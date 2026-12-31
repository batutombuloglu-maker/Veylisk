using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Windows.Controls.Primitives;
using System.Diagnostics;
namespace Liquid {
partial class Island:Surface {
    public int Page;
    public bool Expanded;
    bool pinned,dialog;
    DispatcherTimer enter,leave,notice;
    string message;
    TextBlock compact,caption,battery,elapsed,left,lyric,toggle,now,timer;
    Wave wave;
    Slider volume;
    TextBlock volumeSymbol;

    bool activeShown;
    DateTime month=DateTime.Today;
    List<string> shelf=new List<string>();
    public static DateTime? Deadline;
    public static Stopwatch Watch=new Stopwatch();
    public static string Remaining {get{return Deadline.HasValue?Time((Deadline.Value-DateTime.UtcNow).TotalSeconds):"25:00";}}
    public static string Time(double n){var t=TimeSpan.FromSeconds(Math.Max(0,n));return ((int)t.TotalMinutes)+":"+t.Seconds.ToString("00");}
    internal bool QuickShortcut;
    public Island():base("Island",false){
        ShowActivated=false;
        ContextMenuOpening+=delegate{
            if(!Expanded)ContextMenu=Menu(Item(L("Ayarlar","Settings"),Core.OpenSettings),Item(L("Çıkış","Exit"),Core.Quit));
        };
        MouseEnter+=delegate{
            AppCatalog.Warm();
            if(leave!=null)leave.Stop();
            if(enter!=null)enter.Stop();
            if(!Expanded&&banner==null&&!Core.Game)enter=Later(88,delegate{if(!Expanded&&IsMouseOver&&IsVisible&&!Core.Game&&(quick==null||!quick.IsMouseOver)&&(studyButton==null||!studyButton.IsMouseOver)&&(skyButton==null||!skyButton.IsMouseOver))Open(Page>=8?0:Page,false);});
        };
        MouseLeave+=delegate{if(enter!=null)enter.Stop();Schedule();};
        MouseLeftButtonUp+=delegate{if(!Expanded&&banner==null&&(!Core.Game||C.Game==2))Open(Page>=8?0:Page,false);};
        MouseWheel+=delegate(object o,MouseWheelEventArgs e){if(!Expanded)Sound.Wheel(e.Delta);};
        AllowDrop=true;
        DragEnter+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop)&&(!Expanded||Page!=3))Open(3,false);};
        DragOver+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Effects=DragDropEffects.Copy;e.Handled=true;}};
        Drop+=delegate(object o,DragEventArgs e){
            var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(paths==null)return;
            foreach(var path in paths)if(shelf.Count<100&&Shell.Local(path)&&File.Exists(path)&&!shelf.Contains(path))shelf.Add(path);
            Open(3,true);
        };
        Deactivated+=delegate{
            CheckPanelFocus();
            if(QuickShortcut)Dispatcher.BeginInvoke(new Action(delegate{
                if(!Core.Quitting&&QuickShortcut&&!IsActive&&Expanded&&Page==4&&!dialog)Collapse();
            }));
        };
        Closed+=delegate{if(!Core.Testing&&C.FastPanels)ChatWindow.CancelWarm();};
        Rebuild();
    }
    protected override void Escape(){if(reminderEditor!=null){EndReminder();return;}if(Expanded&&Page==4&&quickPage>=0)Open(4,pinned);else Collapse();}
    bool WithinMargin(){
        var p=System.Windows.Forms.Cursor.Position;
        var b=Box;b.Inflate(5,5);
        return b.Contains(p.X/Scale,p.Y/Scale);
    }
    void Schedule(){
        if(leave!=null)leave.Stop();leave=Later(465,delegate{if(Expanded&&!pinned&&!IsMouseOver&&(WithinMargin()||EdgeAccess.Holding())){Schedule();return;}if(!IsMouseOver&&!pinned&&!dialog&&Expanded&&!StudyEditing&&!(Page==14&&weatherField!=null&&weatherField.IsKeyboardFocused)&&!(Page==7&&draft!=null&&draft.IsKeyboardFocused))Collapse();});
    }
    public void Open(int page,bool stay){
        if(enter!=null)enter.Stop();if(leave!=null)leave.Stop();
        QuickShortcut=false;AppCatalog.Warm();quickPage=-1;Expanded=true;Opacity=1;HideBanner();pinned=stay;Page=page;powerDetail=false;Paint();Rebuild();
    }
    public void Collapse(){
        if(enter!=null)enter.Stop();if(leave!=null)leave.Stop();
        QuickShortcut=false;quickPage=-1;pinned=false;Expanded=false;Paint();Rebuild();
    }
    public void Toast(string text){
        if(banner!=null)return;
        if(message!=null&&!Expanded&&compact!=null){
            message=text;compact.Text=text;
            if(notice!=null){notice.Stop();notice.Start();}
            return;
        }
        if(notice!=null)notice.Stop();message=text;
        if(Expanded){if(now!=null)now.Text=text;}else Rebuild(false);
        notice=Later(2100,delegate{message=null;if(!Expanded)Rebuild(false);else if(now!=null)now.Text=Core.Clock;});
    }
    public void Layout(bool animate){
        var a=Core.Bounds;
        double w=C.Width,h=C.Mode==2?30:C.Height;
        if(Expanded){
            w=new double[]{Music.Video!=IntPtr.Zero?574:557,557,574,514,514,514,512,514,514,514,514,514,514,557,574}[Page];
            h=new double[]{236,348,496,314,quickPage==6||quickPage==7||quickPage==2?442:quickPage>=0?354:310,powerDetail?434:272,StudyPage?(StudyLink.State==null?278:396):StudyLink.Available?274:235,328,266,266,266,308,266,266,forecast!=null&&!choosing?496:432}[Page];
        }
        else if(Core.Game){w=344;h=32;}
        else if(banner!=null){w=418;h=70;}
        else if(message!=null){w=Math.Max(w,294);h=44;}
        else if(C.Mode==3)h=4;
        w=Math.Min(w,a.Width-10);h=Math.Min(h,a.Height-18);
        Edge=C.Mode==1?1:0;Radius=Expanded?Math.Min(40,C.Radius+7):C.Radius;
        double x=a.Left+(a.Width-w)*.5+Core.Shift,y=a.Top+(C.Mode==1||C.Mode==3?0:C.Gap);
        if(C.Anchor!=0&&!Core.Game){
            Edge=C.Mode==1?C.Anchor+2:0;
            if(C.Mode==3&&!Expanded&&message==null&&banner==null){h=166;w=5;}
            double edgeGap=C.Mode==1||C.Mode==3?0:C.Gap;
            x=C.Anchor==1?a.Left+edgeGap:a.Right-w-edgeGap;
            y=a.Top+(a.Height-h)*.5+Core.Shift;
        }
        if(C.Blur==0){Body.Width=w;Body.Height=h;}
        Place(x,y,w,h,animate?(Expanded?190:160):0);ClipPane();
        if(chat!=null)chat.Locate();
    }
    readonly Dictionary<int,Button> serviceTabs=new Dictionary<int,Button>();
    bool loadingTabs;
    internal async void RefreshAppIcons(){
        if(!Expanded||!C.AppsExpanded)return;
        foreach(var pair in serviceTabs)pair.Value.Content=ChatTab(pair.Key);
        if(loadingTabs)return;
        var missing=serviceTabs.Keys.Where(i=>i!=5).Select(Client)
            .Where(row=>row!=null&&ShellImages.Cached(row.Key)==null).ToArray();
        if(missing.Length==0)return;
        loadingTabs=true;
        try{
            await System.Threading.Tasks.Task.Run(delegate{
                foreach(var row in missing)ShellImages.Load(row.Key,true);
            });
            if(!Core.Quitting&&Expanded&&C.AppsExpanded)
                foreach(var pair in serviceTabs)pair.Value.Content=ChatTab(pair.Key);
        }catch(Exception ex){Core.Error(ex);}finally{loadingTabs=false;}
    }
    public void Rebuild(bool fade=true){
        if(reminderEditor!=null)EndReminder();
        serviceTabs.Clear();drawerButton=null;drawerStrip=null;
        // A single child can keep a detached page and all of its rows alive.
        // Keep the draft string and model data, release the previous visual tree.
        draft=null;quickLabels=null;quickMic=quickBattery=statusLine=download=upload=null;
        powerState=etaFirst=etaSecond=etaHint=etaEmpty=null;testDay=null;
        StopVideo();
        if(Page>=8&&Page<14&&AppHidden(Page-8))Page=C.Media?0:1;
        if(!Expanded||Page!=chatIndex)ParkChat();
        ReleaseRemoved();
        if(!C.Media&&Page==0)Page=1;
        ClearStudyUI();ResetCompact();quick=null;weatherField=null;powerGeneration++;metrics=null;powerSummary=null;previousSample=null;usage=null;chartBox=null;activeShown=Music.Active;
        Body.Children.Clear();wave=null;volume=null;volumeSymbol=null;quickVersion++;details=null;quickTiles=null;timer=compact=caption=battery=elapsed=left=lyric=toggle=now=null;
        Layout(IsLoaded);
        UIElement content;
        if(!Expanded){
            if(ContextMenu==null)ContextMenu=new ContextMenu();
            compact=T("",13,1,true);caption=T("",12,.86);battery=T("",11,.85,true);
            caption.MaxWidth=Math.Max(40,C.Width-140);
            if(banner!=null)content=BannerContent();
            else if(Core.Game||message!=null)content=compact;
            else if(C.Mode==3)content=new Grid{Background=Brushes.Transparent};
            else{
                var glyph=G("\uE713",14);
                glyph.Cursor=Cursors.Hand;glyph.ToolTip=L("Ayarlar","Settings");
                glyph.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){e.Handled=true;Core.OpenSettings();};
                var box=new Viewbox{Child=CompactRow(glyph),StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(9,2,9,2)};
                content=box;
            }
            compact.HorizontalAlignment=HorizontalAlignment.Center;if(message!=null)compact.MaxWidth=256;
        }else{
            content=ExpandedContent();
        }
        // Measure the subtree at the destination size once, even while the surround animates.
        if(C.Blur==0){
            Body.Width=Box.Width;Body.Height=Box.Height;
            Frame.ClipToBounds=false;
        }else{
            Body.Width=Body.Height=double.NaN;Frame.ClipToBounds=false;
        }
        Body.Children.Add(content);
        if(Core.Game&&Expanded&&!IsVisible&&Handle!=IntPtr.Zero)Show();
        var element=(FrameworkElement)content;
        if(fade&&IsLoaded&&!C.Reduced){element.Opacity=.32;Animate(element,OpacityProperty,1,Expanded?110:90);}
        Tick();
    }
    UIElement ExpandedContent(){
            ContextMenu=null;
            var tabs=Row();
            var services=Row();
            string[] icons={"\uE8D6","\uECA5","\uE787","\uE8B7","\uE9E9","\uE9D9","\uE916","\uE73E"};
            string[] names={L("Medya ve ses","Media and sound"),L("Widget’lar","Widgets"),L("Takvim","Calendar"),L("Dosya rafı","Shelf"),L("Hızlı ayarlar","Quick settings"),L("Performans","Performance"),L("Odak","Focus"),L("Görevler","Tasks")};
            foreach(int i in new[]{0,13,8,9,10,12,11,14,2,3,4,5,6,7,1}){
                if(i==14){
                    if(services.Children.Count>0)tabs.Children.Add(AppDrawer(services));
                    var sky=Glyph("\uE753",L("Hava durumu","Weather"),delegate{SelectTab(14);},30,32);
                    sky.Content=SkyIcon(2,21,true);if(Page==14)sky.Background=mist;
                    tabs.Children.Add(sky);continue;
                }
                if(i==0&&!C.Media||i>=8&&AppHidden(i-8))continue;
                int j=i;
                var tab=Glyph(i>=8?"\uE8F2":icons[i],i>=8?ChatNames[i-8]:names[i],delegate{SelectTab(j);},30,32);
                tab.Opacity=Page==i||i>=8?1:.81;
                if(i==Page){tab.Background=mist;((TextBlock)tab.Content).Foreground=accent;}

                if(i>=8){serviceTabs[i-8]=tab;tab.Content=null;}
                if(i>=8&&i!=8+Vault){
                    tab.MouseEnter+=async delegate{
                        if(C.AppsExpanded&&!Core.Testing&&C.FastPanels&&panels[j-8]==null)await ChatWindow.Warm(Handle);
                    };
                    tab.ToolTip=ChatNames[i-8]+L(" • Sağ tıkla seçenekleri aç"," • Right-click for options");
                    int service=i-8;
                    tab.ContextMenu=new ContextMenu();
                    tab.ContextMenuOpening+=delegate{tab.ContextMenu=AppOptions(service);};
                }
                (i>=8?services:tabs).Children.Add(tab);
            }
            tabs.Children.Add(new Border{Background=mist,Height=18,Width=1,Margin=new Thickness(6,0,6,0)});
            tabs.Children.Add(Glyph("\uE71D",L("Başlat","Start"),delegate{Collapse();Core.Launch();},30,32));
            tabs.Children.Add(Glyph("\uE713",L("Ayarlar","Settings"),Core.OpenSettings,30,32));
            tabs.Children.Add(Glyph(pinned?"\uE77A":"\uE718",L("Sabitle / Bırak","Pin / Release"),delegate{QuickShortcut=false;pinned=!pinned;Rebuild();},30,32));
            tabs.Children.Add(Glyph("\uE70D",L("Daralt","Collapse"),Collapse,30,32));
            tabs.HorizontalAlignment=HorizontalAlignment.Center;
            UIElement part=Page==14?WeatherPage():Page>=8?ChatPage(Page-8):Page==0?Player():Page==1?Tiles():Page==2?CalendarPage():Page==3?Shelf():Page==4?Quick():Page==5?Performance():Page==7?Agenda():FocusPages();

            var header=new Viewbox{Child=tabs,StretchDirection=StretchDirection.DownOnly,Width=Math.Min(538,Box.Width-32),Height=34};
            ((FrameworkElement)part).HorizontalAlignment=HorizontalAlignment.Center;
            var page=Col(header,Space(0,Page>=8&&Page!=14?17:8),part);
            page.HorizontalAlignment=HorizontalAlignment.Center;
            return new Viewbox{Child=page,StretchDirection=StretchDirection.DownOnly,VerticalAlignment=Page>=8&&Page!=14?VerticalAlignment.Top:VerticalAlignment.Center,Margin=new Thickness(12,9,12,10)};
    }
    public static Border Space(double w,double h=1){return new Border{Width=w,Height=h};}
    UIElement Player(){
        if(Music.Source==""){
            var intro=T(L("Çalan bir şey yok","Nothing playing"),21,1,true);
            var hint=T(L("Bir oynatıcıda müzik veya video başlat.","Play music or video in a media app."),14,.72);
            var icon=TileIcon("\uE8D6",78,22);
            icon.Background=new LinearGradientBrush(ColorOf("#646B9DFF"),ColorOf("#5579EBDC"),45);
            return Col(Space(1,16),Row(icon,Space(17),Col(intro,Space(1,7),hint)),Space(1,18),AudioRow());
        }
        var title=T(Music.Title,18,1,true);title.Width=188;title.ToolTip=Music.Title;
        var artist=T(string.IsNullOrEmpty(Music.Artist)?L("Medya oturumu","Media session"):Music.Artist,15,.92);artist.Width=188;
        if(Studio.Theme!=4)artist.Foreground=Music.Hue??accent;
        var lrc=Btn("LRC",L("Şarkı sözü dosyası","Load lyrics"),delegate{
            dialog=true;try{var d=new Microsoft.Win32.OpenFileDialog{Filter="LRC|*.lrc"};if(d.ShowDialog()==true)Music.Load(d.FileName);}finally{dialog=false;Schedule();}
        },42,25,true);
        var sessions=Row(lrc,Space(6));
        if(Music.Active&&Music.Provider!=""){
            sessions.Children.Add(SourceMark(Music.Provider,18));sessions.Children.Add(Space(5));
            sessions.Children.Add(T(Music.Provider,11,1,true));sessions.Children.Add(Space(6));
        }
        if(Music.Count>1)sessions.Children.Add(Btn((Music.Index+1)+" / "+Music.Count,L("Sonraki oturum","Next session"),delegate{Music.Cycle();},52,25,true));
        var prev=Glyph("\uE892",L("Önceki","Previous"),delegate{Music.Control(-1);},38,42);prev.IsEnabled=Music.Prev;
        toggle=G("\uE768",25);
        var play=Btn(toggle,L("Oynat / Duraklat","Play / Pause"),delegate{Music.Control(0);},50,48,true);play.IsEnabled=Music.Toggle;
        play.Background=accent;toggle.Foreground=B(Studio.Theme==4?"#FFFFFF":"#102333");
        var next=Glyph("\uE893",L("Sonraki","Next"),delegate{Music.Control(1);},38,42);next.IsEnabled=Music.Next;
        var row=Row(VideoArea(),Space(14),Col(title,artist,Space(0,5),sessions),Space(12),prev,play,next);
        row.HorizontalAlignment=HorizontalAlignment.Center;
        elapsed=T("",12,.85,true);left=T("",12,.85,true);elapsed.Width=left.Width=104;left.TextAlignment=TextAlignment.Right;
        wave=new Wave{Width=454};lyric=T("",13,.95,true);lyric.Width=444;lyric.TextAlignment=TextAlignment.Center;
        var strip=Row(elapsed,AudioRow(),left);strip.HorizontalAlignment=HorizontalAlignment.Center;
        return Col(row,Space(0,5),lyric,wave,strip);
    }
    internal bool HasSound(int n,bool muted){
        return volume!=null&&volume.Value==n&&volumeSymbol.Text==Dock.VolumeGlyph(n,muted);
    }
    bool syncingVolume;
    internal void VolumeChanged(){
        if(volume==null)return;
        VolumeIndicator(Sound.Last);
        volume.IsEnabled=Sound.Last>=0;
        if(volume.IsMouseCaptureWithin)return;
        syncingVolume=true;
        try{volume.Value=Math.Max(0,Sound.Last);}finally{syncingVolume=false;}
    }
    void VolumeIndicator(int n){
        if(volumeSymbol==null)return;
        string next=Dock.VolumeGlyph(n,Sound.Muted);
        if(volumeSymbol.Text!=next){volumeSymbol.Text=next;Dock.Pulse(volumeSymbol);}
        volumeSymbol.Foreground=Sound.Muted?B(Studio.Theme==4?"#AD3446":"#FFA1AF"):ink;
    }
    UIElement AudioRow(){
        int v=Sound.Last;
        volumeSymbol=G(Dock.VolumeGlyph(v,Sound.Muted),16);VolumeIndicator(v);
        var btn=Btn(volumeSymbol,L("Sesi kapat / aç","Mute / unmute"),delegate{
            int changed=Sound.Change(-1,false,true);VolumeIndicator(changed);Tick();
        },32,29);
        volume=new Slider{Style=SliderStyle.Value,Maximum=100,Width=164,Value=Math.Max(0,v),IsEnabled=v>=0,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};
        volume.ValueChanged+=delegate{if(!syncingVolume&&(volume.IsMouseOver||volume.IsKeyboardFocusWithin))Sound.Change((int)volume.Value);};
        btn.MouseWheel+=delegate(object sender,MouseWheelEventArgs e){Sound.Wheel(e.Delta);e.Handled=true;Tick();};
        var row=Row(btn,volume);row.HorizontalAlignment=HorizontalAlignment.Center;return row;
    }
    UIElement Tiles(){
        var wrap=new WrapPanel{Width=465};
        for(int i=0;i<Widget.Names.Length;i++){
            int id=i;var label=T(Widget.Label(i),13,1,true);label.Width=101;
            var b=Btn(Row(G(Widget.Icons[i],16),Space(8),label),L("Tıkla veya masaüstüne sürükle","Click or drag to desktop"),delegate{Core.Add(new WidgetData{Kind=id,X=Core.Area.Left+40+(Core.Widgets.Count%3)*30,Y=Core.Area.Top+100+(Core.Widgets.Count%6)*42});},146,50,true);
            b.Margin=new Thickness(4);
            b.PreviewMouseMove+=delegate(object o,MouseEventArgs e){
                if(!b.IsPressed||e.LeftButton!=MouseButtonState.Pressed)return;
                Point p=e.GetPosition(b);if(p.X>0&&p.X<b.ActualWidth&&p.Y>0&&p.Y<b.ActualHeight)return;
                b.ReleaseMouseCapture();var s=System.Windows.Forms.Cursor.Position;
                var data=new WidgetData{Kind=id,X=s.X/Scale-112,Y=s.Y/Scale-55};Core.Add(data);
                Core.Widgets.Last().MoveWidget();
            };
            wrap.Children.Add(b);
        }
        return ScrollHeight(wrap,252);
    }
    static ScrollViewer ScrollHeight(UIElement el,double h){var s=Scroll(el);s.Height=h;return s;}
    UIElement Shelf(){
        var s=Col();
        if(shelf.Count==0){
            var label=T(L("Dosyaları buraya bırak","Drop files here"),21,1,true);
            var info=T(L("Yalnızca dosya yolları bu oturumda tutulur.","Only file paths are kept for this session."),13,.72);
            s.Children.Add(Row(TileIcon("\uE8B7",60,20),Space(14),Col(label,info)));
        }
        foreach(var path in shelf.ToArray()){
            var f=path;var fi=new FileInfo(f);
            var title=T(fi.Name,14,1,true);title.Width=262;
            var hint=T(fi.Exists?(fi.Length/1024d).ToString("N1")+" KB":L("Bulunamadı","Missing"),12,.6);
            var b=Btn(Row(Art(Shell.Icon(f),30),Space(9),Col(title,hint)),f,delegate{Shell.Run("explorer.exe","/select,\""+f+"\"");},326,51,true);
            Point first=new Point();
            b.PreviewMouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){first=e.GetPosition(b);};
            b.PreviewMouseMove+=delegate(object o,MouseEventArgs e){if(b.IsPressed&&fi.Exists&&(e.GetPosition(b)-first).Length>7){b.ReleaseMouseCapture();DragDrop.DoDragDrop(b,new DataObject(DataFormats.FileDrop,new[]{f}),DragDropEffects.Copy);}};
            var row=Row(b,Glyph("\uE711",L("Raftan kaldır","Remove from shelf"),delegate{shelf.Remove(f);Rebuild();}));row.Margin=new Thickness(4);s.Children.Add(row);
        }
        return ScrollHeight(s,222);
    }

    UIElement FocusPanel(){
        timer=T("",35,1,true);timer.Width=157;
        var row=Row(timer,Btn("5 min","5 min",delegate{Deadline=DateTime.UtcNow.AddMinutes(5);Tick();},62,36,true),Space(5),Btn("25 min","25 min",delegate{Deadline=DateTime.UtcNow.AddMinutes(25);Tick();},68,36,true),Glyph("\uE71A",L("Durdur","Stop"),delegate{Deadline=null;Tick();}));
        var watch=T(Time(Watch.Elapsed.TotalSeconds),22);watch.Width=150;elapsed=watch;
        return Col(T(L("Odak süresi","Focus timer"),13,.67),row,Space(1,14),T(L("Kronometre","Stopwatch"),13,.67),Row(watch,Glyph("\uE768",L("Başlat","Start"),Watch.Start),Glyph("\uE769",L("Duraklat","Pause"),Watch.Stop),Glyph("\uE72C",L("Sıfırla","Reset"),Watch.Reset)));
    }
    public void Tick(){
        Alerts();
        if(Expanded&&Page==0&&activeShown!=Music.Active){Rebuild(false);return;}
        bool background=Core.DesktopReady&&!Core.Testing&&(C.RainAlerts||C.CompactWeather&&!Expanded&&IsVisible&&!Core.Game&&C.Mode!=3);
        if((Expanded&&Page==14&&!choosing||background)&&!string.IsNullOrEmpty(C.WeatherLocation)&&!fetching&&DateTime.UtcNow>=retryAt&&NeedsWeather())FetchWeather();
        if(Expanded&&Page==0)SyncVideo();
        if(Deadline.HasValue&&Deadline.Value<=DateTime.UtcNow){Deadline=null;System.Media.SystemSounds.Asterisk.Play();Toast(L("Süre doldu","Time is up"));}
        if(!Expanded){
            if(Core.Game&&!IsVisible)return;
            compact.Text=Core.Game?"CPU  "+Stats.Cpu+"      RAM  "+Stats.Ram+"      ↓ "+Stats.Down:message??Core.Clock;
            UpdateCompact();
            battery.Text=C.NoBattery?"":(Stats.Charging?"ϟ ":"")+Stats.Power;
            battery.Foreground=Stats.Saver?BatteryIcon.Gold:Stats.Charging?accent:ink;return;
        }
        if(now!=null)now.Text=message??Core.Clock;
        if(Page==6)StudyTick();
        if(Page==4)QuickTick();
        if(wave!=null){
            toggle.Text=Music.Playing?"\uE769":"\uE768";
            elapsed.Text=Time(Music.Current);left.Text=Music.Duration>0?"−"+Time(Music.Duration-Music.Current):"";
            lyric.Text=Music.Line;lyric.Visibility=lyric.Text==""?Visibility.Collapsed:Visibility.Visible;wave.Update();
        }
        if(timer!=null){timer.Text=Remaining;elapsed.Text=Time(Watch.Elapsed.TotalSeconds);}
        if(Expanded&&Page==5)UpdatePerformance();
    }
}
}
