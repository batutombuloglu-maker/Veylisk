using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Liquid {
// A foreground change matters immediately. The one-second tick remains a
// fallback for games that resize the same window without changing focus.
static class DesktopFocus {
    delegate void Handler(IntPtr hook,uint kind,IntPtr window,int obj,int child,uint thread,uint stamp);
    [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,Handler handler,uint pid,uint tid,uint flags);
    [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
    static readonly Handler changed=delegate(IntPtr hook,uint kind,IntPtr window,int obj,int child,uint thread,uint stamp){
        Request();
        if(window!=IntPtr.Zero&&!Core.Quitting)DesktopPanels.Foreground(window);
    };
    static IntPtr subscription;
    static DispatcherTimer settle;
    internal static void Start(){
        if(Core.Testing||settle!=null)return;
        settle=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(70)};
        settle.Tick+=delegate{
            settle.Stop();
            if(Core.Quitting)return;
            DesktopPanels.Foreground(Shell.GetForegroundWindow());
            Recovery.ForegroundChanged();Core.RefreshGame();EdgeAccess.Recheck();
            if(Core.Bar.IsVisible)Core.Bar.PollTasks();
        };
        subscription=SetWinEventHook(3,3,IntPtr.Zero,changed,0,0,0);
        EdgeAccess.Start();Request();
    }
    internal static void Request(){
        if(settle!=null&&!Core.Quitting&&!settle.IsEnabled)settle.Start();
    }
    internal static void Stop(){
        DesktopPanels.Activated(false);DesktopPanels.Close();EdgeAccess.Stop();
        if(subscription!=IntPtr.Zero)UnhookWinEvent(subscription);
        subscription=IntPtr.Zero;
        if(settle!=null)settle.Stop();
        settle=null;
    }
}
}
