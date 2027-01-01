using System;
using System.Text;
using System.Diagnostics;
using System.Security.Principal;
using System.IO;
using System.IO.Pipes;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using System.Reflection;

[assembly: AssemblyTitle("Ei Sky • Controle do microfone do Skydive")]
[assembly: AssemblyDescription("Ativa somente a voz na barra do Skydive a pedido do Ei Sky")]
[assembly: AssemblyVersion("1.0.0.0")]
class EiSkyBotao
{
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder text,int size);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint flags, bool inherit,uint access);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr t,int index,StringBuilder b,int count,out int used);
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out int pid);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit,int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h,uint flags,StringBuilder b,ref int length);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetPackageFamilyName(IntPtr h,ref int size,StringBuilder name);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m,ref MonitorInfo info);
    [StructLayout(LayoutKind.Sequential)] struct Rect{public int left,top,right,bottom;}
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo{public int size;public Rect monitor,work;public int flags;}
    static readonly int session=Process.GetCurrentProcess().SessionId;
    static readonly string detector=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Ei Sky\EiSky.exe");
    static bool SameSession(int pid)
    {
        using(var p=Process.GetProcessById(pid))return p.SessionId==session;
    }
    static bool VerifyProcess(int pid,bool sky)
    {
        if(pid<=0 || !SameSession(pid))return false;
        var h=OpenProcess(0x1000,false,pid);
        if(h==IntPtr.Zero)return false;
        try
        {
            var b=new StringBuilder(1024);int n=b.Capacity;
            if(!QueryFullProcessImageName(h,0,b,ref n))return false;
            var path=b.ToString();
            if(!sky)return path.Equals(detector,StringComparison.OrdinalIgnoreCase);
            if(!path.EndsWith(@"\app\resources\skydive\Skydive.exe",StringComparison.OrdinalIgnoreCase))return false;
            n=b.Capacity;
            return GetPackageFamilyName(h,ref n,b)==0 && b.ToString()=="OpenAI.Codex_2p2nqsd0c76g0";
        }
        finally {CloseHandle(h);}
    }
    static bool OnDesktop()
    {
        var desktop=OpenInputDesktop(0,false,1);
        if(desktop==IntPtr.Zero)return false;
        try{var b=new StringBuilder(256);int used;return GetUserObjectInformation(desktop,2,b,512,out used) && b.ToString()=="Default";}
        finally{CloseDesktop(desktop);}
    }
    static bool IsBar(IntPtr h,out int pid)
    {
        pid=0;
        if(h==IntPtr.Zero || !IsWindowVisible(h) || GetForegroundWindow()!=h)return false;
        var c=new StringBuilder(100);
        GetClassName(h,c,c.Capacity);
        if(c.ToString()!="WinUIDesktopWin32WindowClass")return false;
        GetWindowThreadProcessId(h,out pid);
        if(!VerifyProcess(pid,true) || !OnDesktop())return false;
        Rect r;
        var mi=new MonitorInfo();mi.size=Marshal.SizeOf(mi);
        if(!GetWindowRect(h,out r) || !GetMonitorInfo(MonitorFromWindow(h,0),ref mi))return false;
        int height=r.bottom-r.top,width=r.right-r.left;
        return Math.Abs(r.top-mi.monitor.top)<=90 && Math.Abs(r.left-mi.monitor.left)<40 &&
            Math.Abs(r.right-mi.monitor.right)<40 && height>=32 && height<=860 && width>height*1.6;
    }
    static bool Match(string name,params string[] labels)
    {
        foreach(var s in labels) if(name.StartsWith(s,StringComparison.OrdinalIgnoreCase))return true;
        return false;
    }
    static byte CheckButton(bool activate)
    {
        IntPtr h=GetForegroundWindow();int pid;
        if(!IsBar(h,out pid))return 10;
        var root=AutomationElement.FromHandle(h);
        var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
        foreach(AutomationElement item in buttons)
        {
            var v=item.Current;
            if(v.ProcessId!=pid || v.IsOffscreen || !v.IsEnabled)continue;
            string label=v.Name;
            if(Match(label,"Mute microphone","Silenciar microfone","Listening","Ouvindo"))return 3;
            if(!Match(label,"Speak to Skydive","Unmute microphone","Falar com o Skydive","Fale com o Skydive","Reativar microfone","Ativar microfone")){
                if(v.AutomationId=="Mic")return 12;
                continue;
            }
            if(v.AutomationId!="" && v.AutomationId!="Mic")continue;
            object pattern;
            if(!item.TryGetCurrentPattern(InvokePattern.Pattern,out pattern))continue;
            if(!activate)return 1;
            int check;
            if(!IsBar(h,out check) || check!=pid || item.Current.Name!=label || GetForegroundWindow()!=h)return 10;
            ((InvokePattern)pattern).Invoke();
            return 2;
        }
        return 12; // Unsupported UI. Do not guess coordinates or send keystrokes.
    }
    [MTAThread] static void Main()
    {
        bool unique;
        using(var mutex=new Mutex(true,@"Local\EiSky.Desktop.Button.v1",out unique))
        {
            if(!unique)return;
            string pipeName="EiSky.Desktop.Button.v1."+session;
            while(true)
            {
                try
                {
                    using(var pipe=new NamedPipeClientStream(".",pipeName,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Anonymous))
                    {
                        pipe.Connect(170);
                        int server;
                        if(GetNamedPipeServerProcessId(pipe.SafePipeHandle,out server) && VerifyProcess(server,false))
                        {
                            byte[] data=new byte[1];
                            var read=pipe.ReadAsync(data,0,1);
                            if(read.Wait(800) && read.Result==1 && (data[0]==0 || data[0]==1))
                            {
                                byte result=15;
                                try{result=CheckButton(data[0]==1);}catch{}
                                pipe.WriteByte(result);
                                pipe.Flush();
                            }
                        }
                    }
                }
                catch(Exception){}
                Thread.Sleep(170);
            }
        }
    }
}
