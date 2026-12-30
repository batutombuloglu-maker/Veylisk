using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using PointI=System.Drawing.Point;
namespace Liquid {
partial class Island {
    internal bool TransientViewsReleased {get{
        return draft==null&&quickLabels==null&&quickTiles==null&&quickMic==null&&quickBattery==null&&
            statusLine==null&&download==null&&upload==null&&powerState==null&&etaFirst==null&&
            etaSecond==null&&etaHint==null&&etaEmpty==null&&testDay==null;
    }}
    internal Button Drawer {get{return drawerButton;}}
    internal bool DrawerOpen {get{return drawerStrip!=null&&drawerStrip.IsHitTestVisible&&drawerStrip.Visibility==Visibility.Visible;}}
}
partial class Dock {
    internal bool HasMediaTile {get{return mediaArtwork!=null;}}
    internal static ContextMenu ExampleMenu(){
        var group=Item("Close window",delegate{});
        group.Items.Add(Item("First window",delegate{}));
        group.Items.Add(Item("Second window",delegate{}));
        group.Icon=G("\uE711",14);
        return Menu(Item("Pin",delegate{}),group);
    }
    internal bool AllSlotsReady {get{return slots.Values.All(i=>!i.Busy);}}
    internal int IconCount {get{return slots.Values.Count(i=>i.Image!=null);}}
    internal int SlotCount {get{return slots.Count;}}
}
static partial class Checks {
    internal static bool DockOnly;
    static async Task DesktopChecks(){
        var c=Core.C;var d=Core.Bar;var top=Core.Top;
        var screen=new System.Drawing.Rectangle(-1920,-100,1920,1080);
        var rect=new Shell.Box{L=-1920,T=-100,R=0,B=980};
        Verify("Fullscreen borderless",Shell.Covers(screen,rect,0,false));
        Verify("Fullscreen zoomed borderless",Shell.Covers(screen,rect,0,true));
        Verify("Maximized custom browser frame stays on desktop",!Shell.Covers(screen,rect,0x170b0000,true));
        Verify("Maximized custom chat frame stays on desktop",!Shell.Covers(screen,rect,0x15070000,true));
        Verify("Borderless presentation without maximize still hides",Shell.Covers(screen,rect,0x10030000,false));
        Verify("Maximized desktop excluded",!Shell.Covers(screen,rect,0xc00000,true));
        rect.B-=43;
        Verify("Work area excluded",!Shell.Covers(screen,rect,0,false));
        rect.B+=43;rect.L-=8;
        Verify("Resize border excluded",!Shell.Covers(screen,rect,0x40000,true));
        long t=0;var origin=new PointI();var p=new PointI(-112,979);
        Verify("No edge flash",!Dock.Dwell(ref t,ref origin,p,true,1)&&!Dock.Dwell(ref t,ref origin,p,true,1+Stopwatch.Frequency/5));
        Verify("Dwell opens",Dock.Dwell(ref t,ref origin,p,true,1+Stopwatch.Frequency/3));
        Verify("Pointer travel restarts dwell",!Dock.Dwell(ref t,ref origin,new PointI(-133,979),true,1+Stopwatch.Frequency));
        Verify("Click cancels dwell",!Dock.Dwell(ref t,ref origin,p,false,1+Stopwatch.Frequency*2)&&t==0);
        Verify("Edges on negative display",Dock.AtEdge(screen,0,p)&&Dock.AtEdge(screen,1,new PointI(-1920,90))&&Dock.AtEdge(screen,2,new PointI(-1,80))&&!Dock.AtEdge(screen,2,new PointI(0,80)));
        Verify("Resting near dock does not spin at refresh rate",Dock.PollInterval(false,false,true,false,240)==32);
        Verify("Approaching edge samples faster",Dock.PollInterval(false,false,true,true,144)==7&&Dock.PollInterval(false,false,false,true,144)==16);
        Verify("Low power and game sample limit",Dock.PollInterval(true,false,true,true,240)==40&&Dock.PollInterval(false,true,true,true,240)==40);
        Verify("Late live logo recheck",!Dock.Settled(true,false,true,3)&&Dock.Settled(true,false,true,4));
        Verify("Static pins settle immediately",Dock.Settled(false,false,false,1));
        Verify("Messaging stays available",ChatWindow.KeepReceiving("https://mail.google.com/mail/")&&ChatWindow.KeepReceiving("https://web.whatsapp.com/")&&!ChatWindow.KeepReceiving("https://open.spotify.com/"));
        var now=DateTime.UtcNow;
        Verify("Late cover retries are bounded",Music.NeedArtwork(false,true,1,now,now)&&
            !Music.NeedArtwork(false,true,3,now,now)&&!Music.NeedArtwork(false,true,1,now,now.AddSeconds(1))&&
            !Music.NeedArtwork(false,false,1,now,now)&&Music.NeedArtwork(true,false,3,now,now));
        byte[] sample;
        using(var input=typeof(Island).Assembly.GetManifestResourceStream("Ataturk.jpg"))
        using(var stream=new System.IO.MemoryStream()){input.CopyTo(stream);sample=stream.ToArray();}
        var art=await Task.Run(()=>Music.DecodeCover(sample));
        Verify("Worker decodes detached frozen artwork",art.Item1.IsFrozen&&art.Item1.PixelWidth==160&&art.Item2.IsFrozen);
        int held=0;
        foreach(int key in new[]{91,92}){
            StartKey.Tap(ref held,key,false,false);
            Verify("Solo Win "+key,StartKey.Tap(ref held,key,true,false));
            StartKey.Tap(ref held,key,false,false);StartKey.Tap(ref held,0,false,false);
            Verify("Chord "+key,!StartKey.Tap(ref held,key,true,false));
            StartKey.Tap(ref held,key,false,true);
            Verify("Modified "+key,!StartKey.Tap(ref held,key,true,false));
        }
        var empty=BitmapSource.Create(2,2,96,96,PixelFormats.Bgra32,null,new byte[16],8);
        Verify("Invisible logo rejected",!ShellImages.Visible(empty));
        Verify("Guard short duplicate delayed",!Recovery.Due(22,10,18)&&Recovery.Due(28,10,18));
        Verify("Guard tick count wrap",Recovery.Due(int.MinValue+20,int.MaxValue-1,18));
        Verify("Package identities only",ShellImages.ValidIdentity("App_xyz!Main")&&!ShellImages.ValidIdentity(@"C:\bad")&&!ShellImages.ValidIdentity(@"\\remote\x")&&!ShellImages.ValidIdentity("../x"));
        var bright=BitmapSource.Create(1,1,96,96,PixelFormats.Bgra32,null,new byte[]{248,248,248,255},4);
        var dim=BitmapSource.Create(1,1,96,96,PixelFormats.Bgra32,null,new byte[]{9,9,9,255},4);
        Verify("Dark and light icon backing",ShellImages.Contrast(bright)==1&&ShellImages.Contrast(dim)==-1);
        var sparse=new byte[64*64*4];sparse[3]=255;
        Verify("Nearly blank icon rejected",!ShellImages.Visible(BitmapSource.Create(64,64,96,96,PixelFormats.Bgra32,null,sparse,256)));
        var stale=new TaskItem{H=IntPtr.Zero,Pid=-1,Path=""};
        bool groupLive=false;
        var grouped=await Task.Run(()=>ShellImages.DockImage("#fixture",new[]{stale,new TaskItem{H=IntPtr.Zero,Pid=-2,Path=Core.Binary}},out groupLive));
        Verify("Late executable behind splash",grouped!=null&&grouped.IsFrozen&&!groupLive);
        bool live=false;
        var executable=await Task.Run(()=>ShellImages.DockImage(Core.Binary,new TaskItem[0],out live));
        Verify("EXE logo frozen",executable!=null&&executable.IsFrozen&&!live);
        var groups=Shell.Windows().GroupBy(i=>i.Key).Select(g=>g.ToArray()).ToArray();
        var counts=await Task.Run(()=>{
            int loaded=0,windows=0;
            foreach(var group in groups){
                bool direct;
                var source=ShellImages.DockImage(group[0].Key,group,out direct);
                if(source!=null&&source.IsFrozen)loaded++;
                if(direct)windows++;
            }
            return loaded+"/"+groups.Length+" live="+windows;
        });
        Log("Desktop icon coverage "+counts);
        Log("Visible strip "+d.IconCount+"/"+d.SlotCount);
        if(DockOnly){
            var registered=AppCatalog.Items.Where(i=>AppCatalog.IsApp(i.Key)).ToArray();
            var probeApp=registered.FirstOrDefault(a=>a.Key.Contains("!"));
            if(probeApp!=null){
                var fromPackage=await Task.Run(()=>ShellImages.ManifestLogo(ShellImages.Package(probeApp.Key)));
                Log("Direct package icon fallback="+(fromPackage!=null&&fromPackage.IsFrozen));
            }
            var scan=Stopwatch.StartNew();
            var resolved=await Task.Run(()=>{
                int loaded=0;
                foreach(var app in registered){
                    bool direct;
                    var logo=ShellImages.DockImage(app.Key.ToLowerInvariant(),new TaskItem[0],out direct);
                    if(logo!=null&&logo.IsFrozen)loaded++;
                }
                return loaded;
            });
            Log("Catalog logos "+resolved+"/"+registered.Length+" ms="+scan.ElapsedMilliseconds);
            Verify("Catalog icon budget",registered.All(app=>{
                var pic=ShellImages.Cached(app.Key) as BitmapSource;
                return pic==null||pic.IsFrozen&&pic.PixelWidth<=64&&pic.PixelHeight<=64;
            }));
            ShellImages.Prune();
        }
        bool reduce=c.Reduced;c.Reduced=true;
        var center=Core.Monitor.Bounds;
        d.TestPoint=new PointI(center.Left+center.Width/2,center.Top+center.Height/2);
        foreach(bool auto in new[]{false,true}){
            c.AutoHide=auto;
            foreach(bool dwell in new[]{true,false}){
                c.GameEdge=dwell;
                Core.SetGame(true);
                Verify("Game starts hidden "+auto+dwell,!d.IsVisible&&!d.Raised);
                Core.Launch();Core.ApplyIdle(0);
                Verify("Game Win opens Start and dock "+auto+dwell,Core.Start!=null&&Core.Start.IsVisible&&d.IsVisible&&d.Raised);
                Core.Launch();Core.SetGame(false);
                Verify("Game return "+auto+dwell,Core.Start==null&&d.IsVisible==!auto);
            }
        }
        bool originalPreview=PreviewOnly;
        PreviewOnly=true;c.AutoHide=true;Core.ApplyIdle(0);
        var oldSource=Music.Source;
        try{
            Music.Source="test";d.MediaUpdated();d.RevealForStart();
            Verify("First reveal adds new media",d.IsVisible&&d.HasMediaTile);
            d.SetAvailable(false);d.SetAvailable(true);
            Music.Source="";d.MediaUpdated();d.RevealForStart();
            Verify("First reveal removes stopped media",d.IsVisible&&!d.HasMediaTile);
        }finally{Music.Source=oldSource;d.MediaUpdated();PreviewOnly=originalPreview;}
        c.GameEdge=true;c.AutoHide=true;c.Reduced=false;
        // Real borderless WPF HWND, without taking focus or replacing the desktop.
        var bounds=Core.Bounds;
        var fixture=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
            ShowInTaskbar=false,ShowActivated=false,IsHitTestVisible=false,AllowsTransparency=true,
            Background=Brushes.Transparent,Left=bounds.X,Top=bounds.Y,Width=bounds.Width,Height=bounds.Height};
        fixture.Show();
        var hwnd=new System.Windows.Interop.WindowInteropHelper(fixture).Handle;
        try{
            Verify("Borderless HWND",Shell.FullWindow(hwnd,Core.Monitor,true));
            Core.SetGame(true);
            d.TestPoint=new PointI(center.Left+center.Width/2,center.Bottom-1);
            await Task.Delay(115);
            Verify("Game momentary contact ignored",!d.Raised);
            await Task.Delay(540);
            Verify("Game dwell reveals dock",d.IsVisible&&d.Raised);
            top.Open(2,true);Core.ApplyIdle(0);
            Verify("Game calendar reachable",top.IsVisible&&top.Expanded&&top.Page==2);
            top.Collapse();
            d.TestPoint=new PointI(center.Left+center.Width/2,center.Top+center.Height/2);
            await Task.Delay(780);
            Log("Dock settle visible="+d.IsVisible+" raised="+d.Raised+" animation="+d.TestSlidePending);
            Verify("Game exit hides dock",!d.IsVisible&&!d.Raised);
            Core.SetGame(false);
            var latency=Stopwatch.StartNew();d.TestPoint=new PointI(center.Left+center.Width/2,center.Bottom-1);
            while(!d.Raised&&latency.ElapsedMilliseconds<650)await Task.Delay(3);
            Log("Desktop edge request ms="+latency.ElapsedMilliseconds);
            Verify("Normal edge after game",d.Raised);
        }finally{
            fixture.Close();Core.SetGame(false);
            c.AutoHide=false;d.TestPoint=null;Core.ApplyIdle(0);c.Reduced=reduce;
        }
        top.Open(4,true);await Task.Delay(340);
        Verify("Closed by default",top.Drawer!=null&&!top.DrawerOpen);
        Render(top,"drawer-closed");
        var anchor=top.Drawer.PointToScreen(new Point());
        top.Drawer.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(260);
        Verify("Open drawer keeps anchor",top.DrawerOpen&&anchor==top.Drawer.PointToScreen(new Point())&&Core.Read(Core.Settings).AppsExpanded);
        Render(top,"drawer-open");
        c.English=false;top.Rebuild(false);await Task.Delay(160);Render(top,"drawer-open-tr");
        c.English=true;
        top.Collapse();top.Open(2,true);
        Verify("Drawer retained across pages",top.DrawerOpen);
        for(int n=0;n<7;n++)top.Drawer.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(260);
        Verify("Rapid toggles persist",!top.DrawerOpen&&!Core.Read(Core.Settings).AppsExpanded);
        c.English=false;top.Open(4,true);await Task.Delay(320);Render(top,"drawer-closed-tr");c.English=true;
        c.Reduced=true;top.Drawer.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Verify("Reduced motion drawer",top.DrawerOpen);
        top.Drawer.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));c.Reduced=reduce;
        var hidden=c.HiddenApps;c.HiddenApps=Enumerable.Range(0,5).ToList();c.SpotifyQuick=false;top.Rebuild(false);
        Verify("No empty drawer",top.Drawer==null);
        c.HiddenApps=hidden;c.SpotifyQuick=true;top.Collapse();
        top.Open(7,true);top.Collapse();
        Verify("Detached pages released on collapse",top.TransientViewsReleased);
        Verify("Panel chords",DesktopPanels.Shortcut(9)==PanelKind.Windows&&DesktopPanels.Shortcut(83)==PanelKind.Search&&DesktopPanels.Shortcut(81)==PanelKind.Search&&DesktopPanels.Shortcut(78)==PanelKind.Alerts&&DesktopPanels.Shortcut(65)==PanelKind.Quick&&DesktopPanels.Shortcut(69)==PanelKind.None);
        Verify("Shell task view",Shell.IdentifyPanel("XamlExplorerHostIslandWindow","explorer.exe","Görev Görünümü")==PanelKind.Windows);
        Verify("Unrelated shell windows ignored",Shell.IdentifyPanel("XamlExplorerHostIslandWindow","explorer.exe","Other")==PanelKind.None&&Shell.IdentifyPanel("Windows.UI.Core.CoreWindow","other.exe","Bildirim Merkezi")==PanelKind.None);
        Verify("Shell alerts and search",Shell.IdentifyPanel("Windows.UI.Core.CoreWindow","shellexperiencehost.exe","Notification Center")==PanelKind.Alerts&&Shell.IdentifyPanel("Windows.UI.Core.CoreWindow","searchhost.exe","Ara")==PanelKind.Search);
        Verify("Shell quick settings",Shell.IdentifyPanel("ControlCenterWindow","shellhost.exe","Hızlı ayarlar")==PanelKind.Quick);
        var flags=new Config{WinKey=false,Native=true,Replace=true,NoDock=false,PanelSearch=true};
        Verify("Panel shortcuts with native Start",StartKey.NeedsHandler(flags));
        flags.Replace=false;Verify("No handler without Start or replacement",!StartKey.NeedsHandler(flags));
        var itemA=new TaskItem{H=(IntPtr)65,Pid=23,Key="test",Path="app.exe",AppId="id",Title="one"};
        var itemB=new TaskItem{H=(IntPtr)65,Pid=23,Key="test",Path="app.exe",AppId="id",Title="two"};
        Verify("Changing title preserves dock items",Dock.SameTask(itemA,itemB));
        itemB.Pid++;Verify("Reused window handle refreshes dock",!Dock.SameTask(itemA,itemB));
        itemB.Pid--;itemB.AppId="other";Verify("Updated app identity refreshes dock",!Dock.SameTask(itemA,itemB));
        bool oldReplace=c.Replace,oldDock=c.NoDock;
        c.Replace=true;c.NoDock=false;c.PanelSearch=false;
        Verify("Independent panel opt out",!DesktopPanels.Enabled(PanelKind.Search)&&DesktopPanels.Enabled(PanelKind.Windows));
        c.PanelSearch=true;c.Replace=false;
        Verify("Coexistence mode",!DesktopPanels.Enabled(PanelKind.Windows));
        c.Replace=oldReplace;c.NoDock=oldDock;
        Verify("Calendar Monday and rollover",DesktopSheet.FirstCell(new DateTime(2026,1,19))==new DateTime(2025,12,29)&&DesktopSheet.FirstCell(new DateTime(2024,2,29))==new DateTime(2024,1,29));
        Launcher.CheckStandby(59);Verify("Standby threshold",!Launcher.Standby);
        Launcher.CheckStandby(60);Verify("Idle standby",Launcher.Standby);
        Verify("Idle canvas trimmed",c.Blur!=0||(Math.Abs(top.Width-top.Box.Width)<1&&Math.Abs(top.Height-top.Box.Height)<1));
        Launcher.CheckStandby(0);Verify("Standby wake",!Launcher.Standby);
        DesktopPanels.Show(PanelKind.Search,true);await Task.Delay(220);
        Verify("Search opens in app list",Core.Start!=null&&Core.Start.IsSearch&&Core.Start.ResultCount>0);
        DesktopPanels.Show(PanelKind.Alerts,true);await Task.Delay(220);
        var side=DesktopPanels.Current;
        Verify("Alert panel replaces search",Core.Start==null&&side!=null&&side.IsVisible&&side.Kind==PanelKind.Alerts);
        if(side!=null){
            AlertHub.Mute();AlertHub.Mute();await Task.Delay(100);
            Verify("Mute leaves calendar intact",side.MonthBuilds==1);
            AlertHub.Clear();AlertHub.Add("reminder","Test","1");
            Verify("New notice read immediately",side.NoticeCount==1&&!AlertHub.Unread);
            int builds=side.NoticeBuilds;
            side.RefreshAlerts();side.MoveMonth(1);
            Verify("Month change reuses alert cards",side.NoticeBuilds==builds&&side.MonthBuilds==2);
            side.MoveMonth(0);
            for(int i=0;i<34;i++)AlertHub.Add("reminder","Test",i.ToString());
            Verify("Bounded alert cache",side.NoticeCount==32&&!AlertHub.Unread);
            AlertHub.Clear();Verify("Dismissed notices released",side.NoticeCount==0);
            Render(side,"alertsheet");
        }
        DesktopPanels.Show(PanelKind.Alerts,true);
        Verify("Alert panel toggles off",DesktopPanels.Current==null);
        DesktopPanels.Show(PanelKind.Quick,true);await Task.Delay(200);
        Verify("Quick settings routing",top.Expanded&&top.Page==4);
        DesktopPanels.Show(PanelKind.Quick,true);
        Verify("Quick settings toggle",!top.Expanded);
        DesktopPanels.Show(PanelKind.Windows,true);await Task.Delay(480);
        var sheet=DesktopPanels.Current;
        Verify("Task cards bounded",sheet!=null&&sheet.IsVisible&&sheet.CardCount<=6&&sheet.ThumbCount<=sheet.CardCount);
        if(sheet!=null){
            bool savedPreview=c.NoPreview;
            c.NoPreview=true;
            var titles=new[]{"Project notes","Calendar","Files","Messages","Photos","Music","Whiteboard"};
            sheet.Present(titles.Select(x=>new TaskItem{Key=x,Title=x,Path=""}).ToList());
            await Task.Delay(90);
            Verify("Six task cards, previews disabled",sheet.CardCount==6&&sheet.ThumbCount==0);
            Render(sheet,"taskcards");
            sheet.ShowPage(200);
            Verify("Last page clamps",sheet.CardCount==1);
            sheet.ShowPage(-1);
            Verify("First page clamps",sheet.CardCount==6);
            c.NoPreview=savedPreview;
        }
        DesktopPanels.Close();await Task.Delay(90);
        Verify("Task previews released",sheet!=null&&sheet.ThumbCount==0&&sheet.CardCount==0&&DesktopPanels.Current==null);
        var menu=Dock.ExampleMenu();menu.PlacementTarget=d.Frame;
        menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Top;menu.IsOpen=true;
        await Task.Delay(100);
        var groupItem=(MenuItem)menu.Items[1];groupItem.IsSubmenuOpen=true;await Task.Delay(110);
        bool drew=menu.ActualWidth>45&&groupItem.ActualHeight>10&&((MenuItem)groupItem.Items[0]).ActualWidth>10;
        menu.IsOpen=false;Verify("Dock menu and nested windows rendered",drew);
        var prompt=new EndPrompt("Sample app · 2 windows\nUnsaved changes may be lost.");
        prompt.Show();await Task.Delay(170);Render(prompt,"task-confirm");prompt.Close();
        for(int i=0;i<12;i++)d.Build();
        for(int i=0;i<120&&!d.AllSlotsReady;i++)await Task.Delay(40);
        Verify("Icon worker drains rebuilds",d.AllSlotsReady&&d.IconCount>0&&d.SlotCount<=50+groups.Length);
    }
}
}
