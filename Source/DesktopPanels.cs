using System;
using System.Text;
using System.IO;
using System.Windows;
using System.Windows.Threading;
namespace Liquid {
internal enum PanelKind {None,Search,Alerts,Quick,Windows}
static partial class Shell {
    internal static bool SameWindow(TaskItem t){
        int pid;
        return t.H!=IntPtr.Zero&&GetWindowThreadProcessId(t.H,out pid)!=0&&pid==t.Pid&&IsWindowVisible(t.H);
    }
    internal static PanelKind IdentifyPanel(string cls,string process,string title){
        if(cls=="Windows.UI.Core.CoreWindow"){
            if(process=="searchhost.exe"||process=="searchapp.exe")return PanelKind.Search;
            if(process=="shellexperiencehost.exe"&&(title=="Bildirim Merkezi"||title=="Notification Center"||title=="Notification center"))return PanelKind.Alerts;
        }
        if(process=="shellhost.exe"&&cls=="ControlCenterWindow"&&(title=="Hızlı ayarlar"||title=="Quick settings"||title=="Quick Settings"))return PanelKind.Quick;
        if(process=="explorer.exe"&&(cls=="XamlExplorerHostIslandWindow"||cls=="MultitaskingViewFrame")&&
            (title=="Görev Görünümü"||title=="Task View"||title=="Task view"))return PanelKind.Windows;
        return PanelKind.None;
    }
    internal static PanelKind ForegroundPanel(IntPtr h){
        if(GetForegroundWindow()!=h||!IsWindowVisible(h))return PanelKind.None;
        var cls=WindowClass(h);
        if(cls!="Windows.UI.Core.CoreWindow"&&cls!="XamlExplorerHostIslandWindow"&&cls!="MultitaskingViewFrame"&&cls!="ControlCenterWindow")return PanelKind.None;
        int pid;GetWindowThreadProcessId(h,out pid);
        string id,path=Exe(pid,out id);
        string root=Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\";
        if(!path.StartsWith(root,StringComparison.OrdinalIgnoreCase))return PanelKind.None;
        var title=new StringBuilder(100);GetWindowText(h,title,title.Capacity);
        return IdentifyPanel(cls,Path.GetFileName(path).ToLowerInvariant(),title.ToString());
    }
    internal static void DismissPanel(IntPtr h,PanelKind kind){
        if(kind==PanelKind.None||ForegroundPanel(h)!=kind)return;
        // The immersive shell handles system input before the HWND message queue.
        if(GetForegroundWindow()==h)Keys(27);
    }
}
static class DesktopPanels {
    static long soundPickerUntil;
    internal static void AllowSoundPicker(){
        System.Threading.Interlocked.Exchange(ref soundPickerUntil,System.Diagnostics.Stopwatch.GetTimestamp()+2*System.Diagnostics.Stopwatch.Frequency);
    }
    internal static PanelKind Shortcut(int vk){
        switch(vk){
            case 83:case 81:return PanelKind.Search;
            case 78:return PanelKind.Alerts;
            case 65:return PanelKind.Quick;
            case 9:return PanelKind.Windows;
            default:return PanelKind.None;
        }
    }
    internal static bool Enabled(PanelKind kind){
        var c=Core.C;
        if(Core.Quitting||AlertHub.Locked||!c.Replace||c.NoDock)return false;
        switch(kind){
            case PanelKind.Windows:return c.PanelWindows;
            case PanelKind.Quick:return c.PanelQuick;
            case PanelKind.Alerts:return c.PanelAlerts;
            case PanelKind.Search:return c.PanelSearch;
            default:return false;
        }
    }
    internal static DesktopSheet Current;
    internal static void Close(){
        var old=Current;Current=null;
        if(old!=null)old.Close();
    }
    internal static void RefreshAlerts(){
        if(Current!=null&&Current.Kind==PanelKind.Alerts)Current.RefreshAlerts();
    }
    static IntPtr routing;
    static int request;
    internal static void Foreground(IntPtr handle){
        if(handle==IntPtr.Zero||Core.Testing||Core.Quitting||AlertHub.Locked||!Core.C.Replace||Core.C.NoDock||Core.Top==null)return;
        // A precision touchpad may open the native surface without a key event.
        Core.Top.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
            if(Core.Quitting||AlertHub.Locked||routing==handle)return;
            var kind=Shell.ForegroundPanel(handle);
            if(!Enabled(kind))return;
            if(kind==PanelKind.Quick&&System.Diagnostics.Stopwatch.GetTimestamp()<System.Threading.Interlocked.Read(ref soundPickerUntil))return;
            Handoff(handle,kind,++request);
        }));
    }
    static async void Handoff(IntPtr handle,PanelKind kind,int id){
        routing=handle;
        try{
            // Task View ignores Escape while its input surface is being created.
            // Check focus again after each wait and never send it to an app.
            for(int i=0;i<3;i++){
                await System.Threading.Tasks.Task.Delay(i==0?(kind==PanelKind.Windows?145:55):145);
                if(id!=request||!Enabled(kind))return;
                if(Shell.GetForegroundWindow()!=handle){if(i==0)return;break;}
                if(Shell.ForegroundPanel(handle)!=kind||StartKey.ModifiersHeld)return;
                Shell.DismissPanel(handle,kind);
                await System.Threading.Tasks.Task.Delay(65);
                if(Shell.GetForegroundWindow()!=handle)break;
            }
            if(id!=request||!Enabled(kind)||StartKey.ModifiersHeld)return;
            var next=Shell.GetForegroundWindow();
            if(next!=handle&&Shell.ForegroundPanel(next)!=PanelKind.None)return;
            Show(kind,false);
            await System.Threading.Tasks.Task.Delay(155);
            if(id!=request||!Enabled(kind))return;
            if(kind==PanelKind.Quick&&Core.Top.Expanded&&Core.Top.Page==4)Focus(Core.Top);
            else if(kind==PanelKind.Search&&Core.Start!=null&&Core.Start.IsSearch)Focus(Core.Start);
            else if(Current!=null&&Current.Kind==kind)Focus(Current);
        }finally{if(routing==handle)routing=IntPtr.Zero;}
    }
    static Surface pending;
    static DispatcherTimer timeout;
    internal static void Activated(bool activate){
        if(pending==null)return;
        var panel=pending;pending=null;
        timeout.Stop();timeout=null;
        Shell.UnregisterHotKey(Core.Top.Handle,105);
        if(activate&&!Core.Quitting&&!AlertHub.Locked&&panel.IsVisible)Shell.Switch(panel.Handle,false);
    }
    internal static void Focus(Surface panel){
        Activated(false);
        if(panel==null||!panel.IsVisible||Core.Testing||panel.Handle==Shell.GetForegroundWindow())return;
        Shell.Switch(panel.Handle,false);
        if(panel.Handle==Shell.GetForegroundWindow())return;
        // Route the panel request through a short-lived Windows hotkey if
        // activation was declined. Never emit a key unless registration succeeded.
        int mods=StartKey.WinHeld?8:0;
        if(mods==0&&StartKey.ModifiersHeld)return;
        if(!Shell.RegisterHotKey(Core.Top.Handle,105,mods,0x86))return;
        pending=panel;
        timeout=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
        timeout.Tick+=delegate{Activated(false);};timeout.Start();
        Shell.Keys(0x86);
    }
    internal static void Show(PanelKind kind,bool toggle){
        if(Core.Quitting||AlertHub.Locked||kind==PanelKind.None||Core.Top==null||Core.Bar==null)return;
        if(toggle)request++;
        if(Current!=null){
            bool same=Current.Kind==kind;
            if(same&&!toggle){Focus(Current);return;}
            Close();if(same)return;
        }
        if(Core.Start!=null){
            if(kind==PanelKind.Search&&(!toggle||!Core.Start.IsSearch)){Core.Start.BeginSearch();Focus(Core.Start);return;}
            Core.Start.Close();if(kind==PanelKind.Search)return;
        }
        bool quick=Core.Top.Expanded&&Core.Top.Page==4;
        if(Core.Top.Expanded)Core.Top.Collapse();
        Core.Bar.CloseFlyout();Core.Bar.HidePreview();
        if(kind==PanelKind.Search){Core.Launch(true);Focus(Core.Start);return;}
        if(kind==PanelKind.Quick){
            if(toggle&&quick)return;
            if(!Core.Top.IsVisible)Core.Top.Show();
            Core.Top.Open(4,true);Core.Top.QuickShortcut=true;Focus(Core.Top);Shell.Raise(Core.Top);return;
        }
        var panel=Current=new DesktopSheet(kind);
        panel.Closed+=delegate{if(Current==panel)Current=null;};
        panel.Show();Focus(panel);
    }
}
partial class Island {
    internal void ShowDay(DateTime date){
        selectedDay=month=date.Date;
        Open(2,true);Activate();
    }
}
}
