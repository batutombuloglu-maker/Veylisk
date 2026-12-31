using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Web.Script.Serialization;
using Forms=System.Windows.Forms;
using Microsoft.Win32;
[assembly:System.Reflection.AssemblyTitle("Veylisk")]
[assembly:System.Reflection.AssemblyVersion("0.24.0.0")]
namespace Liquid {
public class Config : DisplayOptions {
    public Modules Extras=new Modules();
    public string PreferredDisplay="";
    public Dictionary<string,DisplayOptions> Displays=new Dictionary<string,DisplayOptions>();
    public int Screen;
    public string Note="";
    public bool English=true;
    public bool Clock12,Native,MicKey;
    public bool RainAlerts,WatchDownloads;
    public bool StudyLinkEnabled,StudyPage;
    public bool CompactWeather=true;
    public bool PrivateAlerts=true;
    public int ClipboardHours=24;
    public int ScrollSpeed=1;
    public bool LiveVideo=true,FastPanels=true;
    public bool VaultEurope,VaultRemember;
    public List<int> HiddenApps=new List<int>();
    public int Revision=0;
    public bool WinKey=true,AppsExpanded;
    public bool LowMemoryRendering;
    public bool PanelSearch=true,PanelAlerts=true,PanelQuick=true,PanelWindows=true,IdleSavings=true;
    public List<string> StartPins;
    public List<string> StartHidden=new List<string>();
    public bool Media=true,SpotifyQuick=true;
    public string WeatherLocation="";
    public double Latitude,Longitude;
    public string SpotifyFavorite="";
    public List<string> Pins=new List<string>{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")};
    public List<Reminder> Tasks=new List<Reminder>();
    public List<WidgetData> Widgets=new List<WidgetData>();
    bool DisplaysValid(){
        return PreferredDisplay!=null&&PreferredDisplay.Length<=100&&Displays!=null&&Displays.Count<=32&&
            Displays.All(p=>p.Key.Length<=100&&p.Value!=null&&p.Value.ValidLayout());
    }
    public void Validate(){
        if(Extras==null)Extras=new Modules();Extras.Validate();
        if(Screen<0||!ValidLayout())throw new InvalidDataException();
        if(!DisplaysValid())throw new InvalidDataException();
        Pins=(Pins??new List<string>()).Where(AppCatalog.CanPin).Distinct(StringComparer.OrdinalIgnoreCase).Take(50).ToList();
        if(Spotify.Destination(SpotifyFavorite)==null)SpotifyFavorite="";
        HiddenApps=(HiddenApps??new List<int>()).Where(i=>i>=0&&i<Island.ChatNames.Length).Distinct().ToList();
        if(string.IsNullOrWhiteSpace(WeatherLocation)||WeatherLocation.Length>140||!(Latitude>=35&&Latitude<=43&&Longitude>=25&&Longitude<=46))WeatherLocation="";
        if(ScrollSpeed<0||ScrollSpeed>2)ScrollSpeed=1;
        if(StartPins!=null)StartPins=StartPins.Where(p=>!string.IsNullOrWhiteSpace(p)&&p.Length<=1024&&(p.StartsWith("builtin:",StringComparison.Ordinal)||AppCatalog.CanPin(p))).Distinct(StringComparer.OrdinalIgnoreCase).Take(512).ToList();
        if(StartHidden==null)StartHidden=new List<string>();
        Tasks=(Tasks??new List<Reminder>()).Where(t=>t!=null&&!string.IsNullOrWhiteSpace(t.Text)&&t.Text.Length<=160&&t.Due>=0&&t.Due<DateTime.MaxValue.Ticks).Take(100).ToList();
        foreach(var item in Tasks)if(item.CalendarUtc<0||item.CalendarUtc>=DateTime.MaxValue.Ticks)item.CalendarUtc=0;
        Widgets=(Widgets??new List<WidgetData>()).Where(w=>w!=null&&w.Valid()).Take(30).ToList();
    }
}
static class Core {
    public static Config C=new Config();
    public static string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LiquidIsland");
    public static string Binary=Process.GetCurrentProcess().MainModule.FileName;
    public static string Settings {get{return Path.Combine(Dir,"profile.json");}}
    public static string L(string tr,string en){return C.English?en:tr;}
    public static CultureInfo Culture {get{return CultureInfo.GetCultureInfo(L("tr-TR","en-US"));}}
    public static string Clock {get{return DateTime.Now.ToString(C.Clock12?"h:mm tt":"HH:mm",Culture);}}
    public static string Date {get{return DateTime.Now.ToString("d MMM",Culture);}}
    public static bool Low {get{return C.Quality==0;}}
    public static Forms.Screen Monitor {get{var screens=Forms.Screen.AllScreens;return C.Screen==0||C.Screen>screens.Length?Forms.Screen.PrimaryScreen:screens[C.Screen-1];}}
    static Rect Convert(System.Drawing.Rectangle r){double s=Surface.Scale;return new Rect(r.X/s,r.Y/s,r.Width/s,r.Height/s);}
    public static Rect Bounds {get{return Convert(Monitor.Bounds);}}
    public static Rect Area {get{return Convert(Monitor.WorkingArea);}}
    public static Island Top;
    public static Dock Bar;
    public static Preferences Pref;
    public static Launcher Start;
    public static List<Widget> Widgets=new List<Widget>();
    static Forms.NotifyIcon tray;
    public static bool Testing,Quitting,Game;
    internal static bool DesktopReady;
    internal static long FirstUiMs;
    static string error="";
    public static void Error(Exception e){
        try{string msg=e.GetType().Name+" "+e.StackTrace.Split('\n')[0];if(error==msg)return;error=msg;
            var p=Path.Combine(Dir,"errors.log");
            if(File.Exists(p)&&new FileInfo(p).Length>96000)File.Delete(p);
            File.AppendAllText(p,DateTime.Now+" "+msg+Environment.NewLine);
        }catch{}
    }
    static Config Decode(string path){
        if(new FileInfo(path).Length>500000)throw new InvalidDataException();
        return new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(path));
    }
    public static Config Read(string path){return ValidateProfile(Decode(path));}
    static Config ValidateProfile(Config c){
        c.Validate();
        if(c.Revision<6){c.Blur=0;c.Revision=6;if(c.Opacity==153)c.Opacity=183;}
        if(c.Revision<8){c.Zoom=0;c.Revision=8;}
        return c;
    }
    public static void Save(){
        try{
            Displays.Remember(C);
            C.Revision=23;string tmp=Settings+".tmp";
            File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(C));
            if(File.Exists(Settings))File.Replace(tmp,Settings,null);else File.Move(tmp,Settings);
        }catch(Exception ex){Error(ex);}
    }
    public static void Toast(string s){if(Top!=null)Top.Toast(s);}
    public static void MediaChanged(){if(Top!=null){if(!Top.Expanded)Top.UpdateCompact();else if(Top.Page==0)Top.Rebuild(false);Bar.MediaUpdated();foreach(var w in Widgets)w.Refresh();}}
    public static void OpenSettings(){
        AppCatalog.Warm();
        if(Pref==null){Pref=new Preferences();Pref.Closed+=delegate{Pref=null;};Pref.Show();}
        Pref.Activate();
    }
    public static void Launch(){Launch(false);}
    internal static void Launch(bool search){
        DesktopPanels.Close();
        if(!search&&C.Native){Shell.Keys(0x5B);return;}
        if(Start!=null){Start.Close();return;}
        if(!Testing)RefreshGame();
        Bar.CloseFlyout();Bar.HidePreview();
        if(!C.NoDock){Bar.SetAvailable(true);Bar.RevealForStart();}
        var menu=Start=Launcher.Take();
        menu.Closed+=delegate{
            if(Start!=menu)return;
            Start=null;
            if(Quitting)return;
            if(Game){Bar.ReturnToGame();ApplyIdle(IdleTime());}
            DesktopFocus.Request();Launcher.Schedule();
        };
        if(search)menu.BeginSearch();
        menu.Show();menu.Activate();
    }
    public static void Add(WidgetData data){
        if(C.Widgets.Count>=30)return;
        C.Widgets.Add(data);ShowWidget(data); Save();
    }
    static void ShowWidget(WidgetData data){
        var w=new Widget(data);Widgets.Add(w);if(!data.Hidden)w.Show();
    }
    internal static void ApplyRenderer(){
        var mode=C.LowMemoryRendering?System.Windows.Interop.RenderMode.SoftwareOnly:System.Windows.Interop.RenderMode.Default;
        if(System.Windows.Media.RenderOptions.ProcessRenderMode!=mode)System.Windows.Media.RenderOptions.ProcessRenderMode=mode;
    }
    public static void Apply(){
        DesktopPanels.Close();Launcher.InvalidateReady();ApplyRenderer();Save();
        foreach(var w in Widgets)w.Close();
        Widgets.Clear();foreach(var d in C.Widgets.ToArray())ShowWidget(d);
        if(!C.Media)Music.Clear();
        AlertHub.SyncDownloads();Displays.RefreshHz();Warmth.Locate();Recovery.Sync();Bar.RefreshMonitor();Bar.Paint();Bar.Build();Top.Paint();Top.Rebuild();Hotkeys();UpdateTray();Tick();Launcher.Schedule();
    }
    static void UpdateTray(){
        if(tray==null)return;
        var old=tray.ContextMenuStrip;var m=new Forms.ContextMenuStrip();
        TrayTheme.Style(m);
        m.Items.Add(L("Ayarlar","Settings"),null,delegate{OpenSettings();});
        m.Items.Add(L("Windows çubuğunu geri getir","Restore Windows taskbar"),null,delegate{Recovery.Disable();Reposition();});
        m.Items.Add(L("Çıkış","Exit"),null,delegate{Quit();});
        tray.ContextMenuStrip=m;if(old!=null)old.Dispose();
    }
    // Ctrl+Alt+Q is AltGr+Q on Turkish keyboards. Never register it.
    internal const int ExitModifiers=0x4006,ExitKey=0x7A; // no repeat, Ctrl+Shift+F11
    static void Hotkeys(){
        if(Testing)return;
        StartKey.Sync();
        Shell.UnregisterHotKey(Top.Handle,102);
        Shell.UnregisterHotKey(Top.Handle,104);
        if(!Shell.RegisterHotKey(Top.Handle,104,0x4006,121))Toast(L("Ctrl + Shift + F10 kullanımda","Ctrl + Shift + F10 unavailable"));
        if(C.MicKey&&!Shell.RegisterHotKey(Top.Handle,102,0x4003,77))Toast(L("Kısayol kullanımda","Shortcut in use"));
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int RegisterWindowMessage(string name);
    static readonly int taskbarCreated=RegisterWindowMessage("TaskbarCreated");
    static IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==taskbarCreated&&msg!=0&&!Testing&&!Quitting)Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(ReconnectDesktop));
        if(msg==0x312){
            if(w.ToInt32()==100)OpenSettings();
            if(w.ToInt32()==101)Quit();
            if(w.ToInt32()==102)Mic();
            if(w.ToInt32()==104)EdgeAccess.Recall();
            if(w.ToInt32()==105)DesktopPanels.Activated(true);
        }
        if(msg==0x219||msg==0x218&&w.ToInt32()==18)Connections.Changed();
        if(msg==0x218){Stats.ReadPower();if(Bar!=null)Bar.Tick();if(Top!=null)Top.PowerUpdated();}
        if(msg==126){Displays.RequestReconnect();return IntPtr.Zero;}
        if(msg==0x218&&w.ToInt32()!=10)Application.Current.Dispatcher.BeginInvoke(new Action(delegate{
            if(Quitting)return;
            if(w.ToInt32()==18||w.ToInt32()==7)ReconnectDesktop();
            else Recovery.Sync();
        }));
        if(msg==0x218||msg==26)Application.Current.Dispatcher.BeginInvoke(new Action(delegate{Reposition();Recovery.ForegroundChanged();}));
        return IntPtr.Zero;
    }
    public static void Mic(){int n=Sound.Change(-1,true,true);Toast(n<0?L("Mikrofon yok","No microphone"):n==0?L("Mikrofon sessiz","Mic muted"):L("Mikrofon açık","Mic on"));}
    static void ReconnectDesktop(){
        if(Quitting||Testing)return;
        Recovery.ShellChanged();StartKey.Resume();DesktopFocus.Request();
        Displays.RefreshHz();Bar.RefreshMonitor();
        if(!C.NoDock)Bar.RefreshPackages();
        Launcher.Schedule();
    }
    static void OnSessionSwitch(object sender,SessionSwitchEventArgs e){
        if(e.Reason==SessionSwitchReason.SessionUnlock||e.Reason==SessionSwitchReason.RemoteConnect||e.Reason==SessionSwitchReason.ConsoleConnect){
            if(Top!=null&&!Quitting)Top.Dispatcher.BeginInvoke(new Action(delegate{StudyLink.Locked=false;AlertHub.Session(false);ReconnectDesktop();}));return;
        }
        if(e.Reason!=SessionSwitchReason.SessionLock&&e.Reason!=SessionSwitchReason.RemoteDisconnect&&e.Reason!=SessionSwitchReason.ConsoleDisconnect)return;
        var top=Top;
        if(top!=null&&!Quitting)top.Dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(delegate{
            if(!Quitting){StudyLink.Locked=true;StudyLink.Stop();Top.RefreshStudy();AlertHub.Session(true);DesktopPanels.Close();Launcher.InvalidateReady();ChatWindow.CancelWarm();top.EndVault();if(top.ActivePanel!=null)top.Collapse();}
        }));
    }
    static void Reposition(){
        if(Quitting||Bar==null)return;
        Warmth.Locate();Top.Layout(false);Bar.RefreshMonitor();Bar.Position(false);foreach(var w in Widgets)w.Locate();
    }
    static int tick;
    public static int Shift;
    static bool lastLow;
    internal static void RefreshGame(){
        if(Quitting||Bar==null||Top==null)return;
        // Activating our own Start menu or flyout must not exit fullscreen mode.
        if((Start!=null||Bar.HasFlyout||Top.Expanded&&Shell.GetForegroundWindow()==Top.Handle)&&Game&&C.Game!=0)return;
        SetGame(C.Game!=0&&Shell.Full(Monitor));
    }
    internal static void SetGame(bool value){
        if(Game==value)return;
        Game=value;EdgeAccess.Reset();
        if(Game){Launcher.InvalidateReady();Top.EndVault();ChatWindow.CancelWarm();ShellImages.Prune();}
        Top.Collapse();Bar.HidePreview();
        ApplyIdle(IdleTime());
        if(!Game)Launcher.Schedule();
    }
    static DispatcherTimer wake;
    internal static uint? TestIdle;
    static uint IdleTime(){return TestIdle??(C.Oled?Shell.Idle():0);}
    internal static void ApplyIdle(uint idle){
        if(Quitting)return;
        Bar.Opacity=idle>45?.48:C.Oled?.91:1;
        Top.Opacity=idle<=45&&Top.Expanded?1:Bar.Opacity;
        if(idle>=180){Top.EndVault();if(Top.Expanded)Top.Collapse();}
        Show(Top,(!Game||C.Game==2||Top.Expanded)&&idle<180);
        Bar.SetAvailable((!Game||C.GameEdge||Start!=null)&&!C.NoDock&&idle<180);
        if(idle>45){
            if(wake==null){
                wake=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(120)};
                wake.Tick+=delegate{
                    uint current=IdleTime();
                    if(Quitting||current<=45){wake.Stop();if(!Quitting)ApplyIdle(current);}
                };
            }
            if(!wake.IsEnabled)wake.Start();
        }else if(wake!=null)wake.Stop();
    }
    static void Tick(){
        if(Quitting)return;
        tick++;
        if(tick%30==0&&!Top.Expanded&&!Bar.IsVisible&&Start==null&&Pref==null)ShellImages.Prune();
        if(!Testing)RefreshGame();
        uint idle=IdleTime();
        int offset=C.Oled?(int)((DateTime.Now.Ticks/TimeSpan.TicksPerMinute)%5)-2:0;
        if(offset!=Shift){Shift=offset;Reposition();}
        ApplyIdle(idle);
        if(!Testing){
            Recovery.Maintain();
            Launcher.CheckStandby(C.IdleSavings?(C.Oled?idle:Shell.Idle()):0);
        }
        if(tick%2==1){
            Stats.Update(Testing||tick%30==9||Game&&C.Game==2||Widgets.Count>0||Bar.IsVisible||Top.Expanded&&(Top.Page==4||Top.Page==5));
            Sound.Poll();
            if(lastLow!=Low){lastLow=Low;Top.Paint();Bar.Paint();}
            if(C.Media&&(Top.IsVisible||Bar.IsVisible||Widgets.Any(w=>w.IsVisible))&&(!Game||C.Game==2))Music.Refresh();
            if(Bar.IsVisible)Bar.PollTasks();
        }
        if(!Testing&&DesktopReady){Modules.Tick();StudyLink.Check();}
        if(DesktopPanels.Current!=null)DesktopPanels.Current.CheckDate();
        AlertHub.Pump();Consumption.Tick();Top.Tick();if(Bar.IsVisible)Bar.Tick();
        foreach(var w in Widgets)if(w.IsVisible){w.ReturnToDesktop();w.Refresh();}
    }
    static void Show(Window w,bool visible){if(visible&&!w.IsVisible)w.Show();if(!visible&&w.IsVisible)w.Hide();}
    public static void Quit(){
        if(Quitting)return;Quitting=true;StudyLink.Stop();StartKey.Stop();WorkArea.Release();Save();Recovery.Restore();
        if(tray!=null)tray.Dispose();Application.Current.Shutdown();
    }
    // Keep the first render and recovery hotkeys ahead of optional startup work.
    static void AfterFirstFrame(){
        if(Quitting)return;
        DesktopReady=true;
        Sound.Listen();
        if(!C.NoDock&&C.AutoHide)Bar.PrepareFirstReveal();
        try{
            tray=new Forms.NotifyIcon{Text="Veylisk",Icon=System.Drawing.Icon.ExtractAssociatedIcon(Binary),Visible=true};
            tray.DoubleClick+=delegate{OpenSettings();};UpdateTray();
        }catch(Exception ex){Error(ex);}
        foreach(var data in C.Widgets.ToArray())ShowWidget(data);
        Tick();
        Updates.Start();AlertHub.SyncDownloads();Connections.Changed();
    }
    [STAThread]static void Main(string[] args){
        if(args.Length==2&&args[0]=="--finish-rollback"){Rollback.Finish(args[1]);return;}
        if(args.Length==3&&args[0]=="--guard"){Recovery.Watch(args);return;}
        RunApp(args);
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void RunApp(string[] args){
        ChatRuntime.Register();
        if(args.Length==1&&args[0]=="--fixture"){Checks.Fixture();return;}
        if(args.Length==1&&args[0]=="--upgrade-startup"){
            try{Environment.ExitCode=Login.OwnLink(Binary)?(Login.Enable(Binary)?0:2):3;}
            catch(Exception ex){Error(ex);Environment.ExitCode=4;}
            return;
        }
        if(args.Contains("--restore")){Recovery.Request();return;}
        Checks.DockOnly=args.Length==2&&args[0]=="--test-dock";
        bool chatTest=args.Length==2&&args[0]=="--test-chat";
        Checks.TestForecast=args.Length==2&&args[0]=="--test-release";Testing=Checks.DockOnly||chatTest||Checks.TestForecast||args.Contains("--test");if(Testing){C.Game=0;C.AutoHide=false;}
        if(Testing){if(args.Length!=2)return;Dir=Path.GetFullPath(args[1]);if(Directory.Exists(Dir))return;}
        Directory.CreateDirectory(Dir);
        bool first;
        using(var mutex=new Mutex(true,@"Local\LiquidIsland.v05"+Testing,out first)){
            if(!first)return;
            if(args.Length==2&&(args[0]=="--shell-test"||args[0]=="--guard-test")){
                Environment.ExitCode=Checks.ShellTest(args[1],args[0]=="--guard-test");return;
            }
            // Decode plain settings in parallel with the recovery helper. Keep validation
            // and all display access on the UI thread before changing the taskbar.
            var profile=!Testing&&File.Exists(Settings)?System.Threading.Tasks.Task.Run(()=>Decode(Settings)):null;
            Recovery.Restore();
            if(!Testing)Recovery.Warm();
            if(profile!=null)try{C=ValidateProfile(profile.GetAwaiter().GetResult());}catch(Exception e){
                Error(e);
                try{File.Copy(Settings,Settings+".invalid-"+DateTime.UtcNow.Ticks);}catch{return;}
            }
            if(!Testing)Displays.Connect(C);
            Recovery.Prime();
            try{RunDesktop(args,chatTest);}finally{if(!Testing)Recovery.Restore();}
        }
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void RunDesktop(string[] args,bool chatTest){
            ApplyRenderer();
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            app.DispatcherUnhandledException+=delegate(object o,DispatcherUnhandledExceptionEventArgs e){Error(e.Exception);if(Testing)File.AppendAllText(Path.Combine(Dir,"fatal.txt"),e.Exception.ToString());e.Handled=true;WorkArea.Release();Recovery.Restore();if(Testing)Quit();};
            app.Exit+=delegate{StudyLink.Stop();if(!Testing)SystemEvents.SessionSwitch-=OnSessionSwitch;DesktopFocus.Stop();Warmth.Off();StartKey.Stop();WorkArea.Release();Recovery.Restore();if(tray!=null)tray.Dispose();Sound.Stop();};
            app.Startup+=delegate{
                try{
                    Displays.RefreshHz();
                    Surface.Scale=SystemParameters.PrimaryScreenWidth>0?Forms.Screen.PrimaryScreen.Bounds.Width/SystemParameters.PrimaryScreenWidth:1;
                    Stats.ReadPower();
                    Top=new Island();
                    if(chatTest){Top.Show();Checks.RunChat();return;}
                    Bar=new Dock();
                    Top.Show();
                    if(!Testing){
                        Bar.SetAvailable(!C.NoDock&&IdleTime()<180);
                        using(var me=Process.GetCurrentProcess())FirstUiMs=(long)(DateTime.UtcNow-me.StartTime.ToUniversalTime()).TotalMilliseconds;
                        Recovery.Listen();Recovery.Sync();
                        SystemEvents.SessionSwitch+=OnSessionSwitch;
                        HwndSource.FromHwnd(Top.Handle).AddHook(Hook);
                        Shell.RegisterHotKey(Top.Handle,100,0x4003,73);
                        if(!Shell.RegisterHotKey(Top.Handle,101,ExitModifiers,ExitKey))Toast(L("Çıkış kısayolu kullanımda","Exit shortcut in use"));
                        Hotkeys();DesktopFocus.Start();
                    }
                    if(Testing)Tick();
                    else app.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(AfterFirstFrame));
                    var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=delegate{Tick();};timer.Start();
                    if(Testing||!C.NoDock)AppCatalog.Warm();
                    app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(Surface.PrepareScroll));
                    if(Testing)Checks.Run();
                    else if(args.Length==2&&args[0]=="--overlay-check"&&!File.Exists(args[1]))Checks.Overlay(args[1]);
                    else if(args.Length==2&&args[0]=="--live-check"&&!File.Exists(args[1]))Checks.Live(args[1]);
                }catch(Exception e){Error(e);if(Testing)File.WriteAllText(Path.Combine(Dir,"fatal.txt"),e.ToString());Quit();}
            };
            app.Run();
    }
}
}
