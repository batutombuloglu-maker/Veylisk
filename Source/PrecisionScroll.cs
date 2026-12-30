using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Liquid {
// Touchpads can emit a burst of full wheel notches for a small gesture.
sealed class ScrollBudget {
    int direction;
    double last,available;
    public double Take(int delta,double now,int speed){
        double scale=speed==0?.55:speed==2?1.8:1;
        double limit=32*scale;
        if(direction!=Math.Sign(delta)||now-last>.14)available=limit;
        else available=Math.Min(limit,available+Math.Max(0,now-last)*480*scale);
        direction=Math.Sign(delta);last=now;
        double step=Math.Min(available,Math.Abs((double)delta)*scale/6);
        available-=step;
        return -direction*step;
    }
}
// Only subscribe to rendering while a gesture has an outstanding displacement.
sealed class PrecisionScroll {
    readonly ScrollViewer viewer;
    bool active;
    double position,target;
    long last;
    public PrecisionScroll(ScrollViewer view){
        viewer=view;
        view.PreviewMouseWheel+=Wheel;
        view.PreviewMouseDown+=delegate{Stop();};
        view.PreviewKeyDown+=delegate{Stop();};
        view.Unloaded+=delegate{Stop();};
        view.IsVisibleChanged+=delegate{if(!view.IsVisible)Stop();};
    }
    readonly ScrollBudget budget=new ScrollBudget();
    void Wheel(object sender,MouseWheelEventArgs e){
        if(e.Handled||viewer.ScrollableHeight<=0||e.Delta==0)return;
        e.Handled=true;
        long now=Stopwatch.GetTimestamp();
        double d=budget.Take(e.Delta,(double)now/Stopwatch.Frequency,Core.C.ScrollSpeed);
        if(d==0)return;
        if(!active)position=target=viewer.VerticalOffset;
        if((target-position)*d<0)target=position;
        target=Math.Max(0,Math.Min(viewer.ScrollableHeight,
            Math.Max(position-44,Math.Min(position+44,target+d))));
        if(Core.C.Reduced){
            position=target;viewer.ScrollToVerticalOffset(position);Stop();return;
        }
        if(!active){
            last=Stopwatch.GetTimestamp();active=true;
            CompositionTarget.Rendering+=Frame;
        }
    }
    void Frame(object sender,EventArgs e){
        long now=Stopwatch.GetTimestamp();
        double seconds=(double)(now-last)/Stopwatch.Frequency;
        if(seconds<.75/Displays.MotionRate)return;
        last=now;
        if(!viewer.IsVisible||Core.Quitting){Stop();return;}
        target=Math.Min(target,viewer.ScrollableHeight);
        position+=(target-position)*(1-Math.Exp(-seconds/.031));
        if(Math.Abs(target-position)<.25||Core.C.Reduced){position=target;Stop();}
        viewer.ScrollToVerticalOffset(position);
    }
    void Stop(){
        if(!active)return;
        active=false;CompositionTarget.Rendering-=Frame;
    }
}
sealed class WheelSteps {
    int carry;
    long at;
    public int Take(int delta){
        long now=Stopwatch.GetTimestamp();
        if(now-at>Stopwatch.Frequency/2||Math.Sign(delta)!=Math.Sign(carry))carry=0;
        at=now;carry+=Math.Max(-360,Math.Min(360,delta));
        int steps=carry/120;carry%=120;return steps;
    }
}
}
