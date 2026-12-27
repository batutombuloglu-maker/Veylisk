using System;
using System.Windows;
using System.Windows.Media;
namespace Liquid {
sealed class BatteryIcon:FrameworkElement {
    public static Brush Gold {get{return Surface.B(Studio.Theme==4?"#885400":"#FFE19A");}}
    int percent;bool charging,plugged,saver;
    public BatteryIcon(){Width=26;Height=17;HorizontalAlignment=HorizontalAlignment.Center;VerticalAlignment=VerticalAlignment.Center;}
    public void Read(int n,bool charge,bool mains,bool save){
        percent=Math.Max(0,Math.Min(100,n));charging=charge;plugged=mains;saver=save;InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        bool light=Studio.Theme==4;
        Brush color=saver?Gold:charging?Surface.B(light?"#067452":"#7BF1BE"):Surface.B(light?"#192138":"#EFF4FF");
        var pen=new Pen(color,1.35);
        dc.DrawRoundedRectangle(null,pen,new Rect(1,2.5,21,12),3,3);
        dc.DrawRoundedRectangle(color,null,new Rect(23.5,6,2,5),1,1);
        if(percent>0)dc.DrawRoundedRectangle(color,null,new Rect(3,4.5,Math.Max(1,17*percent/100d),8),1.4,1.4);
        if(charging||plugged){
            var g=Geometry.Parse(charging?"M13.8,0.8 L7,9 H11 L9.7,16.2 L16.6,7.5 H12.6 Z":"M9,6 V3 H10.6 V6 H13 V3 H14.6 V6 H16 V8 Q16,11 12.8,11.6 V14 H10.7 V11.6 Q7.6,11 7.6,8 V6 Z");
            var outline=new Pen(Surface.B("#172331"),1.8){LineJoin=PenLineJoin.Round};
            dc.DrawGeometry(null,outline,g);dc.DrawGeometry(saver?Surface.B("#FFE19A"):Brushes.White,null,g);
        }
    }
}
}
