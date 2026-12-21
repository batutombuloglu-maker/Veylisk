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
    Button wireless;
    StackPanel stats;
    DateTime month=DateTime.Today;
    List<string> shelf=new List<string>();
    public static DateTime? Deadline;
    public static Stopwatch Watch=new Stopwatch();
    public static string Remaining {get{return Deadline.HasValue?Time((Deadline.Value-DateTime.UtcNow).TotalSeconds):"25:00";}}
    public static string Time(double n){var t=TimeSpan.FromSeconds(Math.Max(0,n));return ((int)t.TotalMinutes)+":"+t.Seconds.ToString("00");}
    public Island():base("Island",false){
        ShowActivated=false;
        MouseEnter+=delegate{
            if(leave!=null)leave.Stop();
            if(enter!=null)enter.Stop();
            if(!Expanded&&!Core.Game)enter=Later(125,delegate{if(!Expanded&&IsMouseOver&&IsVisible&&!Core.Game&&(quick==null||!quick.IsMouseOver))Open(Page,false);});
        };
        MouseLeave+=delegate{if(enter!=null)enter.Stop();Schedule();};
        MouseLeftButtonUp+=delegate{if(!Expanded&&!Core.Game)Open(Page,false);};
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
        Rebuild();
    }
    protected override void Escape(){Collapse();}
    bool WithinMargin(){
        var p=System.Windows.Forms.Cursor.Position;
        var b=Box;b.Inflate(5,5);
        return b.Contains(p.X/Scale,p.Y/Scale);
    }
    void Schedule(){
        if(leave!=null)leave.Stop();leave=Later(465,delegate{if(Expanded&&!pinned&&!IsMouseOver&&WithinMargin()){Schedule();return;}if(!IsMouseOver&&!pinned&&!dialog&&Expanded&&!(Page==0&&spotifyField!=null&&spotifyField.IsKeyboardFocused)&&!(Page==7&&draft!=null&&draft.IsKeyboardFocused))Collapse();});
    }
    public void Open(int page,bool stay){
        if(enter!=null)enter.Stop();if(leave!=null)leave.Stop();
        Expanded=true;pinned=stay;Page=page;Rebuild();
    }
    public void Collapse(){
        if(enter!=null)enter.Stop();if(leave!=null)leave.Stop();
        pinned=false;Expanded=false;Rebuild();
    }
    public void Toast(string text){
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
        if(Expanded){w=new double[]{520,524,420,506,486,498,454,490}[Page];h=new double[]{Spotify.Visible?286:236,348,358,314,290,272,235,328}[Page];}
        else if(Core.Game){w=344;h=32;}
        else if(message!=null){w=Math.Max(w,294);h=44;}
        else if(C.Mode==3)h=4;
        w=Math.Min(w,a.Width-10);h=Math.Min(h,a.Height-18);
        Edge=C.Mode==1?1:0;Radius=Expanded?Math.Min(40,C.Radius+7):C.Radius;
        double x=a.Left+(a.Width-w)*.5+Core.Shift,y=a.Top+(C.Mode==1||C.Mode==3?0:C.Gap);
        if(C.Anchor!=0&&!Core.Game){
            Edge=C.Mode==1?C.Anchor+2:0;
            if(C.Mode==3&&!Expanded&&message==null){h=166;w=5;}
            double edgeGap=C.Mode==1||C.Mode==3?0:C.Gap;
            x=C.Anchor==1?a.Left+edgeGap:a.Right-w-edgeGap;
            y=a.Top+(a.Height-h)*.5+Core.Shift;
        }
        Place(x,y,w,h,animate?(Expanded?288:230):0);ClipPane();
    }
    public void Rebuild(bool fade=true){
        if(!C.Media&&Page==0)Page=1;
        bool restoreQuery=spotifyField!=null&&spotifyField.IsKeyboardFocused;
        int caret=restoreQuery?spotifyField.CaretIndex:0;
        quick=null;spotifyField=null;
        Body.Children.Clear();wave=null;volume=null;volumeSymbol=null;wireless=null;timer=compact=caption=battery=elapsed=left=lyric=toggle=now=null;stats=null;
        Layout(IsLoaded);
        UIElement content;
        if(!Expanded){
            ContextMenu=Menu(Item(L("Ayarlar","Settings"),Core.OpenSettings),Item(L("Çıkış","Exit"),Core.Quit));
            compact=T("",13,1,true);caption=T("",12,.86);battery=T("",11,.85,true);
            caption.MaxWidth=Math.Max(40,C.Width-140);
            if(Core.Game||message!=null)content=compact;
            else if(C.Mode==3)content=new Grid{Background=Brushes.Transparent};
            else{
                var glyph=G("\uE713",14);
                glyph.Cursor=Cursors.Hand;glyph.ToolTip=L("Ayarlar","Settings");
                glyph.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){e.Handled=true;Core.OpenSettings();};
                UIElement cover=Music.Cover==null?(UIElement)G(Music.Source!=""?"\uE8D6":"\uE917",16):Art(Music.Cover,24,6);
                var row=Row();
                if(Spotify.Visible){
                    quick=Btn(SpotifyMark(21),L("Spotify’ı aç","Open Spotify"),delegate{Spotify.Launch();},26,27);
                    quick.MouseLeave+=delegate{if(!Expanded&&IsMouseOver)enter=Later(135,delegate{if(IsMouseOver&&!Expanded&&quick!=null&&!quick.IsMouseOver)Open(Page,false);});};
                    row.Children.Add(quick);row.Children.Add(Space(5));
                    if(Music.Cover!=null){row.Children.Add(cover);row.Children.Add(Space(6));caption.MaxWidth=Math.Max(36,C.Width-168);}
                }else{row.Children.Add(cover);row.Children.Add(Space(9));}
                row.Children.Add(Row(caption,Space(12),compact,Space(9),battery,Space(7),glyph));
                var box=new Viewbox{Child=row,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(9,2,9,2)};
                content=box;
            }
            compact.HorizontalAlignment=HorizontalAlignment.Center;if(message!=null)compact.MaxWidth=256;
        }else{
            ContextMenu=null;
            var tabs=Row();
            string[] icons={"\uE8D6","\uECA5","\uE787","\uE8B7","\uE9E9","\uE9D9","\uE916","\uE73E"};
            string[] names={L("Müzik","Music"),L("Widget’lar","Widgets"),L("Takvim","Calendar"),L("Dosya rafı","Shelf"),L("Hızlı ayarlar","Quick settings"),L("Performans","Performance"),L("Odak","Focus"),L("Görevler","Tasks")};
            for(int i=C.Media?0:1;i<icons.Length;i++){
                int j=i;var tab=Glyph(icons[i],names[i],delegate{Open(j,pinned);},34,32);
                tab.Opacity=Page==i?1:.59;
                if(i==Page){tab.Background=mist;((TextBlock)tab.Content).Foreground=accent;}
                if(i==0&&Spotify.Visible)tab.Content=SpotifyMark(19);
                tabs.Children.Add(tab);
            }
            tabs.Children.Add(Space(10));
            tabs.Children.Add(Glyph("\uE71D",L("Başlat","Start"),delegate{Collapse();Core.Launch();},34,32));
            tabs.Children.Add(Glyph("\uE713",L("Ayarlar","Settings"),Core.OpenSettings,34,32));
            tabs.Children.Add(Glyph(pinned?"\uE77A":"\uE718",L("Sabitle / Bırak","Pin / Release"),delegate{pinned=!pinned;Rebuild();},34,32));
            tabs.Children.Add(Glyph("\uE70D",L("Daralt","Collapse"),Collapse,32,32));
            tabs.HorizontalAlignment=HorizontalAlignment.Center;
            UIElement part=Page==0?Player():Page==1?Tiles():Page==2?CalendarPage():Page==3?Shelf():Page==4?Quick():Page==5?Performance():Page==7?Agenda():FocusPanel();
            if(Page==0&&Spotify.Visible)part=Col(SpotifyTools(),Space(0,14),part);
            var header=new Viewbox{Child=tabs,StretchDirection=StretchDirection.DownOnly,Height=34};
            var page=Col(header,Space(0,8),part);
            page.HorizontalAlignment=HorizontalAlignment.Center;
            content=new Viewbox{Child=page,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(12,9,12,10)};
        }
        Body.Children.Add(content);
        if(restoreQuery&&spotifyField!=null){spotifyField.Focus();spotifyField.CaretIndex=Math.Min(query.Length,caret);}
        var element=(FrameworkElement)content;
        if(fade&&IsLoaded&&!C.Reduced){element.Opacity=.05;Animate(element,OpacityProperty,1,Expanded?270:170);}
        Tick();
    }
    public static Border Space(double w,double h=1){return new Border{Width=w,Height=h};}
    UIElement Player(){
        if(Music.Source==""){
            var intro=T(Spotify.Visible?L("Spotify’da müzik bul","Find music on Spotify"):L("Çalan bir şey yok","Nothing playing"),21,1,true);
            var hint=T(Spotify.Visible?L("Yukarıya bir şarkı yaz ve Enter’a bas.","Enter a song above and press Enter."):L("Bir oynatıcıda müzik veya video başlat.","Play music or video in a media app."),14,.72);
            var icon=TileIcon("\uE8D6",78,22);
            icon.Background=new LinearGradientBrush(ColorOf("#646B9DFF"),ColorOf("#5579EBDC"),45);
            return Col(Space(1,16),Row(Spotify.Visible?SpotifyMark(72):icon,Space(17),Col(intro,Space(1,7),hint)),Space(1,18),AudioRow());
        }
        var title=T(Music.Title,19,1,true);title.Width=188;title.ToolTip=Music.Title;
        var artist=T(string.IsNullOrEmpty(Music.Artist)?L("Medya oturumu","Media session"):Music.Artist,15,.92);artist.Width=188;
        if(C.Theme!=4)artist.Foreground=Music.Hue??accent;
        var lrc=Btn("LRC",L("Şarkı sözü dosyası","Load lyrics"),delegate{
            dialog=true;try{var d=new Microsoft.Win32.OpenFileDialog{Filter="LRC|*.lrc"};if(d.ShowDialog()==true)Music.Load(d.FileName);}finally{dialog=false;Schedule();}
        },42,25,true);
        var sessions=Row(lrc,Space(6));
        if(Spotify.Source(Music.Source)){var badge=T("Spotify",12,1,true);badge.Foreground=B(C.Theme==4?"#08732F":"#59E994");sessions.Children.Add(badge);sessions.Children.Add(Space(7));}
        if(Music.Count>1)sessions.Children.Add(Btn((Music.Index+1)+" / "+Music.Count,L("Sonraki oturum","Next session"),delegate{Music.Cycle();},52,25,true));
        var prev=Glyph("\uE892",L("Önceki","Previous"),delegate{Music.Control(-1);},38,42);prev.IsEnabled=Music.Prev;
        toggle=G("\uE768",25);
        var play=Btn(toggle,L("Oynat / Duraklat","Play / Pause"),delegate{Music.Control(0);},50,48,true);play.IsEnabled=Music.Toggle;
        if(Spotify.Source(Music.Source)){play.Background=B("#1ED760");toggle.Foreground=Brushes.Black;}
        var next=Glyph("\uE893",L("Sonraki","Next"),delegate{Music.Control(1);},38,42);next.IsEnabled=Music.Next;
        var row=Row(Art(Music.Cover,88,17),Space(15),Col(title,artist,Space(0,5),sessions),Space(20),prev,play,next);
        row.HorizontalAlignment=HorizontalAlignment.Center;
        elapsed=T("",12,.85,true);left=T("",12,.85,true);elapsed.Width=left.Width=104;left.TextAlignment=TextAlignment.Right;
        wave=new Wave{Width=454};lyric=T("",13,.95,true);lyric.Width=444;lyric.TextAlignment=TextAlignment.Center;
        var strip=Row(elapsed,AudioRow(),left);strip.HorizontalAlignment=HorizontalAlignment.Center;
        return Col(row,Space(0,5),lyric,wave,strip);
    }
    void VolumeIndicator(int n){
        if(volumeSymbol==null)return;
        string next=Dock.VolumeGlyph(n,Sound.Muted);
        if(volumeSymbol.Text!=next){volumeSymbol.Text=next;Dock.Pulse(volumeSymbol);}
        volumeSymbol.Foreground=Sound.Muted?B(C.Theme==4?"#AD3446":"#FFA1AF"):ink;
    }
    UIElement AudioRow(){
        int v=Sound.Change();
        volumeSymbol=G(Dock.VolumeGlyph(v,Sound.Muted),16);VolumeIndicator(v);
        var btn=Btn(volumeSymbol,L("Sesi kapat / aç","Mute / unmute"),delegate{
            int changed=Sound.Change(-1,false,true);VolumeIndicator(changed);Tick();
        },32,29);
        volume=new Slider{Maximum=100,Width=164,Value=Math.Max(0,v),IsEnabled=v>=0,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};
        volume.ValueChanged+=delegate{if(volume.IsMouseOver||volume.IsKeyboardFocused)VolumeIndicator(Sound.Change((int)volume.Value));};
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
    UIElement CalendarPage(){
        var monthTitle=T(month.ToString("MMMM yyyy",Core.Culture),18,1,true);monthTitle.Width=202;monthTitle.TextAlignment=TextAlignment.Center;
        var head=Row(Glyph("\uE76B",L("Önceki","Previous"),delegate{month=month.AddMonths(-1);Rebuild();}),monthTitle,Glyph("\uE76C",L("Sonraki","Next"),delegate{month=month.AddMonths(1);}),Glyph("\uE787",L("Bugün","Today"),delegate{month=DateTime.Today;Rebuild();}));
        var grid=new UniformGrid{Columns=7,Rows=7,Width=340,Height=224};
        var first=new DateTime(month.Year,month.Month,1);int n=((int)first.DayOfWeek+6)%7;
        for(int i=-7;i<42;i++){
            var d=first.AddDays(i-n);
            var cell=T(i<0?Core.Culture.DateTimeFormat.AbbreviatedDayNames[(i+8)%7]:d.Day.ToString(),13,i<0?.7:d.Month==month.Month?1:.35,d==DateTime.Today);
            cell.HorizontalAlignment=HorizontalAlignment.Center;
            var b=Tile(cell,44,30,12);b.Padding=new Thickness(0);b.Margin=new Thickness(0);b.Background=i>=0&&d==DateTime.Today?B("#6A25B9A7"):Brushes.Transparent;
            grid.Children.Add(b);
        }
        return Col(head,grid);
    }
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
    UIElement Quick(){
        now=T(Core.Clock,14,.9,true);now.Width=165;
        var top=Row(now,AudioRow(),Glyph("\uE720",L("Mikrofonu aç / kapat","Toggle microphone"),Core.Mic));
        var wrap=new WrapPanel{Width=432};
        string[] names={"Wi-Fi","Bluetooth",L("Ses çıkışı","Output"),L("Parlaklık","Brightness"),L("Gece ışığı","Night light"),L("Güç","Power"),L("Bildirimler","Notifications"),L("Pano","Clipboard"),L("Ekran alıntısı","Snipping Tool")};
        string[] pages={"network-wifi","bluetooth","sound","display","nightlight","powersleep","notifications","clipboard","snip"};
        string[] icons={"\uE701","\uE702","\uE767","\uE706","\uE708","\uE7E8","\uE7ED","\uE77F","\uE8C8"};
        for(int i=0;i<names.Length;i++){
            var page=pages[i];var b=Btn(Row(G(icons[i],15),Space(7),T(names[i],13)),names[i],delegate{Collapse();if(page=="clipboard"){Shell.Keys(91,86);return;}Shell.Run(page=="snip"?"ms-screenclip:":"ms-settings:"+page);},135,43,true);
            if(i==0)wireless=b;
            b.Margin=new Thickness(4);wrap.Children.Add(b);
        }
        return Col(top,Space(1,10),wrap);
    }
    UIElement Performance(){stats=Col();return stats;}
    UIElement FocusPanel(){
        timer=T("",35,1,true);timer.Width=157;
        var row=Row(timer,Btn("5 min","5 min",delegate{Deadline=DateTime.UtcNow.AddMinutes(5);Tick();},62,36,true),Space(5),Btn("25 min","25 min",delegate{Deadline=DateTime.UtcNow.AddMinutes(25);Tick();},68,36,true),Glyph("\uE71A",L("Durdur","Stop"),delegate{Deadline=null;Tick();}));
        var watch=T(Time(Watch.Elapsed.TotalSeconds),22);watch.Width=150;elapsed=watch;
        return Col(T(L("Odak süresi","Focus timer"),13,.67),row,Space(1,14),T(L("Kronometre","Stopwatch"),13,.67),Row(watch,Glyph("\uE768",L("Başlat","Start"),Watch.Start),Glyph("\uE769",L("Duraklat","Pause"),Watch.Stop),Glyph("\uE72C",L("Sıfırla","Reset"),Watch.Reset)));
    }
    public void Tick(){
        Alerts();
        if(Deadline.HasValue&&Deadline.Value<=DateTime.UtcNow){Deadline=null;System.Media.SystemSounds.Asterisk.Play();Toast(L("Süre doldu","Time is up"));}
        if(!Expanded){
            compact.Text=Core.Game?"CPU  "+Stats.Cpu+"      RAM  "+Stats.Ram+"      ↓ "+Stats.Down:message??Core.Clock;
            caption.Text=Deadline.HasValue?Remaining:Music.Title!=""?Music.Title:DateTime.Now.ToString("ddd d MMM",Core.Culture);
            battery.Text=C.NoBattery?"":Stats.Power;return;
        }
        if(now!=null)now.Text=message??Core.Clock;
        if(volume!=null&&!volume.IsMouseOver&&!volume.IsKeyboardFocused){int v=Sound.Change();if(v>=0)volume.Value=v;VolumeIndicator(v);}
        if(wireless!=null){
            bool connected=Stats.Connection==2;
            if(!object.Equals(wireless.Tag,connected)){
                wireless.Tag=connected;wireless.Background=connected?B("#6045BEB3"):mist;
                wireless.ToolTip=connected?L("Wi-Fi bağlı","Wi-Fi connected"):L("Wi-Fi ayarları","Wi-Fi settings");Dock.Pulse(wireless);
            }
        }
        if(wave!=null){
            toggle.Text=Music.Playing?"\uE769":"\uE768";
            elapsed.Text=Time(Music.Current);left.Text=Music.Duration>0?"−"+Time(Music.Duration-Music.Current):"";
            lyric.Text=Music.Line;lyric.Visibility=lyric.Text==""?Visibility.Collapsed:Visibility.Visible;wave.Update();
        }
        if(timer!=null){timer.Text=Remaining;elapsed.Text=Time(Watch.Elapsed.TotalSeconds);}
        if(stats!=null){
            stats.Children.Clear();
            stats.Children.Add(Row(Metric("CPU",Stats.Cpu),Metric("RAM",Stats.Ram),Metric(L("Disk","Disk"),Stats.Disk)));
            stats.Children.Add(Row(Metric("↓",Stats.Down),Metric("↑",Stats.Up),Metric(L("Pil","Battery"),Stats.Power==""?"—":Stats.Power)));
            stats.Children.Add(Widget.Chart(425,42));
        }
    }
    Border Metric(string title,string value){return Tile(Col(T(title,12,.68),T(value,18,1,true)),137,65,15);}
}
}
