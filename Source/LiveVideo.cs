using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Text;
namespace Liquid {
static partial class Shell {
    static string Flat(string value){
        return new string((value??"").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    }
    internal static bool TitleMatches(string caption,string track){
        var clean=Flat(track);
        return clean.Length>=3&&Flat(caption).Contains(clean);
    }
    static bool Tube(string title){return title.IndexOf(" - YouTube",StringComparison.OrdinalIgnoreCase)>=0||title.EndsWith("YouTube",StringComparison.OrdinalIgnoreCase);}
    public static bool SameVideo(IntPtr h,string title){
        if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h))return false;
        var s=new StringBuilder(512);GetWindowText(h,s,512);
        return TitleMatches(s.ToString(),title)&&(!Music.YouTube||Tube(s.ToString()));
    }
    internal static string Identify(string source,string caption){
        if(Spotify.Source(source))return "Spotify";
        foreach(var name in new[]{"YouTube","Instagram","TikTok","Spotify","SoundCloud","Twitch","Netflix","Vimeo"}){
            if(source.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0||
                System.Text.RegularExpressions.Regex.IsMatch(caption,@"(?:^|[-–—|•·]\s*)"+name+@"(?: Music)?(?:$|\s*[-–—|•·])",System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant))return name;
        }
        return "";
    }
    public static IntPtr VideoWindow(string title,string source,bool video,out bool youtube,out string provider){
        provider=Identify(source,"");
        youtube=false;
        if(string.IsNullOrWhiteSpace(title)||Spotify.Source(source))return IntPtr.Zero;
        var clean=Flat(title);
        if(clean.Length<3)return IntPtr.Zero;
        // Bind only to a visible window matching the current media title.
        foreach(var item in Windows(caption=>Flat(caption).Contains(clean)&&(video||Tube(caption)||Identify("",caption)!=""))){
            bool tube=Tube(item.Title);
            string process=System.IO.Path.GetFileNameWithoutExtension(item.Path).ToLowerInvariant();
            bool browser=new[]{"chrome","msedge","firefox","brave","opera","vivaldi","zen","librewolf","arc"}.Contains(process);
            if(browser&&provider=="")provider=Identify("",item.Title);
            if(tube&&!browser&&source.IndexOf("youtube",StringComparison.OrdinalIgnoreCase)<0)continue;
            if(!tube&&(browser||process.Length<3||source.IndexOf(process,StringComparison.OrdinalIgnoreCase)<0))continue;
            if(tube)provider="YouTube";
            youtube=tube;
            return IsIconic(item.H)?IntPtr.Zero:item.H;
        }
        return IntPtr.Zero;
    }
    public static bool LiveCrop(IntPtr token,int width,int height,bool tube){
        System.Drawing.Size s;
        if(DwmQueryThumbnailSourceSize(token,out s)!=0||s.Width<80||s.Height<60||width<1||height<1)return false;
        // The browser does not publish video bounds. Estimate the standard player area.
        int w=s.Width,h=s.Height;
        int left=0,top=0;
        if(tube){
            bool full=Math.Abs(s.Width-Core.Monitor.Bounds.Width)<8&&Math.Abs(s.Height-Core.Monitor.Bounds.Height)<8;
            if(!full){
                top=Math.Min((int)(190*Surface.Scale),(int)(h*.27));
                left=(int)(w*.045);
                w=(int)(w*(w/Surface.Scale>1030?.63:.90));
                h=Math.Min(h-top,(int)(w*9d/16));
            }
        }
        double ratio=Math.Min(width/(double)w,height/(double)h);
        int dw=(int)(w*ratio),dh=(int)(h*ratio),x=(width-dw)/2,y=(height-dh)/2;
        var props=new Props{flags=15,visible=1,alpha=255,src=new Box{L=left,T=top,R=left+w,B=top+h},
            dest=new Box{L=x,T=y,R=x+dw,B=y+dh}};
        return DwmUpdateThumbnailProperties(token,ref props)==0;
    }
    public static IntPtr LiveStart(IntPtr dest,IntPtr source){
        IntPtr token;return DwmRegisterThumbnail(dest,source,out token)==0?token:IntPtr.Zero;
    }
    internal static void PassThrough(IntPtr h){
        Tool(h,true);SetWindowLong(h,-20,GetWindowLong(h,-20)|0x20);
    }
}
sealed class VideoView:Window {
    IntPtr token,host;
    public readonly IntPtr Video;
    Rect previous;
    public VideoView(Window owner,IntPtr video){
        Owner=owner;Video=video;
        Title="Veylisk · Video";ShowInTaskbar=false;ShowActivated=false;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;Topmost=true;
        AllowsTransparency=false;Background=Brushes.Black;Focusable=false;Width=1;Height=1;
        SourceInitialized+=delegate{host=new WindowInteropHelper(this).Handle;Shell.PassThrough(host);token=Shell.LiveStart(host,video);};
        Closed+=delegate{if(token!=IntPtr.Zero)Shell.DwmUnregisterThumbnail(token);token=IntPtr.Zero;};
    }
    public bool Align(FrameworkElement frame,bool tube){
        var p=frame.PointToScreen(new Point());var end=frame.PointToScreen(new Point(frame.ActualWidth,frame.ActualHeight));
        int w=(int)(end.X-p.X),h=(int)(end.Y-p.Y);
        if(w<=0||h<=0||token==IntPtr.Zero)return false;
        var box=new Rect(p.X,p.Y,w,h);
        if(previous!=box){
            previous=box;
            Shell.SetWindowPos(host,new IntPtr(-1),(int)p.X,(int)p.Y,w,h,0x10);
            Shell.Clip(host,w,h,(int)(11*Surface.Scale),0);
        }
        return Shell.LiveCrop(token,w,h,tube);
    }
}
partial class Island {
    VideoView video;
    FrameworkElement videoFrame;
    DispatcherTimer videoWatch;
    int videoGeneration;
    static UIElement VideoMark(int size){
        return new Border{Width=size,Height=size*.71,CornerRadius=new CornerRadius(size*.2),Background=B("#FF0033"),
            Child=new System.Windows.Shapes.Path{Fill=Brushes.White,Data=Geometry.Parse("M0,0 L8,4.5 L0,9 Z"),Width=size*.34,Height=size*.4,Stretch=Stretch.Fill,Margin=new Thickness(2,0,0,0),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
    }
    UIElement VideoArea(){
        if(!C.LiveVideo||Music.Video==IntPtr.Zero||Core.Testing)return Art(Music.Cover,88,17);
        var frame=new Grid{Width=171,Height=96,Background=Brushes.Transparent,ToolTip=L("Canlı pencere önizlemesi","Live window preview")};
        frame.Children.Add(Art(Music.Cover,88,15));videoFrame=frame;
        int generation=videoGeneration;
        Later(C.Reduced?35:325,delegate{
            if(generation==videoGeneration&&frame.IsVisible)SyncVideo();
        });
        return frame;
    }
    void StopVideo(){
        videoGeneration++;
        if(videoWatch!=null){videoWatch.Stop();videoWatch=null;}
        if(video!=null){video.Close();video=null;}
        videoFrame=null;
    }
    void SyncVideo(){
        if(videoFrame==null||!videoFrame.IsLoaded||!videoFrame.IsVisible||!IsVisible||!C.LiveVideo||!Expanded||Page!=0||!Shell.SameVideo(Music.Video,Music.Title)){
            if(video!=null)StopVideo();return;
        }
        if(Math.Abs(Frame.ActualWidth-Box.Width)>2)return;
        try{
            if(video==null){
                video=new VideoView(this,Music.Video);video.Show();
                videoWatch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(260)};
                videoWatch.Tick+=delegate{if(!Shell.SameVideo(Music.Video,Music.Title)||!IsVisible||videoFrame==null||!videoFrame.IsVisible)SyncVideo();};videoWatch.Start();
            }
            if(video.Video!=Music.Video||!video.Align(videoFrame,Music.YouTube))StopVideo();
        }catch{StopVideo();}
    }
}
}
