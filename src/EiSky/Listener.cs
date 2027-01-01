using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace EiSky;

sealed class Listener
{
    public volatile bool Paused;
    public volatile bool Done;
    public volatile bool Preview;
    public long Frames;
    public string State = "Iniciando";
    public string CurrentDevice = "";
    public int Failures;
    public Action<string,bool> OnState=(_,_)=>{};
    public void Report(string state,bool notify=false)
    {
        if(state==State && !notify) return;
        State=state;
        OnState(state,notify);
    }

    public void Run()
    {
        using var detector=new Detector();
        while(!Done)
        {
            if(!Skydive.Unlocked() || Paused)
            {
                Report(Paused?"Pausado":"Sessão bloqueada");
                Thread.Sleep(250);
                continue;
            }
            try
            {
                detector.Clear();
                Capture(detector);
            }
            catch(Exception error)
            {
                Failures++;
                Report("Falha no microfone. Nova tentativa em 5 s ("+error.GetType().Name+")",Failures==1);
                for(int n=0;n<50 && !Done && !Paused;n++)Thread.Sleep(100);
            }
        }
    }
    void Capture(Detector detector)
    {
        using var devices=new MMDeviceEnumerator();
        using var device=devices.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Console);
        var id=device.ID;
        CurrentDevice=device.FriendlyName;
        using var mic=new WasapiCapture(device,true,65);
        var buffer=new BufferedWaveProvider(mic.WaveFormat)
        {
            BufferDuration=TimeSpan.FromSeconds(3), ReadFully=false, DiscardOnBufferOverflow=true
        };
        ISampleProvider mono=buffer.ToSampleProvider();
        if(mono.WaveFormat.Channels==2)mono=new StereoToMonoSampleProvider(mono);
        else if(mono.WaveFormat.Channels>2)
        {
            var select=new MultiplexingSampleProvider(new[]{mono},1);
            select.ConnectInputToOutput(0,0);
            mono=select;
        }
        if(mono.WaveFormat.SampleRate!=16000)mono=new WdlResamplingSampleProvider(mono,16000);
        int closed=0;
        mic.DataAvailable+=(_,e)=>buffer.AddSamples(e.Buffer,0,e.BytesRecorded);
        mic.RecordingStopped+=(_,_)=>Interlocked.Exchange(ref closed,1);
        mic.StartRecording();
        var check=Stopwatch.StartNew();
        var last=Stopwatch.StartNew();
        long nextAllowed=0;
        var data=new float[1600];
        try
        {
            while(!Paused && !Done && Volatile.Read(ref closed)==0)
            {
                Thread.Sleep(45);
                if(!Skydive.Unlocked())break;
                if(check.ElapsedMilliseconds>2600)
                {
                    using var current=devices.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Console);
                    if(current.ID!=id)break;
                    check.Restart();
                }
                if(last.ElapsedMilliseconds>7000)throw new TimeoutException();
                if(buffer.BufferedBytes<buffer.WaveFormat.AverageBytesPerSecond/9)continue;
                int n=mono.Read(data,0,data.Length);
                if(n==0)continue;
                last.Restart();
                Interlocked.Add(ref Frames,n);
                if(Frames==n || State.StartsWith("Falha") || State=="Pausado" || State=="Sessão bloqueada" || State=="Iniciando")
                    Report("Aguardando Ei Sky ou Hey Sky");
                if(Environment.TickCount64<nextAllowed) continue;
                if(nextAllowed>0) { nextAllowed=0; Report("Aguardando Ei Sky ou Hey Sky"); }
                if(detector.Push(n==data.Length?data:data[..n])=="")continue;
                detector.Clear();
                if(Paused || Done || !Skydive.Unlocked())continue;
                try
                {
                    if(Preview)Report("Frase reconhecida. Teste local concluído",true);
                    else
                    {
                        Report("Chamando o Skydive");
                        var result=Skydive.Wake(false,()=>Paused || Done || Preview);
                        try {
                            var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EiSky");
                            Directory.CreateDirectory(folder);
                            File.WriteAllText(Path.Combine(folder,"ultimo-acionamento.txt"),$"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {Ui.Status(result)}");
                        } catch(IOException) {}
                        Report(result,!result.Contains("está ouvindo"));
                    }
                }
                catch(Exception) {Report("Não foi possível abrir o Skydive",true);}
                buffer.ClearBuffer();
                last.Restart();
                nextAllowed=Environment.TickCount64+4500;
            }
        }
        finally { mic.StopRecording(); buffer.ClearBuffer(); detector.Clear(); }
        if(Volatile.Read(ref closed)!=0 && !Paused && !Done)Thread.Sleep(350);
    }
}
