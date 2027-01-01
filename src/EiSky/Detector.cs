using System;
using System.IO;
using SherpaOnnx;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace EiSky;

sealed class Detector : IDisposable
{
    readonly KeywordSpotter engine;
    readonly VoiceActivityDetector vad;
    OnlineStream stream;
    readonly float[] frame=new float[512];
    int count;

    public Detector(float score = 2.0f, float threshold = .25f, int blanks = 2)
    {
        var cfg = new KeywordSpotterConfig();
        cfg.FeatConfig.SampleRate = 16000;
        cfg.FeatConfig.FeatureDim = 80;
        cfg.ModelConfig.NumThreads = 1;
        cfg.ModelConfig.Provider = "cpu";
        cfg.ModelConfig.Tokens = "model/tokens.txt";
        cfg.ModelConfig.Transducer.Encoder = "model/encoder.onnx";
        cfg.ModelConfig.Transducer.Decoder = "model/decoder.onnx";
        cfg.ModelConfig.Transducer.Joiner = "model/joiner.onnx";
        cfg.KeywordsFile = "model/ei-sky.txt";
        cfg.KeywordsScore = score;
        cfg.KeywordsThreshold = threshold;
        cfg.NumTrailingBlanks = blanks;
        engine = new KeywordSpotter(cfg);
        stream = engine.CreateStream();
        var vc = new VadModelConfig();
        vc.SileroVad.Model = "model/silero_vad.onnx";
        vc.SileroVad.MinSilenceDuration = .44f;
        vc.SileroVad.MinSpeechDuration = .20f;
        vc.SileroVad.MaxSpeechDuration = 15f;
        vc.SileroVad.Threshold = .43f;
        vc.SileroVad.WindowSize = 512;
        vc.NumThreads = 1;
        vc.SampleRate = 16000;
        vad = new VoiceActivityDetector(vc, 25);
    }

    public void Clear()
    {
        vad.Reset(); vad.Clear();
        count = 0;
        Array.Clear(frame);
    }

    string Classify(float[] speech,int lead)
    {
        stream.Dispose();
        stream = engine.CreateStream();
        stream.AcceptWaveform(16000, new float[lead]);
        stream.AcceptWaveform(16000, speech);
        stream.AcceptWaveform(16000, new float[9600]);
        while (engine.IsReady(stream))
        {
            engine.Decode(stream);
            string? word = engine.GetResult(stream).Keyword;
            if (!string.IsNullOrEmpty(word)) return word;
        }
        return "";
    }
    // "Ei" and "Hey" have a vowel before the hiss of the S. Avoid accepting
    // "Sky" alone, and reject long sentences where "sky" was only one word.
    static bool HasTwoParts(float[] speech)
    {
        int n=speech.Length/320;
        Span<float> volume=stackalloc float[n];
        Span<float> treble=stackalloc float[n];
        float peak=0;
        for(int i=0;i<n;i++)
        {
            float v=0,t=0;
            for(int j=i*320+1;j<(i+1)*320;j++){
                float x=speech[j],d=x-speech[j-1]; v+=x*x; t+=d*d;
            }
            volume[i]=MathF.Sqrt(v/319);
            treble[i]=MathF.Sqrt(t/(v+1e-8f));
            peak=Math.Max(peak,volume[i]);
        }
        int before=0,after=0,hiss=0,center=-1,last=0;
        int lastS=-100,voicesSinceS=0;
        for(int i=0;i<n;i++)
        {
            if(volume[i]>.035f*peak && treble[i]>.84f) hiss++;
            else hiss=0;
            if(hiss>=2)
            {
                if(hiss>=3) {
                    if(lastS>=0 && voicesSinceS>=5)return false;
                    lastS=i; voicesSinceS=0;
                }
                if(before>=6 && center<0) center=i;
            }
            if(volume[i]>.08f*peak && treble[i]<.85f){
                voicesSinceS++;
                if(center<0)before++;
                else {after++;last=i;}
            }
        }
        return center>=0 && after>=6 && last-center<=30;
    }
    public string Push(float[] samples)
    {
        int pos=0;
        while(pos<samples.Length)
        {
            int n=Math.Min(samples.Length-pos,512-count);
            Array.Copy(samples,pos,frame,count,n);
            count+=n; pos+=n;
            if(count<512) continue;
            count=0; vad.AcceptWaveform(frame);
            while(!vad.IsEmpty())
            {
                var speech=vad.Front().Samples;
                vad.Pop();
                if(speech.Length is < 5800 or > 30500)continue;
                float peak=0;
                foreach(float x in speech) peak=Math.Max(peak,Math.Abs(x));
                if(peak<.002f || !HasTwoParts(speech)) continue;
                for(int i=0;i<speech.Length;i++) speech[i]*=.65f/peak;
                foreach(int lead in new[]{5040,3600,6400,8320})
                {
                    var got=Classify(speech,lead);
                    if(got.Length>0) return "Ei Sky";
                }
            }
        }
        return "";
    }

    public string FromWave(string path)
    {
        Clear();
        using var wav = new WaveFileReader(path);
        ISampleProvider src = wav.ToSampleProvider();
        if (src.WaveFormat.Channels != 1) throw new Exception("Use áudio mono.");
        if (src.WaveFormat.SampleRate != 16000) src = new WdlResamplingSampleProvider(src, 16000);
        Push(new float[6400]);
        var buf = new float[1280];
        int n;
        while ((n=src.Read(buf,0,buf.Length))>0)
        {
            string got = Push(n == buf.Length ? buf : buf[..n]);
            if (got.Length > 0) return got;
        }
        return Push(new float[12800]);
    }
    public void Dispose() { stream.Dispose(); engine.Dispose(); vad.Dispose(); }
}
