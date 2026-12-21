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
    static string[] apps;
    static Task<string[]> loading;
    TextBox search;
    StackPanel list;
    WrapPanel pins;
    ScrollViewer scroll;
    string[] results=new string[0];
    int selected;
    bool busy,closed;
    public Launcher():base("Start",false){
        var area=Core.Area;
        double w=Math.Min(492,area.Width-126),h=Math.Min(558,area.Height-102);
        double x=C.Side==0?area.Left+(area.Width-w)/2:C.Side==1?Core.Bar.Left+Core.Bar.Width+9:Core.Bar.Left-w-9;
        Place(x,C.Side==0?Core.Bar.Top-h-10:area.Top+(area.Height-h)/2,w,h);
        Density=221;
        search=Field("",379);search.Height=38;
        search.TextChanged+=delegate{Refresh();};
        var header=Row(G("\uE721"),Island.Space(10),search,Glyph("\uE711",L("Kapat","Close"),Close));
        pins=new WrapPanel{Width=438};
        list=new StackPanel();scroll=Scroll(list);scroll.Width=440;scroll.Height=268;
        var label=T(L("Uygulamalar","Apps"),17,1,true);label.Width=224;
        var power=Glyph("\uE7E8",L("Güç","Power"),null);
        power.ContextMenu=Menu(Item(L("Kilitle","Lock"),delegate{Shell.LockWorkStation();}),
            Item(L("Uyku","Sleep"),delegate{Confirm(0);}),Item(L("Yeniden başlat","Restart"),delegate{Confirm(1);}),Item(L("Bilgisayarı kapat","Shut down"),delegate{Confirm(2);}));
        power.Click+=delegate{power.ContextMenu.IsOpen=true;};
        var foot=Row(label,Glyph("\uE8B7",L("Gezgin","Explorer"),delegate{Shell.Run("explorer.exe");Close();}),Glyph("\uE713","Windows",delegate{Shell.Run("ms-settings:");Close();}),Glyph("\uE91B","Liquid Island",delegate{Core.OpenSettings();}),power);
        var hint=T(L("Uygulama ara   ·   ↑ ↓   Enter   ·   Sağ tıkla ve sabitle","Search apps   ·   ↑ ↓   Enter   ·   Right-click to pin"),12,.68);
        var col=Col(header,Island.Space(1,9),hint,Island.Space(1,12),pins,Island.Space(1,8),scroll,Island.Space(1,11),foot);
        Body.Children.Add(new Viewbox{Child=col,Margin=new Thickness(21),StretchDirection=StretchDirection.DownOnly});
        Closing+=delegate{closed=true;};
        Deactivated+=delegate{if(!busy&&!closed)Dispatcher.BeginInvoke(new Action(delegate{if(!closed&&!busy&&!IsActive)Close();}));};
        PreviewKeyDown+=delegate(object o,KeyEventArgs e){
            if(results.Length==0)return;
            if(e.Key==Key.Enter){Run(results[selected]);e.Handled=true;}
            if(e.Key==Key.Up||e.Key==Key.Down){
                selected=Math.Max(0,Math.Min(results.Length-1,selected+(e.Key==Key.Down?1:-1)));
                Highlight();e.Handled=true;
            }
        };
        Loaded+=delegate{search.Focus();LoadApps();};
    }
    void Confirm(int i){
        busy=true;
        try{
            var name=i==0?L("Uyku","Sleep"):i==1?L("Yeniden başlat","Restart"):L("Bilgisayarı kapat","Shut down");
            if(MessageBox.Show(name+"?","Liquid Island",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            Recovery.Restore();
            if(i==0)System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend,false,false);
            else Shell.Run(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),i==1?"/r /t 0":"/s /t 0");
        }finally{busy=false;}
    }
    public static bool Match(string s,string term){
        return CultureInfo.GetCultureInfo("tr-TR").CompareInfo.IndexOf(s,term,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0||s.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;
    }
    static void Collect(string dir,List<string> paths){
        try{
            if(!Shell.Local(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return;
            paths.AddRange(Directory.GetFiles(dir,"*.lnk"));foreach(var child in Directory.GetDirectories(dir))Collect(child,paths);
        }catch{}
    }
    async void LoadApps(){
        Refresh();
        if(apps==null){
            if(loading==null)loading=Task.Run(delegate{
                var paths=new List<string>();
                Collect(Environment.GetFolderPath(Environment.SpecialFolder.Programs),paths);
                Collect(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),paths);
                return paths.Distinct().OrderBy(s=>Path.GetFileNameWithoutExtension(s),StringComparer.Create(Core.Culture,true)).ToArray();
            });
            apps=await loading;if(!closed)Refresh();
        }
    }
    void Run(string p){if(Shell.Local(p))Shell.Run(p);if(!closed)Close();}
    void Highlight(){
        for(int j=0;j<list.Children.Count;j++)((Button)list.Children[j]).Background=j==selected?mist:Brushes.Transparent;
        if(list.Children.Count>0)((Button)list.Children[selected]).BringIntoView();
    }
    void Refresh(){
        pins.Children.Clear();list.Children.Clear();selected=0;
        foreach(string file in C.Pins.Take(7)){
            var p=file;var button=Btn(Art(Shell.Icon(p),32),Path.GetFileNameWithoutExtension(p),delegate{Run(p);},54,49,true);
            button.Margin=new Thickness(4);button.ContextMenu=Menu(Item(L("Kaldır","Unpin"),delegate{Core.Bar.Pin(p);Refresh();}));pins.Children.Add(button);
        }
        var q=search.Text.Trim();
        results=(apps??new string[0]).Where(s=>Match(Path.GetFileNameWithoutExtension(s),q)).ToArray();
        foreach(string file in results){
            var p=file;var name=Path.GetFileNameWithoutExtension(p);
            var t=T(name);t.Width=355;
            var b=Btn(Row(G("\uE8A9",16),Island.Space(12),t),name,delegate{Run(p);},412,36);
            bool has=C.Pins.Contains(p,StringComparer.OrdinalIgnoreCase);
            b.ContextMenu=Menu(Item(has?L("Kaldır","Unpin"):L("Sabitle","Pin"),delegate{Core.Bar.Pin(p);Refresh();}));list.Children.Add(b);
        }
        Highlight();scroll.ScrollToTop();
        if(results.Length==0)list.Children.Add(T(apps==null?L("Yükleniyor…","Loading…"):L("Eşleşme yok","No matches"),15,.75));
    }
}
}
