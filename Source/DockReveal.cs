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
    bool available,tracking,raised,slidingOut;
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
        bool watch=value&&C.AutoHide;
        if(value==available&&watch==tracking&&side==C.Side)return;
        CloseFlyout();edgeTimer.Stop();
        generation++;
        available=value;tracking=watch;side=C.Side;
        raised=slidingOut=false;
        ResetSlide();
        if(!value){HidePreview();if(IsVisible)Hide();return;}
        Position(false);
        if(!tracking){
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
            if(C.Pins.Any(AppCatalog.IsApp))await AppCatalog.Refresh();
            else AppCatalog.Warm();
            if(Core.Quitting||!C.AutoHide||C.NoDock||track!=null)return;
            await Dispatcher.InvokeAsync(new Action(delegate{
                if(Core.Quitting||!C.AutoHide||C.NoDock||track!=null||IsVisible)return;
                try{
                    Scan();
                    new System.Windows.Interop.WindowInteropHelper(this).EnsureHandle();
                    Frame.Measure(new Size(Width,Height));
                }catch(Exception ex){Core.Error(ex);}
            }),DispatcherPriority.Background);
        }catch(Exception ex){Core.Error(ex);}
    }
    public void RefreshMonitor(){monitor=Core.Monitor.Bounds;AdjustPolling(false);}
    void AdjustPolling(bool nearby){
        int ms=Core.Low?40:nearby?Math.Max(8,(int)Math.Round(1000d/Displays.MotionRate)):30;
        if(edgeTimer.Interval.TotalMilliseconds!=ms)edgeTimer.Interval=TimeSpan.FromMilliseconds(ms);
    }
    void ResetSlide(){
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
        if(track!=null&&track.Children.OfType<FrameworkElement>().Any(b=>b.ContextMenu!=null&&b.ContextMenu.IsOpen))return true;
        if(!monitor.Contains(p))return false;
        // Allow travel along the entire edge and across the gap to the floating bar.
        double band=(C.Edge?0:C.BarGap)+Math.Max(56,vertical?Box.Width:Box.Height)+9;
        int inset=(int)Math.Ceiling(band*Scale);
        return side==1?p.X-monitor.Left<inset:side==2?monitor.Right-p.X<=inset:monitor.Bottom-p.Y<=inset;
    }
    public void RevealForStart(){
        if(!tracking)return;
        lastInside=Stopwatch.GetTimestamp();
        if(!raised)Reveal(true);
    }
    void PollEdge(){
        if(!tracking||Core.Quitting)return;
        var p=TestPoint??Forms.Cursor.Position;
        bool edge=AtEdge(monitor,side,p);
        int distance=side==1?p.X-monitor.Left:side==2?monitor.Right-p.X:monitor.Bottom-p.Y;
        AdjustPolling(!raised&&distance>=0&&distance<=130&&monitor.Contains(p));
        long now=Stopwatch.GetTimestamp();
        if(!raised){
            if(edge||(slidingOut&&KeepOpen(p))){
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
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(delegate{
                if(generation==token&&raised&&IsVisible&&!Core.Quitting)PollTasks();
            }));
            Position(false);
            slide.SetValue(axis,from);Frame.Opacity=alpha;
            Show(); // ShowActivated is false, and WS_EX_NOACTIVATE is set.
        }
        if(C.Reduced){
            ResetSlide();slidingOut=false;
            if(!show)Hide();
            return;
        }
        var duration=Displays.Duration(show?145:125);
        var motion=new DoubleAnimation(from,show?0:offset,duration){
            EasingFunction=new CubicEase{EasingMode=show?EasingMode.EaseOut:EasingMode.EaseIn}
        };
        var opacity=new DoubleAnimation(alpha,show?1:0,duration);
        Timeline.SetDesiredFrameRate(motion,Displays.MotionRate);Timeline.SetDesiredFrameRate(opacity,Displays.MotionRate);
        motion.Completed+=delegate{
            if(token!=generation)return;
            if(!show&&IsVisible)Hide();
            slidingOut=false;ResetSlide();
        };
        Frame.BeginAnimation(OpacityProperty,opacity);
        slide.BeginAnimation(axis,motion);
    }
}
}
