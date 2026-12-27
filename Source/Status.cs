using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Liquid {
partial class Dock {
    Button batteryButton;
    BatteryIcon cell;
    string lastPower;
    Button BatteryButton(){
        power=T(Stats.Power,11,1,true);
        cell=new BatteryIcon();
        var panel=vertical?Col(cell,power):Row(cell,Island.Space(5),power);
        panel.HorizontalAlignment=HorizontalAlignment.Center;
        batteryButton=Btn(panel,L("Pil","Battery"),delegate{ShowControl(1);},69,42);
        lastPower=null;UpdateBattery();return batteryButton;
    }
    internal string BatteryCheck(){return Stats.Power+" "+Stats.PowerLabel+" "+power.Foreground.ToString();}
    public void UpdateBattery(){
        if(batteryButton==null||cell==null)return;
        string key=Stats.Power+Stats.PowerLabel+C.Theme;
        if(flyout!=null)flyout.ReadPower();
        if(lastPower==key)return;
        power.Text=Stats.Power;
        power.Foreground=Stats.Saver?BatteryIcon.Gold:ink;
        cell.Read(Stats.Battery,Stats.Charging,Stats.Plugged,Stats.Saver);
        batteryButton.ToolTip=Stats.Power+"  ·  "+Stats.PowerLabel;
        if(lastPower!=null)Pulse(cell);
        lastPower=key;
    }
    Button speaker;
    TextBlock speakerIcon;
    Border level;
    int lastLevel=-2,lastLink=-1;
    bool lastMuted;
    public static string VolumeGlyph(int n,bool muted){
        return muted||n<=0?"\uE74F":n<34?"\uE993":n<67?"\uE994":"\uE995";
    }
    public static string LinkGlyph(int connection){
        return connection==2?"\uE701":connection==1?"\uE839":"\uE774";
    }
    internal static void Pulse(FrameworkElement el){
        if(C.Reduced||el==null||!el.IsVisible)return;
        var scale=new ScaleTransform(1,1);el.RenderTransformOrigin=new Point(.5,.5);el.RenderTransform=scale;
        var a=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
        a.KeyFrames.Add(new LinearDoubleKeyFrame(.84,KeyTime.FromTimeSpan(TimeSpan.Zero)));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(1.14,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(95)),new QuadraticEase{EasingMode=EasingMode.EaseOut}));
        a.KeyFrames.Add(new EasingDoubleKeyFrame(1,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(245)),new CubicEase{EasingMode=EasingMode.EaseOut}));
        Timeline.SetDesiredFrameRate(a,Displays.MotionRate);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty,a);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty,a);
        var opacity=new DoubleAnimation(.48,1,Displays.Duration(175)){FillBehavior=FillBehavior.Stop};
        Timeline.SetDesiredFrameRate(opacity,Displays.MotionRate);el.BeginAnimation(OpacityProperty,opacity);
    }
    internal bool AnimationCheck(){
        if(!Core.Testing||network==null||speakerIcon==null||!IsVisible)return false;
        var icon=(TextBlock)network.Content;
        DisplayVolume(0,true);DisplayVolume(80,false);DisplayNetwork(0);DisplayNetwork(2);
        bool running=icon.RenderTransform.HasAnimatedProperties&&speakerIcon.RenderTransform.HasAnimatedProperties&&level.HasAnimatedProperties;
        UpdateConnection();UpdateVolume();
        return running;
    }
    void InitStatus(){
        IsVisibleChanged+=delegate{
            if(IsVisible){VolumeChanged();UpdateConnection();}
            else CloseFlyout();
        };
        Closed+=delegate{CloseFlyout();};
    }
    Button SpeakerButton(){
        var tile=new Grid{Width=23,Height=30};
        speakerIcon=G("\uE767",17);tile.Children.Add(speakerIcon);
        var bar=new Grid{Width=17,Height=2,VerticalAlignment=VerticalAlignment.Bottom,Background=mist};
        level=new Border{CornerRadius=new CornerRadius(1),Width=0,Height=2,HorizontalAlignment=HorizontalAlignment.Left,Background=accent};
        bar.Children.Add(level);tile.Children.Add(bar);
        speaker=Btn(tile,L("Ses","Volume"),delegate{Pulse(speakerIcon);ShowControl(0);});
        speaker.MouseWheel+=delegate(object o,System.Windows.Input.MouseWheelEventArgs e){
            Sound.Wheel(e.Delta);e.Handled=true;
        };
        speaker.MouseRightButtonUp+=delegate{Sound.Change(-1,false,true);};
        lastLevel=-2;
        if(Core.Testing)UpdateVolume();else VolumeChanged();
        return speaker;
    }
    internal bool HasSound(int n,bool muted){
        return lastLevel==n&&lastMuted==muted&&speakerIcon.Text==VolumeGlyph(n,muted);
    }
    internal void VolumeChanged(){
        if(speakerIcon!=null)DisplayVolume(Sound.Last,Sound.Muted);
    }
    void UpdateVolume(){
        if(speaker==null||speakerIcon==null)return;
        int n=Sound.Change();bool muted=Sound.Muted;
        DisplayVolume(n,muted);
    }
    void DisplayVolume(int n,bool muted){
        if(flyout!=null)flyout.SetSound(n,muted);
        if(n==lastLevel&&muted==lastMuted)return;
        speakerIcon.Text=VolumeGlyph(n,muted);
        speakerIcon.Foreground=n<0?Brushes.Gray:muted?B(Studio.Theme==4?"#AF2A45":"#FF9EAA"):ink;
        speaker.ToolTip=(n<0?L("Çıkış aygıtı yok","No audio device"):muted?L("Sessiz","Muted"):Sound.Loud(n))+
            L("\nTekerlekle değiştir · Sağ tıkla sessize al/aç","\nScroll to adjust · Right-click to toggle mute");
        Animate(level,WidthProperty,17*Math.Max(0,n)/100d,65);
        if(lastLevel!=-2&&(muted!=lastMuted||VolumeGlyph(lastLevel,lastMuted)!=speakerIcon.Text))Pulse(speakerIcon);
        lastLevel=n;lastMuted=muted;
    }
    void UpdateConnection(){
        if(network==null)return;
        DisplayNetwork(Stats.Connection);
    }
    void DisplayNetwork(int link){
        if(lastLink==link)return;
        var icon=(TextBlock)network.Content;
        icon.Text=LinkGlyph(link);
        icon.Foreground=link==0?B(Studio.Theme==4?"#AC364D":"#FFACB7"):ink;
        network.ToolTip=link==2?L("Wi-Fi bağlı · Ağları göster","Wi-Fi connected · Show networks"):link==1?L("Kablolu ağ","Ethernet"):link==3?L("Ağ bağlantısı","Connected"):L("Bağlantı yok","Disconnected");
        if(lastLink!=-1)Pulse(icon);
        lastLink=link;
    }
}
}
