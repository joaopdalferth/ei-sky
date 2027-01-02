using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Security.Principal;

namespace EiSky;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        using var identity=WindowsIdentity.GetCurrent();
        if(new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
        {
            MessageBox.Show(Ui.Label("Abra o Ei Sky pelo menu Iniciar, sem privilégios de administrador.","Open Ei Sky from Start without administrator privileges."),"Ei Sky");
            return 5;
        }
        if (args.Length == 2 && args[0]=="--status") { File.WriteAllText(args[1],Skydive.Status()); return 0; }
        if (args.Length == 3 && args[0]=="--preview")
        {
            using var detector=new Detector();
            var test=detector.FromWave(args[1])!="" ? Skydive.Wake(true) : "Frase não reconhecida";
            File.WriteAllText(args[2],test);return 0;
        }
        if (args.Length == 2 && args[0]=="--check")
        {
            var l=new Listener{Preview=true};
            var t=Task.Run(l.Run);
            Thread.Sleep(3400);
            var n=Interlocked.Read(ref l.Frames);
            l.Paused=true;
            Thread.Sleep(800);
            var b=Interlocked.Read(ref l.Frames);
            Thread.Sleep(700);
            var c=Interlocked.Read(ref l.Frames);
            l.Paused=false;
            Thread.Sleep(1900);
            l.Done=true;
            t.Wait(2500);
            File.WriteAllText(args[1],$"{l.CurrentDevice}. Amostras {n}, pausado {b} / {c}, retomado {l.Frames}. Falhas {l.Failures}. {l.State}.");
            return n>0 && b==c && l.Frames>c && l.Failures==0?0:1;
        }
        if (args.Length == 6 && args[0]=="--test")
        {
            using var engine = new Detector(float.Parse(args[3]),float.Parse(args[4]),int.Parse(args[5]));
            using var results = File.CreateText(args[2]);
            foreach(var file in Directory.GetFiles(args[1],"*.wav").Order())
                results.WriteLine(Path.GetFileName(file)+"|"+engine.FromWave(file));
            return 0;
        }
        using var mutex=new Mutex(true,@"Local\EiSky.Desktop.Listener.v1",out bool unique);
        if(!unique)return 0;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using var tray = new Tray(args.Contains("--login"));
        Application.Run(tray);
        return 0;
    }
}

