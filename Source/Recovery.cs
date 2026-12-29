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
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
    [DllImport("user32")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
    [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32")]static extern IntPtr GetShellWindow();
    static Process helper;
    static string target;
    static int lastAttempt;
    static System.Windows.Threading.DispatcherTimer retry;
    static int attempts;
    public static long HiddenMs=-1;
    static void StopRetry(){
        if(retry!=null){retry.Stop();retry=null;}
        attempts=0;
    }
    // At sign-in Explorer can create Shell_TrayWnd after the app has started.
    static void WaitForShell(){
        if(retry!=null)return;
        retry=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(30)};
        retry.Tick+=delegate{
            if(Core.Quitting||!Core.C.Replace||Core.C.NoDock||target!=null){StopRetry();return;}
            if(++attempts==65)retry.Interval=TimeSpan.FromMilliseconds(110);
            if(attempts==160)retry.Interval=TimeSpan.FromMilliseconds(450);
            if(attempts>275){StopRetry();EndWarm();Core.Toast(Core.L("Windows çubuğu korundu","Windows taskbar kept"));return;}
            if(Visible&&(prepared==null||prepared.WaitOne(0)||helper==null||helper.HasExited)){
                if(prepared==null||helper==null||helper.HasExited)
                    retry.Interval=TimeSpan.FromMilliseconds(450);
                Sync();
            }
        };
        retry.Start();
    }
    static readonly object primeGate=new object();
    static bool priming;
    static void CancelPrime(){lock(primeGate)priming=false;}
    // Only start after reading the selected display and the user's replace setting.
    // The worker stops at handoff. WinEvent subscriptions always belong to the UI loop.
    public static void Prime(){
        if(Core.Testing||!Core.C.Replace||Core.C.NoDock||Active){EndWarm();return;}
        string screen=Core.Monitor.DeviceName;
        lock(primeGate)priming=true;
        ThreadPool.QueueUserWorkItem(delegate{
            try{
                for(int n=0;n<90;n++){
                    lock(primeGate){
                        if(!priming||Core.Quitting||prepared==null)return;
                        if(prepared.WaitOne(0)){
                            var h=Tray(screen);
                            if(h!=IntPtr.Zero&&IsWindowVisible(h)){
                                if(!Active)Commit(screen,h);
                                return;
                            }
                        }
                    }
                    Thread.Sleep(16);
                }
            }catch(Exception ex){Core.Error(ex);}
        });
    }
    static IntPtr observed,subscription;
    delegate void WindowEvent(IntPtr hook,uint evt,IntPtr h,int obj,int child,uint tid,uint stamp);
    [DllImport("user32")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr dll,WindowEvent cb,uint process,uint thread,uint flags);
    [DllImport("user32")]static extern bool UnhookWinEvent(IntPtr hook);
    static readonly WindowEvent handler=OnShow;
    public static int Reappearances;
    static bool ValidGuard {get{
        try{return target!=null&&helper!=null&&!helper.HasExited&&Active;}catch{return false;}
    }}
    static bool checking;
    static System.Windows.Threading.DispatcherTimer settle;
    static int remaining;
    internal static bool Due(int now,int earlier,int delay){return unchecked((uint)(now-earlier))>=(uint)delay;}
    static void HideAgain(IntPtr h){
        if(checking||h==IntPtr.Zero||h!=observed||!IsWindowVisible(h))return;
        checking=true;
        try{
            if(!ValidGuard||!OwnShellWindow(h)||Tray(target)!=h)return;
            int now=Environment.TickCount;
            if(Due(now,lastAttempt,18)&&ShowWindowAsync(h,0)){lastAttempt=now;Reappearances++;}
        }finally{checking=false;}
    }
    static void OnShow(IntPtr hook,uint evt,IntPtr h,int obj,int child,uint tid,uint stamp){
        if(h!=observed||obj!=0||child!=0||target==null||hook!=subscription||Core.Quitting)return;
        HideAgain(h);
        // A second show can land inside the debounce interval. Check it again
        // even if Explorer sends no more notifications.
        Settle();
    }
    static void Settle(){
        if(target==null||Core.Quitting)return;
        if(settle==null){
            settle=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(32)};
            settle.Tick+=delegate{
                if(target==null||Core.Quitting||remaining--<=0){settle.Stop();return;}
                Maintain();
            };
        }
        remaining=12;
        if(!settle.IsEnabled)settle.Start();
    }
    static uint observedPid;
    static void Observe(IntPtr h){
        int pid=0;
        uint thread=h==IntPtr.Zero?0:GetWindowThreadProcessId(h,out pid);
        if(observed==h&&observedPid==(uint)pid&&(subscription!=IntPtr.Zero||h==IntPtr.Zero))return;
        if(subscription!=IntPtr.Zero)UnhookWinEvent(subscription);
        observed=h;observedPid=(uint)pid;subscription=IntPtr.Zero;
        if(pid!=0&&thread!=0)subscription=SetWinEventHook(0x8002,0x8002,IntPtr.Zero,handler,(uint)pid,thread,0);
    }
    public static void ShellChanged(){
        if(Core.Testing||Core.Quitting)return;
        Observe(IntPtr.Zero);
        lastAttempt=unchecked(Environment.TickCount-1000);
        Sync();Maintain();Settle();
    }
    internal static void ForegroundChanged(){
        if(target!=null&&!Core.Quitting&&!Core.Testing){
            if(observed==IntPtr.Zero||IsWindowVisible(observed)){Maintain();Settle();}
        }
    }
    static EventWaitHandle reset;
    public static void Listen(){reset=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LiquidIsland.Restore6");}
    public static void Request(){
        try{using(var e=EventWaitHandle.OpenExisting(@"Local\LiquidIsland.Restore6")){e.Set();return;}}catch(WaitHandleCannotBeOpenedException){}
        Restore();
    }
    static bool OwnShellWindow(IntPtr h){
        int explorer,pid;GetWindowThreadProcessId(GetShellWindow(),out explorer);
        GetWindowThreadProcessId(h,out pid);return pid!=0&&explorer==pid;
    }
    static IntPtr Tray(string screen){
        var primary=FindWindow("Shell_TrayWnd",null);
        if(primary!=IntPtr.Zero&&OwnShellWindow(primary)&&(screen=="primary"||System.Windows.Forms.Screen.FromHandle(primary).DeviceName==screen))return primary;
        IntPtr next=IntPtr.Zero;
        while((next=FindWindowEx(IntPtr.Zero,next,"Shell_SecondaryTrayWnd",null))!=IntPtr.Zero)
            if(OwnShellWindow(next)&&System.Windows.Forms.Screen.FromHandle(next).DeviceName==screen)return next;
        return IntPtr.Zero;
    }
    public static bool Visible {get{var h=Tray(target??Core.Monitor.DeviceName);return h!=IntPtr.Zero&&IsWindowVisible(h);}}
    public static void Maintain(){
        if(reset!=null&&reset.WaitOne(0)){Disable();return;}
        if(target==null)return;
        if(!ValidGuard){
            target=null;WorkArea.Release();Restore();Core.C.Replace=false;Core.Bar.Position(false);return;
        }
        var h=Tray(target);
        bool changed=observed!=h;Observe(h);
        if(changed&&h!=IntPtr.Zero){lastAttempt=unchecked(Environment.TickCount-1000);HideAgain(h);Settle();WorkArea.Sync();Core.Bar.RefreshMonitor();Core.Bar.Position(false);}
        HideAgain(h);
    }
    public static void Sync(){
        CancelPrime();
        if(Core.Testing||Core.Quitting)return;
        if(!Core.C.Replace||Core.C.NoDock||target!=Core.Monitor.DeviceName){
            WorkArea.Release();Restore();
        }
        if(!Core.C.Replace||Core.C.NoDock){StopRetry();EndWarm();return;}
        if(!Active&&!Visible){WaitForShell();return;}
        if(!Active){
            Warm();
            if(prepared==null||!prepared.WaitOne(0)||!Start()){
                // Explorer can replace the tray between the readiness test and
                // Commit. Retain the bounded retry timer until the handoff succeeds.
                WaitForShell();return;
            }
        }
        StopRetry();
        if(target!=null){
            Observe(Tray(target));HideAgain(observed);Settle();
        }
        WorkArea.Sync();Core.Bar.Position(false);
    }
    public static void Disable(){
        StopRetry();EndWarm();Core.C.Replace=false;WorkArea.Release();Restore();Core.Save();
        if(Core.Bar!=null)Core.Bar.Position(false);
    }
    static EventWaitHandle prepared;
    static string token;
    // The helper may load in parallel with profile validation. It cannot hide
    // anything. Start still requires the chosen monitor and an explicit handshake.
    internal static void Warm(){
        if(Core.Testing||Active)return;
        if(prepared!=null&&helper!=null&&!helper.HasExited)return;
        EndWarm();
        try{
            token=Guid.NewGuid().ToString("N");
            prepared=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\LiquidReady"+token);
            using(var me=Process.GetCurrentProcess())helper=Process.Start(Core.Binary,"--guard "+me.Id+" "+token);
        }catch(Exception ex){Core.Error(ex);EndWarm();}
    }
    internal static void EndWarm(){
        if(prepared!=null)prepared.Dispose();
        prepared=null;token=null;
    }
    public static bool Start(){
        if(Active)return false;
        string screen=Core.Monitor.DeviceName;
        var h=Tray(screen);if(h==IntPtr.Zero||!IsWindowVisible(h))return false;
        Warm();
        if(prepared==null)return false;
        if(!prepared.WaitOne(Core.Bar==null?4000:0))return false;
        bool success=Commit(screen,h);
        if(success)Observe(h);
        return success;
    }
    static bool Commit(string screen,IntPtr h){
        try{
            if(helper==null||helper.HasExited||!prepared.WaitOne(0)||!OwnShellWindow(h)||Tray(screen)!=h)return false;
            var staged=marker+"."+token;
            File.WriteAllText(staged,token+" visible "+screen);
            File.Move(staged,marker);
            if(!ShowWindowAsync(h,0))throw new Exception("Shell unavailable");
            target=screen;lastAttempt=unchecked(Environment.TickCount-100);
            using(var me=Process.GetCurrentProcess())HiddenMs=(long)(DateTime.UtcNow-me.StartTime.ToUniversalTime()).TotalMilliseconds;
            return true;
        }catch(Exception e){Core.Error(e);Restore(token);return false;}
        finally{EndWarm();}
    }
    public static void Restore(string tag=null){
        try{
            CancelPrime();if(settle!=null)settle.Stop();
            target=null;Observe(IntPtr.Zero);
            if(!Active)return;
            var p=File.ReadAllText(marker).Split(' ');
            if(p.Length<2||tag!=null&&p[0]!=tag)return;
            // 0.5 wrote the old autohide flags. 0.6 only changes window visibility.
            if(p.Length==2){int old;if(int.TryParse(p[1],out old)&&(old==0||old==2)&&State(old)>=0)File.Delete(marker);return;}
            if(p.Length!=3||p[1]!="visible")return;
            for(int i=0;i<12;i++){
                var h=Tray(p[2]);
                if(h==IntPtr.Zero){
                    if(!Array.Exists(System.Windows.Forms.Screen.AllScreens,s=>s.DeviceName==p[2])){File.Delete(marker);return;}
                }else{
                    if(i>0&&IsWindowVisible(h)){
                        if(Active&&File.ReadAllText(marker).StartsWith(p[0]+" "))File.Delete(marker);
                        return;
                    }
                    ShowWindowAsync(h,8);
                }
                Thread.Sleep(45);
            }
        }catch(Exception e){Core.Error(e);}
    }
    public static void Watch(string[] a){
        bool watching=false;
        try{
            using(var parent=Process.GetProcessById(int.Parse(a[1])))
            using(var ready=EventWaitHandle.OpenExisting(@"Local\LiquidReady"+a[2])){
                if(!string.Equals(parent.MainModule.FileName,Core.Binary,StringComparison.OrdinalIgnoreCase))return;
                watching=true;ready.Set();
                ready.Dispose();
                // Until Explorer exists the parent owns the readiness handle.
                // Keep one standby helper, then watch only our own recovery marker.
                while(!parent.WaitForExit(1500)){
                    if(!Active){
                        EventWaitHandle pending;
                        if(EventWaitHandle.TryOpenExisting(@"Local\LiquidReady"+a[2],out pending)){
                            pending.Dispose();continue;
                        }
                        if(!Active)return;
                    }
                    if(!File.ReadAllText(marker).StartsWith(a[2]+" ",StringComparison.Ordinal))return;
                }
            }
        }catch{}
        finally{if(watching)Restore(a[2]);}
    }
}
}
