using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;

[assembly: AssemblyTitle("Ei Sky • Windows integration")]
[assembly: AssemblyVersion("1.0.1.0")]

internal static class Logon
{
    const string LoginName = "Ei Sky - Start at sign-in";
    const string TaskName = "Ei Sky - Skydive voice button";
    static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Ei Sky");
    static readonly string Button = Path.Combine(Home, @"Helper\EiSkyBotao.exe");
    static readonly string Detector = Path.Combine(Home, "EiSky.exe");

    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int id);
    [DllImport("advapi32.dll", SetLastError=true)] static extern bool OpenProcessToken(IntPtr proc, uint access, out IntPtr token);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,int id);

    // A credential prompt for a different account must not attach a microphone to it.
    static bool SameInteractiveUser(WindowsIdentity who)
    {
        int pid;
        GetWindowThreadProcessId(GetShellWindow(), out pid);
        IntPtr proc=OpenProcess(0x1000,false,pid), token=IntPtr.Zero;
        if(proc==IntPtr.Zero) return false;
        try
        {
            if(!OpenProcessToken(proc,8,out token))return false;
            using(var owner=new WindowsIdentity(token)) return owner.User.Equals(who.User);
        }
        finally
        {
            if(token!=IntPtr.Zero) CloseHandle(token);
            CloseHandle(proc);
        }
    }

    static object Definition(dynamic service, string account, bool login)
    {
        dynamic task=service.NewTask(0);
        task.RegistrationInfo.Description=login ? "Ei Sky | Start the local detector without elevation" : "Ei Sky | Skydive microphone button for the signed-in user";
        task.RegistrationInfo.Author="joaopdalferth";
        task.Principal.UserId=account;
        task.Principal.LogonType=3; // interactive session, no stored password
        task.Principal.RunLevel=login ? 0 : 1;
        task.Settings.Enabled=true;
        task.Settings.Hidden=false;
        task.Settings.AllowDemandStart=true;
        task.Settings.MultipleInstances=2;
        task.Settings.ExecutionTimeLimit="PT0S";
        task.Settings.DisallowStartIfOnBatteries=false;
        task.Settings.StopIfGoingOnBatteries=false;
        task.Settings.StartWhenAvailable=true;
        dynamic trigger=task.Triggers.Create(9);
        trigger.UserId=account;
        trigger.Enabled=true;
        dynamic action=task.Actions.Create(0);
        if(login)
        {
            trigger.Delay="PT5S";
            task.Settings.RestartInterval="PT1M";
            task.Settings.RestartCount=2;
            action.Arguments="--login";
        }
        action.Path=login ? Detector : Button;
        action.WorkingDirectory=Path.GetDirectoryName(login ? Detector : Button);
        return task;
    }

    static bool Owned(dynamic task, string path, string arguments, WindowsIdentity who)
    {
        if(task==null)return true;
        dynamic definition=task.Definition;
        dynamic actions=definition.Actions;
        string user=(string)definition.Principal.UserId;
        return actions.Count==1 && actions.Item(1).Type==0 &&
            String.Equals((string)actions.Item(1).Path,path,StringComparison.OrdinalIgnoreCase) &&
            ((string)actions.Item(1).Arguments ?? "")==arguments &&
            (String.Equals(user,who.Name,StringComparison.OrdinalIgnoreCase) || user==who.User.Value);
    }

    [STAThread] static int Main(string[] args)
    {
        try
        {
            if(args.Length!=1)return 1;
            string mode=args[0];
            using(var who=WindowsIdentity.GetCurrent())
            {
                if(!SameInteractiveUser(who))return 2;
                dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                service.Connect();
                dynamic def=Definition(service,who.Name,false);
                dynamic login=Definition(service,who.Name,true);
                if(login.Actions.Count!=1 || login.Actions.Item(1).Path!=Detector ||
                   login.Actions.Item(1).Arguments!="--login" || login.Principal.RunLevel!=0 ||
                   login.Principal.LogonType!=3 || login.Triggers.Count!=1 ||
                   login.Triggers.Item(1).Delay!="PT5S" || login.Settings.ExecutionTimeLimit!="PT0S" ||
                   def.Principal.RunLevel!=1 || login.XmlText.Length<60)return 3;
                string xml=def.XmlText;
                if(def.Actions.Count!=1 || def.Actions.Item(1).Path!=Button || xml.Length<60)return 3;
                if(mode=="--validate")return 0; // never register a task in the build/test path
                if(!new WindowsPrincipal(who).IsInRole(WindowsBuiltInRole.Administrator))return 4;
                if(!String.Equals(Assembly.GetExecutingAssembly().Location, Path.Combine(Home,@"Helper\Logon.exe"),StringComparison.OrdinalIgnoreCase))return 5;
                if((File.GetAttributes(Home)&FileAttributes.ReparsePoint)!=0 ||
                   (File.GetAttributes(Path.GetDirectoryName(Button))&FileAttributes.ReparsePoint)!=0)return 6;
                dynamic root=service.GetFolder("\\");
                dynamic current=null, detectorTask=null;
                foreach(dynamic t in root.GetTasks(1))
                {
                    if(String.Equals((string)t.Name,TaskName,StringComparison.OrdinalIgnoreCase))current=t;
                    if(String.Equals((string)t.Name,LoginName,StringComparison.OrdinalIgnoreCase))detectorTask=t;
                }
                if(!Owned(current,Button,"",who) || !Owned(detectorTask,Detector,"--login",who))return 7;
                if(mode=="--uninstall" || mode=="--stop")
                {
                    if(current!=null)
                    {
                        if(current.State==4)current.Stop(0);
                        for(int i=0;i<30 && current.State==4;i++)Thread.Sleep(100);
                        if(current.State==4)return 8;
                    }
                    if(mode=="--uninstall")
                    {
                        if(detectorTask!=null)root.DeleteTask(LoginName,0);
                        if(current!=null)root.DeleteTask(TaskName,0);
                    }
                    return 0;
                }
                if((mode!="--install" && mode!="--install-login") || !File.Exists(Detector) || !File.Exists(Button))return 9;
                // A clean install must not overwrite an existing task.
                if(current!=null || detectorTask!=null)return 7;
                dynamic registration=root.RegisterTaskDefinition(TaskName,def,2,who.Name,null,3,null);
                bool added=false;
                try
                {
                    if(mode=="--install-login")
                    {
                        root.RegisterTaskDefinition(LoginName,login,2,who.Name,null,3,null);
                        added=true;
                    }
                    registration.Run(null);
                }
                catch
                {
                    if(added)root.DeleteTask(LoginName,0);
                    root.DeleteTask(TaskName,0);
                    throw;
                }
                return 0;
            }
        }
        catch(COMException ex){return ex.ErrorCode;}
        catch(Exception){return 10;}
    }
}