sealed class Tray : ApplicationContext
{
    readonly NotifyIcon icon=new();
    readonly Icon active=new("sky.ico"),paused=new("pause.ico");
    readonly ContextMenuStrip menu=new();
    readonly Listener listener=new();
    readonly Control ui=new();
    readonly ToolStripMenuItem state=new("Iniciando…"){Enabled=false};
    readonly ToolStripMenuItem input=new("Microfone padrão");
    readonly ToolStripMenuItem pause=new("Pausar escuta local");
    readonly ToolStripMenuItem test=new("Testar frase sem abrir o Skydive"){CheckOnClick=true};
    readonly Task worker;
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EiSky");
    static void WriteStatus(string s)
    {
        try {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder,"estado.txt"),$"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {s}");
        } catch {}
    }
    public Tray(bool login)
    {
        ui.CreateControl();
        pause.Text=Ui.Label("Pausar escuta local","Pause local listening");
        state.Text=Ui.Label("Iniciando…","Starting…");
        test.Text=Ui.Label("Testar frase sem abrir o Skydive","Test the phrase without opening Skydive");
        icon.Text=Ui.Label("Ei Sky • Iniciando","Ei Sky • Starting");
        icon.Icon=active;
        menu.Items.AddRange(new ToolStripItem[]{new ToolStripMenuItem("Ei Sky  ·  Hey Sky"){Enabled=false},state,input,new ToolStripSeparator(),pause,test});
        menu.Items.Add(Ui.Label("Abrir Skydive","Open Skydive"),null,(_,_)=>{try{Skydive.Launch();}catch{Notify("Não foi possível abrir o Skydive");}});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Ui.Label("Sair do Ei Sky","Quit Ei Sky"),null,(_,_)=>ExitThread());
        pause.Click+=(_,_)=> {
            listener.Paused=!listener.Paused;
            pause.Text=listener.Paused?Ui.Label("Retomar escuta local","Resume local listening"):Ui.Label("Pausar escuta local","Pause local listening");
            icon.Icon=listener.Paused?paused:active;
            if(listener.Paused)test.Checked=false;
            test.Enabled=!listener.Paused;
        };
        test.CheckedChanged+=(_,_)=> {
            listener.Preview=test.Checked;
            if(test.Checked) Notify(Ui.Label("Diga “Ei Sky” ou “Hey Sky”. Desmarque o teste para voltar a abrir o Skydive.","Say “Ei Sky” or “Hey Sky”. Uncheck test mode to open Skydive again."));
            Display(listener.State,false);
        };
        icon.ContextMenuStrip=menu;
        icon.Visible=true;
        icon.DoubleClick+=(_,_)=>pause.PerformClick();
        menu.Opening+=(_,_)=>Microphones.Populate(input, listener, Notify);
        listener.OnState=(s,notify)=> {
            if(listener.Done || ui.IsDisposed)return;
            try {ui.BeginInvoke(()=>Display(s,notify));}catch(InvalidOperationException){}
        };
        if(login)Task.Run(StartAtLogin);
        worker=Task.Run(()=>{
            try{ listener.Run(); }
            catch(Exception ex){ listener.Report("Erro ao iniciar a escuta ("+ex.GetType().Name+")",true); }
        });
    }
    async Task StartAtLogin()
    {
        void Log(string message, bool reset=false)
        {
            try {
                Directory.CreateDirectory(Folder);
                var file=Path.Combine(Folder,"login.txt");
                var line=$"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}{Environment.NewLine}";
                if(reset)File.WriteAllText(file,line);
                else File.AppendAllText(file,line);
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        void Alert(string message)
        {
            Log(message);
            try { ui.BeginInvoke(()=>{if(!listener.Done)Notify(message);}); }
            catch(InvalidOperationException) {}
        }
        bool Cancelled() => listener.Done || listener.Paused || listener.Preview;
        var startup=new Startup();
        Log(Ui.Label("Ei Sky iniciado","Ei Sky started"),true);
        while(!Cancelled())
        {
            bool unlocked=Skydive.Unlocked();
            int pid=unlocked ? Skydive.Pid() : 0;
            bool setup=pid!=0 && Skydive.SetupVisible();
            var step=startup.Tick(Cancelled(),unlocked,pid!=0,setup);
            switch(step)
            {
                case Startup.Step.Ready:
                    Log(Ui.Label("Skydive aberto","Skydive is running")); return;
                case Startup.Step.Setup:
                    Alert(Ui.Label("Conclua a configuração no Skydive. Se o atalho estiver ocupado, use o ícone do Skydive na barra de tarefas.",
                        "Finish setting up Skydive. If the shortcut is unavailable, use its taskbar icon.")); return;
                case Startup.Step.Failed:
                    Alert(Ui.Label("O Skydive não abriu. Confira o ChatGPT e diga Ei Sky para tentar novamente.",
                        "Skydive did not open. Check ChatGPT and say Hey Sky to try again.")); return;
                case Startup.Step.Stop: return;
                case Startup.Step.Show:
                case Startup.Step.Launch:
                    try {
                        if(Cancelled())return;
                        if(step==Startup.Step.Show && (!Skydive.SetupVisible() || Skydive.UsingMic(pid)))return;
                        Log(step==Startup.Step.Show ? Ui.Label("Solicitando a barra","Requesting the bar") :
                            Ui.Label("Abrindo o Skydive","Opening Skydive"));
                        Skydive.Launch();
                    } catch(Exception ex) { Log(ex.GetType().Name); }
                    break;
            }
            await Task.Delay(1000);
        }
    }
    void Display(string s,bool notify)
    {
        state.Text=(listener.Preview?Ui.Label("Teste local • ","Local test • "):"")+Ui.Status(s);
        icon.Text=("Ei Sky • "+state.Text);
        WriteStatus(state.Text);
        if(notify)Notify(s);
    }
    void Notify(string s)=>icon.ShowBalloonTip(3500,"Ei Sky",Ui.Status(s),ToolTipIcon.Info);
    protected override void ExitThreadCore()
    {
        listener.Done=true;
        worker.Wait(1500);
        icon.Visible=false;
        icon.Dispose();
        ui.Dispose();
        menu.Dispose();
        active.Dispose();
        paused.Dispose();
        WriteStatus(Ui.Label("Encerrado","Closed"));
        base.ExitThreadCore();
    }
}
