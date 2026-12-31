using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;

namespace Liquid {
// Public fields are populated by JavaScriptSerializer.
#pragma warning disable 0649
sealed class StudyState {
    public string date,rev,title,subject,phase,ack,error;
    public int round,rounds,seconds,total,done,missed,position,minutes,questions;
    public bool running,blocked,watch;
    public long ends,saved,watchStart;
    internal static long Now {get{return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();}}
    internal int Left {get{return running?(int)Math.Max(0,(ends-Now+999)/1000):seconds;}}
    internal double Elapsed {get{return (saved+(watch?Math.Max(0,Now-watchStart):0))/1000.0;}}
    internal bool Valid {
        get{return rev!=null&&rev.Length<=80&&rev.Length>0&&title!=null&&title.Length<=160&&subject!=null&&subject.Length<=50
          &&total>=0&&done>=0&&missed>=0&&done<=total&&missed<=total-done&&position>=0&&position<=total
          &&minutes>=0&&minutes<=1440&&questions>=0&&questions<=100000&&seconds>=0&&saved>=0
          &&ends>=0&&ends<9000000000000000L&&watchStart>=0&&saved<9000000000000000L;}
    }
}
#pragma warning restore 0649
// The pipe is created only after the user selects the second Focus page.
// One authenticated local client, no TCP port and no saved study records.
static class StudyLink {
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Procats");
    static readonly string Program=Path.Combine(Folder,"Procats.exe");
    static string Descriptor {get{return Path.Combine(Core.Dir,"study-link");}}
    static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=8192,RecursionLimit=4};
    static NamedPipeServerStream pipe;
    static int epoch;
    static string pending;
    static DateTime sent,heard,probe;
    internal static bool Available,Locked;
    internal static StudyState State;
    internal static bool Busy {get{return pending!=null;}}
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetNamedPipeClientProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle h,out uint id);

    static bool Expected(NamedPipeServerStream stream){
        uint pid;
        if(!GetNamedPipeClientProcessId(stream.SafePipeHandle,out pid))return false;
        using(var client=Process.GetProcessById((int)pid))
            return string.Equals(client.MainModule.FileName,Program,StringComparison.OrdinalIgnoreCase);
    }
    internal static void OpenApp(){
        if(!Core.Testing&&File.Exists(Program))try{
            Process.Start(new ProcessStartInfo(Program){UseShellExecute=false,WorkingDirectory=Folder});
        }catch{Tell("open");}
    }
    static void Tell(string result){if(Core.Top!=null&&!Core.Quitting)Core.Top.StudyResult(result);}
    static void Refresh(){if(Core.Top!=null&&!Core.Quitting)Core.Top.RefreshStudy();}
    internal static void Stop(){
        epoch++;
        var p=pipe;pipe=null;State=null;pending=null;
        if(p!=null){
            try{p.Dispose();}catch{}
            try{File.Delete(Descriptor);}catch{}
        }
    }
    internal static void Check(){
        if(Core.Testing||Core.Quitting)return;
        var now=DateTime.UtcNow;
        if(now>=probe){
            probe=now.AddSeconds(15);
            bool found=File.Exists(Program)&&File.Exists(Path.Combine(Folder,"resources","app.asar"));
            if(Available!=found){Available=found;if(!found)Stop();Refresh();}
        }
        if(Locked||!Available||!Core.C.StudyLinkEnabled){if(pipe!=null)Stop();return;}
        if(pipe==null&&now>=retry){Listen();return;}
        if(pending!=null&&(now-sent).TotalSeconds>8){Tell("sync");Stop();Refresh();}
        else if(State!=null&&(now-heard).TotalSeconds>32){Stop();Refresh();}
    }
    static DateTime retry;
    static async Task Write(NamedPipeServerStream p,object data){
        byte[] bytes=Encoding.UTF8.GetBytes(json.Serialize(data)+"\n");
        await p.WriteAsync(bytes,0,bytes.Length);
    }
    static async void Listen(){
        int ticket=++epoch;
        try{
            var rule=new PipeSecurity();
            rule.SetAccessRuleProtection(true,false);
            using(var who=WindowsIdentity.GetCurrent())
                rule.AddAccessRule(new PipeAccessRule(who.User,PipeAccessRights.ReadWrite|PipeAccessRights.Synchronize|PipeAccessRights.CreateNewInstance,System.Security.AccessControl.AccessControlType.Allow));
            string id=Guid.NewGuid().ToString("N");
            var p=pipe=new NamedPipeServerStream("Veylisk-"+id,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,8192,2048,rule);
            File.WriteAllText(Descriptor,id,Encoding.ASCII);
            await Task.Factory.FromAsync(p.BeginWaitForConnection,p.EndWaitForConnection,null);
            if(ticket!=epoch||!Expected(p))return;
            await Write(p,new {op="connect"});
            var buffer=new byte[8192];int used=0;
            while(ticket==epoch&&!Core.Quitting){
                int size=await p.ReadAsync(buffer,used,buffer.Length-used);
                if(size==0||ticket!=epoch)return;
                used+=size;
                int offset=0;
                for(int i=0;i<used;i++){
                    if(buffer[i]!=10)continue;
                    var model=json.Deserialize<StudyState>(Encoding.UTF8.GetString(buffer,offset,i-offset));
                    offset=i+1;
                    if(model==null||!model.Valid)return;
                    heard=DateTime.UtcNow;
                    bool changed=State==null||model.rev!=State.rev;
                    State=model;
                    if(pending!=null&&pending==model.ack){
                        pending=null;Tell(string.IsNullOrEmpty(model.error)?"ok":model.error);changed=true;
                    }
                    if(changed)Refresh();
                }
                if(offset>0){used-=offset;Buffer.BlockCopy(buffer,offset,buffer,0,used);}
                if(used>=buffer.Length)return;
            }
        }catch(Exception){/* The companion can exit or reload at any time. */}
        finally{
            if(ticket==epoch){
                if(Busy)Tell("sync");
                Stop();retry=DateTime.UtcNow.AddSeconds(1);Refresh();
            }
        }
    }
    internal static async void Send(StudyState view,string op,int minutes=0,int questions=0){
        if(Busy||Core.Testing)return;
        if(view==null||State==null||view.rev!=State.rev||pipe==null){Tell("changed");return;}
        if(view.blocked){Tell("sync");return;}
        int ticket=epoch;
        sent=DateTime.UtcNow;pending=Guid.NewGuid().ToString("N");
        Tell("busy");
        try{await Write(pipe,new {op,id=pending,rev=view.rev,minutes,questions});}
        catch{if(ticket==epoch){Tell("sync");Stop();Refresh();}}
    }
}
}
