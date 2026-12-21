using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Liquid {
static class Checks {
    static void Log(string line){File.AppendAllText(Path.Combine(Core.Dir,"results.txt"),line+Environment.NewLine);}
    static void Render(Surface w,string name){
        w.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth),(int)Math.Ceiling(w.ActualHeight),96,96,PixelFormats.Pbgra32);
        bmp.Render((FrameworkElement)w.Content);
        using(var f=File.Create(Path.Combine(Core.Dir,name+".png"))){
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));enc.Save(f);
        }
    }
    public static void Fixture(){
        var win=new Window{Width=336,Height=192,WindowStartupLocation=WindowStartupLocation.CenterScreen,Title="Liquid Island • API check",Content="Liquid Island     /     Window test",FontSize=16};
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
            if(window==null)return;
            var preview=new Surface("Test",true){Width=280,Height=180,Left=40,Top=90,AllowsTransparency=false,Background=Brushes.Black};
            preview.Show();await Task.Delay(250);
            var token=Shell.Thumb(preview.Handle,h,10,10,241,131);
            Log("DWM API "+(token!=IntPtr.Zero));await Task.Delay(420);
            if(token!=IntPtr.Zero)Shell.DwmUnregisterThumbnail(token);
            preview.Close();
            if(!Shell.IsIconic(h)&&Shell.GetForegroundWindow()==h){Shell.Switch(h,true);await Task.Delay(580);Log("Minimized "+Shell.IsIconic(h));}
            Shell.Switch(h,false);await Task.Delay(640);
            Log("Restored "+!Shell.IsIconic(h)+" foreground "+(Shell.GetForegroundWindow()==h));
            if(Shell.GetForegroundWindow()==h){Shell.Switch(h,true);await Task.Delay(530);Log("Minimize via toggle "+Shell.IsIconic(h));}
            Shell.Close(h);await Task.Delay(540);Log("Closed "+proc.HasExited);
        }
    }
    public static async void Run(){
        try{
            File.WriteAllText(Path.Combine(Core.Dir,"results.txt"),"");
            Log("OS "+Environment.OSVersion.Version+" x64 "+Environment.Is64BitProcess+" scale "+Surface.Scale);
            await Task.Delay(2650);
            Log("Windows "+Shell.Windows().Count+" Audio endpoint "+(Sound.Change()>=0)+" sessions "+Music.Count+" has metadata "+(Music.Title!="")+" art "+(Music.Cover!=null));
            Log("CPU "+Stats.Cpu+" RAM "+Stats.Ram+" Disk "+Stats.Disk+" Battery "+Stats.Power);
            Log("Turkish "+(Launcher.Match("İstanbul","istanbul")&&Launcher.Match("Işık","ışık")));
            Log("Composition call "+Core.Top.Composed+" low "+Core.Low);
            var proc=Process.GetCurrentProcess();
            var cpu=proc.TotalProcessorTime;var sw=Stopwatch.StartNew();
            long initial=proc.WorkingSet64;
            await Task.Delay(30000);proc.Refresh();
            Log("Idle seconds "+sw.Elapsed.TotalSeconds.ToString("0.0")+" Logical "+Environment.ProcessorCount+" TotalCPUms "+(proc.TotalProcessorTime-cpu).TotalMilliseconds.ToString("0.0")+" WS start "+initial+" WS end "+proc.WorkingSet64+" Private "+proc.PrivateMemorySize64);
            Render(Core.Top,"island");Render(Core.Bar,"dock");
            for(int i=0;i<8;i++){
                Core.Top.Open(i,true);await Task.Delay(470);Render(Core.Top,"panel"+i);
                Log("Tab "+i+" "+Core.Top.ActualWidth+" x "+Core.Top.ActualHeight);
            }
            Core.Top.Collapse();await Task.Delay(400);Log("Collapsed "+Core.Top.ActualWidth+" x "+Core.Top.ActualHeight);
            Render(Core.Top,"closed");Log("After close "+Core.Top.Width+" x "+Core.Top.Height);
            Core.OpenSettings();await Task.Delay(400);
            Render(Core.Top,"island");Render(Core.Bar,"dock");
            for(int i=0;i<7;i++){Core.Pref.Select(i);await Task.Delay(100);Render(Core.Pref,"pref"+i);}
            Core.Pref.Close();
            Core.Launch();await Task.Delay(800);if(Core.Start!=null){Render(Core.Start,"launcher");Core.Start.Close();}
            for(int i=0;i<Widget.Names.Length;i++){
                var w=new Widget(new WidgetData{Kind=i,X=Core.Area.Left+40,Y=Core.Area.Top+140});w.Show();await Task.Delay(60);Render(w,"w"+i);w.Close();
            }
            await WindowTest();
            for(int k=0;k<4;k++){
                Core.C.Mode=k;Core.C.Side=k%3;Core.C.Anchor=k%3;
                Core.C.Sections.Reverse();if(k==2)Core.C.HiddenSections.Add(6);
                Core.Top.Rebuild();Core.Bar.Build();await Task.Delay(400);Log("Mode "+k+" size "+Core.Top.ActualWidth+" x "+Core.Top.ActualHeight+" left "+Core.Top.Left+" dock "+Core.Bar.ActualWidth+" x "+Core.Bar.ActualHeight);
                Render(Core.Bar,"dock"+k);
            }
            Core.C.Note="İstanbul Işık";Core.C.Theme=7;Core.Save();
            var cfg=Core.Read(Core.Settings);Log("Profile "+(cfg.Theme==7&&cfg.Note==Core.C.Note&&cfg.HiddenSections.Contains(6)&&cfg.Sections.SequenceEqual(Core.C.Sections)));
            Core.C.English=true;Core.C.Mode=0;Core.C.Game=0;Core.C.Media=false;Core.Apply();Core.Top.Open(0,true);
            await Task.Delay(650);Render(Core.Top,"widgets-en");Log("English + media off "+(Core.Top.Page==1));
            Core.Top.Open(7,true);
            Core.C.Tasks.Add(new Reminder{Text="Test",Due=DateTime.UtcNow.AddSeconds(-2).Ticks});
            Core.Top.Tick();Log("Reminder fired "+(Core.C.Tasks[0].Due==0));
            Log("Done");
        }catch(Exception e){Log(e.ToString());}finally{Core.Quit();}
    }
}
}
