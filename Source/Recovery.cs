using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
namespace Liquid {
static class Recovery {
    [StructLayout(LayoutKind.Sequential)] struct Bar {public int size; public IntPtr h;public uint message,edge;public Shell.Box rect;public IntPtr param;}
    [DllImport("shell32")]static extern UIntPtr SHAppBarMessage(uint op,ref Bar b);
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string c,string title);
    static string marker {get{return Path.Combine(Core.Dir,"taskbar.state");}}
    static int State(int set=-1){
        var b=new Bar{size=Marshal.SizeOf(typeof(Bar)),h=FindWindow("Shell_TrayWnd",null),param=(IntPtr)set};
        if(b.h==IntPtr.Zero)return -1;
        return (int)SHAppBarMessage(set<0?4u:10u,ref b).ToUInt32();
    }
    public static bool Active {get{return File.Exists(marker);}}
    static Process helper;
    public static bool Start(){
        if(Active)return false;
        int old=State();if(old<0||old>3)return false;
        if((old&1)!=0){Core.Toast(Core.L("Otomatik gizleme zaten açık","Already auto-hidden"));return false;}
        string tag=Guid.NewGuid().ToString("N");
        using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\LiquidReady"+tag)){
            File.WriteAllText(marker,tag+" "+old);
            try{
                helper=Process.Start(Core.Binary,"--guard "+Process.GetCurrentProcess().Id+" "+tag);
                if(!ready.WaitOne(2200)||helper.HasExited)throw new Exception("Recovery unavailable");
                State(old|1);
                return true;
            }catch(Exception e){Core.Error(e);Restore(tag);return false;}
        }
    }
    public static void Restore(string tag=null){
        try{
            if(!Active)return;
            var p=File.ReadAllText(marker).Split(' ');
            if(p.Length!=2||tag!=null&&p[0]!=tag)return;
            int old=int.Parse(p[1]);if(old!=0&&old!=2)return;
            if(State(old)>=0)File.Delete(marker);
        }catch(Exception e){Core.Error(e);}
    }
    public static void Watch(string[] a){
        try{
            using(var parent=Process.GetProcessById(int.Parse(a[1])))
            using(var ready=EventWaitHandle.OpenExisting(@"Local\LiquidReady"+a[2])){
                if(parent.MainModule.FileName!=Core.Binary)return;
                ready.Set();
                while(!parent.WaitForExit(1500)&&Active){
                    if(!File.ReadAllText(marker).StartsWith(a[2]))return;
                }
            }
        }catch{}
        finally{if(a.Length==3)Restore(a[2]);}
    }
}
}
