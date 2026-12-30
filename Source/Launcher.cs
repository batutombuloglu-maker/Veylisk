using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace Liquid {
class Launcher:Surface {
    bool loading;
    int renderVersion;
    TextBox search;
    Canvas list;
    const int RowHeight=44;
    const int PageSize=12;
    int page;
    static readonly StringComparer Same=StringComparer.OrdinalIgnoreCase;
    readonly Dictionary<int,StackPanel> visible=new Dictionary<int,StackPanel>();
    Entry[] catalog;
    CatalogItem[] source;
    string[] dockKeys;
    readonly Dictionary<string,Entry> aliases=new Dictionary<string,Entry>(Same);
    Grid stage;
    ScrollViewer scroll;
    Button mode;
    TextBlock heading,hint;
    bool all;
    Entry[] results=new Entry[0];
    List<Entry> common=new List<Entry>();
    class Entry {
        public string Name,Path,Symbol,Color,AlternateNames;
        public Action Open;
        public bool Builtin;
    }
    int selected;
    bool busy,closed;
    Entry Built(string title,string path,string symbol,string color,Action action=null){
        var e=new Entry{Name=title,Path=path,Symbol=symbol,Color=color,Builtin=true,Open=action??delegate{Shell.Run(path);}};
        common.Add(e);return e;
    }
    Entry FileItem(string p){
        return new Entry{Path=p,Name=AppCatalog.Title(p),Open=delegate{AppCatalog.Open(p);}};
    }
    void CommonApps(){
        string sys=Environment.SystemDirectory+"\\";
        Built(L("Gezgin","Explorer"),System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\uE8B7","#FFBE45");
        Built(L("Ayarlar","Settings"),"ms-settings:","\uE713","#6798CA");
        Built(L("Not Defteri","Notepad"),sys+"notepad.exe","\uE70B","#1BA0CA");
        Built(L("Hesap Makinesi","Calculator"),sys+"calc.exe","\uE8EF","#3F799D");
        Built(L("Ekran Alıntısı","Snipping Tool"),"ms-screenclip:","\uE8C8","#B94875");
        Built("Paint","mspaint.exe","\uE790","#7461D5",delegate{if(ShellImages.Load("mspaint.exe")!=null)Shell.Run("explorer.exe",@"shell:AppsFolder\Microsoft.Paint_8wekyb3d8bbwe!App");else Shell.Run("mspaint.exe");});
        Built("PowerShell",sys+@"WindowsPowerShell\v1.0\powershell.exe","\uE756","#377DD0");
        Built(L("Görev Yöneticisi","Task Manager"),sys+"Taskmgr.exe","\uE9D9","#1D8EB7");
        Built("Store","ms-windows-store:","\uE719","#4776D9");
        if(!AppCatalog.Ready||AppCatalog.Photos||AppCatalog.Find(AppCatalog.PinKey("ms-photos:"))!=null)Built(L("Fotoğraflar","Photos"),"ms-photos:","\uE91B","#238C90");
        else Built(L("Resimler","Pictures"),"shell:My Pictures","\uE91B","#238C90",delegate{Shell.Run("explorer.exe","\"shell:My Pictures\"");});
        Built(L("Saat","Clock"),"ms-clock:","\uE917","#6351BC");
        Built("Veylisk",Core.Binary,"\uE91B","#467CAF",Core.OpenSettings);
    }
    // Keep just the first page ready. No active search, user input or results are retained.
    static Launcher ready;
    static bool standby;
    internal static bool Standby {get{return standby;}}
    internal static void CheckStandby(uint idle){
        bool next=idle>=60;
        if(next==standby)return;
        standby=next;
        if(next&&Core.Top!=null&&!Core.Top.Expanded&&C.Blur==0)Core.Top.Layout(false);
        if(next){InvalidateReady();ShellImages.Prune();ChatWindow.CancelWarm();}
        else if(!Core.Game&&!AlertHub.Locked)Schedule();
    }
    internal bool IsSearch {get;private set;}
    internal void BeginSearch(){
        IsSearch=true;all=true;page=0;Refresh();
        search.Focus();
    }
    static System.Windows.Threading.DispatcherTimer warm;
    string[] preparedPins;
    bool prepared,english;
    int theme;
    internal static void InvalidateReady(){
        if(warm!=null){warm.Stop();warm=null;}
        var old=ready;ready=null;
        if(old!=null)old.Close();
    }
    internal static void Schedule(){
        if(standby||Core.Quitting||Core.Start!=null||C.Native||!AppCatalog.Ready||warm!=null)return;
        warm=Later(420,delegate{
            warm=null;
            if(Core.Quitting||Core.Start!=null||C.Native||Core.Game||Core.Bar==null||AlertHub.Locked)return;
            if(ready!=null&&ready.Fresh())return;
            InvalidateReady();
            try{
                var menu=ready=new Launcher();
                menu.Refresh();
                menu.preparedPins=C.StartPins.ToArray();menu.prepared=true;
                new System.Windows.Interop.WindowInteropHelper(menu).EnsureHandle();
                menu.Frame.Measure(new Size(menu.Width,menu.Height));
                menu.Frame.Arrange(new Rect(0,0,menu.Width,menu.Height));
                // Queue the first virtualized viewport behind the pinned icons.
                if(!Core.Low&&!Stats.Saver){
                    foreach(var e in menu.catalog.OrderBy(x=>x.Name,StringComparer.Create(Core.Culture,true)).Take(11))
                        if(ShellImages.Cached(e.Path)==null)menu.EnqueueIcon(e.Path,null,24);
                }
            }catch(Exception ex){InvalidateReady();Core.Error(ex);}
        });
    }
    bool Fresh(){
        return !closed&&prepared&&english==C.English&&theme==Studio.Theme&&source==AppCatalog.Items&&
            dockKeys.SequenceEqual(C.Pins)&&C.StartPins!=null&&preparedPins.SequenceEqual(C.StartPins);
    }
    internal static Launcher Take(){
        if(ready==null||!ready.Fresh()){InvalidateReady();return new Launcher();}
        var menu=ready;ready=null;menu.PositionStart();return menu;
    }
    internal bool Prepared {get{return prepared;}}
    internal int IconsReady {get{return Pinned().Skip(page*PageSize).Take(PageSize).Count(e=>ShellImages.Cached(e.Path)!=null);}}
    void PositionStart(){
        var a=Core.Area;
        var d=Core.Bar.Box;
        double w=Math.Min(594,a.Width-42),h=Math.Min(579,a.Height-32);
        double bottom=C.Side==0&&!C.NoDock?Math.Min(a.Bottom,d.Top)-9:a.Bottom-14;
        h=Math.Min(h,bottom-a.Top-12);
        double x=C.Side==0?a.Left+(a.Width-w)*.5:C.Side==1?d.Right+12:d.Left-w-12;
        Place(Math.Max(a.Left+6,Math.Min(a.Right-w-6,x)),C.Side==0?bottom-h:a.Top+(a.Height-h)*.5,w,h);
    }
    public Launcher():base("Start",false){
        english=C.English;theme=Studio.Theme;
        PositionStart();Density=254;Radius=25;CommonApps();
        search=Field("",398);search.Height=31;search.MaxLength=160;search.Background=Brushes.Transparent;search.Padding=new Thickness(0);search.VerticalAlignment=VerticalAlignment.Center;
        search.TextChanged+=delegate{Refresh();};
        hint=T(L("Uygulama ve ayar ara","Search apps and settings"),14,.58);
        hint.IsHitTestVisible=false;hint.Margin=new Thickness(2,0,0,0);
        var input=new Grid{Height=35,Width=398};input.Children.Add(hint);input.Children.Add(search);
        var symbol=G("\uE721",16);symbol.Foreground=accent;
        var clear=Glyph("\uE711",L("Temizle","Clear"),delegate{search.Clear();search.Focus();},31,30);
        clear.Visibility=Visibility.Hidden;
        search.TextChanged+=delegate{clear.Visibility=search.Text.Length==0?Visibility.Hidden:Visibility.Visible;};
        var glass=new Border{CornerRadius=new CornerRadius(15),Background=Studio.Theme==4?mist:B("#4B0A1425"),BorderBrush=B("#5695BDD1"),BorderThickness=new Thickness(1),
            Width=524,Height=45,Child=Row(Island.Space(17),symbol,Island.Space(13),input,Island.Space(33),clear)};
        glass.MouseLeftButtonDown+=delegate{search.Focus();};
        heading=T("",16,1,true);heading.Width=352;
        var add=Glyph("\uE710",L("Dosyadan uygulama sabitle","Pin app from file"),AddFile,36,31);add.Background=mist;
        mode=Btn("",L("Görünümü değiştir","Change view"),delegate{all=search.Text.Trim().Length==0&&!all;if(search.Text.Length==0)Refresh();else search.Clear();search.Focus();},112,31,true);
        var head=Row(heading,add,Island.Space(9),mode);head.HorizontalAlignment=HorizontalAlignment.Center;
        stage=new Grid{Width=536,Height=350};
        var power=Glyph("\uE7E8",L("Güç","Power"),null,40,37);
        power.Click+=delegate{Dock.Pulse(power);PowerPanel(-1);};
        var avatar=TileIcon("\uE77B",32,16);
        var user=T(Core.Testing?L("Yerel hesap","Local account"):Environment.UserName,13,1,true);user.Width=281;
        var profile=Btn(Row(avatar,Island.Space(11),user),L("Hesap ayarları","Account settings"),delegate{OpenUri("ms-settings:yourinfo");},340,44);
        var foot=Row(profile,Glyph("\uE8B7",L("Gezgin","Explorer"),delegate{OpenUri("explorer.exe");},39),Glyph("\uE713","Windows",delegate{OpenUri("ms-settings:");},39),
          Glyph("\uE72E",L("Kilitle","Lock"),delegate{PowerPanel(3);},39),power);
        foot.HorizontalAlignment=HorizontalAlignment.Center;
        var line=new Border{Background=B("#3A8EACC7"),Height=1,Width=531};
        var col=Col(glass,Island.Space(1,19),head,Island.Space(1,10),stage,Island.Space(1,11),line,Island.Space(1,10),foot);
        Body.Children.Add(new Viewbox{Child=col,Margin=new Thickness(20,19,20,14),StretchDirection=StretchDirection.DownOnly});
        Closing+=delegate{closed=true;renderVersion++;lock(iconJobs)iconJobs.Clear();visible.Clear();stage.Children.Clear();};
        Deactivated+=delegate{if(!busy&&!closed)Dispatcher.BeginInvoke(new Action(delegate{if(!closed&&!busy&&!IsActive)Close();}));};
        PreviewKeyDown+=delegate(object o,KeyEventArgs e){
            if(closed||powerLayer!=null)return;
            if(e.Key==Key.F5){LoadApps(true);e.Handled=true;return;}
            if(e.Key==Key.Escape&&!e.Handled&&(all||search.Text.Length>0)){all=false;if(search.Text.Length==0)Refresh();else search.Clear();e.Handled=true;return;}
            if(results.Length==0){
                if(!all&&search.Text.Length==0&&(e.Key==Key.PageDown||e.Key==Key.PageUp)){
                    page=Math.Max(0,page+(e.Key==Key.PageDown?1:-1));Refresh();e.Handled=true;
                }
                return;
            }
            if(e.Key==Key.Enter&&search.IsKeyboardFocused){Run(results[selected]);e.Handled=true;}
            if(e.Key==Key.Up||e.Key==Key.Down){
                selected=Math.Max(0,Math.Min(results.Length-1,selected+(e.Key==Key.Down?1:-1)));
                Highlight();e.Handled=true;
            }
        };
        Loaded+=delegate{
            search.Focus();LoadApps();
            if(!C.Reduced){
                var trans=new TranslateTransform();Body.RenderTransform=trans;
                var intro=new System.Windows.Media.Animation.DoubleAnimation(6,0,Displays.Duration(125)){EasingFunction=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut}};
                System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(intro,Displays.MotionRate);
                trans.BeginAnimation(TranslateTransform.YProperty,intro);
                Body.Opacity=.72;Animate(Body,OpacityProperty,1,105);
            }
        };
    }
    protected override void Escape(){if(powerLayer!=null){HidePower();return;}if(IsSearch&&search.Text.Length==0){Close();return;}if(search!=null&&(all||search.Text.Length>0)){all=false;if(search.Text.Length==0)Refresh();else search.Clear();}else Close();}
    void OpenUri(string uri){Shell.Run(uri);if(!closed)Close();}
    Grid powerLayer;
    void HidePower(){
        if(powerLayer!=null)Body.Children.Remove(powerLayer);
        powerLayer=null;search.Focus();
    }
    internal void PowerPanel(int action){
        if(powerLayer!=null)Body.Children.Remove(powerLayer);
        string[] names={L("Uyku","Sleep"),L("Yeniden başlat","Restart"),L("Bilgisayarı kapat","Shut down"),L("Kilitle","Lock")};
        string[] glyphs={"\uE708","\uE777","\uE7E8","\uE72E"};
        var overlay=powerLayer=new Grid();
        var shade=new Border{CornerRadius=new CornerRadius(Radius),Background=B("#53030A14")};
        shade.MouseLeftButtonDown+=delegate{HidePower();};overlay.Children.Add(shade);
        var rows=Col();
        var card=Tile(rows,action<0?248:330,double.NaN,21);
        card.HorizontalAlignment=action<0?HorizontalAlignment.Right:HorizontalAlignment.Center;
        card.VerticalAlignment=action<0?VerticalAlignment.Bottom:VerticalAlignment.Center;
        card.Margin=action<0?new Thickness(0,0,24,72):new Thickness(0);
        card.Padding=new Thickness(12);
        var tint=ColorOf(Studio.Theme==10?C.Custom:Tints[Studio.Theme]);
        card.Background=new SolidColorBrush(Color.FromArgb(255,tint.R,tint.G,tint.B));
        card.BorderBrush=B("#6395B8D1");card.BorderThickness=new Thickness(1);
        if(action<0){
            var title=T(L("Güç seçenekleri","Power options"),13,.74,true);title.Width=171;
            rows.Children.Add(Row(Island.Space(9),title,Glyph("\uE711",L("Kapat","Close"),HidePower,33,30)));
            foreach(int id in new[]{3,0,1,2}){
                int n=id;var text=T(names[n],14,1,true);text.Width=152;
                var glyph=G(glyphs[n],17);glyph.Foreground=n==2?B(Studio.Theme==4?"#AB3145":"#FF98A6"):accent;
                rows.Children.Add(Btn(Row(glyph,Island.Space(14),text),names[n],delegate{PowerPanel(n);},215,42));
            }
        }else{
            var icon=TileIcon(glyphs[action],46,15);
            var name=T(names[action]+"?",18,1,true);name.Width=222;
            rows.Children.Add(Row(icon,Island.Space(12),name));
            if(action==1||action==2){
                var warning=T(L("Önce açık çalışmalarını kaydet.","Save your work before continuing."),13,.77);
                warning.Margin=new Thickness(5,13,0,0);rows.Children.Add(warning);
            }
            var yes=Btn(names[action],names[action],delegate{HidePower();Confirm(action);},164,40,true);
            yes.Background=B(action==1||action==2?"#738C374B":"#7451979F");
            rows.Children.Add(Island.Space(1,17));
            rows.Children.Add(Row(Btn(L("Vazgeç","Cancel"),L("Vazgeç","Cancel"),HidePower,121,40,true),Island.Space(9),yes));
        }
        overlay.Children.Add(card);Body.Children.Add(overlay);
        overlay.Focusable=true;overlay.Focus();card.Opacity=.08;Animate(card,OpacityProperty,1,165);
    }
    void Confirm(int i){
        if(Core.Testing)return;
        busy=true;
        try{
            if(i==3){Shell.LockWorkStation();return;}
            if(i!=0){WorkArea.Release();Recovery.Restore();}
            if(i==0)System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend,false,false);
            else Shell.Run(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),i==1?"/r /t 0":"/s /t 0");
        }finally{busy=false;}
    }
    public static bool Match(string s,string term){
        return CultureInfo.GetCultureInfo("tr-TR").CompareInfo.IndexOf(s,term,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0||s.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
    }
    async void LoadApps(bool force=false){
        loading=true;if(force||!prepared)Refresh();
        var before=AppCatalog.Items;
        await AppCatalog.Refresh(force);
        loading=false;
        if(!closed&&(before!=AppCatalog.Items||results.Length==0&&(all||search.Text.Length>0)))Refresh();
    }
    string StartKey(Entry e){
        // The same glyph can represent more than one application.
        if(!e.Builtin)return e.Path;
        if(e.Path==Core.Binary)return "builtin:veylisk";
        if(e.Path=="shell:My Pictures")return "builtin:ms-photos:";
        return "builtin:"+e.Path.Substring(e.Path.LastIndexOf('\\')+1).ToLowerInvariant();
    }
    void Index(){
        if(source==AppCatalog.Items&&dockKeys!=null&&dockKeys.SequenceEqual(C.Pins))return;
        source=AppCatalog.Items;dockKeys=C.Pins.ToArray();aliases.Clear();
        var apps=new List<Entry>();
        var names=new Dictionary<string,Entry>(Same);
        foreach(var e in common){
            aliases[StartKey(e)]=aliases[e.Path]=aliases[AppCatalog.PinKey(e.Path)]=e;
            e.AlternateNames=e.Path==Core.Binary?"":Path.GetFileNameWithoutExtension(e.Path);names[e.Name]=e;apps.Add(e);
        }
        foreach(var item in source){
            Entry e;
            if(!aliases.TryGetValue(item.Key,out e)&&
               (string.IsNullOrEmpty(item.Target)||!aliases.TryGetValue(item.Target,out e)||!e.Builtin)&&
               (!names.TryGetValue(item.Name,out e)||!e.Builtin)){
                e=new Entry{Name=item.Name,Path=item.Key,Open=delegate{AppCatalog.Open(item.Key);}};
                apps.Add(e);
            }
            if(e.Builtin&&!Same.Equals(e.Name,item.Name))e.AlternateNames+="\n"+item.Name;
            if(!string.IsNullOrWhiteSpace(item.Target)&&item.Target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
                e.AlternateNames+="\n"+item.Target.Substring(item.Target.LastIndexOf('\\')+1);
            aliases[item.Key]=e;
            if(!string.IsNullOrEmpty(item.Target)&&!aliases.ContainsKey(item.Target))aliases[item.Target]=e;
        }
        foreach(string path in C.Pins.Concat((C.StartPins??new List<string>()).Where(k=>!AppCatalog.IsApp(k)&&AppCatalog.CanPin(k))))if(!aliases.ContainsKey(path)){
            var e=FileItem(path);aliases[path]=e;apps.Add(e);
        }
        catalog=apps.ToArray();
        // Migrate the previous home layout once. Later dock edits cannot change Start.
        if(C.StartPins==null){
            C.StartPins=C.Pins.Select(p=>aliases[p]).Where(e=>!e.Builtin)
                .Concat(common.Where(e=>!C.StartHidden.Contains(e.Path)))
                .Select(StartKey).Distinct(Same).ToList();
            Core.Save();
        }
        var mapped=C.StartPins.Select(k=>aliases.ContainsKey(k)?StartKey(aliases[k]):k).Distinct(Same).ToList();
        if(!mapped.SequenceEqual(C.StartPins)){C.StartPins=mapped;Core.Save();}
    }
    bool OnStart(Entry e){return C.StartPins.Contains(StartKey(e),Same);}
    void AddFile(){
        busy=true;
        try{
            var picker=new Microsoft.Win32.OpenFileDialog{Title=L("Başlat’a sabitle","Pin to Start"),
                Filter=L("Uygulamalar","Applications")+" (*.exe, *.lnk)|*.exe;*.lnk",DereferenceLinks=false,CheckFileExists=true};
            if(picker.ShowDialog(this)!=true||closed)return;
            PinFile(picker.FileName);
        }catch(Exception ex){Core.Error(ex);}finally{busy=false;if(!closed)search.Focus();}
    }
    bool PinFile(string key){
        if(!AppCatalog.CanPin(key)||AppCatalog.IsApp(key)||key.Length>1024||!File.Exists(key)){
            Core.Toast(L("Yerel bir uygulama seç.","Select a local application."));return false;
        }
        Entry entry;
        if(!aliases.TryGetValue(key,out entry))entry=FileItem(key);
        if(!OnStart(entry))ToggleStart(entry);
        if(!OnStart(entry))return false;
        source=null;all=false;search.Clear();Index();
        page=Math.Max(0,Array.FindIndex(Pinned(),x=>Same.Equals(StartKey(x),StartKey(entry))))/PageSize;
        Refresh();return true;
    }
    void ToggleStart(Entry e){
        var id=StartKey(e);
        if(!e.Builtin&&!AppCatalog.IsApp(e.Path))source=null;
        if(OnStart(e))C.StartPins.RemoveAll(x=>Same.Equals(x,id));
        else{
            if(C.StartPins.Count>=512){Core.Toast(L("Başlat listesi dolu","Start is full"));return;}
            C.StartPins.Insert(0,id);page=0;
        }
        Core.Save();RefreshPins();
    }
    void TogglePin(string key){
        Core.Bar.Pin(key);RefreshPins();
    }
    void RefreshPins(){
        if(scroll==null)Refresh();
        else{
            list.Children.Clear();visible.Clear();ShowRows();
        }
        search.Focus();
    }
    void Run(Entry e){if(!closed)Close();e.Open();}
    void Highlight(){
        if(list==null)return;
        foreach(var pair in visible)((Button)pair.Value.Children[0]).Background=pair.Key==selected?mist:Brushes.Transparent;
        double top=selected*RowHeight;
        if(top<scroll.VerticalOffset)scroll.ScrollToVerticalOffset(top);
        else if(scroll.ViewportHeight>0&&top+RowHeight>scroll.VerticalOffset+scroll.ViewportHeight)
            scroll.ScrollToVerticalOffset(top+RowHeight-scroll.ViewportHeight);
    }
    // Resolve shell icons on a single short-lived STA. Discard obsolete rows as
    // the user types. Frozen bitmaps are the only WPF objects shared with the worker.
    readonly Queue<Action> iconJobs=new Queue<Action>();
    bool readingIcons;
    void EnqueueIcon(string path,Border slot,double size){
        int version=renderVersion;
        Action job=delegate{
            ImageSource icon=null;
            try{icon=ShellImages.Load(path,true);}catch(Exception ex){Core.Error(ex);}
            if(slot==null||icon==null||!icon.IsFrozen||Dispatcher.HasShutdownStarted)return;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(delegate{
                if(!closed&&version==renderVersion)
                    {slot.Background=null;slot.Child=new Image{Width=size,Height=size,Source=icon,Stretch=Stretch.Uniform};}
            }));
        };
        lock(iconJobs){
            // Skip rows scrolled out of view before the shell could supply an icon.
            while(iconJobs.Count>=28)iconJobs.Dequeue();
            iconJobs.Enqueue(job);
            if(readingIcons)return;
            readingIcons=true;
        }
        var thread=new System.Threading.Thread(new System.Threading.ThreadStart(delegate{
            while(true){
                Action next;
                lock(iconJobs){
                    if(iconJobs.Count==0){readingIcons=false;return;}
                    next=iconJobs.Dequeue();
                }
                next();
            }
        })){IsBackground=true,Name="Start icons"};
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
    }
    FrameworkElement ImageFor(Entry e,double size){
        var img=ShellImages.Cached(e.Path);
        if(img!=null)return new Image{Width=size,Height=size,Source=img,Stretch=Stretch.Uniform};
        var glyph=G(e.Symbol??"\uE8A9",size*.56);glyph.Foreground=Brushes.White;
        var c=ColorOf(e.Color??"#516693");
        var slot=new Border{CornerRadius=new CornerRadius(size*.26),Width=size,Height=size,Child=glyph,
            Background=new LinearGradientBrush(Color.FromRgb((byte)Math.Min(255,c.R+42),(byte)Math.Min(255,c.G+35),(byte)Math.Min(255,c.B+26)),c,80)};
        EnqueueIcon(e.Path,slot,size);
        return slot;
    }
    void Attach(Button b,Entry e){
        b.ContextMenu=new ContextMenu();
        b.ContextMenuOpening+=delegate{
            var key=AppCatalog.PinKey(e.Path);
            bool pinned=AppCatalog.Existing(key)!=null;
            var dock=AppCatalog.CanPin(key)?Item(pinned?L("Çubuktan kaldır","Unpin from dock"):L("Çubuğa sabitle","Pin to dock"),delegate{TogglePin(key);}):null;
            var pin=Item(OnStart(e)?L("Başlat’tan kaldır","Unpin from Start"):L("Başlat’a sabitle","Pin to Start"),delegate{ToggleStart(e);});
            b.ContextMenu=Menu(pin,dock);
        };
    }
    Entry[] Pinned(){
        return C.StartPins.Select(k=>aliases.ContainsKey(k)?aliases[k]:
            AppCatalog.CanPin(k)&&(!AppCatalog.IsApp(k)||AppCatalog.Ready)?FileItem(k):null)
            .Where(e=>e!=null).ToArray();
    }
    void Home(){
        var pins=Pinned();
        int pages=Math.Max(1,(pins.Length+PageSize-1)/PageSize);
        page=Math.Min(page,pages-1);
        var tiles=new WrapPanel{Width=528,Height=184};
        foreach(var e in pins.Skip(page*PageSize).Take(PageSize)){
            var label=T(e.Name,e.Name.Length>=14?11:12);label.Width=83;label.TextAlignment=TextAlignment.Center;
            var b=Btn(Col(ImageFor(e,36),Island.Space(1,8),label),e.Name,delegate{Run(e);},84,84);
            b.Margin=new Thickness(2,3,2,3);b.Background=B(Studio.Theme==4?"#0C072752":"#0AFFFFFF");
            Attach(b,e);tiles.Children.Add(b);
        }
        if(pins.Length==0){
            var guide=T(L("Tümü listesinden bir uygulama seçip Başlat’a sabitle.","Open All apps and select Start beside an app to pin it."),14,.83);
            guide.Margin=new Thickness(12,38,0,0);tiles.Children.Add(guide);
        }
        var subtitle=T(L("Hızlı erişim","Quick access"),16,1,true);subtitle.Width=506;
        var picks=new WrapPanel{Width=528,Height=116};
        var choices=new[]{
            new Entry{Name=L("Belgeler","Documents"),Path="shell:Personal",Symbol="\uE8A5",Color="#5283BD"},
            new Entry{Name=L("İndirilenler","Downloads"),Path="shell:Downloads",Symbol="\uE896",Color="#278A87"},
            new Entry{Name=L("Resimler","Pictures"),Path="shell:My Pictures",Symbol="\uE91B",Color="#795DBA"},
            new Entry{Name=L("Bu bilgisayar","This PC"),Path="shell:MyComputerFolder",Symbol="\uE770",Color="#46648F"}};
        foreach(var e in choices){
            var name=T(e.Name,13,1,true);name.Width=168;
            var arrow=G("\uE76C",10);arrow.Opacity=.6;
            var link=Btn(Row(ImageFor(e,26),Island.Space(12),name,arrow),e.Name,delegate{Shell.Run("explorer.exe","\""+e.Path+"\"");if(!closed)Close();},256,49,true);
            link.Margin=new Thickness(4);picks.Children.Add(link);
        }
        subtitle.Width=pages>1?390:506;
        var section=Row(subtitle);
        if(pages>1){
            var prev=Glyph("\uE76B",L("Önceki sayfa","Previous page"),delegate{page--;Refresh();},31,28);
            var next=Glyph("\uE76C",L("Sonraki sayfa","Next page"),delegate{page++;Refresh();},31,28);
            prev.IsEnabled=page>0;next.IsEnabled=page+1<pages;
            prev.Opacity=prev.IsEnabled?1:.34;next.Opacity=next.IsEnabled?1:.34;
            var counter=T((page+1)+" / "+pages,12,.86,true);counter.Width=52;counter.TextAlignment=TextAlignment.Center;
            section.Children.Add(prev);section.Children.Add(counter);section.Children.Add(next);
        }
        section.Height=30;section.HorizontalAlignment=HorizontalAlignment.Center;
        stage.Children.Add(Col(tiles,Island.Space(1,8),section,Island.Space(1,6),picks));
    }
    internal async Task<bool> TestStart(){
        if(!Core.Testing)return false;
        Index();
        var before=C.Pins.ToArray();
        var old=C.StartPins.ToArray();
        var app=catalog.FirstOrDefault(e=>!e.Builtin&&!OnStart(e)&&AppCatalog.IsApp(e.Path));
        if(app==null)return false;
        ToggleStart(app);
        bool saved=Core.Read(Core.Settings).StartPins.First()==app.Path&&C.Pins.SequenceEqual(before);
        bool extra=Pinned().Length>PageSize&&common.Select(StartKey).Distinct(Same).Count()==common.Count;
        page=1;Refresh();
        bool second=page==1;
        ToggleStart(app);
        bool removed=Core.Read(Core.Settings).StartPins.SequenceEqual(old);
        var file=Path.Combine(Core.Dir,"local-pin.exe");
        File.Copy(Core.Binary,file);
        if(!PinFile(file)||!Core.Read(Core.Settings).StartPins.Contains(file)||!catalog.Any(e=>e.Path==file))return false;
        ToggleStart(aliases[file]);
        if(!Core.Read(Core.Settings).StartPins.SequenceEqual(old)||catalog.Any(e=>e.Path==file))return false;
        Checks.LauncherLog("Manual Start pin persisted and removed=True");
        all=true;Refresh();await Task.Delay(100);
        bool allMapped=source.All(x=>aliases.ContainsKey(x.Key)&&results.Contains(aliases[x.Key]));
        bool bounded=visible.Count<=11&&results.Length>visible.Count;
        scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,-30){RoutedEvent=Mouse.PreviewMouseWheelEvent});
        await Task.Delay(320);
        bool precise=Math.Abs(scroll.VerticalOffset-5)<=1;
        double initial=scroll.VerticalOffset;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<12;i++)scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,-120){RoutedEvent=Mouse.PreviewMouseWheelEvent});
        double limit=32+timer.Elapsed.TotalSeconds*480;
        await Task.Delay(235);
        double stopped=scroll.VerticalOffset;
        await Task.Delay(120);
        Checks.LauncherLog("Touchpad burst DIP="+(stopped-initial)+" drift="+(scroll.VerticalOffset-stopped));
        precise&=stopped>initial&&stopped-initial<=limit+1&&Math.Abs(scroll.VerticalOffset-stopped)<=1;
        scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,30){RoutedEvent=Mouse.PreviewMouseWheelEvent});
        await Task.Delay(230);
        precise&=Math.Abs(scroll.VerticalOffset-stopped+5)<=1;
        scroll.ScrollToEnd();await Task.Delay(150);
        bool end=visible.Count<=11&&visible.ContainsKey(results.Length-1);
        bool unique=results.Count(e=>e.Name=="Task Manager"||e.Name=="Görev Yöneticisi"||e.Name=="Görev Yön.")==1;
        Checks.LauncherLog("Start persisted="+saved+" extra="+extra+" page="+second+" removed="+removed+
            " mapped="+allMapped+" bounded="+bounded+" precision="+precise+" end="+end+" unique="+unique+" rows="+results.Length);
        all=false;Refresh();
        return saved&&extra&&second&&removed&&allMapped&&bounded&&precise&&end&&unique;
    }
    internal double TextOffset(){
        var bounds=search.GetRectFromCharacterIndex(0);
        return bounds.IsEmpty?999:bounds.Y+bounds.Height/2-search.ActualHeight/2;
    }
    internal string TestList(){
        if(!Core.Testing)return "";
        all=true;Refresh();
        int found=AppCatalog.Items.Count(i=>AppCatalog.IsApp(i.Key)&&aliases.ContainsKey(i.Key)&&results.Contains(aliases[i.Key]));
        int total=results.Length;
        if(total>0){selected=total-1;Highlight();}
        all=false;Refresh();
        return "All apps Windows names="+found+"/"+AppCatalog.Registered+" rows="+total;
    }
    internal bool TestPin(string appKey){
        if(!Core.Testing||list==null)return false;
        int index=Array.FindIndex(results,e=>Same.Equals(appKey,e.Path));
        StackPanel row;
        if(!visible.TryGetValue(index,out row)||row.Children.Count!=5)return false;
        ((Button)row.Children[4]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return true;
    }
    internal void EscapeTest(){HidePower();}
    public void SearchTest(string text){search.Text=text;search.CaretIndex=text.Length;}
    public int ResultCount {get{return results.Length;}}
    void Refresh(){
        if(closed)return;
        lock(iconJobs)iconJobs.Clear();
        Index();visible.Clear();stage.Children.Clear();selected=0;results=new Entry[0];list=null;scroll=null;int version=++renderVersion;
        var q=search.Text.Trim();
        bool home=!all&&q.Length==0;
        hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        heading.Text=home?L("Sabitlenenler","Pinned"):q.Length>0?L("Arama sonuçları","Search results"):L("Tüm uygulamalar","All apps");
        mode.Content=home?L("Tümü   ›","All apps   ›"):L("‹   Geri","‹   Back");
        if(home){Home();return;}
        list=new Canvas{VerticalAlignment=VerticalAlignment.Top,Width=494,Background=Brushes.Transparent};
        scroll=Scroll(list);scroll.Width=510;scroll.Height=348;stage.Children.Add(scroll);
        results=catalog.Where(e=>Match(e.Name,q)||e.AlternateNames!=null&&Match(e.AlternateNames,q)||q.Length>=2&&!e.Builtin&&!AppCatalog.IsApp(e.Path)&&Match(Path.GetFileNameWithoutExtension(e.Path),q))
          .OrderBy(e=>q.Length==0?0:string.Equals(e.Name,q,StringComparison.OrdinalIgnoreCase)?0:Match(e.Name.Substring(0,Math.Min(q.Length,e.Name.Length)),q)?1:2)
          .ThenBy(e=>e.Name,StringComparer.Create(Core.Culture,true)).ToArray();
        heading.Text+="  ·  "+results.Length;
        list.Height=Math.Max(348,results.Length*RowHeight);
        if(results.Length==0){
            var empty=T(loading?L("Uygulamalar yükleniyor…","Loading apps…"):L("Sonuç bulunamadı. Listeyi yenilemek için F5’e bas.","No results. Press F5 to refresh the list."),14,.85);
            Canvas.SetTop(empty,12);list.Children.Add(empty);
        }
        scroll.ScrollChanged+=delegate{if(version==renderVersion)ShowRows();};
        ShowRows();
    }
    Button PinButton(Entry e,bool start){
        string key=AppCatalog.PinKey(e.Path);
        bool active=start?OnStart(e):AppCatalog.Existing(key)!=null;
        string help=start?(active?L("Başlat’tan kaldır","Unpin from Start"):L("Başlat’a sabitle","Pin to Start")):
            (active?L("Çubuktan kaldır","Unpin from dock"):L("Çubuğa sabitle","Pin to dock"));
        var glyph=G(active?"\uE73E":"\uE718",13);
        if(active)glyph.Foreground=accent;
        var label=T(start?L("Başlat","Start"):L("Çubuk","Dock"),12,1,true);
        var btn=Btn(Row(glyph,Island.Space(6),label),help,delegate{if(start)ToggleStart(e);else TogglePin(key);},87,31,true);
        System.Windows.Automation.AutomationProperties.SetName(btn,help+" "+e.Name);
        if(active)btn.Background=B("#4C399F9C");
        return btn;
    }
    void ShowRows(){
        if(scroll==null||closed||results.Length==0)return;
        int first=Math.Max(0,(int)(scroll.VerticalOffset/RowHeight)-1);
        int last=Math.Min(first+11,results.Length);
        foreach(var j in visible.Keys.Where(k=>k<first||k>=last).ToArray()){
            list.Children.Remove(visible[j]);visible.Remove(j);
        }
        for(int j=first;j<last;j++){
            if(visible.ContainsKey(j))continue;
            var e=results[j];
            var label=T(e.Name,14);label.Width=245;
            var art=new Border{Width=26,Height=26,Child=ImageFor(e,24)};
            var b=Btn(Row(art,Island.Space(12),label),e.Name,delegate{Run(e);},298,RowHeight);
            if(j==selected)b.Background=mist;
            Attach(b,e);
            var row=Row(b,Island.Space(8),PinButton(e,true));
            if(AppCatalog.CanPin(AppCatalog.PinKey(e.Path))){row.Children.Add(Island.Space(6));row.Children.Add(PinButton(e,false));}
            Canvas.SetTop(row,j*RowHeight);visible.Add(j,row);list.Children.Add(row);
        }
    }
}
}
