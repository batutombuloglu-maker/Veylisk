using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Liquid {
static class TrayOverflow {
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32")]static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32")]static extern IntPtr GetShellWindow();
    [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    static bool Explorer(IntPtr h){
        int shell,id;
        GetWindowThreadProcessId(GetShellWindow(),out shell);
        GetWindowThreadProcessId(h,out id);
        return shell!=0&&id==shell;
    }
    static bool Visible(){
        foreach(var cls in new[]{"TopLevelWindowForOverflowXamlIsland","NotifyIconOverflowWindow"}){
            var window=FindWindowEx(IntPtr.Zero,IntPtr.Zero,cls,null);
            if(window!=IntPtr.Zero&&Explorer(window)&&IsWindowVisible(window))return true;
        }
        return false;
    }
    // UI Automation on an MTA worker. Never invoke an arbitrary notification icon.
    internal static bool Open(bool probe){
        try{
            var tray=FindWindowEx(IntPtr.Zero,IntPtr.Zero,"Shell_TrayWnd",null);
            if(tray==IntPtr.Zero||!Explorer(tray))return false;
            var bridge=FindWindowEx(tray,IntPtr.Zero,"Windows.UI.Composition.DesktopWindowContentBridge",null);
            if(bridge!=IntPtr.Zero&&!Explorer(bridge))return false;
            var root=AutomationElement.FromHandle(bridge==IntPtr.Zero?tray:bridge);
            var match=bridge==IntPtr.Zero?new PropertyCondition(AutomationElement.ClassNameProperty,"Button"):
                new PropertyCondition(AutomationElement.ClassNameProperty,"SystemTray.NormalButton");
            foreach(AutomationElement el in root.FindAll(TreeScope.Descendants,match)){
                var name=el.Current.Name??"";
                if(bridge!=IntPtr.Zero&&el.Current.AutomationId!="SystemTrayIcon")continue;
                if(name.IndexOf("hidden icons",StringComparison.OrdinalIgnoreCase)<0&&name.IndexOf("gizli simge",StringComparison.OrdinalIgnoreCase)<0)continue;
                object pattern;
                if(!el.TryGetCurrentPattern(InvokePattern.Pattern,out pattern))continue;
                if(probe)return true;
                if(Core.Quitting)return false;
                bool before=Visible();
                ((InvokePattern)pattern).Invoke();
                for(int i=0;i<16;i++){
                    System.Threading.Thread.Sleep(30);
                    if(Visible()!=before)return true;
                }
                return false;
            }
        }catch(COMException){}catch(ElementNotAvailableException){}catch(Exception ex){Core.Error(ex);}
        return false;
    }
}
partial class Dock {
    DockControl flyout;
    bool openingTray;
    Button overflow;
    public bool HasFlyout {get{return flyout!=null;}}
    internal void CloseFlyout(){if(flyout!=null)flyout.Close();}
    async void TrayClick(){
        if(openingTray)return;
        CloseFlyout();HidePreview();openingTray=true;
        try{
            bool ok=await Task.Run(()=>TrayOverflow.Open(Core.Testing));
            if(!ok&&!Core.Quitting&&IsVisible&&overflow.IsVisible)ShowControl(2);
        }finally{openingTray=false;}
    }
    Button ControlButton(int kind){return kind==0?speaker:kind==1?batteryButton:overflow;}
    void ShowControl(int kind){
        bool toggle=flyout!=null&&flyout.Kind==kind;
        CloseFlyout();HidePreview();
        if(toggle||!IsVisible)return;
        var button=ControlButton(kind);
        if(button==null||!button.IsVisible)return;
        var panel=flyout=new DockControl(kind);
        panel.Closed+=delegate{if(flyout==panel)flyout=null;};
        panel.Locate(this,button);
        panel.Show();panel.Activate();
        if(kind==0){panel.SetSound(lastLevel,lastMuted);PollVolume();}
        else if(kind==1)panel.ReadPower();
    }
    internal DockControl TestControl(int kind){
        if(!Core.Testing)return null;
        var button=ControlButton(kind);
        if(button==null||!button.IsVisible)return null;
        if(kind==2)ShowControl(kind);
        else button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        return flyout;
    }
    void AlignControl(){
        if(flyout==null)return;
        var b=ControlButton(flyout.Kind);
        if(!IsVisible||b==null||!b.IsVisible)CloseFlyout();
        else flyout.Locate(this,b);
    }
}
sealed class DockControl:Surface {
    internal readonly int Kind;
    readonly StackPanel rows=Col();
    TextBlock number,icon,state;
    Slider slider;
    Button mute;
    bool syncing,busy,closed;
    int mode=-2;
    readonly Button[] choices=new Button[3];
    string signature;
    internal DockControl(int kind):base("Dock controls",false){
        Kind=kind;Density=252;Radius=19;
        Width=292;Height=kind==0?108:kind==1?200:158;
        rows.HorizontalAlignment=HorizontalAlignment.Center;Body.Children.Add(rows);
        var label=T(kind==0?L("Ses düzeyi","Volume"):kind==1?L("Pil ve güç","Battery and power"):L("Sistem tepsisi","System tray"),15,1,true);
        label.Width=169;
        number=T("",14,1,true);number.Foreground=accent;number.Width=52;number.TextAlignment=TextAlignment.Right;
        rows.Children.Add(Row(label,number,Island.Space(7),Glyph("\uE711",L("Kapat","Close"),Close,31,30)));
        rows.Children.Add(Island.Space(1,6));
        if(kind==0)Audio();
        else if(kind==1)Power();
        else{
            var note=T(L("Windows gizli simge düğmesini sunmadı.","Windows did not expose its hidden icons button."),13,.82);
            note.TextWrapping=TextWrapping.Wrap;note.Width=250;
            rows.Children.Add(note);rows.Children.Add(Island.Space(1,9));
            rows.Children.Add(Btn(L("Görev çubuğu ayarları","Taskbar settings"),"Windows",delegate{Close();if(!Core.Testing)Shell.Run("ms-settings:taskbar");},255,35,true));
        }
        Closed+=delegate{closed=true;};
        Deactivated+=delegate{Dispatcher.BeginInvoke(new Action(delegate{if(!closed&&!IsActive)Close();}));};
        Loaded+=delegate{if(!C.Reduced){Body.Opacity=.62;Animate(Body,OpacityProperty,1,100);}};
    }
    internal void Locate(Dock dock,Button anchor){
        var bounds=Core.Bounds;
        var center=anchor.PointToScreen(new Point(anchor.ActualWidth/2,anchor.ActualHeight/2));
        var box=dock.Box;
        double x=C.Side==0?center.X/Scale-Width/2:C.Side==1?box.Right+8:box.Left-Width-8;
        double y=C.Side==0?box.Top-Height-8:center.Y/Scale-Height/2;
        Place(Math.Max(bounds.Left+6,Math.Min(bounds.Right-Width-6,x)),Math.Max(bounds.Top+6,Math.Min(bounds.Bottom-Height-6,y)),Width,Height);
    }
    void Audio(){
        icon=G("\uE767",18);
        mute=Btn(icon,L("Sessize al / aç","Mute / unmute"),delegate{
            if(!Core.Testing)SetSound(Sound.Change(-1,false,true),Sound.Muted);
        },38,36,true);
        slider=new Slider{Style=SliderStyle.Value,Maximum=100,Width=207,IsMoveToPointEnabled=true,
            SmallChange=1,LargeChange=5,VerticalAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(slider,L("Ses düzeyi","Volume"));
        slider.ValueChanged+=delegate{
            if(syncing||closed)return;
            int value=(int)Math.Round(slider.Value);
            if(!Core.Testing)value=Sound.Change(value);
            SetSound(value,!Core.Testing&&Sound.Muted);
        };
        rows.Children.Add(Row(mute,Island.Space(12),slider));
    }
    internal void SetSound(int value,bool muted){
        if(Kind!=0||closed)return;
        icon.Text=Dock.VolumeGlyph(value,muted);
        icon.Foreground=muted?B(C.Theme==4?"#A32446":"#FF9CAB"):accent;
        number.Text=value<0?"—":value+"%";
        slider.IsEnabled=mute.IsEnabled=value>=0;
        if(!slider.IsMouseCaptureWithin){
            syncing=true;slider.Value=Math.Max(0,value);syncing=false;
        }
    }
    void Power(){
        state=T("",12,.82);state.Width=253;
        rows.Children.Add(state);rows.Children.Add(Island.Space(1,8));
        string[] names={L("Enerji verimliliği","Power efficiency"),L("Dengeli","Balanced"),L("Performans","Performance")};
        string[] glyphs={"\uEC0A","\uE9D9","\uE945"};
        for(int i=0;i<3;i++){
            int n=i;
            var text=T(names[i],13);text.Width=180;
            var b=choices[i]=Btn(Row(G(glyphs[i],15),Island.Space(12),text,G("\uE73E",14)),names[i],delegate{ReadPower(n);},257,35);
            b.Margin=new Thickness(0,1,0,1);b.IsEnabled=false;
            rows.Children.Add(b);
        }
    }
    internal async void ReadPower(int choose=-1){
        if(Kind!=1||closed||busy)return;
        number.Text=Stats.Power;
        string key=Stats.PowerLabel+Stats.OnBattery;
        if(choose<0&&key==signature)return;
        bool battery=Stats.OnBattery;
        if(choose>=0&&(key!=signature||Core.Testing))choose=-1;
        busy=true;
        try{
            mode=await Task.Run(()=>DeviceControls.Mode(battery,choose));
            if(closed)return;
            signature=key;
            state.Text=choose>=0&&mode!=choose?L("Güç modu değiştirilemedi.","Could not change power mode."):mode<0?L("Bu planda mod değiştirilemiyor.","Power mode unavailable for this plan."):Stats.PowerLabel;
            for(int i=0;i<3;i++){
                choices[i].IsEnabled=mode>=0;
                choices[i].Background=mode==i?B("#5138B1AE"):Brushes.Transparent;
                ((StackPanel)choices[i].Content).Children[3].Opacity=mode==i?1:0;
            }
        }finally{busy=false;}
    }
    internal bool TestSlider(){
        if(!Core.Testing||slider==null)return false;
        slider.Value=42;return number.Text=="42%";
    }
}
}
