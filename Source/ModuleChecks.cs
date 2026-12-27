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
        Verify("Module defaults",!x.GameLight&&!x.GameStats&&!x.GameSummary&&!x.GameQuiet&&!x.PhoneBattery&&!x.PhoneCalls&&!x.StartWatch&&!x.DailyReport&&!x.Translate&&!x.Progress&&!x.Badges&&!x.Wallpaper&&!x.AutoTheme);
        x.Motion=9;x.Speed=0;x.PhoneKey="invalid";x.Validate();
        Verify("Invalid module settings clamped",x.Motion==2&&x.Speed==50&&x.PhoneKey=="");
        x.Motion=0;x.Speed=100;
        decimal v;
        Verify("Expression order and local comma",Arithmetic.Try("(48 + 12) × 1,2",out v)&&v==72m);
        Verify("Negative and percent",Arithmetic.Try("-2+10% * 3",out v)&&v==-1.7m);
        Verify("Invalid arithmetic",!Arithmetic.Try("3/0",out v)&&!Arithmetic.Try("1 2",out v)&&!Arithmetic.Try("((1)",out v)&&!Arithmetic.Try("run()",out v));
        Verify("Temperature conversion",Units.Convert(32,2,1,0)==0m&&Units.Convert(100,2,0,2)==373.15m);
        Verify("Length and mass",Units.Convert(1,0,1,0)==1000m&&Units.Convert(1,1,0,1)==1000m);
        string day;
        using(var xml=new MemoryStream(Encoding.UTF8.GetBytes("<x><Cube time='2026-12-22'><Cube currency='TRY' rate='42.5'/></Cube></x>"))){
            var rates=Units.Parse(xml,out day);
            Verify("Rates fixture",rates["EUR"]==1&&rates["TRY"]==42.5m&&day=="2026-12-22");
        }
        bool blocked=false;
        try{using(var xml=new MemoryStream(Encoding.UTF8.GetBytes("<!DOCTYPE x><x/>")))Units.Parse(xml,out day);}catch(System.Xml.XmlException){blocked=true;}
        Verify("Rates reject DTD",blocked);
        Verify("Only active sensor records",Protection.Active(123L,0L)&&!Protection.Active(0L,0L)&&!Protection.Active(120L,180L)&&!Protection.Active(1L,null));
        Verify("Device fingerprint only",Protection.Fingerprint("test").Length==64&&Protection.Fingerprint("test")!=Protection.Fingerprint("test2"));
        Verify("Defender local path only",!Protection.SafeFile(@"\\server\file")&&!Protection.SafeFile("bad\"file"));
        Verify("No date badge",Dock.CountPrefix("(2026) Notes")==0);
        Verify("Badge prefixes",Dock.CountPrefix("(23) Demo")==23&&Dock.CountPrefix("[7] Mail")==7&&Dock.CountPrefix("Mail 2027")==0&&Dock.CountPrefix("(20264)")==0);
        Verify("Download state",Transfers.Progress(-1,0)==null&&Transfers.Progress(20,40)=="50%"&&Transfers.Progress(80,40)=="99%"&&Transfers.Partial("one.PART")&&!Transfers.Partial("two.exe"));
        Verify("Wallpaper contrast",Studio.Tint(new byte[]{255,255,255,255})=="#4F5157"&&Studio.Tint(new byte[0])==null);
        Verify("Day switch",!Studio.IsDay(6)&&Studio.IsDay(7)&&Studio.IsDay(18)&&!Studio.IsDay(19));
        var normal=Studio.Duration(160);x.Speed=170;Verify("Motion timing",Studio.Duration(160)<normal&&Displays.Duration(160)==normal);x.Speed=100;
        Verify("Skip browser and chat windows",!Sessions.Eligible("ChatGPT")&&!Sessions.Eligible("chrome")&&Sessions.Eligible("sample_game"));
        string[] frames={"game,42,10","game,42,10","other,20,20","game,42,10"};
        Verify("FPS by PID",Sessions.Fps("Application,ProcessID,MsBetweenPresents",frames,42)==100&&Sessions.Fps("Application,ProcessID,FrameTime",frames,20)==-1);
        var r=new DailyRow();r.Add(40,52,72,true);r.Add(20,48,65,false);
        Verify("Daily aggregates",r.Count==2&&r.Games==1&&r.Cpu==30&&r.Ram==50&&r.PeakMB==72);
        var bounds=Core.Monitor.Bounds;var point=new Point(bounds.Left+bounds.Width/2,bounds.Top);
        Verify("Top edge only",EdgeAccess.TopEdge(bounds,point,0)&&!EdgeAccess.TopEdge(bounds,new Point(bounds.Left,bounds.Top),0));
        var copy=new System.Web.Script.Serialization.JavaScriptSerializer();
        var restored=copy.Deserialize<Config>(copy.Serialize(new Config{Extras=new Modules{Speed=145,PhoneCalls=true,Motion=1}}));
        restored.Validate();
        Verify("Module preferences persist",restored.Extras.Speed==145&&restored.Extras.Motion==1&&restored.Extras.PhoneCalls&&!restored.Extras.DailyReport);
        var old=copy.Deserialize<Config>("{\"Extras\":null}");old.Validate();Verify("Old profile defaults",old.Extras.Speed==100&&!old.Extras.StartWatch);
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
        try{
            string words=await Task.Run(async delegate{
                using(var bitmap=new Bitmap(460,94))using(var ctx=Graphics.FromImage(bitmap))using(var font=new Font("Arial",34)){
                    ctx.Clear(Color.White);ctx.DrawString("TEST 1234",font,Brushes.Black,12,12);
                    return await RegionReader.Recognize(bitmap);
                }
            });
            Log("OCR fixture recognized="+words.Contains("1234"));
        }catch(Exception ex){Log("OCR unavailable "+ex.GetType().Name);}
        x.Badges=true;Core.Bar.Build();Core.Bar.Tick();
        var center=new Center();
        try{
            center.Navigate(0);center.Show();
            for(int i=0;i<5;i++){
                center.Navigate(i);await Task.Delay(110);Render(center,"tools-"+i);
                Verify("Hub layout "+i,center.Body.Children.Count==1&&center.Frame.ActualWidth>300);
            }
            bool lang=c.English;
            try{
                c.English=false;
                var turkish=new Center();
                try{turkish.Navigate(0);turkish.Show();await Task.Delay(140);Render(turkish,"tools-tr");}
                finally{turkish.Close();}
            }finally{c.English=lang;}
        }finally{center.Close();}
        var pref=new Preferences();
        try{
            pref.Select(9);pref.Show();await Task.Delay(160);Render(pref,"tools-settings");
            pref.Select(0);await Task.Delay(160);Render(pref,"tools-themes");
        }finally{pref.Close();}
        c.Extras=before;Core.Bar.Build();
    }
}
}
