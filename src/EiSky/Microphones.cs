using System;
using System.IO;
using System.Windows.Forms;
using NAudio.CoreAudioApi;

namespace EiSky;

internal static class Microphones
{
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EiSky");
    static readonly string FileName=Path.Combine(Folder,"microphone.txt");
    internal static string? Load()
    {
        if(!File.Exists(FileName))return "";
        try {
            var value=File.ReadAllText(FileName).Trim();
            return value.Length>0 ? value : null;
        } catch(IOException) { return null; }
          catch(UnauthorizedAccessException) { return null; }
    }
    internal static MMDevice? Resolve(MMDeviceEnumerator devices,string? selected)
    {
        if(selected==null)return null;
        if(selected.Length==0)return devices.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Console);
        MMDevice? found=null;
        foreach(var device in devices.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active))
        {
            if(found==null && device.ID==selected)found=device;
            else device.Dispose();
        }
        return found;
    }
    internal static void Populate(ToolStripMenuItem menu,Listener listener,Action<string> notify)
    {
        while(menu.DropDownItems.Count>0) {
            var old=menu.DropDownItems[0];
            menu.DropDownItems.RemoveAt(0);
            old.Dispose();
        }
        string label=Ui.Label("Microfone","Microphone");
        string fallback=Ui.Label("Padrão do Windows","Windows default");
        var selected=listener.Selected;
        string current=selected=="" ? fallback : Ui.Label("Indisponível","Unavailable");
        void Add(string id,string text)
        {
            var option=new ToolStripMenuItem(text.Replace("&","&&")){Checked=id==selected};
            option.Click+=(_,_)=>{
                try {
                    Directory.CreateDirectory(Folder);
                    if(id.Length==0)File.Delete(FileName);
                    else {
                        string temp=Path.Combine(Folder,Guid.NewGuid().ToString("N")+".tmp");
                        File.WriteAllText(temp,id);
                        File.Move(temp,FileName,true);
                    }
                    listener.Selected=id;
                    notify(label+": "+text);
                } catch(Exception) {
                    notify(Ui.Label("Não foi possível salvar a escolha.","Could not save the microphone selection."));
                }
            };
            menu.DropDownItems.Add(option);
        }
        try {
            using var devices=new MMDeviceEnumerator();
            if(devices.HasDefaultAudioEndpoint(DataFlow.Capture,Role.Console))
            {
                using var def=devices.GetDefaultAudioEndpoint(DataFlow.Capture,Role.Console);
                fallback+=" ("+def.FriendlyName+")";
                if(selected=="")current=def.FriendlyName;
            }
            Add("",fallback);
            menu.DropDownItems.Add(new ToolStripSeparator());
            foreach(var d in devices.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active))
            using(d) {
                if(selected==d.ID)current=d.FriendlyName;
                Add(d.ID,d.FriendlyName);
            }
        } catch(Exception) {
            if(menu.DropDownItems.Count==0)Add("",fallback);
            menu.DropDownItems.Add(new ToolStripMenuItem(Ui.Label("Não foi possível listar os microfones","Could not list microphones")){Enabled=false});
        }
        menu.Text=label+": "+current.Replace("&","&&");
    }
}
