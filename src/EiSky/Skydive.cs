using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using Microsoft.Win32.SafeHandles;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace EiSky;

static class Skydive
{
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(SafePipeHandle h,out int pid);
    static byte AskHelper(bool preview,Func<bool>? cancel=null)
    {
        try
        {
            using var me=Process.GetCurrentProcess();
            var channel="EiSky.Desktop.Button.v1."+me.SessionId;
            using var pipe=new NamedPipeServerStream(channel,PipeDirection.InOut,1,
                PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly|PipeOptions.FirstPipeInstance);
            using var deadline=new CancellationTokenSource(3000);
            pipe.WaitForConnectionAsync(deadline.Token).GetAwaiter().GetResult();
            if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out var client))return 20;
            var helper=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Ei Sky\Helper\EiSkyBotao.exe");
            using var p=Process.GetProcessById(client);
            if(p.SessionId!=me.SessionId || !Identity(client).path.Equals(helper,StringComparison.OrdinalIgnoreCase))return 21;
            if(!preview && (cancel?.Invoke()==true || !Unlocked() || !LauncherFocused(Pid())))return 10;
            pipe.WriteByte((byte)(preview?0:1));
            var result=new byte[1];
            return pipe.ReadAsync(result,0,1,deadline.Token).GetAwaiter().GetResult()==1?result[0]:(byte)22;
        }
        catch(OperationCanceledException){return 23;}
        catch(Exception){return 24;}
    }
    const string AppId = @"shell:AppsFolder\OpenAI.Codex_2p2nqsd0c76g0!Skydive";
    delegate bool EnumCallback(nint hwnd, nint data);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback fn, nint data);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(nint parent, EnumCallback fn, nint data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(nint hwnd, StringBuilder name, int cap);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(nint hwnd, StringBuilder name, int cap);
    [DllImport("user32.dll")] static extern nint OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] static extern bool CloseDesktop(nint desk);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformation(nint target, int index, StringBuilder buf, int size, out int used);

    public static bool Unlocked()
    {
        var h = OpenInputDesktop(0,false,1);
        if (h == 0) return false;
        try {
            var b=new StringBuilder(256);
            return GetUserObjectInformation(h,2,b,512,out _) && b.ToString().Equals("Default",StringComparison.OrdinalIgnoreCase);
        } finally { CloseDesktop(h); }
    }
    static string WinClass(nint h) { var b=new StringBuilder(150); GetClassName(h,b,b.Capacity); return b.ToString(); }
    static string Title(nint h) { var b=new StringBuilder(150); GetWindowText(h,b,b.Capacity); return b.ToString(); }
    [DllImport("kernel32.dll")] static extern nint OpenProcess(uint access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint h);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern bool QueryFullProcessImageName(nint proc,uint flags,StringBuilder text,ref int length);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern int GetPackageFamilyName(nint process,ref int length,StringBuilder name);
    static (string path,string family) Identity(int pid)
    {
        var h=OpenProcess(0x1000,false,pid);
        if(h==0)return ("","");
        try {
            var b=new StringBuilder(1024);int n=b.Capacity;
            var p=QueryFullProcessImageName(h,0,b,ref n)?b.ToString():"";
            n=b.Capacity;
            return (p,GetPackageFamilyName(h,ref n,b)==0?b.ToString():"");
        } finally { CloseHandle(h); }
    }
    public static int Pid()
    {
        using var self = Process.GetCurrentProcess();
        foreach(var proc in Process.GetProcessesByName("Skydive"))
        using(proc)
        try {
            if (proc.SessionId != self.SessionId) continue;
            var (path,family)=Identity(proc.Id);
            if (family!="OpenAI.Codex_2p2nqsd0c76g0") continue;
            if (path.EndsWith(@"\app\resources\skydive\Skydive.exe",StringComparison.OrdinalIgnoreCase) &&
                path.Contains(@"\WindowsApps\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase) &&
                path.Contains(@"__2p2nqsd0c76g0\",StringComparison.OrdinalIgnoreCase)) return proc.Id;
        } catch { }
        return 0;
    }
    static List<nint> Windows(int pid,bool child=false)
    {
        var windows=new List<nint>();
        if (pid==0) return windows;
        EnumWindows((h,_)=>{
            GetWindowThreadProcessId(h,out var owner);
            if (owner==pid && IsWindowVisible(h) && WinClass(h)=="WinUIDesktopWin32WindowClass")
            {
                windows.Add(h);
                if(child) EnumChildWindows(h,(c,_)=>{ if(IsWindowVisible(c)) windows.Add(c);return true; },0);
            }
            return true;
        },0);
        return windows;
    }
    static bool IsSetup(nint h) => Title(h).Contains("Set Up", StringComparison.OrdinalIgnoreCase)
        || Title(h).Contains("Configurar",StringComparison.OrdinalIgnoreCase);
    public static bool UsingMic(int pid)
    {
        if(pid==0) return false;
        using var devices=new MMDeviceEnumerator();
        foreach (var device in devices.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active))
        using(device)
        {
            var sessions=device.AudioSessionManager.Sessions;
            for(int i=0;i<sessions.Count;i++)
            {
                using var s=sessions[i];
                if (s.GetProcessID==pid && s.State==AudioSessionState.AudioSessionStateActive) return true;
            }
        }
        return false;
    }
    public static string Status()
    {
        var sb=new StringBuilder();
        int pid=Pid();
        foreach(var p in Process.GetProcessesByName("Skydive")) using(p) sb.AppendLine($"{p.Id} {Identity(p.Id)}");
        sb.AppendLine($"PID={pid} desbloqueado={Unlocked()} micSkydive={UsingMic(pid)}");
        using (var mm=new MMDeviceEnumerator())
        using (var def=Microphones.Resolve(mm,Microphones.Load()))
        { sb.AppendLine(def==null ? "Entrada indisponível" : $"Entrada Ei Sky={def.FriendlyName}, mudo={def.AudioEndpointVolume.Mute}"); }
        if (LauncherFocused(pid))sb.AppendLine("Sondagem do botão sem ativar: "+AskHelper(true));
        foreach(var h in Windows(pid,true))
        {
            var node=AutomationElement.FromHandle(h);
            sb.AppendLine($"{h} {WinClass(h)} setup={IsSetup(h)} {node.Current.BoundingRectangle}");
            var items=node.FindAll(TreeScope.Descendants,Condition.TrueCondition);
            sb.AppendLine($"controles={items.Count}");
            foreach(AutomationElement item in items)
            {
                var c=item.Current;
                if(c.ControlType!=ControlType.Button && c.ControlType!=ControlType.CheckBox && c.AutomationId!="Mic")continue;
                var label=c.Name.Length>85 ? "..." : c.Name;
                sb.AppendLine($"{c.AutomationId} {label} {c.BoundingRectangle} off={c.IsOffscreen} enabled={c.IsEnabled} invoke={item.TryGetCurrentPattern(InvokePattern.Pattern,out _)}");
            }
        }
        return sb.ToString();
    }
    public static void Launch()
    {
        if(!Unlocked()) return;
        // Reuse the verified ChatGPT package even when Skydive is already running.
        // The AppsFolder shortcut may leave the existing bar in the background.
        using var self=Process.GetCurrentProcess();
        var processes=Process.GetProcessesByName("ChatGPT");
        try {
            foreach(var proc in processes)
            try {
                if(proc.SessionId!=self.SessionId)continue;
                var (path,family)=Identity(proc.Id);
                if(family!="OpenAI.Codex_2p2nqsd0c76g0" ||
                   !path.Contains(@"\WindowsApps\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase) ||
                   !path.EndsWith(@"__2p2nqsd0c76g0\app\ChatGPT.exe",StringComparison.OrdinalIgnoreCase))continue;
                if(!Unlocked())return;
                using var app=Process.Start(new ProcessStartInfo(path,"--open-skydive"){UseShellExecute=false});
                if(app!=null)return;
            } catch(InvalidOperationException) {} catch(System.ComponentModel.Win32Exception) { break; }
        } finally { foreach(var proc in processes)proc.Dispose(); }
        if(!Unlocked())return;
        using var start=Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),AppId){ UseShellExecute=false });
    }
    public static bool SetupVisible() => Windows(Pid()).Any(IsSetup);
    static AutomationElement? Mic(int pid)
    {
        foreach(var h in Windows(pid,true))
        {
            if(IsSetup(h)) continue;
            var window = AutomationElement.FromHandle(h);
            var item = window.FindFirst(TreeScope.Descendants,new AndCondition(
                new PropertyCondition(AutomationElement.AutomationIdProperty,"Mic"),
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)
            ));
            if(item!=null && item.Current.ProcessId==pid && !item.Current.IsOffscreen && item.Current.IsEnabled) return item;
        }
        return null;
    }
    static bool LauncherFocused(int pid)
    {
        var hwnd=GetForegroundWindow();
        if (hwnd==0 || !Windows(pid).Contains(hwnd) || IsSetup(hwnd)) return false;
        var r=AutomationElement.FromHandle(hwnd).Current.BoundingRectangle;
        // Only the narrow floating input bar, never a settings or onboarding window.
        return !r.IsEmpty && r.Width>=160 && r.Height>=30 && r.Height<=860 && r.Width/r.Height>=1.6
            && System.Windows.Forms.Screen.AllScreens.Any(s=>Math.Abs(s.Bounds.Top-r.Top)<70);
    }
    public static string Wake(bool preview=false, Func<bool>? cancel=null)
    {
        if(!Unlocked())return "Sessão bloqueada";
        int pid=Pid();
        if(UsingMic(pid))return "O Skydive já está ouvindo";
        // Request the normal launcher, never invoke a setup or permission control.
        if(!LauncherFocused(pid)) Launch();
        AutomationElement? mic;
        var start=Stopwatch.StartNew();
        byte reply=0;
        while(start.Elapsed.TotalSeconds<12 && Unlocked())
        {
            Thread.Sleep(130);
            if(cancel?.Invoke()==true)return "Cancelado";
            pid=Pid();
            if(pid==0)continue;
            if(UsingMic(pid))return "O Skydive está ouvindo";
            if(Windows(pid).Any(IsSetup)) {
                if(start.ElapsedMilliseconds<2200)continue;
                return "Conclua a configuração no Skydive";
            }
            mic=Mic(pid);
            if(mic!=null && LauncherFocused(pid))
            {
                var label=mic.Current.Name;
                if(label.StartsWith("Mute microphone",StringComparison.OrdinalIgnoreCase)
                    || label.StartsWith("Silenciar",StringComparison.OrdinalIgnoreCase))return "O Skydive já está ouvindo";
                if(!label.StartsWith("Speak to Skydive",StringComparison.OrdinalIgnoreCase)
                    && !label.StartsWith("Unmute microphone",StringComparison.OrdinalIgnoreCase)
                    && !label.StartsWith("Falar com",StringComparison.OrdinalIgnoreCase)
                    && !label.StartsWith("Reativar microfone",StringComparison.OrdinalIgnoreCase))continue;
                if(mic.TryGetCurrentPattern(InvokePattern.Pattern,out var pattern))
                {
                    if(preview)return "Botão de voz disponível";
                    if(!Unlocked() || UsingMic(pid) || !LauncherFocused(pid) || cancel?.Invoke()==true)return "Ativação dispensada";
                    ((InvokePattern)pattern).Invoke();
                    reply=2;
                    break;
                }
            }
            if(start.Elapsed.TotalMilliseconds>380 && LauncherFocused(pid)
                && new[]{16,17,18,91,92}.All(k=>GetAsyncKeyState(k)>=0))
            {
                if(!Unlocked() || UsingMic(pid) || !LauncherFocused(pid))return "Ativação dispensada";
                if(cancel?.Invoke()==true)return "Cancelado";
                reply=AskHelper(preview,cancel);
                if(preview)return "Sondagem do botão sem ativar: "+reply;
                if(reply==3)return "O Skydive já está ouvindo";
                if(reply is 10 or 12 or 13 && start.ElapsedMilliseconds<2200)continue;
                if(reply!=2)return "Confira o botão do Skydive (código "+reply+")";
                break;
            }
        }
        if(reply==0)return "Não foi possível abrir o Skydive";
        for(int n=0;n<24 && Unlocked();n++)
        {
            if(UsingMic(pid))return "O Skydive está ouvindo";
            Thread.Sleep(200);
        }
        return "O Skydive não iniciou a voz (código "+reply+")";
    }
}
