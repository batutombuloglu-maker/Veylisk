using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
namespace Liquid {
static partial class Shell {
    static string Flat(string value){
        return new string((value??"").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    }
    internal static bool TitleMatches(string caption,string track){
        var clean=Flat(track);
        return clean.Length>=3&&Flat(caption).Contains(clean);
    }
    static readonly string[] Providers={"YouTube","TikTok","Spotify","SoundCloud","Twitch","Netflix","Vimeo"};
    static readonly string[] Browsers={"chrome","msedge","firefox","brave","opera","vivaldi","zen","librewolf","arc","msedgewebview2","waterfox","floorp"};
    static readonly Regex Brand=new Regex(@"(?:^|[-–—|•·]\s*|\(\d+\)\s*)(YouTube|TikTok|Spotify|SoundCloud|Twitch|Netflix|Vimeo)(?: Music)?(?=$|\s*[-–—|•·:])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    // A browser can expose several services under the same app identifier.
    internal static bool IgnoredMedia(string source){
        return !string.IsNullOrEmpty(source)&&source.IndexOf("instagram",StringComparison.OrdinalIgnoreCase)>=0;
    }
    static readonly Regex IgnoredTab=new Regex(@"(?:^|[-–—|•·]\s*|\(\d+\)\s*)Instagram(?:\s*[-–—|•·]\s*(?:Mozilla Firefox|Google Chrome|Microsoft Edge|Brave|Zen Browser|Opera|Browser))?\s*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static bool Tube(string caption){return Identify("",caption)=="YouTube";}
    public static bool SameVideo(IntPtr h,string title){
        if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h))return false;
        var s=new StringBuilder(512);GetWindowText(h,s,512);
        return TitleMatches(s.ToString(),title)&&(!Music.YouTube||Tube(s.ToString()));
    }
    internal static string Identify(string source,string caption){
        if(IgnoredMedia(source)||IgnoredTab.IsMatch(caption??""))return "";
        if(Spotify.Source(source))return "Spotify";
        if(!string.IsNullOrEmpty(source))foreach(var name in Providers)
            if(source.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0)return name;
        if(!string.IsNullOrWhiteSpace(caption)){
            var matches=Brand.Matches(caption);
            if(matches.Count>0){
                string found=matches[matches.Count-1].Groups[1].Value;
                return Providers.FirstOrDefault(p=>p.Equals(found,StringComparison.OrdinalIgnoreCase))??"";
            }
        }
        return "";
    }
    static string BrowserFor(string id){
        if(string.IsNullOrEmpty(id))return "";
        if(id.IndexOf("MicrosoftEdge",StringComparison.OrdinalIgnoreCase)>=0)return "msedge";
        foreach(var name in Browsers)if(id.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0)return name;
        return "";
    }
    internal static TaskItem MatchPlayer(TaskItem[] list,string source,string title,bool video,IntPtr foreground,out string provider){
        string app=Identify(source,""),browser=BrowserFor(source);
        provider=app;
        int high=0;TaskItem selected=null;bool conflict=false,ambiguous=false;
        string clean=Flat(title);
        if(clean.Length<3||IgnoredMedia(source))return null;
        foreach(var item in list){
            if(!Flat(item.Title).Contains(clean)||IgnoredTab.IsMatch(item.Title))continue;
            string proc=(System.IO.Path.GetFileNameWithoutExtension(item.Path)??"").ToLowerInvariant();
            bool web=Browsers.Contains(proc);
            bool exact=!string.IsNullOrEmpty(item.AppId)&&string.Equals(item.AppId,source,StringComparison.OrdinalIgnoreCase);
            string label=Identify("",item.Title);
            if(web){
                if(browser!=""&&browser!=proc&&!exact)continue;
                if(label==""||app!=""&&app!=label)continue;
            }else{
                if(!exact&&(proc.Length<3||source.IndexOf(proc,StringComparison.OrdinalIgnoreCase)<0))continue;
                if(!video&&app=="")continue;
                label=app;
            }
            int rank=(exact?100:0)+(web&&browser==proc?40:0)+(item.H==foreground?10:0)+1;
            if(rank<high)continue;
            if(rank==high){ambiguous=true;if(provider!=label)conflict=true;continue;}
            selected=item;high=rank;provider=label;ambiguous=conflict=false;
        }
        if(conflict)provider=app;
        return ambiguous?null:selected;
    }
    internal static TaskItem[] MediaCandidates(string title){
        string clean=Flat(title);
        return clean.Length<3?new TaskItem[0]:Windows(caption=>Flat(caption).Contains(clean),false).ToArray();
    }
    internal static bool ExcludedTrack(TaskItem[] candidates,string source,string title){
        if(Spotify.Source(source))return false;
        if(IgnoredMedia(source)||IgnoredTab.IsMatch(title??""))return true;
        string browser=BrowserFor(source);
        bool ignored=false;
        foreach(var item in candidates){
            if(browser!=""&&!string.Equals(System.IO.Path.GetFileNameWithoutExtension(item.Path),browser,StringComparison.OrdinalIgnoreCase)
                &&!string.Equals(item.AppId,source,StringComparison.OrdinalIgnoreCase))continue;
            if(IgnoredTab.IsMatch(item.Title))ignored=true;
            else if(Identify("",item.Title)!="")return false;
        }
        return ignored;
    }
    public static IntPtr VideoWindow(TaskItem[] candidates,string title,string source,bool video,out bool youtube,out string provider){
        provider=Identify(source,"");youtube=false;
        if(Spotify.Source(source))return IntPtr.Zero;
        var match=MatchPlayer(candidates,source,title,video,GetForegroundWindow(),out provider);
        youtube=provider=="YouTube";
        if(match==null||IsIconic(match.H))return IntPtr.Zero;
        if(!youtube&&(!video||Browsers.Contains((System.IO.Path.GetFileNameWithoutExtension(match.Path)??"").ToLowerInvariant())))return IntPtr.Zero;
        return match.H;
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
        if(Math.Abs(RenderWidth-Box.Width)>2)return;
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
