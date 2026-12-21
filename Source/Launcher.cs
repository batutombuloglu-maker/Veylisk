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
    StackPanel list;
    Grid stage;
    ScrollViewer scroll;
    Button mode;
    TextBlock heading,hint;
    bool all;
    Entry[] results=new Entry[0];
    List<Entry> common=new List<Entry>();
    class Entry {
        public string Name,Path,Symbol,Color,Hint;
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
        Built(L("Görev Yön.","Task Manager"),sys+"Taskmgr.exe","\uE9D9","#1D8EB7");
        Built("Store","ms-windows-store:","\uE719","#4776D9");
        if(ShellImages.Load("ms-photos:")!=null)Built(L("Fotoğraflar","Photos"),"ms-photos:","\uE91B","#238C90");
        else Built(L("Resimler","Pictures"),"shell:My Pictures","\uE91B","#238C90",delegate{Shell.Run("explorer.exe","\"shell:My Pictures\"");});
        Built(L("Saat","Clock"),"ms-clock:","\uE917","#6351BC");
        Built("Liquid Island",Core.Binary,"\uE91B","#467CAF",Core.OpenSettings);
    }
    public Launcher():base("Start",false){
        var a=Core.Area;
        var d=Core.Bar.Box;
        double w=Math.Min(594,a.Width-42),h=Math.Min(579,a.Height-32);
        double bottom=C.Side==0&&!C.NoDock?Math.Min(a.Bottom,d.Top)-9:a.Bottom-14;
        h=Math.Min(h,bottom-a.Top-12);
        double x=C.Side==0?a.Left+(a.Width-w)*.5:C.Side==1?d.Right+12:d.Left-w-12;
        Place(Math.Max(a.Left+6,Math.Min(a.Right-w-6,x)),C.Side==0?bottom-h:a.Top+(a.Height-h)*.5,w,h);
        Density=235;Radius=27;CommonApps();
        search=Field("",455);search.Height=37;search.Background=Brushes.Transparent;search.Padding=new Thickness(0);
        search.TextChanged+=delegate{Refresh();};
        hint=T(L("Uygulama ve ayar ara","Search apps and settings"),14,.58);
        hint.IsHitTestVisible=false;
        var input=new Grid();input.Children.Add(hint);input.Children.Add(search);
        var glass=new Border{CornerRadius=new CornerRadius(21),Background=mist,BorderBrush=B("#469DAECC"),BorderThickness=new Thickness(1),
            Width=524,Height=43,Child=Row(Island.Space(16),G("\uE721",16),Island.Space(13),input)};
        glass.MouseLeftButtonDown+=delegate{search.Focus();};
        heading=T("",16,1,true);heading.Width=398;
        mode=Btn("",L("Görünümü değiştir","Change view"),delegate{all=search.Text.Trim().Length==0&&!all;search.Clear();Refresh();search.Focus();},112,31,true);
        var head=Row(heading,mode);head.HorizontalAlignment=HorizontalAlignment.Center;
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
        Closing+=delegate{closed=true;};
        Deactivated+=delegate{if(!busy&&!closed)Dispatcher.BeginInvoke(new Action(delegate{if(!closed&&!busy&&!IsActive)Close();}));};
        PreviewKeyDown+=delegate(object o,KeyEventArgs e){
            if(powerLayer!=null)return;
            if(e.Key==Key.F5){LoadApps(true);e.Handled=true;return;}
            if(e.Key==Key.Escape&&(all||search.Text.Length>0)){all=false;search.Clear();Refresh();e.Handled=true;return;}
            if(results.Length==0)return;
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
                trans.BeginAnimation(TranslateTransform.YProperty,new System.Windows.Media.Animation.DoubleAnimation(14,0,TimeSpan.FromMilliseconds(195)){EasingFunction=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut}});
                Body.Opacity=.12;Animate(Body,OpacityProperty,1,175);
            }
        };
    }
    protected override void Escape(){if(powerLayer!=null){HidePower();return;}if(search!=null&&(all||search.Text.Length>0)){all=false;search.Clear();Refresh();}else Close();}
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
        var tint=ColorOf(C.Theme==10?C.Custom:Tints[C.Theme]);
        card.Background=new SolidColorBrush(Color.FromArgb(255,tint.R,tint.G,tint.B));
        card.BorderBrush=B("#6395B8D1");card.BorderThickness=new Thickness(1);
        if(action<0){
            var title=T(L("Güç seçenekleri","Power options"),13,.74,true);title.Width=171;
            rows.Children.Add(Row(Island.Space(9),title,Glyph("\uE711",L("Kapat","Close"),HidePower,33,30)));
            foreach(int id in new[]{3,0,1,2}){
                int n=id;var text=T(names[n],14,1,true);text.Width=152;
                var glyph=G(glyphs[n],17);glyph.Foreground=n==2?B(C.Theme==4?"#AB3145":"#FF98A6"):accent;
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
        loading=true;Refresh();
        var before=AppCatalog.Items;
        await AppCatalog.Refresh(force);
        loading=false;
        if(!closed&&(before!=AppCatalog.Items||results.Length==0&&(all||search.Text.Length>0)))Refresh();
    }
    IEnumerable<Entry> Available(){
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var builtNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in common){
            var key=AppCatalog.PinKey(e.Path);
            seen.Add(key);builtNames.Add(e.Name);yield return e;
        }
        foreach(var item in AppCatalog.Items){
            if(!seen.Add(item.Key)&&builtNames.Contains(item.Name))continue;
            if(!AppCatalog.IsApp(item.Key)&&builtNames.Contains(item.Name))continue;
            if(!string.IsNullOrEmpty(item.Target)&&seen.Contains(item.Target)&&builtNames.Contains(item.Name))continue;
            yield return FileItem(item.Key);
        }
        foreach(var path in C.Pins)if(seen.Add(path))yield return FileItem(path);
    }
    void TogglePin(string key){
        double y=scroll==null?0:scroll.VerticalOffset;
        int old=selected;
        Core.Bar.Pin(key);Refresh();
        if(scroll!=null&&results.Length>0){selected=Math.Min(old,results.Length-1);Highlight();scroll.ScrollToVerticalOffset(y);}
        search.Focus();
    }
    void Run(Entry e){if(!closed)Close();e.Open();}
    void Highlight(){
        if(list==null)return;
        for(int j=0;j<list.Children.Count;j++)((Button)((StackPanel)list.Children[j]).Children[0]).Background=j==selected?mist:Brushes.Transparent;
        if(list.Children.Count>0)((FrameworkElement)list.Children[selected]).BringIntoView();
    }
    FrameworkElement ImageFor(Entry e,double size){
        var img=ShellImages.Load(e.Path);
        if(img!=null)return new Image{Width=size,Height=size,Source=img,Stretch=Stretch.Uniform};
        var glyph=G(e.Symbol??"\uE8A9",size*.56);glyph.Foreground=Brushes.White;
        var c=ColorOf(e.Color??"#516693");
        return new Border{CornerRadius=new CornerRadius(size*.26),Width=size,Height=size,Child=glyph,
            Background=new LinearGradientBrush(Color.FromRgb((byte)Math.Min(255,c.R+42),(byte)Math.Min(255,c.G+35),(byte)Math.Min(255,c.B+26)),c,80)};
    }
    void Attach(Button b,Entry e,bool home){
        var key=AppCatalog.PinKey(e.Path);
        bool pinned=AppCatalog.Existing(key)!=null;
        var dock=AppCatalog.CanPin(key)?Item(pinned?L("Çubuktan kaldır","Unpin from dock"):L("Çubuğa sabitle","Pin to dock"),delegate{TogglePin(key);}):null;
        var pin=e.Builtin?Item(C.StartHidden.Contains(e.Path)?L("Başlat'a ekle","Pin to Start"):L("Başlat'tan kaldır","Unpin from Start"),delegate{
            if(!C.StartHidden.Remove(e.Path))C.StartHidden.Add(e.Path);Core.Save();Refresh();
        }):null;
        if(pin!=null||dock!=null)b.ContextMenu=Menu(pin,dock);
    }
    void Home(){
        var tiles=new WrapPanel{Width=528,Height=178};
        var defaults=common.Where(e=>!C.StartHidden.Contains(e.Path)&&!C.Pins.Any(p=>AppCatalog.IsApp(p)&&string.Equals(p,AppCatalog.PinKey(e.Path),StringComparison.OrdinalIgnoreCase)));
        var pins=C.Pins.Where(p=>!common.Any(e=>string.Equals(e.Path,p,StringComparison.OrdinalIgnoreCase))).Select(FileItem).Concat(defaults);
        foreach(var e in pins.Take(12)){
            var label=T(e.Name,e.Name.Length>=13?11:12,1,false);label.Width=84;label.TextAlignment=TextAlignment.Center;
            var b=Btn(Col(ImageFor(e,34),Island.Space(1,8),label),e.Name,delegate{Run(e);},88,86);
            Attach(b,e,true);tiles.Children.Add(b);
        }
        var subtitle=T(L("Önerilen","Recommended"),16,1,true);subtitle.Width=506;
        var picks=new WrapPanel{Width=516,Height=126};
        var choices=new[]{
            new Entry{Name=L("Belgeler","Documents"),Hint=L("Kişisel klasör","Personal folder"),Path="shell:Personal",Symbol="\uE8A5",Color="#5283BD"},
            new Entry{Name=L("İndirilenler","Downloads"),Hint=L("Kişisel klasör","Personal folder"),Path="shell:Downloads",Symbol="\uE896",Color="#278A87"},
            new Entry{Name=L("Resimler","Pictures"),Hint=L("Kişisel klasör","Personal folder"),Path="shell:My Pictures",Symbol="\uE91B",Color="#795DBA"},
            new Entry{Name=L("Bu bilgisayar","This PC"),Hint=L("Cihazlar ve sürücüler","Devices and drives"),Path="shell:MyComputerFolder",Symbol="\uE770",Color="#46648F"}};
        foreach(var e in choices){
            var name=T(e.Name,14,1,true);name.Width=181;
            var info=T(e.Hint,12,.65);
            picks.Children.Add(Btn(Row(ImageFor(e,32),Island.Space(13),Col(name,info)),e.Name,delegate{Shell.Run("explorer.exe","\""+e.Path+"\"");if(!closed)Close();},258,59));
        }
        stage.Children.Add(Col(tiles,Island.Space(1,9),subtitle,Island.Space(1,9),picks));
    }
    internal string TestList(){
        if(!Core.Testing)return "";
        all=true;Refresh();
        int found=AppCatalog.Items.Count(i=>AppCatalog.IsApp(i.Key)&&results.Any(e=>string.Equals(e.Name,i.Name,StringComparison.OrdinalIgnoreCase)));
        int total=results.Length;
        if(total>0){selected=total-1;Highlight();}
        all=false;Refresh();
        return "All apps Windows names="+found+"/"+AppCatalog.Registered+" rows="+total;
    }
    internal bool TestPin(){
        if(!Core.Testing||results.Length!=1||list==null)return false;
        var row=(StackPanel)list.Children[0];
        if(row.Children.Count!=3)return false;
        ((Button)row.Children[2]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return true;
    }
    internal void EscapeTest(){HidePower();}
    public void SearchTest(string text){search.Text=text;search.CaretIndex=text.Length;}
    public int ResultCount {get{return results.Length;}}
    void Refresh(){
        if(closed)return;
        stage.Children.Clear();selected=0;results=new Entry[0];list=null;scroll=null;int version=++renderVersion;
        var q=search.Text.Trim();
        bool home=!all&&q.Length==0;
        hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        heading.Text=home?L("Sabitlenenler","Pinned"):q.Length>0?L("Arama sonuçları","Search results"):L("Tüm uygulamalar","All apps");
        mode.Content=home?L("Tümü   ›","All apps   ›"):L("‹   Geri","‹   Back");
        if(home){Home();return;}
        list=new StackPanel();
        scroll=Scroll(list);scroll.Width=510;scroll.Height=348;stage.Children.Add(scroll);
        results=Available().Where(e=>Match(e.Name,q))
          .OrderBy(e=>q.Length==0?0:string.Equals(e.Name,q,StringComparison.OrdinalIgnoreCase)?0:Match(e.Name.Substring(0,Math.Min(q.Length,e.Name.Length)),q)?1:2)
          .ThenBy(e=>e.Name,StringComparer.Create(Core.Culture,true)).ToArray();
        heading.Text+="  ·  "+results.Length;
        var icons=new List<Border>();
        foreach(var e in results){
            var label=T(e.Name,14);label.Width=299;label.TextTrimming=TextTrimming.CharacterEllipsis;
            var art=new Border{Width=26,Height=26};icons.Add(art);
            var b=Btn(Row(art,Island.Space(14),label),e.Name,delegate{Run(e);},360,43);
            Attach(b,e,false);
            var key=AppCatalog.PinKey(e.Path);
            var row=Row(b,Island.Space(8));
            if(AppCatalog.CanPin(key)){
                bool pinned=AppCatalog.Existing(key)!=null;
                string help=pinned?L("Çubuktan kaldır","Unpin from dock"):L("Çubuğa sabitle","Pin to dock");
                var glyph=G(pinned?"\uE73E":"\uE718",13);
                if(pinned)glyph.Foreground=accent;
                var tag=T(pinned?L("Sabitlendi","Pinned"):L("Sabitle","Pin"),12,1,true);
                var pin=Btn(Row(glyph,Island.Space(7),tag),help,delegate{TogglePin(key);},112,32,true);
                System.Windows.Automation.AutomationProperties.SetName(pin,help+" "+e.Name);
                if(pinned)pin.Background=B("#4051BFB9");
                row.Children.Add(pin);
            }
            list.Children.Add(row);
        }
        Action show=delegate{
            if(closed||version!=renderVersion||scroll==null)return;
            int i=Math.Max(0,(int)(scroll.VerticalOffset/43)-1);
            for(int j=i;j<Math.Min(i+11,results.Length);j++)
                if(icons[j].Child==null)icons[j].Child=ImageFor(results[j],24);
        };
        scroll.ScrollChanged+=delegate{show();};
        Highlight();scroll.ScrollToTop();
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,show);
        if(results.Length==0)list.Children.Add(T(loading?L("Uygulamalar yükleniyor…","Loading apps…"):L("Eşleşme yok. F5 ile listeyi yenile.","No matches. Refresh with F5."),15,.75));
    }
}
}
