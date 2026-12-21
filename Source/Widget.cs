using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Linq;
namespace Liquid {
public class WidgetData {
    public int Kind,Theme=-1,Alpha;
    public double X,Y,Size=1;
    public bool Hidden,Locked;
    public bool Valid(){return Kind>=0&&Kind<Widget.Names.Length&&Theme>=-1&&Theme<11&&Alpha>=0&&Alpha<=255&&Size>=.65&&Size<=2&&Math.Abs(X)<100000&&Math.Abs(Y)<100000;}
}
class Widget:Surface {
    public static string[] Names={"Saat","Analog","Tarih","Dünya saati","CPU","Bellek","Ağ","Disk","Pil","Gün","Yıl","Müzik","Odak","Kronometre","Not"};
    static string[] namesEn={"Clock","Analog","Date","World clock","CPU","Memory","Network","Disk","Battery","Day","Year","Music","Focus","Stopwatch","Note"};
    public static string[] Icons={"\uE917","\uE823","\uE787","\uE774","\uE9D9","\uE950","\uE701","\uEDA2","\uE83F","\uE706","\uE787","\uE8D6","\uE916","\uE823","\uE70B"};
    public static string Label(int i){return C.English?namesEn[i]:Names[i];}
    WidgetData d;
    string key="";
    public Widget(WidgetData data):base("Widget",false,false){
        d=data;Tint=d.Theme;Density=d.Alpha;ShowActivated=false;Radius=22;
        Locate();MenuFor();Refresh();
        Loaded+=delegate{Bottom();};
        MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
            if(e.ClickCount==2){
                if(d.Kind==14){Core.OpenSettings();Core.Pref.Select(4);}
                else Core.Top.Open(d.Kind==11?0:d.Kind==12||d.Kind==13?6:d.Kind==2?2:5,true);
            }else MoveWidget();
        };
        var steps=new WheelSteps();
        MouseWheel+=delegate(object o,MouseWheelEventArgs e){if(!d.Locked){int n=steps.Take(e.Delta);if(n==0)return;d.Size=Math.Min(2,Math.Max(.7,d.Size+n*.1));Locate();Core.Save();}};
    }
    protected override void Escape(){Bottom();}
    void Bottom(){if(Handle!=IntPtr.Zero)Shell.SetWindowPos(Handle,(IntPtr)1,0,0,0,0,19);}
    public void ReturnToDesktop(){
        if(!d.Hidden&&Handle!=IntPtr.Zero&&Shell.IsIconic(Handle)){Shell.RestoreWidget(Handle);Later(180,Bottom);}
    }
    public void MoveWidget(){
        if(!d.Locked&&Mouse.LeftButton==MouseButtonState.Pressed){
            try{DragMove();d.X=Left;d.Y=Top;Core.Save();}catch(InvalidOperationException){}
        }
        Bottom();
    }
    public void Locate(){
        double w=(d.Kind==1?154:242)*d.Size,h=(d.Kind==1?154:114)*d.Size;
        var r=new Rect(d.X,d.Y,w,h);
        if(!System.Windows.Forms.Screen.AllScreens.Any(s=>new Rect(s.Bounds.X/Scale,s.Bounds.Y/Scale,s.Bounds.Width/Scale,s.Bounds.Height/Scale).Contains(new Point(r.X+30,r.Y+30)))){d.X=Core.Area.Left+20;d.Y=Core.Area.Top+90;}
        Place(d.X,d.Y,w,h);
    }
    void MenuFor(){
        var color=Item(L("Renk","Color"),delegate{});
        for(int i=-1;i<Themes.Length;i++){int j=i;color.Items.Add(Item(j==-1?L("Ortak tema","Inherit"):Themes[j],delegate{d.Theme=Tint=j;Paint();key="";Refresh();Core.Save();}));}
        var density=Item(L("Cam yoğunluğu","Opacity"),delegate{});
        foreach(int n in new[]{0,82,146,220}){int j=n;density.Items.Add(Item(j==0?L("Varsayılan","Default"):(j/255.0).ToString("0%"),delegate{d.Alpha=j;Density=j;Paint();key="";Refresh();Core.Save();}));}
        ContextMenu=Menu(Item(d.Locked?L("Kilidi aç","Unlock"):L("Kilitle","Lock"),delegate{d.Locked=!d.Locked;Core.Save();MenuFor();}),color,density,
            Item(L("Gizle","Hide"),delegate{d.Hidden=true;Hide();Core.Save();}),
            Item(L("Kaldır","Remove"),delegate{Core.C.Widgets.Remove(d);Core.Widgets.Remove(this);Close();Core.Save();}));
    }
    public static Canvas Chart(double w,double h){
        var g=new Canvas{Width=w,Height=h};var p=new Polyline{Stroke=accent,StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round};
        int i=52-Stats.Graph.Count;
        foreach(var v in Stats.Graph){p.Points.Add(new Point(w*(i++)/51,h-2-v*(h-4)/100));}
        g.Children.Add(p);return g;
    }
    public void Refresh(){
        try{
            var t=DateTime.Now;int i=d.Kind;
            string value=Core.Clock,sub=t.ToString("dddd, d MMMM",Core.Culture);
            switch(i){
                case 1:value=t.ToString("HHmm");break;
                case 2:value=t.ToString("dddd",Core.Culture);sub=t.ToString("dd MMMM yyyy",Core.Culture);break;
                case 3:value=TimeZoneInfo.ConvertTimeBySystemTimeZoneId(t,"Tokyo Standard Time").ToString("HH:mm");sub="Tokyo    •    UTC "+DateTime.UtcNow.ToString("HH:mm");break;
                case 4:value=Stats.Cpu;sub="CPU";break;
                case 5:value=Stats.Ram;sub=L("Bellek kullanımı","Memory in use");break;
                case 6:value="↓ "+Stats.Down;sub="↑ "+Stats.Up;break;
                case 7:value=Stats.Disk;sub=Environment.SystemDirectory.Substring(0,2)+"   "+L("Dolu","Used");break;
                case 8:value=Stats.Power==""?"—":Stats.Power;sub=Stats.Power==""?L("Pil düzeyi","Battery level"):Stats.PowerLabel;break;
                case 9:value=t.TimeOfDay.TotalDays.ToString("0.00%");sub=L("Gün ilerlemesi","Day progress");break;
                case 10:value=((t.DayOfYear-1+t.TimeOfDay.TotalDays)/(DateTime.IsLeapYear(t.Year)?366:365)).ToString("0.00%");sub=t.Year.ToString();break;
                case 11:value=Music.Title==""?L("Müzik yok","No music"):Music.Title;sub=Music.Artist;break;
                case 12:value=Island.Remaining;sub=L("Odak","Focus");break;
                case 13:value=Island.Time(Island.Watch.Elapsed.TotalSeconds);sub=Label(i);break;
                case 14:value=C.Note==""?L("Düzenlemek için çift tıkla","Double-click to edit"):C.Note;sub=Label(i);break;
            }
            if(value+sub==key&&i!=4)return;key=value+sub;
            var big=T(value,i==11?17:i==14?15:i==6?25:32,1,true);big.Width=i==11?126:204;
            big.Foreground=InkForTile;if(i==14){big.TextWrapping=TextWrapping.Wrap;big.MaxHeight=58;}
            var small=T(sub,14,.78);small.Width=big.Width;small.Foreground=InkForTile;
            UIElement panel;
            if(i==8&&Stats.Battery>=0){
                var icon=new BatteryIcon();icon.Read(Stats.Battery,Stats.Charging,Stats.Plugged,Stats.Saver);
                big.Width=154;small.Width=204;
                if(Stats.Saver)big.Foreground=BatteryIcon.Gold;
                panel=Col(Row(icon,Island.Space(10),big),small);
            }
            else panel=Col(big,small);
            if(i==11)panel=Row(Art(Music.Cover,66,14),Island.Space(10),panel);
            if(i==4)panel=Col(Row(T("CPU     ",13,.75),T(value,23,1,true)),Chart(198,39));
            if(i==1)panel=Dial(t);
            Body.Children.Clear();Body.Children.Add(new Viewbox{Child=panel,Margin=new Thickness(14*d.Size)});
        }catch(Exception ex){Core.Error(ex);}
    }
    Canvas Dial(DateTime t){
        var c=new Canvas{Width=120,Height=120};
        Action<double,double,double,double,Brush> line=delegate(double angle,double from,double to,double width,Brush color){
            double a=angle*Math.PI/180;
            c.Children.Add(new Line{X1=60+from*Math.Sin(a),X2=60+to*Math.Sin(a),Y1=60-from*Math.Cos(a),Y2=60-to*Math.Cos(a),StrokeThickness=width,Stroke=color,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round});
        };
        for(int j=0;j<60;j++)line(j*6,j%5==0?50:55,57,j%5==0?2:1,j%5==0?InkForTile:mist);
        line(t.Hour*30+t.Minute*.5,-5,27,5,InkForTile);line(t.Minute*6,-7,42,3,accent);return c;
    }
}
}
