using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Liquid {
partial class Island {
    Grid slot;
    StackPanel mediaLine;
    Button skyButton;
    ImageSource shownCover;
    Forecast.Current shownWeather;
    string shownProvider;
    long nextSwitch;
    bool onSky,onStudy,wasStudying;
    Button studyButton;
    TextBlock studyName,studyTime;
    void ShowStudyLine(StudyState state){
        if(studyButton==null){
            var book=G("\uE82D",14);book.Foreground=accent;
            studyName=T("",12,.96,true);
            studyName.MaxWidth=Math.Max(25,slot.Width-77);
            studyTime=T("",12,1,true);studyTime.Foreground=accent;
            var box=new Viewbox{Child=Row(book,Space(5),studyName,Space(4),studyTime),Width=slot.Width-2,Height=23,StretchDirection=StretchDirection.DownOnly};
            studyButton=Btn(box,"Procats",delegate{SelectStudy(true);},slot.Width,28);
        }
        studyName.Text=StudyTitle(state);studyTime.Text="· "+StudyClock(state.Left);
    }

    void ResetCompact(){
        slot=null;mediaLine=null;skyButton=null;shownCover=null;shownProvider=null;shownWeather=null;
        nextSwitch=0;onSky=onStudy=wasStudying=false;studyButton=null;studyName=studyTime=null;
    }
    UIElement CompactRow(TextBlock gear){
        // A fixed left cell keeps both right-hand readouts still on track changes.
        double clockWidth=C.Clock12?62:39;
        double batteryWidth=C.NoBattery?0:37;
        double space=Math.Max(96,C.Width-18-clockWidth-batteryWidth-39);
        slot=new Grid{Width=space,Height=28,ClipToBounds=true};
        compact.Width=clockWidth;compact.TextAlignment=TextAlignment.Center;
        battery.Width=batteryWidth;battery.TextAlignment=TextAlignment.Center;
        var row=Row(slot,Space(8),compact);
        if(!C.NoBattery){row.Children.Add(Space(6));row.Children.Add(battery);}
        row.Children.Add(Space(7));row.Children.Add(gear);
        return row;
    }
    void BuildMediaLine(){
        mediaLine=Row();mediaLine.HorizontalAlignment=HorizontalAlignment.Left;
        activeShown=Music.Active;shownProvider=Music.Provider;shownCover=Music.Cover;
        double width=slot.Width;
        if(activeShown){
            quick=Btn(SourceMark(shownProvider,20),string.IsNullOrEmpty(shownProvider)?L("Medya","Media"):shownProvider,delegate{
                if(Music.Video!=IntPtr.Zero&&Shell.SameVideo(Music.Video,Music.Title))Shell.Switch(Music.Video,false);
                else if(Spotify.Source(Music.Source))Spotify.Launch();
                else Open(0,true);
            },26,27);
            quick.MouseLeave+=delegate{if(!Expanded&&IsMouseOver)enter=Later(95,delegate{if(IsMouseOver&&!Expanded&&quick!=null&&!quick.IsMouseOver)Open(0,false);});};
            mediaLine.Children.Add(quick);mediaLine.Children.Add(Space(4));width-=30;
            if(shownCover!=null&&width>=76){
                mediaLine.Children.Add(Art(shownCover,23,6));mediaLine.Children.Add(Space(5));width-=28;
            }
        }else quick=null;
        caption=T("",12,.90);caption.MaxWidth=width;mediaLine.Children.Add(caption);
        if(!activeShown)mediaLine.HorizontalAlignment=HorizontalAlignment.Center;
    }
    void BuildSkyLine(){
        var c=shownWeather=forecast.current;
        var temp=T(Deg(c.temperature_2m)+"C",13,1,true);
        var condition=T(SkyText(c.weather_code),11,.90);
        var detail=Row(SkyIcon(c.weather_code,21,c.is_day==1),Space(5),temp,Space(6),condition);
        var box=new Viewbox{Child=detail,StretchDirection=StretchDirection.DownOnly,Width=slot.Width-2,Height=25};
        skyButton=Btn(box,C.WeatherLocation+" · "+condition.Text+" · Open-Meteo",delegate{Open(14,true);},slot.Width,28);
    }
    static long NineSeconds {get{return 9*Stopwatch.Frequency;}}
    internal bool TestRotation(Action<string> capture){
        if(!Core.Testing||slot==null)return false;
        bool setting=C.CompactWeather;var old=forecast;var time=forecastAt;var key=weatherKey;var place=C.WeatherLocation;
        var motion=C.Reduced;bool oldMute=Sound.Muted,oldZero=Sound.Zero;
        try{
            C.Reduced=true;C.CompactWeather=true;C.WeatherLocation="Sample";
            forecastAt=DateTime.UtcNow;weatherKey=Forecast.Key(C.Latitude,C.Longitude);
            forecast=new Forecast.Report{current=new Forecast.Current{temperature_2m=18,weather_code=2,is_day=1}};
            Sound.Muted=Sound.Zero=false;Music.Playing=true;Music.Provider="YouTube";Music.Source="Sample";Music.Title="Daybreak";
            Rebuild(false);UpdateLayout();
            var anchor=compact.TranslatePoint(new Point(),Frame);
            var power=battery.TranslatePoint(new Point(),Frame);
            var at=nextSwitch;
            UpdateCompact(at-1);capture("rotation-media");
            if(onSky||caption.Text!="Daybreak")return false;
            UpdateCompact(at);capture("rotation-weather");
            if(!onSky||anchor!=compact.TranslatePoint(new Point(),Frame)||power!=battery.TranslatePoint(new Point(),Frame))return false;
            if(NeedsWeather())return false;
            Music.Title="Evening";UpdateCompact(at+NineSeconds-1);
            if(!onSky)return false;
            UpdateCompact(at+NineSeconds);
            if(onSky||caption.Text!="Evening")return false;
            Music.Playing=false;UpdateCompact(at+2*NineSeconds);
            if(!onSky)return false;
            forecastAt=DateTime.UtcNow.AddHours(-1);UpdateCompact(at+2*NineSeconds);
            if(onSky||activeShown)return false;
            forecastAt=DateTime.UtcNow;
            C.CompactWeather=false;UpdateCompact(at+3*NineSeconds);
            return !onSky&&nextSwitch==0;
        }finally{
            Music.Clear();Sound.Muted=oldMute;Sound.Zero=oldZero;C.Reduced=motion;
            C.CompactWeather=setting;C.WeatherLocation=place;forecast=old;forecastAt=time;weatherKey=key;Rebuild(false);
        }
    }
    internal void UpdateCompact(){UpdateCompact(Stopwatch.GetTimestamp());}
    void UpdateCompact(long nowTicks){
        if(Expanded||slot==null||Core.Quitting)return;
        var age=DateTime.UtcNow-forecastAt;
        bool ready=C.CompactWeather&&!Deadline.HasValue&&!string.IsNullOrEmpty(C.WeatherLocation)
            &&forecast!=null&&forecast.current!=null&&age>=TimeSpan.Zero&&age<TimeSpan.FromMinutes(30)
            &&weatherKey==Forecast.Key(C.Latitude,C.Longitude);
        var state=StudyLink.State;
        bool studying=C.StudyLinkEnabled&&state!=null&&!state.blocked&&state.running&&state.Left>0;
        bool media=Music.Active||Deadline.HasValue;
        if(studying&&!wasStudying){
            onStudy=true;onSky=false;nextSwitch=nowTicks+NineSeconds;
        }else if(studying){
            if(onSky&&!ready||!onSky&&!onStudy&&!media){onSky=false;onStudy=true;nextSwitch=nowTicks+NineSeconds;}
            if(nowTicks>=nextSwitch&&(Core.Testing||!slot.IsMouseOver)){
                if(onStudy&&media){onStudy=false;onSky=false;}
                else if(!onSky&&ready){onStudy=false;onSky=true;}
                else{onStudy=true;onSky=false;}
                nextSwitch=nowTicks+NineSeconds;
            }
        }else{
            if(wasStudying){onStudy=onSky=false;nextSwitch=0;studyButton=null;studyName=studyTime=null;}
            if(!ready){nextSwitch=0;onSky=false;}
            else if(!activeShown&&Music.Active&&mediaLine!=null&&!onSky)nextSwitch=nowTicks+NineSeconds;
            else if(nextSwitch==0)nextSwitch=nowTicks+NineSeconds;
            else if(nowTicks>=nextSwitch&&(Core.Testing||!slot.IsMouseOver)){
                onSky=!onSky;nextSwitch=nowTicks+NineSeconds;
            }
        }
        wasStudying=studying;
        if(onStudy)ShowStudyLine(state);
        if(onSky&&shownWeather!=forecast.current)BuildSkyLine();
        if(!onSky&&!onStudy){
            if(mediaLine==null||activeShown!=Music.Active||activeShown&&(shownProvider!=Music.Provider||shownCover!=Music.Cover))BuildMediaLine();
            string text=Deadline.HasValue?Remaining:Music.Active&&!string.IsNullOrEmpty(Music.Title)?Music.Title:DateTime.Now.ToString("ddd d MMM",Core.Culture);
            if(caption.Text!=text)caption.Text=text;
        }
        FrameworkElement line=onStudy?studyButton:onSky?(FrameworkElement)skyButton:mediaLine;
        if(slot.Children.Count!=0&&slot.Children[0]==line)return;
        bool switching=slot.Children.Count!=0;
        slot.Children.Clear();slot.Children.Add(line);
        if(switching&&IsVisible&&!C.Reduced&&!Core.Low){
            line.BeginAnimation(OpacityProperty,null);line.Opacity=1;
            var fade=new System.Windows.Media.Animation.DoubleAnimation(.25,1,Studio.Duration(155)){
                FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop};
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(fade,Displays.MotionRate);
            line.BeginAnimation(OpacityProperty,fade);
        }
    }
}
}
