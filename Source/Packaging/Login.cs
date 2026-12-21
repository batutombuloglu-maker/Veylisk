using System;
using System.IO;
using System.Security.Principal;
using System.Runtime.InteropServices;

namespace Liquid {
static class Login {
    // One visible, interactive, least-privilege task per user. No credentials.
    static string Sid {get{return WindowsIdentity.GetCurrent().User.Value;}}
    static string Name {get{return "Liquid Island - "+Sid;}}
    const string Source="Liquid Island / Logon";
    public static string Shortcut {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"LiquidIsland.lnk");}}
    static dynamic Folder(){
        dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
        service.Connect();return service.GetFolder(@"\");
    }
    static dynamic ReadTask(string exe){
        try{
            dynamic task=Folder().GetTask(Name);
            var xml=new System.Xml.XmlDocument{XmlResolver=null};
            xml.LoadXml((string)task.Xml);
            var source=xml.GetElementsByTagName("Source");
            var commands=xml.GetElementsByTagName("Command");
            if(source.Count==1&&source[0].InnerText==Source&&commands.Count==1&&
               string.Equals(commands[0].InnerText,exe,StringComparison.OrdinalIgnoreCase))return task;
        }catch{}
        return null;
    }
    static dynamic Link(){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        return shell.CreateShortcut(Shortcut);
    }
    public static bool OwnLink(string exe){
        return File.Exists(Shortcut)&&string.Equals((string)Link().TargetPath,exe,StringComparison.OrdinalIgnoreCase);
    }
    public static bool Early(string exe){
        try{dynamic task=ReadTask(exe);return task!=null&&(bool)task.Enabled;}catch{return false;}
    }
    public static bool Enabled(string exe){
        try{return OwnLink(exe)||Early(exe);}catch{return false;}
    }
    public static void Disable(string exe){
        if(ReadTask(exe)!=null)Folder().DeleteTask(Name,0);
        if(OwnLink(exe))File.Delete(Shortcut);
    }
    public static bool Enable(string exe){
        dynamic previous=ReadTask(exe);
        try{
            if(previous!=null)previous.Enabled=true;
            else{
                dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
                service.Connect();
                dynamic task=service.NewTask(0);
                task.RegistrationInfo.Description="Liquid Island • Oturum açıldığında başlat / Start at sign-in";
                task.RegistrationInfo.Source=Source;
                task.Principal.UserId=Sid;
                task.Principal.LogonType=3;
                task.Principal.RunLevel=0;
                task.Settings.ExecutionTimeLimit="PT0S";
                task.Settings.MultipleInstances=2;
                task.Settings.StartWhenAvailable=true;
                task.Settings.Priority=5;
                task.Settings.DisallowStartIfOnBatteries=false;
                task.Settings.StopIfGoingOnBatteries=false;
                task.Settings.AllowDemandStart=true;
                task.Settings.Hidden=false;
                dynamic trigger=task.Triggers.Create(9);
                trigger.UserId=Sid;trigger.Enabled=true;
                dynamic action=task.Actions.Create(0);
                action.Path=exe;action.WorkingDirectory=Path.GetDirectoryName(exe);
                service.GetFolder(@"\").RegisterTaskDefinition(Name,task,2,Sid,null,3,null);
            }
            if(Early(exe)){
                if(OwnLink(exe))File.Delete(Shortcut);
                return true;
            }
        }catch(COMException){}catch(UnauthorizedAccessException){}
        if(!OwnLink(exe)){
            if(File.Exists(Shortcut))throw new IOException("Shortcut in use");
            dynamic link=Link();link.TargetPath=exe;link.WorkingDirectory=Path.GetDirectoryName(exe);link.Save();
        }
        return false;
    }
}
}
