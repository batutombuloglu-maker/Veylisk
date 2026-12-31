using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Liquid {
static partial class Checks {
    public static bool PreviewOnly,TestForecast;
    internal static void LauncherLog(string message){Log(message);}
    static void PerformanceReleaseChecks(){
        Log("Screen "+Displays.Hz+" Hz · motion "+Displays.MotionRate+" Hz · continuous "+Displays.Rate);
        var step=new WheelSteps();
        Verify("Wheel partial deltas",step.Take(30)==0&&step.Take(30)==0&&step.Take(60)==1&&step.Take(-120)==-1);
        var budget=new ScrollBudget();
        Verify("Touchpad delta scale",budget.Take(-30,0,1)==5&&budget.Take(-120,1,1)==20&&budget.Take(-1200,2,1)==32);
        double burst=0;
        for(int n=0;n<=12;n++)burst+=budget.Take(-120,3+n*.008,1);
        Verify("Touchpad burst and reverse",burst>32&&burst<79&&budget.Take(30,3.1,1)==-5);
        Verify("Scroll speed options",budget.Take(-120,4,0)==11&&budget.Take(-120,5,2)==36);
        Verify("Refresh 120 / 144 / 240",Displays.Target(1,120)==120&&Displays.Target(1,144)==144&&Displays.Target(2,240)==240&&Displays.Target(0,144)==30);
        var profile=new Config();
        Verify("New profiles start in English",profile.English&&Core.C.English);
        Verify("Turkish profile preserved",!new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Config>("{\"English\":false}").English);
        Displays.Activate(profile,"A",1);profile.Theme=5;profile.Width=315;profile.AutoHide=false;
        Displays.Activate(profile,"B",2);profile.Theme=9;profile.Width=208;profile.AutoHide=true;profile.HiddenSections.Add(3);
        Displays.Activate(profile,"A",1);
        Verify("Display A",profile.Width==315&&!profile.AutoHide&&profile.Theme==5&&!profile.HiddenSections.Contains(3));
        string data=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(profile);
        var config=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Config>(data);config.Validate();
        Displays.Activate(config,"B",2);
        Verify("Display B saved",config.Width==208&&config.Theme==9&&config.AutoHide&&config.HiddenSections.Contains(3));
        Displays.Connect(Core.C);
        Verify("Release tag guard",Updates.Valid("example/Veylisk")&&!Updates.Valid("https://example.com/")&&!Updates.Valid("name/../file")&&Updates.Parse("v0.25.0")>Updates.Current&&Updates.Parse("1.0.0-rc")==null);
        Verify("GitHub stable only",Updates.FromJson("{\"tag_name\":\"v0.24.0\"}")==new Version("0.24.0")&&Updates.FromJson("{\"tag_name\":\"v1.0.0\",\"prerelease\":true}")==null);
        string temp=Path.Combine(Core.Dir,"update-checks");
        Directory.CreateDirectory(temp);
        string current=Path.Combine(temp,"current.txt"),prior=Path.Combine(temp,"old.txt"),copy=Path.Combine(temp,"saved.txt");
        File.WriteAllText(current,"new");File.WriteAllText(prior,"old");
        File.WriteAllText(Path.Combine(temp,"Veylisk-0.22.1.bak"),"old");
        File.WriteAllText(Path.Combine(temp,"Veylisk-0.23.0.bak"),"new");
        File.WriteAllText(Path.Combine(temp,"Veylisk-0.23.1.bak"),"patch");
        var latestBackup=Rollback.FindBackup(temp);
        Verify("Newest known backup pairs version and digest",latestBackup.Version=="0.23.1"&&latestBackup.Hash==Rollback.Patch23);
        string expected=Rollback.Digest(current),backup=Rollback.Digest(prior);
        bool blocked=false;
        try{Rollback.Replace(current,prior,expected,expected,copy);}catch(InvalidDataException){blocked=true;}
        Verify("Rollback rejects unexpected file",blocked&&File.ReadAllText(current)=="new");
        Rollback.Replace(current,prior,expected,backup,copy);
        Verify("Rollback swap",File.ReadAllText(current)=="old"&&File.ReadAllText(copy)=="new");
        File.WriteAllText(Path.Combine(temp,"Veylisk-0.25.0-win-x64.zip"),"package name test");
        File.WriteAllText(Path.Combine(temp,"Veylisk-0.25.0-beta-win-x64.zip"),"ignore");
        Verify("Local version order",Updates.LocalVersion(temp)==new Version("0.25.0"));
        string site;
        var items=new[]{
            new TaskItem{H=(IntPtr)10,Title="Deneme 2026 - YouTube – Google Chrome",Path="chrome.exe"},
            new TaskItem{H=(IntPtr)11,Title="Deneme 2026 • TikTok — Mozilla Firefox",Path="firefox.exe"}};
        var hit=Shell.MatchPlayer(items,"firefox.exe","Deneme 2026",true,(IntPtr)10,out site);
        Verify("Browser identity beats foreground",hit==items[1]&&site=="TikTok");
        hit=Shell.MatchPlayer(items,"opaque","Deneme 2026",true,IntPtr.Zero,out site);
        Verify("Ambiguity falls back",hit==null&&site=="");
        hit=Shell.MatchPlayer(items,"chrome.exe","Deneme 2026",true,(IntPtr)11,out site);
        var ignored=new TaskItem{H=(IntPtr)12,Title="Deneme 2026 • Instagram — Google Chrome",Path="chrome.exe"};
        var both=new[]{ignored,items[0]};
        var match=Shell.MatchPlayer(both,"chrome.exe","Deneme 2026",true,ignored.H,out site);
        Verify("YouTube wins over Instagram in same browser",match==items[0]&&site=="YouTube"&&!Shell.ExcludedTrack(both,"chrome.exe","Deneme 2026"));
        Verify("Instagram excluded",Shell.ExcludedTrack(new[]{ignored},"chrome.exe","Deneme 2026")&&Shell.IgnoredMedia("Instagram.exe")&&Shell.Identify("browser","Instagram tutorial - YouTube")=="YouTube");
        Verify("Chrome provider",hit==items[0]&&site=="YouTube"&&Shell.Identify("browser","(1) TikTok | Web")=="TikTok");
        Verify("A Spotify title is not a browser tab",!Shell.ExcludedTrack(new TaskItem[0],"Spotify.exe","Instagram"));
    }
    static async Task StudyChecks(){
        var c=Core.C;var top=Core.Top;bool english=c.English;
        try{
            c.English=false;
            Verify("Study link opt-in",!c.StudyLinkEnabled&&!top.StudyPage);
            StudyLink.Available=true;
            top.Open(6,true);await Task.Delay(350);Render(top,"focus-local");
            top.SelectStudy(true);await Task.Delay(350);Render(top,"study-wait");
            Verify("Procats focus page",c.StudyLinkEnabled&&top.StudyPage);
            var demo=new StudyState{rev="example",subject="Fizik",title="Dalga mekaniği · Test 4",phase="work",
                position=4,done=3,total=5,running=true,ends=StudyState.Now+2304000,round=2,rounds=4,minutes=30,questions=15};
            Verify("Study card validation",demo.Valid&&Math.Abs(demo.Left-2304)<=1);
            demo.questions=100001;Verify("Reject invalid question count",!demo.Valid);demo.questions=15;
            StudyLink.State=demo;top.RefreshStudy();await Task.Delay(340);Render(top,"study");
            top.Collapse();await Task.Delay(320);Render(top,"study-compact");
            Verify("Compact study duration",Island.StudyClock(2304)=="38:24"&&Island.StudyClock(3670)=="01:01:10");
            top.Open(6,true);await Task.Delay(320);c.English=true;
            demo.subject="Physics";demo.title="Wave mechanics · Practice set 4";top.RefreshStudy();Render(top,"study-en");
            demo.position=0;demo.done=4;demo.missed=1;demo.running=false;demo.seconds=0;
            top.RefreshStudy();Render(top,"study-finished");
            top.SelectStudy(false);Verify("Local page keeps link",!top.StudyPage&&c.StudyLinkEnabled);
            StudyLink.Available=false;c.StudyPage=true;
            Verify("No Procats single page",!top.StudyPage);
        }finally{
            StudyLink.Available=false;StudyLink.State=null;c.StudyPage=c.StudyLinkEnabled=false;c.English=english;
            top.Collapse();
        }
        await Task.Delay(320);
    }
    static async Task ReleaseChecks(){
        Log("Veylisk 0.24.0");
        PerformanceReleaseChecks();
        await DesktopChecks();await ModuleChecks();
        Verify("Spatial picker labels",Spatial.Identify("Kapalı")=="off"&&Spatial.Identify("Off")=="off"&&Spatial.Identify("Windows Sonic for Headphones")=="sonic"&&Spatial.Identify("Kulaklıklar için Windows Sonic")=="sonic"&&Spatial.Identify("Dolby Atmos for Speakers")=="atmos"&&Spatial.Identify("Speakers")==null);
        Verify("Unsupported profile rejected",Spatial.Profile("other")==null&&Spatial.Profiles.Distinct().Count()==8);
        var dolby=AppCatalog.Find(AppCatalog.Prefix+Spatial.DolbyId);
        if(dolby!=null)Verify("Dolby package logo",ShellImages.Load(dolby.Key)!=null&&AppCatalog.WindowKey("",Spatial.DolbyId)==AppCatalog.Prefix+Spatial.DolbyId);
        Core.Top.Open(0,true);
        Verify("Live mute and latest volume on both surfaces",await Sound.TestNotifications());
        Verify("Spotify navigation",ChatWindow.CanNavigate("open.spotify.com","https://accounts.spotify.com/")&&!ChatWindow.CanNavigate("open.spotify.com","https://open.spotify.com.invalid/"));
        Verify("Media providers",Shell.Identify("browser","Example - YouTube - Mozilla Firefox")=="YouTube"&&Shell.Identify("browser","Example • Instagram - Browser")==""&&Shell.Identify("TikTok.exe","")=="TikTok"&&Shell.Identify("Spotify.exe","")=="Spotify"&&Shell.Identify("browser","")=="");
        PreviewOnly=true;Music.Clear();Core.Top.Collapse();
        await Task.Delay(320);Render(Core.Top,"idle");
        Verify("Nine-second weather rotation, fixed clock and battery, fallback",Core.Top.TestRotation(name=>Render(Core.Top,name)));
        await StudyChecks();
        bool mute=Sound.Muted,zero=Sound.Zero;Sound.Zero=false;
        foreach(var provider in new[]{"YouTube","TikTok","Spotify"}){
            Music.Playing=true;Music.Title="Kıyıda";Music.Artist="Örnek";Music.Provider=provider;Music.Source="Sample";Sound.Muted=false;
            Core.Top.Rebuild(false);Render(Core.Top,"mini-"+provider);
        }
        Music.Playing=false;Core.Top.Rebuild(false);Verify("Paused logo hidden",!Music.Active);Render(Core.Top,"paused");
        Sound.Zero=zero;Sound.Muted=mute;Music.Clear();
        ArtworkCheck();
        Core.Top.CalendarTest(new DateTime(2026,12,27));await Task.Delay(420);Render(Core.Top,"ankara");
        Core.Top.Open(5,true);await Task.Delay(480);Render(Core.Top,"metrics");
        Core.Top.ShowPower();await Task.Delay(3450);Render(Core.Top,"watts");Log("Battery rate "+Core.Top.Measurement+" · "+Core.Top.Estimates);
        var stamp=Consumption.Minute;
        Consumption.Record(stamp-1440,-30);Consumption.Record(stamp-60,-9);Consumption.Record(stamp-40,-11);Consumption.Record(stamp,12);
        Verify("Battery history rolling day",Consumption.Snapshot(stamp).Length==2&&Consumption.Snapshot(stamp).Average(k=>k.Value)==10);
        Core.Top.ShowArchive();await Task.Delay(1650);Render(Core.Top,"health");
        var testNow=new DateTime(2026,12,19,10,0,0);
        Verify("Rain before onset",Forecast.RainStart(new Forecast.Series{time=new[]{"2026-12-19T10:45"},rain=new double?[]{.2},showers=new double?[]{0}},testNow)==testNow.AddMinutes(30));
        Verify("No rain when dry",Forecast.RainStart(new Forecast.Series{time=new[]{"2026-12-19T10:45"},rain=new double?[]{0},showers=new double?[]{0}},testNow)==null);
        Verify("Clipboard exclusions",!ClipPolicy.Allow("Bitwarden",new string[0])&&!ClipPolicy.Allow("",new[]{"ExcludeClipboardContentFromMonitorProcessing"})&&ClipPolicy.Allow("Paint",new[]{"Bitmap"}));
        ClipPolicy.Vault(true);var copyStamp=DateTime.UtcNow;ClipPolicy.Vault(false);
        Verify("Embedded vault excluded",ClipPolicy.Protected(copyStamp)&&!ClipPolicy.Protected(copyStamp.AddMinutes(-1)));
        var preview=Island.DecodePreview(File.ReadAllBytes(Path.Combine(Core.Dir,"health.png")));
        Verify("Bounded preview",preview.PixelWidth<=88&&preview.PixelHeight<=88&&preview.IsFrozen);
        var clipKey=ClipPolicy.Key("test-only-id");
        File.WriteAllLines(ClipPolicy.FileName,new[]{clipKey});
        Verify("Pin by ID",ClipPolicy.Pins().Contains(clipKey)&&clipKey.Length==64);
        Verify("Clipboard expiry",ClipPolicy.Keep(testNow,testNow.AddHours(25),24,true)&&!ClipPolicy.Keep(testNow,testNow.AddHours(24),24,false));
        Verify("Notification origin",AlertHub.Allowed("mail.google.com","https://mail.google.com/")&&!AlertHub.Allowed("web.whatsapp.com","https://web.whatsapp.com.example.org/"));
        Verify("Battery alerts",AlertHub.Threshold(5)==5&&AlertHub.Threshold(10)==10&&AlertHub.Threshold(19)==20&&AlertHub.Threshold(80)==101&&AlertHub.Threshold(-1)==101);
        Verify("Download completion",AlertHub.CompletedName("x.part","x.zip")&&!AlertHub.CompletedName("x.part","x.crdownload"));
        Verify("Headphones",Connections.IsHeadphones("AirPods")&&!Connections.IsHeadphones("Monitor"));
        Core.C.PrivateAlerts=false;AlertHub.Add("download","Download complete","Project brief.pdf",true);
        AlertHub.Add("gmail","Gmail","Design review  ·  Meeting invitation",true);
        AlertHub.Add("whatsapp","WhatsApp","Alex  ·  See you tomorrow!",true);
        Core.Top.Collapse();await Task.Delay(400);Core.Top.Banner(AlertHub.History.First());await Task.Delay(450);Render(Core.Top,"banner");
        Verify("Unread notifications",AlertHub.Unread);
        var notices=Core.Bar.TestControl(3);
        await Task.Delay(290);
        Verify("Bell panel anchored",notices!=null&&notices.IsVisible&&notices.Box.Bottom<Core.Bar.Box.Top&&!AlertHub.Unread);
        Render(notices,"notification-center");
        AlertHub.Remove(AlertHub.History.Last());Verify("Individual dismissal",AlertHub.History.Count==2);
        AlertHub.Mute();Verify("Local quiet",AlertHub.Quiet);AlertHub.Mute();
        Core.Bar.TestControl(3);Verify("Bell closes",!Core.Bar.HasFlyout);
        Core.Top.OpenQuick(6);await Task.Delay(400);Render(Core.Top,"alerts");
        AlertHub.Privacy(true);Verify("Privacy purges previews",AlertHub.History.Count==0);
        Core.Top.Collapse();
        for(int j=0;j<40;j++)AlertHub.Add("test","Test"+j,"secret",true);
        Verify("History bounded and masked",AlertHub.History.Count==32&&AlertHub.History.All(x=>!x.Text.Contains("secret")));
        AlertHub.Clear();
        long due;
        var day=DateTime.Today.AddDays(2);
        Verify("Invalid calendar time",!Island.ReminderTime(day,"25:30",DateTime.UtcNow,out due));
        Verify("Reject past reminder",!Island.ReminderTime(DateTime.Today.AddDays(-1),"09:00",DateTime.UtcNow,out due));
        var beforeMotion=Core.C.Reduced;Core.C.Reduced=true;
        Core.Top.CalendarTest(day);await Task.Delay(150);
        Verify("Calendar right click, persist, edit and delete",Core.Top.TestReminder(day,name=>Render(Core.Top,name)));
        Core.C.Reduced=beforeMotion;
        var sample=new Reminder{Text="Private reminder",Due=DateTime.UtcNow.AddMinutes(-1).Ticks};
        Core.C.Tasks.Add(sample);
        AlertHub.Session(true);Core.Top.Tick();
        Verify("Lock defers reminder",sample.Due>0&&AlertHub.History.Count==0);
        AlertHub.Session(false);Core.Top.Tick();Core.Top.Tick();
        Verify("One private reminder",sample.Due==0&&AlertHub.History.Count==1&&AlertHub.History[0].Kind=="reminder"&&!AlertHub.History[0].Text.Contains(sample.Text));
        var other=new Reminder{Text="Also private",Due=DateTime.UtcNow.AddMinutes(-1).Ticks};
        Core.C.Tasks.Add(other);Core.Top.Tick();Core.Top.Tick();
        Verify("Independent masked reminders",other.Due==0&&AlertHub.History.Count==2);
        Core.C.Tasks.Remove(other);Core.C.Tasks.Remove(sample);Core.Save();AlertHub.Clear();
        var anchor=new TrayOverflow.Anchor{Center=-700,Edge=900,Gap=12,Screen=new System.Drawing.Rectangle(-1920,0,1920,1080)};
        Verify("Tray above chevron",anchor.Target(300,150)==new System.Drawing.Point(-850,738));
        anchor.Side=1;anchor.Edge=-1850;anchor.Center=60;
        Verify("Left tray clamped",anchor.Target(300,150)==new System.Drawing.Point(-1838,0));
        anchor.Side=2;anchor.Edge=-60;anchor.Center=1070;
        Verify("Right tray clamped",anchor.Target(300,150)==new System.Drawing.Point(-372,930));
        var capacity=new BatterySample{FullWh=60,RemainingWh=36};
        Verify("Battery discharge ETA",capacity.Minutes(-12,0)==180&&capacity.Minutes(-12,20)==120&&capacity.Minutes(-12,10)==150);
        Verify("Battery charge ETA",capacity.Minutes(24,80)==30&&capacity.Minutes(24,100)==60);
        Verify("Battery ETA boundaries",capacity.Minutes(0,20)==null&&capacity.Minutes(-10,70)==0&&new BatterySample().Minutes(-10,10)==null);
        var a=new BatterySample{Stamp=1};var b=new BatterySample{Stamp=Stopwatch.Frequency+1};
        for(int i=0;i<5;i++){a.Cpu[i]=Tuple.Create("app"+(i%4),0L);b.Cpu[i]=Tuple.Create("app"+(i%4),100000L*(i+1));}
        Verify("Top 3 grouped",b.Top(a).Count()==3&&b.Top(a).First().Key=="app0");
        Core.Top.Open(14,true);await Task.Delay(440);Render(Core.Top,"location");
        if(TestForecast){
            try{
                var places=await Task.Run(()=>Forecast.Search("Çankaya"));
                var p=places.First(i=>i.admin1=="Ankara");
                Core.C.WeatherLocation=p.Label;Core.C.Latitude=p.latitude;Core.C.Longitude=p.longitude;Core.Save();
                Verify("Weather district saved",Core.Read(Core.Settings).WeatherLocation==p.Label);
                Core.Top.Open(14,true);
                for(int j=0;j<230&&!Core.Top.HasForecast;j++)await Task.Delay(100);
                Verify("Weather hourly and daily",Core.Top.HasForecast);
                Verify("Weather details",Core.Top.HasDetails);Log("CAMS AQI="+Core.Top.HasAir);
                await Task.Delay(420);Render(Core.Top,"weather");
            }catch(Exception e){Log("Forecast test "+e.Message+" "+(e.InnerException==null?"":e.InnerException.Message));Environment.ExitCode=1;}
        }
        Core.Top.Collapse();Music.Clear();PreviewOnly=false;
    }
    internal static void MixerLog(int count){Log("Audio sessions "+count);}
    internal static void ArchiveLog(string h,string wh,bool cycle,bool temp){Log("Health "+h+" capacity "+wh+" cycles="+cycle+" temperature="+temp);}
    static void Log(string line){File.AppendAllText(Path.Combine(Core.Dir,"results.txt"),line+Environment.NewLine);}
    static void ArtworkCheck(){
        var cards=new System.Collections.Generic.HashSet<DrawingBrush>();
        var canvas=new DrawingVisual();int total=0;
        using(var dc=canvas.RenderOpen()){
            dc.DrawRectangle(Brushes.MidnightBlue,null,new Rect(0,0,830,688));
            for(var date=new DateTime(2026,1,1);date.Year==2026;date=date.AddDays(1)){
                foreach(var e in Occasion.On(date)){
                    var art=Postcard.For(e,date);
                    if(art.IsFrozen)cards.Add(art);
                    dc.DrawRoundedRectangle(art,null,new Rect(3+166*(total%5),3+86*(total/5),160,80),10,10);
                    total++;
                }
            }
        }
        Verify("Calendar artwork "+cards.Count+"/"+total,cards.Count==total&&total>=39);
        var bmp=new RenderTargetBitmap(830,688,96,96,PixelFormats.Pbgra32);bmp.Render(canvas);
        using(var f=File.Create(Path.Combine(Core.Dir,"artwork.png"))){
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));enc.Save(f);
        }
    }
    static void Render(Surface w,string name){
        w.UpdateLayout();
        var bmp=new RenderTargetBitmap(Math.Max(1,(int)Math.Round(w.Frame.ActualWidth)),Math.Max(1,(int)Math.Round(w.Frame.ActualHeight)),96,96,PixelFormats.Pbgra32);
        var dv=new DrawingVisual();
        using(var dc=dv.RenderOpen())dc.DrawRectangle(new VisualBrush(w.Frame),null,new Rect(0,0,bmp.PixelWidth,bmp.PixelHeight));
        bmp.Render(dv);
        using(var f=File.Create(Path.Combine(Core.Dir,name+".png"))){
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));enc.Save(f);
        }
    }
    public static void Fixture(){
        var win=new Window{Width=336,Height=192,WindowStartupLocation=WindowStartupLocation.CenterScreen,Title="Veylisk • API check",Content="Veylisk     /     Window test",FontSize=16};
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(12)};
        timer.Tick+=delegate{win.Close();};timer.Start();win.WindowState=WindowState.Minimized;new Application().Run(win);
    }
    static async Task WindowTest(){
        using(var proc=Process.Start(Core.Binary,"--fixture")){
            await Task.Delay(1350);proc.Refresh();
            var h=proc.MainWindowHandle;
            if(h==IntPtr.Zero){Log("No fixture");return;}
            var window=Shell.Windows().FirstOrDefault(x=>x.H==h);
            Log("Enumerated fixture "+(window!=null)+" starts minimized "+Shell.IsIconic(h));
            Verify("Fixture in window list",window!=null);
            bool directIcon=false;
            var img=await Task.Run(()=>ShellImages.DockImage(window.Key,new[]{window},out directIcon));
            Verify("Fixture icon",img!=null&&img.IsFrozen);
            Log("Fixture live icon="+directIcon);
            Verify("Reject stale PID",ShellImages.WindowImage(new TaskItem{H=h,Pid=-1})==null);
            var preview=new Surface("Test",true){Width=280,Height=180,Left=40,Top=90,AllowsTransparency=false,Background=Brushes.Black};
            preview.Show();await Task.Delay(250);
            var token=Shell.Thumb(preview.Handle,h,10,10,241,131);
            Log("DWM API "+(token!=IntPtr.Zero));await Task.Delay(420);
            if(token!=IntPtr.Zero)Shell.DwmUnregisterThumbnail(token);
            preview.Close();
            if(!Shell.IsIconic(h)&&Shell.GetForegroundWindow()==h){Shell.Switch(h,true);await Task.Delay(580);Log("Minimized "+Shell.IsIconic(h));}
            Shell.Switch(h,false);await Task.Delay(640);
            Log("Restored "+!Shell.IsIconic(h)+" foreground "+(Shell.GetForegroundWindow()==h));
            var live=new VideoView(Core.Top,h);live.Show();
            try{Log("Live crop "+live.Align(Core.Top.Frame,true));await Task.Delay(160);}
            finally{live.Close();}
            if(Shell.GetForegroundWindow()==h){Shell.Switch(h,true);await Task.Delay(530);Log("Minimize via toggle "+Shell.IsIconic(h));}
            Shell.RequestClose(window);await Task.Delay(780);Log("Closed "+proc.HasExited);
        }
    }
    public static int ShellTest(string path,bool guard){
        var dest=Path.GetFullPath(path);
        if(File.Exists(dest)||Recovery.Active)return 1;
        Directory.CreateDirectory(Core.Dir);
        Action<string> write=line=>File.AppendAllText(dest,line+Environment.NewLine);
        write("Before visible "+Recovery.Visible);
        if(!Recovery.Start()){write("Guard startup failed");return 2;}
        try{
            System.Threading.Thread.Sleep(600);
            write("During visible "+Recovery.Visible);
            if(guard){write("Parent exiting without cleanup");Environment.Exit(0);}
        }finally{Recovery.Restore();}
        write("Restored visible "+Recovery.Visible+" marker "+Recovery.Active);
        return 0;
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(System.Drawing.Point p);
    static void Probe(Surface s){
        var origin=s.Frame.PointToScreen(new Point(0,0));
        var w=s.Frame.ActualWidth*Surface.Scale;var h=s.Frame.ActualHeight*Surface.Scale;
        int miss=0;
        foreach(int dx in new[]{1,(int)w-2})foreach(int dy in new[]{1,(int)h-2})
            if(WindowFromPoint(new System.Drawing.Point((int)origin.X+dx,(int)origin.Y+dy))!=s.Handle)miss++;
        var center=WindowFromPoint(new System.Drawing.Point((int)(origin.X+w/2),(int)(origin.Y+h/2)));
        Log(s.Title+" corner pass-through "+miss+"/4 center hit "+(center==s.Handle));
    }
    static async Task Motion(){
        int sizes=Core.Top.SizeEvents,bar=Core.Bar.SizeEvents;
        for(int round=0;round<4;round++){
            var deltas=new System.Collections.Generic.List<double>();
            var sw=Stopwatch.StartNew();double prev=0,first=-1,final=0;
            double width=Core.Top.RenderWidth;
            EventHandler sample=delegate{
                double now=sw.Elapsed.TotalMilliseconds;
                if(Math.Abs(width-Core.Top.RenderWidth)>.001){
                    if(first<0)first=now;else deltas.Add(now-prev);
                    prev=now;width=Core.Top.RenderWidth;final=now;
                }
            };
            CompositionTarget.Rendering+=sample;
            if(round%2==0)Core.Top.Open(1,true);else Core.Top.Collapse();
            await Task.Delay(470);CompositionTarget.Rendering-=sample;
            Log("Motion "+round+" width "+width+" firstMs "+first.ToString("0.0")+" endMs "+final.ToString("0.0")+" steps "+(deltas.Count+1)+" intervalAvgMs "+deltas.DefaultIfEmpty().Average().ToString("0.00")+" maxMs "+deltas.DefaultIfEmpty().Max().ToString("0.00"));
        }
        Log("WM size changes island "+(Core.Top.SizeEvents-sizes)+" dock "+(Core.Bar.SizeEvents-bar));
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr h,int attr,out Shell.Box r,int len);
    public static async void Overlay(string file){
        var report=new System.Text.StringBuilder();
        var d=Core.Bar;var b=Core.Monitor.Bounds;
        var middle=new System.Drawing.Point(b.Left+b.Width/2,b.Top+b.Height/2);
        var edge=new System.Drawing.Point(b.Left+b.Width/2,b.Bottom-1);
        Window test=null;
        try{
            d.TestPoint=middle;
            report.AppendLine("OLED enabled="+Core.C.Oled+" actual idle before simulated input="+Shell.Idle());
            Core.TestIdle=181;Core.ApplyIdle(181);
            report.AppendLine("Simulated idle hides="+(!d.IsVisible&&!Core.Top.IsVisible));
            Core.TestIdle=0;
            await Task.Delay(270);
            report.AppendLine("Simulated activity wakes="+Core.Top.IsVisible+" clock checks="+(Shell.IdleSeconds(2100,uint.MaxValue-900)==3&&Shell.IdleSeconds(15,16)==0&&Shell.IdleSeconds(183000,1000)==182));
            await Task.Delay(1430);
            var c=Core.C;
            report.AppendLine("Hide request from process start ms="+Recovery.HiddenMs);
            report.AppendLine("First UI startup ms="+Core.FirstUiMs);
            report.AppendLine("WinKey installed="+StartKey.Installed);
            report.AppendLine("First dock icons="+d.IconCount+"/"+d.SlotCount);
            if(Recovery.Active&&Core.C.Replace&&!Core.C.NoDock){
                Recovery.ShellChanged();
                await Task.Delay(180);
                report.AppendLine("Shell reconnect hidden="+!Recovery.Visible+" guarded="+Recovery.Active);
            }
            report.AppendLine("AutoHide="+c.AutoHide+" Guard="+Recovery.Active+" NativeVisible="+Recovery.Visible+" ScreenHeight="+b.Height);
            var fg=Shell.GetForegroundWindow();
            bool actualChat=false;
            try{using(var p=System.Diagnostics.Process.GetProcessById(Shell.ForegroundPid()))actualChat=Shell.IsChatShell(p.ProcessName+".exe");}catch{}
            d.TestPoint=edge;await Task.Delay(410);
            var pt=new System.Drawing.Point((int)((d.Box.X+d.Box.Width/2)*Surface.Scale),(int)((d.Box.Y+d.Box.Height/2)*Surface.Scale));
            var cap=new System.Drawing.Point((int)((Core.Top.Box.X+Core.Top.Box.Width/2)*Surface.Scale),(int)((Core.Top.Box.Y+Core.Top.Box.Height/2)*Surface.Scale));
            report.AppendLine("Fullscreen classification="+Shell.Full(Core.Monitor));
            report.AppendLine("Foreground chat="+actualChat+" remained focused="+(Shell.GetForegroundWindow()==fg)+" upper hit="+(WindowFromPoint(cap)==Core.Top.Handle)+" lower hit="+(WindowFromPoint(pt)==d.Handle));
            d.TestPoint=middle;await Task.Delay(740);
            test=new Window{Title="Veylisk • Window size test",ShowActivated=false,ShowInTaskbar=false,
                Left=b.Left/Surface.Scale+60,Top=b.Top/Surface.Scale+90,Height=275,Width=430,
                Background=Surface.B("#172231"),Foreground=Brushes.White,Content="Veylisk   /   Otomatik gizleme testi",FontSize=18};
            test.Show();test.WindowState=WindowState.Maximized;
            await Task.Delay(500);
            var h=new System.Windows.Interop.WindowInteropHelper(test).Handle;
            Action<string> sample=delegate(string label){
                Shell.Box r;
                int hr=DwmGetWindowAttribute(h,9,out r,16);
                var p=new System.Drawing.Point((int)((d.Box.X+d.Box.Width/2)*Surface.Scale),(int)((d.Box.Y+d.Box.Height/2)*Surface.Scale));
                report.AppendLine(label+" dock="+d.IsVisible+" raised="+d.Raised+" hit="+(d.IsVisible&&WindowFromPoint(p)==d.Handle)+" appbar="+WorkArea.Active+" workBottom="+Math.Round(Core.Area.Bottom*Surface.Scale)+" clientFrame="+(hr==0?r.B-r.T:-1)+" frameBottom="+r.B+" WindowsTray="+Recovery.Visible);
            };
            sample("Initial");
            d.TestPoint=new System.Drawing.Point(edge.X,edge.Y-15);await Task.Delay(220);sample("Near");
            var edgeWatch=Stopwatch.StartNew();d.TestPoint=edge;
            while(!d.Raised&&edgeWatch.ElapsedMilliseconds<400)await Task.Delay(4);
            report.AppendLine("Dock request to reveal ms="+edgeWatch.ElapsedMilliseconds);
            await Task.Delay(480);sample("Edge");
            d.TestPoint=new System.Drawing.Point(edge.X,edge.Y-40);await Task.Delay(760);sample("OverDock");report.AppendLine("Active dock icons="+d.IconCount+"/"+d.SlotCount);
            d.TestPoint=middle;await Task.Delay(180);sample("Grace");await Task.Delay(600);sample("Left");
            edgeWatch.Restart();d.TestPoint=edge;
            while(!d.Raised&&edgeWatch.ElapsedMilliseconds<900)await Task.Delay(4);
            report.AppendLine("Dock repeat reveal ms="+edgeWatch.ElapsedMilliseconds);
            await Task.Delay(400);d.TestPoint=middle;await Task.Delay(450);d.TestPoint=edge;await Task.Delay(360);sample("Reenter");
            d.TestPoint=middle;await Task.Delay(800);sample("Idle");
            c.AutoHide=false;WorkArea.Sync();d.Position(false);d.SetAvailable(true);await Task.Delay(800);sample("Fixed");
            c.AutoHide=true;WorkArea.Sync();d.Position(false);d.SetAvailable(true);await Task.Delay(900);sample("AutoAgain");
            report.AppendLine("Triggers bottom="+Dock.AtEdge(b,0,edge)+" left="+Dock.AtEdge(b,1,new System.Drawing.Point(b.Left,middle.Y))+" right="+Dock.AtEdge(b,2,new System.Drawing.Point(b.Right-1,middle.Y))+" outside="+Dock.AtEdge(b,0,new System.Drawing.Point(b.Right,b.Bottom-1)));
        }catch(Exception ex){report.AppendLine(ex.ToString());}
        finally{
            Core.TestIdle=null;
            if(test!=null)test.Close();
            WorkArea.Release();Recovery.Restore();
            report.AppendLine("Restored="+Recovery.Visible+" Marker="+Recovery.Active);
            File.WriteAllText(file,report.ToString());
            Core.Quitting=true;Application.Current.Shutdown();
        }
    }
    public static async void Live(string file){
        try{
            await Task.Delay(2000);
            var report=new System.Text.StringBuilder();
            for(int i=0;i<20;i++){
                report.AppendLine("Visible="+Recovery.Visible+" Guard="+Recovery.Active+" AppBar="+WorkArea.Active+" Dock="+Core.Bar.IsVisible+" Area="+Core.Area.Bottom+" Edge="+Core.Bounds.Bottom+" DockBottom="+Core.Bar.Box.Bottom);
                await Task.Delay(240);
            }
            WorkArea.Release();Recovery.Restore();await Task.Delay(650);
            report.AppendLine("Reappeared and suppressed="+Recovery.Reappearances);
            report.AppendLine("Restored="+Recovery.Visible+" Area="+Core.Area.Bottom+" Marker="+Recovery.Active);
            File.WriteAllText(file,report.ToString());
        }finally{Core.Quitting=true;Application.Current.Shutdown();}
    }
    static async Task QuickChecks(){
        var meter=new Stats.WirelessMeter();
        meter.Sample("a",1024,20,1);meter.Sample("a",1049600,1044,2);
        Verify("Wi-Fi independent counter rates",meter.Down.EndsWith(" MB/s")&&meter.Up=="1 KB/s");
        meter.Sample("b",100,200,3);Verify("Wi-Fi adapter switch",meter.Down=="—"&&meter.Up=="—");
        meter.Sample("b",0,300,4);Verify("Wi-Fi reset",meter.Down=="—"&&meter.Up=="—");
        meter.Sample("b",500,800,15);Verify("Wi-Fi wake",meter.Down=="—");
        Log("Tray overflow accessible="+await Task.Run(()=>TrayOverflow.Open(true)));
        var preview=new Surface("Battery examples"){Width=448,Height=86,Left=Core.Area.Left+20,Top=Core.Area.Top+80};
        var strip=new System.Windows.Controls.StackPanel{Orientation=System.Windows.Controls.Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        for(int i=0;i<4;i++){
            var icon=new BatteryIcon();icon.Read(64,i==1,i==1||i==2,i==3);
            var row=new System.Windows.Controls.StackPanel{Width=108};
            var line=new System.Windows.Controls.StackPanel{Orientation=System.Windows.Controls.Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            line.Children.Add(icon);
            line.Children.Add(new System.Windows.Controls.TextBlock{Text="  64%",FontSize=13,Foreground=i==3?BatteryIcon.Gold:Brushes.White});
            row.Children.Add(line);
            row.Children.Add(new System.Windows.Controls.TextBlock{Margin=new Thickness(0,7,0,0),Text=new[]{"On battery","Charging","Plugged in","Battery saver"}[i],Foreground=Brushes.White,Opacity=.83,HorizontalAlignment=HorizontalAlignment.Center});
            strip.Children.Add(row);
        }
        preview.Body.Children.Add(strip);preview.Show();await Task.Delay(200);Render(preview,"battery-states");preview.Close();
        Log("Power source battery="+Stats.OnBattery+" charging="+Stats.Charging+" mains="+Stats.Plugged+" saver="+Stats.Saver+" percent="+Stats.Battery);
        Log("Native WLAN adapters="+Wireless.AdapterCount()+" network structure="+Wireless.NetworkBytes);
        Log("Power mode="+DeviceControls.Mode(Stats.OnBattery)+" brightness readable="+(await Task.Run(()=>DeviceControls.Brightness())>=0));
        try{
            var wifi=await Wireless.Find(Windows.Devices.Radios.RadioKind.WiFi);
            var bt=await Wireless.Find(Windows.Devices.Radios.RadioKind.Bluetooth);
            Log("WiFi radio="+(wifi==null?"missing":wifi.State.ToString())+" Bluetooth radio="+(bt==null?"missing":bt.State.ToString()));
            var outputs=await DeviceControls.Outputs();
            Log("Audio outputs="+outputs.Length+" default mapped="+outputs.Any(o=>string.Equals(o.Id,DeviceControls.DefaultOutput(),StringComparison.OrdinalIgnoreCase))+" parsed="+outputs.Count(o=>DeviceControls.Endpoint(o.Id)!=null));
        }catch(Exception ex){Log("Device check "+ex.GetType().Name+" "+ex.HResult);}
        Core.Top.OpenQuick(1);await Task.Delay(40);Core.Top.OpenQuick(3);await Task.Delay(550);
        Log("Quick navigation "+Core.Top.QuickResult);
        foreach(int id in new[]{0,1,2,3,4,5,7}){
            Core.Top.OpenQuick(id);await Task.Delay(id==1?1400:550);
            Log("Quick page "+id+" "+Core.Top.QuickResult);
            if(id==0)Verify("Wi-Fi rate fields",Core.Top.SpeedTest);
            if(id==2)Verify("Spatial controls visible",Core.Top.HasProfiles);
            Render(Core.Top,"quick"+id);
            if(id==2){
                bool english=Core.C.English;
                try{
                    Core.C.English=false;Core.Top.OpenQuick(2);await Task.Delay(650);
                    Verify("Turkish effect controls",Core.Top.HasProfiles);
                    Render(Core.Top,"effects-tr");
                }finally{Core.C.English=english;}
            }
        }
        Core.Top.Open(4,true);await Task.Delay(580);Render(Core.Top,"controls");
        bool charge=Stats.Charging,plug=Stats.Plugged,save=Stats.Saver;
        try{
            for(int i=0;i<4;i++){
                Stats.Charging=i==1;Stats.Plugged=i==1||i==3;Stats.Saver=i==2;Core.Bar.UpdateBattery();
                Log("Battery icon "+i+" "+Core.Bar.BatteryCheck());
            }
        }finally{Stats.Charging=charge;Stats.Plugged=plug;Stats.Saver=save;Core.Bar.UpdateBattery();}
        Core.Top.Collapse();await Task.Delay(300);
    }
    static async Task ExtraChecks(){
        Log("Video match="+(Shell.TitleMatches("Örnek Film - YouTube - Edge","Örnek Film")&&!Shell.TitleMatches("Coffee","Örnek Film")));
        foreach(var day in new[]{new DateTime(2026,12,27),new DateTime(2026,12,20),new DateTime(2026,5,29),new DateTime(2026,8,26),new DateTime(2026,10,13)}){
            Core.Top.CalendarTest(day);await Task.Delay(410);Render(Core.Top,"date"+day.ToString("MMdd"));
            Log("Date "+day.ToString("MMdd")+" events="+Occasion.On(day).Count);
        }
        Log("Calendar overlap="+(Occasion.On(new DateTime(2027,5,19)).Count==2)+" monthly="+(Occasion.On(new DateTime(2026,3,19)).Count==1));
        for(int i=8;i<13;i++){Core.Top.Open(i,true);await Task.Delay(400);Render(Core.Top,"chat"+i);}
        Log("Managed WebView2 SDK loaded="+AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name=="Microsoft.Web.WebView2.Core"));
        Verify("No browser environment before panel use",!ChatWindow.BrowserRequested);
        await PanelChecks();
    }
    internal static async void RunChat(){
        try{
            await Task.Delay(180);
            await PanelChecks();
            Log("Done");
        }catch(Exception ex){Log(ex.GetType().Name);Environment.ExitCode=1;}
        finally{Core.Quit();}
    }
    static int assertions;
    static void Verify(string label,bool valid){
        assertions++;
        Log(label+"="+valid);
        if(!valid)throw new InvalidOperationException(label);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int GetKeyboardLayoutList(int count,[System.Runtime.InteropServices.Out] IntPtr[] layouts);
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern short VkKeyScanEx(char c,IntPtr layout);
    static void CheckKeyboard(){
        var keys=new IntPtr[64];int n=GetKeyboardLayoutList(keys.Length,keys);
        for(int i=0;i<n;i++){
            if((keys[i].ToInt64()&0xffff)!=0x041f)continue;
            int value=VkKeyScanEx('@',keys[i]);
            if(value<0)continue;
            int mods=((value&0x100)!=0?4:0)|((value&0x200)!=0?2:0)|((value&0x400)!=0?1:0);
            Log("TR layout @ key="+(value&255)+" modifiers="+mods);
            Verify("At sign free of exit binding",(value&255)!=Core.ExitKey||mods!=(Core.ExitModifiers&15));
        }
    }
    static async Task PanelChecks(){
        CheckKeyboard();
        Verify("Exit Ctrl Shift F11",Core.ExitModifiers==0x4006&&Core.ExitKey==0x7a);
        string us="vault.bitwarden.com",eu="vault.bitwarden.eu";
        Verify("Vault addresses",ChatWindow.CanNavigate(us,"https://"+us+"/")&&ChatWindow.CanNavigate(eu,"https://"+eu+"/")&&
            !ChatWindow.CanNavigate(us,"https://"+eu+"/")&&!ChatWindow.CanNavigate(us,"http://"+us+"/")&&!ChatWindow.CanNavigate(us,"https://example.invalid/")&&
            !ChatWindow.CanNavigate(us,"https://"+us+":8443/")&&!ChatWindow.CanNavigate(us,"file:///test"));
        Verify("Chat addresses",ChatWindow.CanNavigate("web.whatsapp.com","https://web.whatsapp.com/")&&ChatWindow.CanNavigate("chatgpt.com","https://chatgpt.com/")&&
            ChatWindow.CanNavigate("gemini.google.com","https://gemini.google.com/app")&&!ChatWindow.CanNavigate("web.whatsapp.com","https://"+us+"/"));
        Verify("Gmail navigation",ChatWindow.CanNavigate("mail.google.com","https://mail.google.com/mail/")&&ChatWindow.CanNavigate("mail.google.com","https://accounts.google.com/")&&!ChatWindow.CanNavigate("mail.google.com","https://example.invalid/"));
        Core.Top.Open(11,true);await Task.Delay(385);Render(Core.Top,"vault");

        // Exercise the same island, launcher and controller as the actual tabs.
        // Test mode always uses an isolated user data directory and local HTML.
        Core.C.FastPanels=false;
        await ChatWindow.Warm(Core.Top.Handle);
        Verify("Warm-up off",!ChatWindow.HasSpare);
        Core.C.FastPanels=true;
        int n=0;
        foreach(int index in new[]{0,0,1,2,0,1,5,4}){
            if(n==1){
                var warm=Stopwatch.StartNew();
                await ChatWindow.Warm(Core.Top.Handle);
                Log("Prepare local blank ms="+warm.ElapsedMilliseconds);
            }
            var watch=Stopwatch.StartNew();
            var chat=Core.Top.TestPanel(index);
            for(int i=0;i<120&&!chat.Ready&&!chat.Failed;i++)await Task.Delay(15);
            Log("Local panel "+(++n)+" tab="+(index+8)+" ready="+chat.Ready+" ms="+watch.ElapsedMilliseconds+" warm="+chat.WarmHit);
            if(!chat.Ready){Environment.ExitCode=1;Core.Top.Collapse();return;}
            if(n==1){
                Verify("Direct WhatsApp icon",Core.Top.ActivePanel==chat&&chat.IsVisible);chat.Close();
                await ChatWindow.Warm(Core.Top.Handle);
                Verify("Single spare created",ChatWindow.HasSpare);
                ChatWindow.CancelWarm();
                Verify("Unused controller released",!ChatWindow.HasSpare);
            }
            if(n==2){
                Verify("Claim blank controller",chat.WarmHit&&!ChatWindow.HasSpare);
                var value=chat.Completed;
                chat.MinimizePanel();await Task.Delay(310);
                Verify("Parked",!chat.IsVisible&&!chat.Released&&!Core.Top.Expanded);
                Verify("Messages stay active",!chat.SleepAttempted);
                Core.Top.Open(2,false);await Task.Delay(380);Render(Core.Top,"resume");
                Verify("No automatic reveal",!chat.IsVisible);
                watch.Restart();Core.Top.SelectTab(8);Log("Resume show ms="+watch.ElapsedMilliseconds);await Task.Delay(340);
                Verify("Resume same web view",Core.Top.ActivePanel==chat&&chat.IsVisible&&chat.Completed==value);
                Core.Top.SelectTab(2);await Task.Delay(170);
                Verify("Other tab keeps chat",!chat.IsVisible&&!chat.Released);
                Core.Top.SelectTab(8);await Task.Delay(230);
                Verify("Return without navigation",Core.Top.ActivePanel==chat&&chat.Completed==value&&chat.IsVisible);
            }
            if(index==1||index==2||index==4||index==5){
                var done=chat.Completed;
                Verify(Island.ChatNames[index]+" direct open",Core.Top.ActivePanel==chat&&chat.IsVisible);
                Core.Top.SelectTab(8+index);await Task.Delay(index==5?500:160);
                if(index==5)Log("Spotify sleep attempted="+chat.SleepAttempted);
                Verify(Island.ChatNames[index]+" toggle hide",!chat.IsVisible&&!Core.Top.Expanded);
                Core.Top.SelectTab(8+index);await Task.Delay(180);
                Verify(Island.ChatNames[index]+" toggle resume",Core.Top.ActivePanel==chat&&chat.IsVisible&&chat.Completed==done);
            }
            if(n==3){Core.Top.TestPanel(0).Close();}
            if(n==5){chat.Close();await Task.Delay(1600);}
        }
        var gmail=Core.Top.ActivePanel;
        Core.C.HiddenApps.Add(4);Core.Top.Rebuild();
        Verify("Remove closes Gmail",gmail.Released&&Core.Top.ActivePanel==null);
        Core.Top.SelectTab(12);Verify("Hidden app stays hidden",Core.Top.ActivePanel==null);
        Core.C.HiddenApps.Clear();
        var vault=Core.Top.TestPanel(3);
        for(int i=0;i<120&&!vault.Ready&&!vault.Failed;i++)await Task.Delay(100);
        Verify("Private vault panel",vault.Vault&&vault.Ready&&vault.IsPrivate);
        var initial=vault.Completed;
        Core.Top.SelectTab(9);
        for(int i=0;i<80&&!vault.Ready&&!vault.Released;i++)await Task.Delay(100);
        Verify("Vault refreshed while hidden",!vault.IsVisible&&vault.Ready&&vault.Completed>initial);
        Core.Top.SelectTab(11);
        Verify("Vault resumed in same tab",Core.Top.ActivePanel==vault&&vault.IsVisible);
        Core.Top.EndVault();
        Verify("Full vault close",vault.Released&&!vault.IsVisible);
        Core.C.VaultRemember=true;Core.C.VaultEurope=true;Core.Save();
        var config=Core.Read(Core.Settings);
        Verify("Region saved",config.VaultEurope&&config.VaultRemember);
        var device=Core.Top.TestPanel(3);
        for(int i=0;i<120&&!device.Ready&&!device.Failed;i++)await Task.Delay(100);
        Verify("Optional separate profile",device.Ready&&!device.IsPrivate&&device.Home=="https://vault.bitwarden.eu/");
        Core.Top.EndVault();Core.C.VaultRemember=false;Core.C.VaultEurope=false;
        Core.Top.SelectTab(9);
        Verify("Normal chat isolated",Core.Top.ActivePanel!=null&&!Core.Top.ActivePanel.IsPrivate);
        Core.Top.Collapse();
    }
    public static async void Run(){
        try{
            File.WriteAllText(Path.Combine(Core.Dir,"results.txt"),"");
            Log("OS "+Environment.OSVersion.Version+" x64 "+Environment.Is64BitProcess+" scale "+Surface.Scale);
            await Task.Delay(2650);
            await AppCatalog.Refresh();
            if(DockOnly){
                await DesktopChecks();await ModuleChecks();await WindowTest();Log("Assertions "+assertions);Log("Done");return;
            }
            Log("Catalog Windows="+AppCatalog.Registered+" total="+AppCatalog.Items.Length+" unique="+AppCatalog.Items.Select(i=>i.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            var spotify=AppCatalog.Items.FirstOrDefault(i=>i.Name.Equals("Spotify",StringComparison.OrdinalIgnoreCase));
            Log("Spotify found="+(spotify!=null)+" packaged="+(spotify!=null&&AppCatalog.IsApp(spotify.Key))+" icon="+(spotify!=null&&ShellImages.Load(spotify.Key)!=null));
            Log("Video candidate="+(Music.Video!=IntPtr.Zero)+" youtube="+Music.YouTube);
            Log("Windows "+Shell.Windows().Count+" Audio endpoint "+(Sound.Change()>=0)+" sessions "+Music.Count+" has metadata "+(Music.Title!="")+" art "+(Music.Cover!=null));
            Log("CPU "+Stats.Cpu+" RAM "+Stats.Ram+" Disk "+Stats.Disk+" Battery "+Stats.Power);
            Log("Turkish "+(Launcher.Match("İstanbul","istanbul")&&Launcher.Match("Işık","ışık")));
            int held=0;
            StartKey.Tap(ref held,91,false,false);bool tap=StartKey.Tap(ref held,91,true,false);
            StartKey.Tap(ref held,92,false,false);StartKey.Tap(ref held,0,false,false);bool chord=StartKey.Tap(ref held,92,true,false);
            Log("Win routing solo="+tap+" chord intercepted="+chord);
            Log("Volume states="+new[]{Dock.VolumeGlyph(50,true),Dock.VolumeGlyph(15,false),Dock.VolumeGlyph(55,false),Dock.VolumeGlyph(85,false)}.Distinct().Count()+" network states="+new[]{Dock.LinkGlyph(0),Dock.LinkGlyph(1),Dock.LinkGlyph(2)}.Distinct().Count());
            Log("Composition call "+Core.Top.Composed+" low "+Core.Low);
            Probe(Core.Top);Probe(Core.Bar);await Motion();
            Log("Hover default "+await Core.Bar.CheckHover(Core.C.Zoom));
            Log("Hover optional "+await Core.Bar.CheckHover(36));
            await ReleaseChecks();
            var proc=Process.GetCurrentProcess();
            var cpu=proc.TotalProcessorTime;var sw=Stopwatch.StartNew();
            long initial=proc.WorkingSet64;
            await Task.Delay(12000);proc.Refresh();
            Log("Idle seconds "+sw.Elapsed.TotalSeconds.ToString("0.0")+" Logical "+Environment.ProcessorCount+" TotalCPUms "+(proc.TotalProcessorTime-cpu).TotalMilliseconds.ToString("0.0")+" WS start "+initial+" WS end "+proc.WorkingSet64+" Private "+proc.PrivateMemorySize64);
            Render(Core.Top,"island");Render(Core.Bar,"dock");
            for(int i=0;i<8;i++){
                Core.Top.Open(i,true);await Task.Delay(470);Render(Core.Top,"panel"+i);
                Log("Tab "+i+" "+Core.Top.Frame.ActualWidth+" x "+Core.Top.Frame.ActualHeight);
            }
            Core.Top.Collapse();await Task.Delay(400);Log("Collapsed "+Core.Top.Frame.ActualWidth+" x "+Core.Top.Frame.ActualHeight);
            Render(Core.Top,"closed");Log("After close "+Core.Top.Frame.Width+" x "+Core.Top.Frame.Height);
            Core.OpenSettings();await Task.Delay(400);
            Render(Core.Top,"island");Render(Core.Bar,"dock");
            Log("Status animations "+Core.Bar.AnimationCheck());
            var pref=Core.Pref;
            Core.C.English=false;Core.Apply();
            Log("Settings 12h "+pref.CheckSwitch(1,"12 saat biçimi",()=>Core.C.Clock12));
            Verify("Default hardware preference",!Core.C.LowMemoryRendering);
            Verify("Low RAM on/off and save",pref.CheckSwitch(0,"Düşük RAM modu",()=>Core.C.LowMemoryRendering&&Core.Read(Core.Settings).LowMemoryRendering&&System.Windows.Media.RenderOptions.ProcessRenderMode==System.Windows.Interop.RenderMode.SoftwareOnly)
                &&!Core.C.LowMemoryRendering&&!Core.Read(Core.Settings).LowMemoryRendering&&System.Windows.Media.RenderOptions.ProcessRenderMode==System.Windows.Interop.RenderMode.Default);
            Log("Settings Reduce motion "+pref.CheckSwitch(0,"Hareketi azalt",()=>Core.C.Reduced));
            Log("Settings auto-hide "+pref.CheckSwitch(2,"Görev çubuğunu otomatik gizle",()=>Core.C.AutoHide));
            Log("Settings WinKey "+pref.CheckSwitch(2,"Win tuşuyla Veylisk Başlat",()=>Core.C.WinKey));
            Log("Settings video "+pref.CheckSwitch(3,"Canlı video önizlemesi",()=>Core.C.LiveVideo));
            Log("Settings Spotify "+pref.CheckSwitch(3,"Üst panelde Spotify",()=>Core.C.SpotifyQuick));
            Verify("Language selector switches to English",pref.CheckLanguage("English")&&Core.C.English&&Core.Read(Core.Settings).English);
            Verify("Language selector saves Turkish",pref.CheckLanguage("Türkçe")&&!Core.C.English&&!Core.Read(Core.Settings).English);
            Verify("Language selector restores English",pref.CheckLanguage("English")&&Core.C.English);
            Core.C.AutoHide=true;
            for(int j=0;j<5;j++){
                string name=Island.ChatNames[j];
                Verify(name+" remove saved",pref.TestApp(name)&&Core.Read(Core.Settings).HiddenApps.Contains(j));
                if(j==2){await Task.Delay(160);Render(pref,"apps-edit");}
                Verify(name+" add saved",pref.TestApp(name)&&!Core.Read(Core.Settings).HiddenApps.Contains(j));
            }
            Verify("Spotify toggle",pref.TestApp("Spotify")&&!Core.C.SpotifyQuick&&pref.TestApp("Spotify")&&Core.C.SpotifyQuick);
            for(int i=0;i<9;i++){Core.Pref.Select(i);await Task.Delay(100);Render(Core.Pref,"pref"+i);}
            Core.Pref.Close();Core.C.AutoHide=false;
            Core.Bar.SetAvailable(true);Core.Bar.UpdateLayout();
            Core.Top.Collapse();await Task.Delay(390);
            for(int kind=0;kind<=2;kind++){
                if(kind==1&&Stats.Power=="")continue;
                var panel=Core.Bar.TestControl(kind);
                await Task.Delay(240);
                Verify("Dock control "+kind,panel!=null&&panel.IsVisible&&panel.Kind==kind&&!Core.Top.Expanded&&
                    Core.Bounds.Contains(panel.Box)&&panel.Box.Bottom<Core.Bar.Box.Top);
                if(kind==0)Verify("Local volume slider",panel.TestSlider());
                Render(panel,"local"+kind);
                Core.Bar.CloseFlyout();
                Verify("Dock control dismissed",!Core.Bar.HasFlyout);
            }
            var launchWatch=Stopwatch.StartNew();Core.Launch();Log("Start Show ms="+launchWatch.ElapsedMilliseconds+" prepared="+Core.Start.Prepared+" icons="+Core.Start.IconsReady);await Task.Delay(800);if(Core.Start!=null){var menu=Core.Start;Probe(menu);Render(menu,"launcher");
                menu.PowerPanel(-1);await Task.Delay(245);Render(menu,"power");
                menu.PowerPanel(2);await Task.Delay(245);Render(menu,"power-confirm");menu.EscapeTest();
                Log(menu.TestList());
                Verify("Start pins and virtual list",await menu.TestStart());
                menu.SearchTest("NoSuchApplication42");await Task.Delay(180);Render(menu,"empty-search");
                Log("Search caret offset "+menu.TextOffset());
                Verify("Search alignment",Math.Abs(menu.TextOffset())<=2.0);
                menu.SearchTest("Task Manager");await Task.Delay(180);Render(menu,"start-search");
                menu.SearchTest("");
                if(spotify!=null&&AppCatalog.IsApp(spotify.Key)&&AppCatalog.Existing(spotify.Key)==null){
                    menu.SearchTest("Spotify");await Task.Delay(220);
                    Log("Spotify results="+menu.ResultCount);
                    if(Core.Start!=null){
                        Render(menu,"spotify");
                        bool hit=menu.TestPin(spotify.Key);
                        await Task.Delay(265);
                        Verify("Spotify dock pin",hit&&Core.Read(Core.Settings).Pins.Contains(spotify.Key));
                        Log("Spotify pin="+hit+" persisted="+Core.Read(Core.Settings).Pins.Contains(spotify.Key)+" grouped="+(AppCatalog.WindowKey("test.exe",spotify.Key.Substring(AppCatalog.Prefix.Length))==spotify.Key));
                        if(Core.Start!=null){
                            Render(menu,"spotify-pin");
                            Verify("Spotify dock unpin",menu.TestPin(spotify.Key)&&!Core.Read(Core.Settings).Pins.Contains(spotify.Key));
                        }
                    }
                }
                menu.SearchTest("Hesap");await Task.Delay(280);
                Log("Launcher match "+menu.ResultCount);if(Core.Start!=null){Render(menu,"search");menu.Close();}}
            for(int i=0;i<Widget.Names.Length;i++){
                var w=new Widget(new WidgetData{Kind=i,X=Core.Area.Left+40,Y=Core.Area.Top+140});w.Show();await Task.Delay(60);if(w.Body.Children.Count==0)Log("Empty widget "+i);Render(w,"w"+i);w.Close();
            }
            await WindowTest();
            for(int k=0;k<4;k++){
                Core.C.Mode=k;Core.C.Side=k%3;Core.C.Anchor=k%3;
                Core.C.Sections.Reverse();if(k==2)Core.C.HiddenSections.Add(6);
                Core.Top.Rebuild();Core.Bar.Build();await Task.Delay(400);Log("Mode "+k+" size "+Core.Top.Frame.ActualWidth+" x "+Core.Top.Frame.ActualHeight+" left "+Core.Top.Box.Left+" dock "+Core.Bar.Frame.ActualWidth+" x "+Core.Bar.Frame.ActualHeight);
                Render(Core.Bar,"dock"+k);
                if(k==1||k==2){
                    var flyer=Core.Bar.TestControl(2);await Task.Delay(120);
                    Log("Side "+k+" bar="+Core.Bar.Box+" panel="+(flyer==null?"missing":flyer.Box+" visible="+flyer.IsVisible));
                    Verify("Side flyout "+k,flyer!=null&&flyer.IsVisible&&Core.Bounds.Contains(flyer.Box)&&!Core.Bar.Box.IntersectsWith(flyer.Box));
                    Core.Bar.CloseFlyout();
                }
            }
            File.WriteAllText(Core.Settings,"{\"Revision\":7,\"Zoom\":36,\"Theme\":4}");
            var old=Core.Read(Core.Settings);
            Log("Migration "+(old.Zoom==0&&old.Revision==8&&old.Theme==4));
            Core.C.Zoom=21;
            Core.C.Note="İstanbul Işık";Core.C.Theme=7;Core.Save();
            var cfg=Core.Read(Core.Settings);Log("Profile "+(cfg.Zoom==21&&cfg.AutoHide==Core.C.AutoHide&&cfg.WinKey==Core.C.WinKey&&cfg.Theme==7&&cfg.Note==Core.C.Note&&cfg.HiddenSections.Contains(6)&&cfg.Sections.SequenceEqual(Core.C.Sections)));
            Core.C.English=true;Core.C.Mode=0;Core.C.Game=0;Core.C.Media=false;Core.Apply();Core.Top.Open(0,true);
            await Task.Delay(650);Render(Core.Top,"widgets-en");Log("English + media off "+(Core.Top.Page==1));
            Core.Top.Open(7,true);
            Core.C.Tasks.Add(new Reminder{Text="Test",Due=DateTime.UtcNow.AddSeconds(-2).Ticks});
            Core.Top.Tick();Log("Reminder fired "+(Core.C.Tasks[0].Due==0));
            Core.C.English=true;Core.C.Theme=0;Core.C.Sections=Enumerable.Range(0,11).ToList();
            Core.C.HiddenSections.Clear();Core.Bar.Build();Core.Top.Collapse();await Task.Delay(420);
            Render(Core.Top,"clean-island");Render(Core.Bar,"clean-dock");
            const string track="6rqhFgbbKwnb9MLmUQDhG6";
            Log("Spotify search="+(Spotify.Destination("Işık & şarkı")=="spotify:search:I%C5%9F%C4%B1k%20%26%20%C5%9Fark%C4%B1")+
                " link="+(Spotify.Destination("https://open.spotify.com/intl-tr/track/"+track+"?si=example")=="spotify:track:"+track)+
                " foreign rejected="+(Spotify.Destination("https://example.org/song")==null)+
                " session="+(Spotify.Source("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify")&&!Spotify.Source("browser.exe")));
            PreviewOnly=true;Core.C.Media=true;Music.Clear();Core.Top.Rebuild(false);Core.Top.UpdateLayout();Render(Core.Top,"quick");
            Core.Top.Open(0,true);
            Log("Spotify quick="+Spotify.Visible+" field retained="+Core.Top.SpotifyFieldTest());
            Core.Top.Layout(false);await Task.Delay(340);Core.Top.UpdateLayout();
            if(Music.Source=="")Render(Core.Top,"spotify-tools");
            Core.C.SpotifyFavorite="spotify:playlist:"+track;Core.Save();
            Log("Spotify shortcut persisted="+(Core.Read(Core.Settings).SpotifyFavorite==Core.C.SpotifyFavorite));
            Core.C.SpotifyFavorite="";
            Core.Top.Paint();Core.Bar.Paint();await QuickChecks();
            await ExtraChecks();Log("Assertions "+assertions);Log("Done");
        }catch(Exception e){Environment.ExitCode=1;Log(e.ToString());}finally{Core.Quit();}
    }
}
}
