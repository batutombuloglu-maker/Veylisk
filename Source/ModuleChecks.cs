using System;
using System.IO;
using System.Threading.Tasks;
using System.Drawing;
using System.Text;
using System.Linq;
namespace Liquid {
static partial class Checks {
    static async Task ModuleChecks(){
        var c=Core.C;var before=c.Extras;var x=new Modules();c.Extras=x;
        Verify("Tools hub removed",typeof(Core).Assembly.GetType("Liquid.Center")==null&&typeof(Core).Assembly.GetType("Liquid.RegionReader")==null);
        Verify("Dock options default off",!x.Progress&&!x.Badges);
        x.Speed=10;x.Motion=9;x.Validate();
        Verify("Animation limits",x.Speed==50&&x.Motion==2);x.Speed=100;x.Motion=0;
        Verify("No date badge",Dock.CountPrefix("(2026) Notes")==0);
        Verify("Badge prefixes",Dock.CountPrefix("(23) Demo")==23&&Dock.CountPrefix("[7] Mail")==7&&Dock.CountPrefix("Mail 2027")==0&&Dock.CountPrefix("(20264)")==0);
        Verify("Download state",Transfers.Progress(-1,0)==null&&Transfers.Progress(20,40)=="50%"&&Transfers.Progress(80,40)=="99%"&&Transfers.Partial("one.PART")&&!Transfers.Partial("two.exe"));
        Verify("Wallpaper contrast",Studio.Tint(new byte[]{255,255,255,255})=="#4F5157"&&Studio.Tint(new byte[0])==null);
        Verify("Day switch",!Studio.IsDay(6)&&Studio.IsDay(7)&&Studio.IsDay(18)&&!Studio.IsDay(19));
        var normal=Studio.Duration(160);x.Speed=170;Verify("Motion timing",Studio.Duration(160)<normal&&Displays.Duration(160)==normal);x.Speed=100;
        var bounds=Core.Monitor.Bounds;var point=new Point(bounds.Left+bounds.Width/2,bounds.Top);
        Verify("Top edge only",EdgeAccess.TopEdge(bounds,point,0)&&!EdgeAccess.TopEdge(bounds,new Point(bounds.Left,bounds.Top),0));
        var copy=new System.Web.Script.Serialization.JavaScriptSerializer();
        var legacy=copy.Deserialize<Config>("{\"Extras\":{\"PhoneCalls\":true,\"GameStats\":true,\"DailyReport\":true,\"Wallpaper\":true,\"Progress\":true}}");
        legacy.Validate();
        Verify("Retired options dropped on save",legacy.Extras.Wallpaper&&legacy.Extras.Progress&&!copy.Serialize(legacy).Contains("PhoneCalls"));
        var restored=copy.Deserialize<Config>(copy.Serialize(new Config{Extras=new Modules{Speed=145,Progress=true,Motion=1}}));
        restored.Validate();
        Verify("Module preferences persist",restored.Extras.Speed==145&&restored.Extras.Motion==1&&restored.Extras.Progress);
        var old=copy.Deserialize<Config>("{\"Extras\":null}");old.Validate();Verify("Old profile defaults",old.Extras.Speed==100);
        Verify("Windowed chat stays accessible",Shell.IsChatShell("CHATGPT.exe")&&Shell.IsChatShell("Codex.exe")&&!Shell.IsChatShell("chrome.exe"));
        var desk=new Rectangle(0,0,1920,1080);
        Verify("Overhanging window is not fullscreen",!Shell.Covers(desk,new Shell.Box{L=320,T=135,R=1380,B=1215},0x14C70000,false));
        bool was=c.AutoHide;c.AutoHide=true;Core.SetGame(true);
        c.GameEdge=false;EdgeAccess.Reset();EdgeAccess.Poll(point);await Task.Delay(325);EdgeAccess.Poll(point);
        Verify("Top edge respects disabled fullscreen gesture",!Core.Top.Expanded);
        c.GameEdge=true;EdgeAccess.Reset();EdgeAccess.Poll(point);await Task.Delay(325);EdgeAccess.Poll(point);
        Verify("Upper edge opens over fullscreen",Core.Top.Expanded&&Core.Top.IsVisible);
        Core.Top.Collapse();Core.SetGame(false);EdgeAccess.Recall();
        Verify("Recall both bars without minimize",Core.Top.IsVisible&&Core.Top.Expanded&&Core.Bar.IsVisible&&Core.Bar.Raised);
        Core.Top.Collapse();
        EdgeAccess.Reset();EdgeAccess.Poll(point);await Task.Delay(320);EdgeAccess.Poll(point);
        Verify("Upper edge in a normal app",Core.Top.Expanded&&Core.Top.IsVisible);
        Core.Top.Collapse();EdgeAccess.Reset();c.AutoHide=was;Core.ApplyIdle(0);
        x.Badges=true;Core.Bar.Build();Core.Bar.Tick();
        var pref=new Preferences();
        try{
            pref.Select(2);pref.Show();await Task.Delay(160);Render(pref,"dock-options");
            pref.Select(0);await Task.Delay(160);Render(pref,"appearance");
        }finally{pref.Close();}
        c.Extras=before;Core.Bar.Build();
    }
}
}
