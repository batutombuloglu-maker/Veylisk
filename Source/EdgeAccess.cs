using System;
using System.Diagnostics;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
namespace Liquid {
static partial class Shell {
    internal static int ForegroundPid(){
        int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
        return pid==self?0:pid;
    }
    internal static void Raise(Surface window){
        if(window!=null&&window.IsVisible&&window.Handle!=IntPtr.Zero)
            SetWindowPos(window.Handle,new IntPtr(-1),0,0,0,0,0x13);
    }
}
static class EdgeAccess {
    static DispatcherTimer timer;
    static long contact,lastLift;
    static bool opened;
    static System.Drawing.Point at;
    internal static void Start(){
        timer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(100)};
        timer.Tick+=delegate{Poll(Forms.Cursor.Position);};timer.Start();
    }
    internal static void Stop(){if(timer!=null)timer.Stop();timer=null;}
    internal static void Reset(){contact=0;opened=false;}
    internal static void Recheck(){
        if(Core.Quitting||AlertHub.Locked||Shell.ForegroundPid()==0)return;
        if(!Core.Top.Expanded)Shell.Raise(Core.Top);
        if(!Core.Bar.HasFlyout)Shell.Raise(Core.Bar);
    }
    internal static bool TopEdge(System.Drawing.Rectangle r,System.Drawing.Point p,int side){
        if(!r.Contains(p))return false;
        if(side==0)return p.Y-r.Top<4&&Math.Abs(p.X-r.Left-r.Width/2)<Math.Min(365,r.Width/3);
        return (side==1?p.X-r.Left<4:r.Right-p.X<=4)&&Math.Abs(p.Y-r.Top-r.Height/2)<200;
    }
    internal static bool Holding(){
        return opened&&TopEdge(Core.Monitor.Bounds,Forms.Cursor.Position,Core.Game?0:Core.C.Anchor);
    }
    internal static void Poll(System.Drawing.Point p){
        if(Core.Quitting||AlertHub.Locked||Core.Top==null||Core.Bar==null)return;
        var r=Core.Monitor.Bounds;var c=Core.C;var top=Core.Top;
        long now=Stopwatch.GetTimestamp();
        bool allowed=!Core.Game||c.GameEdge;
        bool edge=allowed&&TopEdge(r,p,Core.Game?0:c.Anchor);
        if(!edge)Reset();
        if(!allowed||Forms.Control.MouseButtons!=Forms.MouseButtons.None){contact=0;return;}
        if(Core.Start!=null||Core.Bar.HasFlyout||Core.Pref!=null&&Core.Pref.IsActive)return;
        if(now-lastLift>Stopwatch.Frequency/2){
            if(!c.NoDock&&Dock.AtEdge(r,c.Side,p)&&!Core.Bar.IsMouseOver){
                Core.Bar.RecoverEdge(p);lastLift=now;
            }else if(edge&&!top.IsMouseOver){Shell.Raise(top);lastLift=now;}
        }
        if(edge&&!opened&&!top.Expanded&&Dock.Dwell(ref contact,ref at,p,true,now)){
            opened=true;top.RevealAtEdge();
        }
    }
    internal static void Recall(){
        if(AlertHub.Locked||Core.Quitting)return;
        Core.ApplyIdle(0);
        if(!Core.C.NoDock){Core.Bar.SetAvailable(true);Core.Bar.RevealForStart();Shell.Raise(Core.Bar);}
        if(!Core.Top.Expanded)Core.Top.Open(4,true);
        Shell.Raise(Core.Top);
    }
}
partial class Dock {
    internal void RecoverEdge(System.Drawing.Point cursor){
        if(!available||HasFlyout)return;
        if(tracking&&!edgeTimer.IsEnabled)edgeTimer.Start();
        if(!raised&&!inGame&&AtEdge(monitor,side,cursor)){lastInside=Stopwatch.GetTimestamp();Reveal(true);}
        else if(raised){if(!IsVisible)Show();Lift();}
    }
}
partial class Island {
    internal void RevealAtEdge(){
        if(Expanded||banner!=null)return;
        Open(Page>=8?0:Page,false);
        Shell.Raise(this);
        Schedule();
    }
}
}
