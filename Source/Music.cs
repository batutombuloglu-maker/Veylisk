using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Point=System.Windows.Point;
using Rect=System.Windows.Rect;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
namespace Liquid {
static class Music {
    static Manager manager;
    static Session session;
    static bool busy;
    static string rememberedTrack="",rememberedService="";
    static DateTime matched;
    static void ProviderHistory(){
        string key=Source+"\n"+Title+"\n"+Artist;
        if(Provider!=""){rememberedTrack=key;rememberedService=Provider;matched=DateTime.UtcNow;}
        else if(Playing&&key==rememberedTrack&&DateTime.UtcNow-matched<TimeSpan.FromSeconds(45))Provider=rememberedService;
    }
    static int misses,artAttempts;
    static DateTime retryArt;
    internal static bool NeedArtwork(bool changed,bool missing,int tries,DateTime now,DateTime next){
        return changed||missing&&tries<3&&now>=next;
    }
    public static string Title="",Artist="",Source="",LyricsFor="";
    public static bool Playing,Seek,Next,Prev,Toggle;
    public static int Count,Index;
    public static IntPtr Video;
    public static bool YouTube;
    public static string Provider="";
    public static bool Active {get{return Core.C.Media&&Playing&&Source!=""&&!Sound.Muted&&!Sound.Zero;}}
    static bool IsPlaying(Session s){var info=s==null?null:s.GetPlaybackInfo();return info!=null&&info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;}
    static bool manual;
    static DateTime preferUntil;
    public static void PreferSpotify(){
        manual=false;preferUntil=DateTime.UtcNow.AddSeconds(45);
        Refresh();
    }
    public static BitmapSource Cover;
    public static Brush Hue;
    public static double Duration,Position;
    static double rate;
    static DateTime stamp;
    static System.Collections.Generic.SortedDictionary<double,string> lyrics=new System.Collections.Generic.SortedDictionary<double,string>();
    public static double Current {get{return Math.Max(0,Math.Min(Duration,Position+(Playing?(DateTime.UtcNow-stamp).TotalSeconds*rate:0)));}}
    public static string Line {get{return LyricsFor==Title+Artist?lyrics.LastOrDefault(x=>x.Key<=Current).Value??"":"";}}
    public static void Load(string file){
        if(new FileInfo(file).Length>1024*1024)return;
        lyrics.Clear();LyricsFor=Title+Artist;
        foreach(var line in File.ReadAllLines(file)){
            foreach(Match m in Regex.Matches(line,@"\[(\d{1,3}):(\d\d(?:\.\d{1,3})?)\]")){
                double t=int.Parse(m.Groups[1].Value)*60+double.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture);
                lyrics[t]=line.Substring(line.LastIndexOf(']')+1).Trim();
            }
        }
    }
    internal static Task<T> Wait<T>(IAsyncOperation<T> op){
        var t=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        op.Completed=delegate(IAsyncOperation<T> a,AsyncStatus s){
            try{t.TrySetResult(a.GetResults());}catch(Exception e){t.TrySetException(e);}
        };return t.Task;
    }
    // Only frozen, decoded thumbnails cross back to the dispatcher. Do not
    // retain the encoded image (which can be several MB) for a whole track.
    internal static Tuple<BitmapSource,Brush> DecodeCover(byte[] bytes){
        using(var stream=new MemoryStream(bytes)){
            var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;
            bmp.DecodePixelWidth=160;bmp.StreamSource=stream;bmp.EndInit();
            if(bmp.PixelHeight<1||bmp.PixelHeight>1024)return null;
            var copy=new WriteableBitmap(bmp);copy.Freeze();
            var small=new TransformedBitmap(copy,new ScaleTransform(1d/copy.PixelWidth,1d/copy.PixelHeight));
            var bgra=new FormatConvertedBitmap(small,PixelFormats.Bgra32,null,0);
            var pix=new byte[4];bgra.CopyPixels(pix,4,0);
            var hue=new SolidColorBrush(Color.FromRgb((byte)(130+pix[2]/2),(byte)(130+pix[1]/2),(byte)(130+pix[0]/2)));
            hue.Freeze();
            return Tuple.Create<BitmapSource,Brush>(copy,hue);
        }
    }
    static async Task ReadArt(IRandomAccessStreamReference art,Session current){
        Cover=null;Hue=null;if(art==null)return;
        try{
            using(var s=await Wait(art.OpenReadAsync())){
                if(s.Size==0||s.Size>8388608)return;
                using(var r=new DataReader(s.GetInputStreamAt(0))){
                    uint count=await Wait(r.LoadAsync((uint)s.Size));
                    if(Core.Quitting||current!=session)return;
                    var bytes=new byte[count];r.ReadBytes(bytes);
                    var decoded=await Task.Run(()=>DecodeCover(bytes));
                    if(Core.Quitting||current!=session||decoded==null||!Core.C.Media)return;
                    Cover=decoded.Item1;Hue=decoded.Item2;
                }
            }
        }catch(FileNotFoundException){/* The source closed before art became available. */}
        catch(Exception ex){Core.Error(ex);}
    }
    public static async void Refresh(){
        if(busy||Core.Quitting||Core.Testing&&Checks.PreviewOnly)return;busy=true;
        var oldVideo=Video;var oldCover=Cover;bool oldYouTube=YouTube;
        string previous=Title+Artist+Source+Count+Next+Prev+Toggle+Playing+Provider;
        try{
            if(manager==null)manager=await Wait(Manager.RequestAsync());
            if(Core.Quitting||Core.Testing&&Checks.PreviewOnly)return;
            var all=manager==null?null:manager.GetSessions();
            if(all==null){Clear();return;}
            var list=all.Where(s=>s!=null&&!Shell.IgnoredMedia(s.SourceAppUserModelId)).ToList();
            Count=list.Count;
            if(Index>=Count||Count<2){Index=0;manual=false;}
            session=Count==0?null:manual?list[Index]:manager.GetCurrentSession()??list[0];
            if(session!=null&&Shell.IgnoredMedia(session.SourceAppUserModelId))session=list[0];
            if(Count>1){
                if(!manual&&DateTime.UtcNow<preferUntil){
                    var requested=list.FirstOrDefault(s=>Spotify.Source(s.SourceAppUserModelId)&&IsPlaying(s));
                    if(requested!=null){session=requested;preferUntil=DateTime.MinValue;}
                }
                if(!manual&&!IsPlaying(session))session=list.FirstOrDefault(IsPlaying)??session;
            }
            if(session==null||!Core.C.Media){Clear();return;}
            // Resolve titles away from the dispatcher. Only inspect another playing
            // session if Windows selected an excluded tab, or two tabs share a host.
            var selected=session;
            var meta=await Wait(selected.TryGetMediaPropertiesAsync());
            if(Core.Quitting||session!=selected||Core.Testing&&Checks.PreviewOnly)return;
            if(meta==null){Clear();return;}
            string src=selected.SourceAppUserModelId??"";
            string mediaTitle=meta.Title??"";
            var candidates=Spotify.Source(src)?new TaskItem[0]:await Task.Run(()=>Shell.MediaCandidates(mediaTitle));
            if(Core.Quitting||session!=selected||Core.Testing&&Checks.PreviewOnly)return;
            bool excluded=Shell.ExcludedTrack(candidates,src,meta.Title);
            if(Count>1&&(excluded||!manual&&!Spotify.Source(src))){
                string label;
                Shell.MatchPlayer(candidates,src,meta.Title,true,Shell.GetForegroundWindow(),out label);
                if(excluded||label==""){
                    // A foreground tab can have the same source ID as the player.
                    // Require a matching title before preferring another session.
                    foreach(var other in list){
                        if(other==selected||!IsPlaying(other))continue;
                        string otherSource=other.SourceAppUserModelId??"";
                        if(!excluded&&otherSource!=src)continue;
                        var alt=await Wait(other.TryGetMediaPropertiesAsync());
                        if(Core.Quitting||session!=selected||Core.Testing&&Checks.PreviewOnly)return;
                        if(alt==null)continue;
                        string otherTitle=alt.Title??"";
                        var alternate=await Task.Run(()=>Shell.MediaCandidates(otherTitle));
                        if(Core.Quitting||session!=selected||Core.Testing&&Checks.PreviewOnly)return;
                        if(Shell.ExcludedTrack(alternate,otherSource,otherTitle))continue;
                        string service;
                        Shell.MatchPlayer(alternate,otherSource,otherTitle,true,Shell.GetForegroundWindow(),out service);
                        bool remembered=Source==otherSource&&Provider=="YouTube"&&otherTitle==Title&&DateTime.UtcNow-matched<TimeSpan.FromSeconds(45);
                        if(!excluded&&service!="YouTube"&&!remembered)continue;
                        session=other;meta=alt;candidates=alternate;src=otherSource;
                        manual=false;excluded=false;break;
                    }
                }
            }
            if(excluded){Clear();return;}
            if(!manual&&session!=null){
                int sameApp=-1;
                for(int i=0;i<Count;i++){
                    if(object.ReferenceEquals(list[i],session)){sameApp=i;break;}
                    if(sameApp<0&&list[i].SourceAppUserModelId==session.SourceAppUserModelId)sameApp=i;
                }
                if(sameApp>=0)Index=sameApp;
            }
            if(!Core.C.Media){Clear();return;}
            if(session==null){Clear();return;}
            misses=0;
            var current=session;
            var play=current.GetPlaybackInfo();
            if(play==null||play.Controls==null){Clear();return;}
            var controls=play.Controls;
            Next=controls.IsNextEnabled;Prev=controls.IsPreviousEnabled;Seek=controls.IsPlaybackPositionEnabled;
            Toggle=controls.IsPlayPauseToggleEnabled||controls.IsPauseEnabled||controls.IsPlayEnabled;
            Playing=play.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            rate=play.PlaybackRate??1;
            var time=current.GetTimelineProperties();
            if(time==null){Clear();return;}
            Duration=Math.Max(0,time.EndTime.TotalSeconds);
            Position=time.Position.TotalSeconds;stamp=time.LastUpdatedTime.UtcDateTime;
            if(stamp.Year<2000)stamp=DateTime.UtcNow;
            bool changed=(meta.Title??"")!=Title||(meta.Artist??"")!=Artist||Source!=src;
            if(NeedArtwork(changed,Cover==null,artAttempts,DateTime.UtcNow,retryArt)){
                if(changed)artAttempts=0;
                Title=meta.Title??"";Artist=meta.Artist??"";Source=src;
                retryArt=DateTime.UtcNow.AddSeconds(++artAttempts==1?1:6);
                await ReadArt(meta.Thumbnail,current);
                if(Core.Quitting||current!=session)return;
            }
            Video=Shell.VideoWindow(candidates,Title,Source,play.PlaybackType==Windows.Media.MediaPlaybackType.Video,out YouTube,out Provider);
            ProviderHistory();
            if(!Core.C.LiveVideo)Video=IntPtr.Zero;
        }catch(Exception e){Core.Error(e);manager=null;if(++misses>1)Clear();}
        finally{busy=false;if(oldCover!=Cover||oldVideo!=Video||oldYouTube!=YouTube||previous!=Title+Artist+Source+Count+Next+Prev+Toggle+Playing+Provider)Core.MediaChanged();}
    }
    public static void Cycle(){if(Count<2)return;manual=true;Index=(Index+1)%Count;Refresh();}
    public static void Clear(){artAttempts=0;retryArt=DateTime.MinValue;rememberedTrack=rememberedService=Provider="";YouTube=false;Video=IntPtr.Zero;Title=Artist=Source="";Cover=null;Hue=null;Playing=Seek=Next=Prev=Toggle=false;Count=0;Duration=Position=0;session=null;}
    public static async void Control(int action,double seconds=0){
        if(session==null)return;
        try{
            var info=session.GetPlaybackInfo();if(info==null||info.Controls==null)return;
            var caps=info.Controls;
            var op=action==2?session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(seconds).Ticks):
                action==1?session.TrySkipNextAsync():action==-1?session.TrySkipPreviousAsync():
                caps.IsPlayPauseToggleEnabled?session.TryTogglePlayPauseAsync():Playing?session.TryPauseAsync():session.TryPlayAsync();
            if(!await Wait(op))Core.Toast(Core.L("Oynatıcı desteklemiyor","Unsupported control"));
            Refresh();
        }catch(Exception ex){Core.Error(ex);}
    }
}
class Wave:FrameworkElement {
    double phase,amp;
    readonly Pen track=new Pen(Surface.B("#638996AC"),3);
    Pen fill;
    // A fixed stroke scrolls under a reusable clip. No per-frame path allocation.
    static readonly StreamGeometry stroke=Stroke();
    readonly RectangleGeometry played=new RectangleGeometry();
    readonly MatrixTransform motion=new MatrixTransform();
    static StreamGeometry Stroke(){
        var shape=new StreamGeometry();
        using(var c=shape.Open()){
            c.BeginFigure(new Point(0,0),false,false);
            for(int i=1;i<=1100;i+=2)c.LineTo(new Point(i,3.6*Math.Sin(i*.235)),true,false);
        }
        shape.Freeze();return shape;
    }
    public Wave(){
        Height=22;ToolTip=Core.L("Dekoratif dalga • Konuma atla","Decorative wave • Seek");
        MouseLeftButtonDown+=delegate{if(Music.Seek&&Music.Duration>0)CaptureMouse();};
        MouseMove+=delegate{if(IsMouseCaptured)InvalidateVisual();};
        MouseLeftButtonUp+=delegate{if(IsMouseCaptured){double target=Fraction();ReleaseMouseCapture();Music.Control(2,target*Music.Duration);}};
        IsVisibleChanged+=delegate{Update();};
        Unloaded+=delegate{Listen(false);};
    }
    double Fraction(){return Math.Min(1,Math.Max(0,System.Windows.Input.Mouse.GetPosition(this).X/ActualWidth));}
    bool listening;
    void Listen(bool active){
        if(active==listening)return;
        listening=active;
        if(active)CompositionTarget.Rendering+=Frame;else CompositionTarget.Rendering-=Frame;
    }
    public void Update(){
        Listen(IsVisible&&!Core.C.Reduced&&(Music.Playing||amp>.1));
        if(!listening)InvalidateVisual();
    }
    double last;
    void Frame(object sender,EventArgs e){
        double now=((RenderingEventArgs)e).RenderingTime.TotalSeconds;
        if(now-last<.85/Displays.Rate)return;
        double dt=Math.Min(.1,now-last);last=now;phase=now*5; amp=Music.Playing?3.6:amp*Math.Exp(-10*dt);
        if(amp<.1)Listen(false);
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth;double x=IsMouseCaptured?Fraction()*w:Music.Duration>0?w*Music.Current/Music.Duration:0;
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        dc.DrawLine(track,new Point(Math.Min(w,x+5),11),new Point(w,11));
        played.Rect=new Rect(0,0,Math.Max(0,x),22);
        motion.Matrix=new Matrix(1,0,0,Math.Max(.001,amp/3.6),(phase%(2*Math.PI)-2*Math.PI)/.235,11);
        var color=Music.Hue??Surface.B("#7CE7D5");
        if(fill==null||fill.Brush!=color)fill=new Pen(color,3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        if(amp<.1)dc.DrawLine(fill,new Point(0,11),new Point(x,11));
        else{
            dc.PushClip(played);dc.PushTransform(motion);
            dc.DrawGeometry(null,fill,stroke);dc.Pop();dc.Pop();
        }
        if(Music.Duration>0)dc.DrawRoundedRectangle(Studio.Theme==4?Brushes.Black:Brushes.White,null,new Rect(x-2,4,4,14),2,2);
    }
}
}
