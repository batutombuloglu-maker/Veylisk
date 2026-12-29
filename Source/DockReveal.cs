using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Diagnostics;
using Forms=System.Windows.Forms;

namespace Liquid {
partial class Dock {
    // The edge is sampled in physical pixels. There is no input-catching strip.
    readonly DispatcherTimer edgeTimer=new DispatcherTimer(DispatcherPriority.Input);
    readonly TranslateTransform slide=new TranslateTransform();
    bool available,tracking,raised,slidingOut,inGame;
    long edgeSince,slideUntil;
    internal bool TestSlidePending {get{return slideUntil!=0;}}
    void FinishSlide(){
        slideUntil=0;
        if(!raised&&IsVisible)Hide();
        slidingOut=false;ResetSlide();
    }
    System.Drawing.Point pausedAt;
    internal static bool Dwell(ref long since,ref System.Drawing.Point origin,System.Drawing.Point point,bool eligible,long now){
        if(!eligible){since=0;return false;}
        if(since==0||Math.Abs(point.X-origin.X)>6||Math.Abs(point.Y-origin.Y)>6){
            since=now;origin=point;return false;
        }
        return now-since>=Stopwatch.Frequency*.28;
    }
    int side=-1,generation;
    long lastInside;
    System.Drawing.Rectangle monitor;
    public bool Raised {get{return raised;}}
    internal System.Drawing.Point? TestPoint;
    void InitReveal(){
        Frame.RenderTransform=slide;
        edgeTimer.Interval=TimeSpan.FromMilliseconds(30);
        edgeTimer.Tick+=delegate{PollEdge();};
        Closed+=delegate{edgeTimer.Stop();generation++;};
    }
    public void SetAvailable(bool value){
        bool watch=value&&(C.AutoHide||Core.Game);
        if(value==available&&watch==tracking&&side==C.Side&&inGame==Core.Game)return;
        inGame=Core.Game;edgeSince=0;
        CloseFlyout();edgeTimer.Stop();
        generation++;
        available=value;tracking=watch;side=C.Side;
        raised=slidingOut=false;
        ResetSlide();
        if(!value){HidePreview();if(IsVisible)Hide();return;}
        Position(false);
        if(!tracking){
            if(mediaDirty)SyncMedia();
            raised=true;
            if(!IsVisible)Show();
            return;
        }
        HidePreview();
        if(IsVisible)Hide();
        monitor=Core.Monitor.Bounds;
        edgeTimer.Start();PollEdge();
    }
    // Build the hidden dock once after the shell is ready. Do not display a
    // transparent input window or keep scanning tasks while the dock is hidden.
    internal async void PrepareFirstReveal(){
        try{
            if(Core.Quitting||!C.AutoHide||C.NoDock||track!=null)return;
            AppCatalog.Warm();
            int snapshot=scanVersion;
            var items=await System.Threading.Tasks.Task.Run(()=>Shell.Windows(null,false));
            await Dispatcher.InvokeAsync(new Action(delegate{
                if(Core.Quitting||!C.AutoHide||C.NoDock||track!=null||IsVisible)return;
                try{
                    if(snapshot!=scanVersion)return;
                    foreach(var task in items){
                        string key=AppCatalog.WindowKey(task.Path,task.AppId);
                        task.Key=string.IsNullOrEmpty(key)?"#"+task.H:key.ToLowerInvariant();
                    }
                    ApplyTasks(items,false);
                    new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
                    Frame.Measure(new Size(Width,Height));
                }catch(Exception ex){Core.Error(ex);}
            }),DispatcherPriority.Background);
        }catch(Exception ex){Core.Error(ex);}
    }
    public void RefreshMonitor(){monitor=Core.Monitor.Bounds;AdjustPolling(false);}
    // Stay at the idle interval when a pointer rests in the approach zone.
    long fastUntil;
    internal static int PollInterval(bool low,bool game,bool nearby,bool moving,int hz){
        if(low||game)return 40;
        if(!moving)return 32;
        return nearby?Math.Max(5,(int)Math.Round(1000d/Math.Max(24,hz))):16;
    }
    System.Drawing.Point previousCursor;
    void AdjustPolling(bool nearby){
        int ms=PollInterval(Core.Low,inGame,nearby,Stopwatch.GetTimestamp()<fastUntil,Displays.MotionRate);
        if(edgeTimer.Interval.TotalMilliseconds!=ms)edgeTimer.Interval=TimeSpan.FromMilliseconds(ms);
    }
    void ResetSlide(){
        slideUntil=0;
        slide.BeginAnimation(TranslateTransform.XProperty,null);
        slide.BeginAnimation(TranslateTransform.YProperty,null);
        Frame.BeginAnimation(OpacityProperty,null);
        slide.X=slide.Y=0;
        Frame.Opacity=1;
    }
    internal static bool AtEdge(System.Drawing.Rectangle screen,int placement,System.Drawing.Point p){
        if(!screen.Contains(p))return false;
        return placement==1?p.X-screen.Left<3:placement==2?screen.Right-p.X<=3:screen.Bottom-p.Y<=3;
    }
    bool KeepOpen(System.Drawing.Point p){
        if(HasFlyout||openingTray||TrayShowing||Core.Start!=null||preview!=null||IsMouseCaptureWithin)return true;
        if(track!=null)foreach(FrameworkElement button in track.Children)
            if(button.ContextMenu!=null&&button.ContextMenu.IsOpen)return true;
        if(!monitor.Contains(p))return false;
        // Allow travel along the entire edge and across the gap to the floating bar.
        double band=(C.Edge?0:C.BarGap)+Math.Max(56,vertical?Box.Width:Box.Height)+9;
        int inset=(int)Math.Ceiling(band*Scale);
        return side==1?p.X-monitor.Left<inset:side==2?monitor.Right-p.X<=inset:monitor.Bottom-p.Y<=inset;
    }
    public void RevealForStart(){
        if(!available)return;
        lastInside=Stopwatch.GetTimestamp();
        if(!raised)Reveal(true);
        else Lift();
    }
    void Lift(){
        if(IsVisible&&Handle!=IntPtr.Zero)Shell.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
    }
    internal void ReturnToGame(){
        edgeSince=0;
        if(inGame&&raised&&!HasFlyout&&!IsMouseOver)Reveal(false);
    }
    void PollEdge(){
        if(!tracking||Core.Quitting)return;
        var p=TestPoint??Forms.Cursor.Position;
        bool edge=AtEdge(monitor,side,p);
        int distance=side==1?p.X-monitor.Left:side==2?monitor.Right-p.X:monitor.Bottom-p.Y;
        long now=Stopwatch.GetTimestamp();
        if(previousCursor!=p){
            previousCursor=p;
            fastUntil=now+Stopwatch.Frequency/6;
        }
        AdjustPolling(!raised&&distance>=0&&distance<=130&&monitor.Contains(p));
        // A compositor stall or covered window can delay the Completed callback.
        if(slideUntil!=0&&now>=slideUntil)FinishSlide();
        if(raised&&!IsVisible&&edge){Show();Lift();}
        if(!raised){
            bool trigger=inGame?Dwell(ref edgeSince,ref pausedAt,p,edge&&C.GameEdge&&Forms.Control.MouseButtons==Forms.MouseButtons.None,now):edge;
            if(trigger||(slidingOut&&KeepOpen(p)&&(!inGame||IsMouseOver||Core.Start!=null))){
                edgeSince=0;
                lastInside=now;Reveal(true);
            }
            return;
        }

        if(edge||KeepOpen(p)){lastInside=now;return;}
        if((now-lastInside)*1000.0/Stopwatch.Frequency>=380)Reveal(false);
    }
    void Reveal(bool show){
        int token=++generation;
        raised=show;
        bool reverse=slidingOut;
        slidingOut=!show;
        var axis=vertical?TranslateTransform.XProperty:TranslateTransform.YProperty;
        double offset=(side==1?-1:1)*(Math.Max(56,vertical?Box.Width:Box.Height)+5);
        double from=show&&!reverse?offset:(double)slide.GetValue(axis);
        double alpha=show&&!reverse?0:Frame.Opacity;
        if(show&&!IsVisible){
            AppCatalog.Warm();
            if(track==null)Build();
            else if(mediaDirty)SyncMedia();
            RetryIcons();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(delegate{
                if(generation==token&&raised&&IsVisible&&!Core.Quitting)PollTasks();
            }));
            Position(false);
            slide.SetValue(axis,from);Frame.Opacity=alpha;
            Show();Lift(); // ShowActivated is false, and WS_EX_NOACTIVATE is set.
        }
        if(C.Reduced){
            ResetSlide();slidingOut=false;
            if(!show)Hide();
            return;
        }
        var duration=Studio.Duration(show?125:110);
        slideUntil=Stopwatch.GetTimestamp()+(long)((duration.TotalSeconds+.09)*Stopwatch.Frequency);
        var motion=new DoubleAnimation(from,show?0:offset,duration){
            EasingFunction=Studio.Ease(new CubicEase{EasingMode=show?EasingMode.EaseOut:EasingMode.EaseIn})
        };
        var opacity=new DoubleAnimation(alpha,show?1:0,duration);
        Timeline.SetDesiredFrameRate(motion,Displays.MotionRate);Timeline.SetDesiredFrameRate(opacity,Displays.MotionRate);
        motion.Completed+=delegate{
            if(token==generation&&slideUntil!=0)FinishSlide();
        };
        Frame.BeginAnimation(OpacityProperty,opacity);
        slide.BeginAnimation(axis,motion);
    }
}
}
