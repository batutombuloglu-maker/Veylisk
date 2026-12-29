using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using Windows.Media.Audio;

namespace Liquid {
// Windows owns the format picker. Dolby Access owns its individual presets.
// Only select known items in the verified provider's own list, then read back.
static class Spatial {
    internal const string DolbyId="DolbyLaboratories.DolbyAccess_rz1tebttyb220!App";
    internal static readonly string[] Profiles={"dynamic","game","movie","music","voice","custom1","custom2","custom3"};
    internal sealed class State {
        internal bool sonic;
        internal string dolby,active,profile;
    }
    internal static State Read(string output){
        var s=new State();
        try{
            var c=SpatialAudioDeviceConfiguration.GetForDeviceId(output);
            if(c==null||!c.IsSpatialAudioSupported)return s;
            var sonic=SpatialAudioFormatSubtype.WindowsSonic;
            var speaker=SpatialAudioFormatSubtype.DolbyAtmosForSpeakers;
            var phones=SpatialAudioFormatSubtype.DolbyAtmosForHeadphones;
            var theater=SpatialAudioFormatSubtype.DolbyAtmosForHomeTheater;
            var active=c.DefaultSpatialAudioFormat;
            s.sonic=c.IsSpatialAudioFormatSupported(sonic);
            if(c.IsSpatialAudioFormatSupported(speaker)||c.IsSpatialAudioFormatSupported(phones)||c.IsSpatialAudioFormatSupported(theater))s.dolby="atmos";
            s.active=string.IsNullOrEmpty(active)||active.Trim('{','}')==Guid.Empty.ToString()?"off":
                active==sonic?"sonic":active==speaker||active==phones||active==theater?"atmos":"other";
        }catch{}
        return s;
    }
    static AutomationElement Find(AutomationElement root,string id){
        return root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,id));
    }
    static bool Select(AutomationElement item,bool apply){
        object value;
        if(item==null||!item.Current.IsEnabled||!item.TryGetCurrentPattern(SelectionItemPattern.Pattern,out value))return false;
        var selection=(SelectionItemPattern)value;
        if(selection.Current.IsSelected)return true;
        if(!apply)return false;
        selection.Select();
        for(int i=0;i<9;i++){
            Thread.Sleep(25);
            if(selection.Current.IsSelected)return true;
        }
        return false;
    }
    [DllImport("user32",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    internal static IntPtr DolbyWindow(){
        IntPtr h=IntPtr.Zero;
        while((h=FindWindowEx(IntPtr.Zero,h,null,"Dolby Access"))!=IntPtr.Zero)
            if(string.Equals(Shell.WindowAppId(h),DolbyId,StringComparison.OrdinalIgnoreCase))return h;
        return IntPtr.Zero;
    }
    internal static string Profile(string requested=null,string output=null){
        bool apply=requested!=null;
        if(apply&&(!Profiles.Contains(requested)||Core.Testing))return null;
        bool settings=false,atmos=false,clicked=false;
        for(int i=0;i<(apply?38:1)&&!Core.Quitting;i++){
            if(i>0)Thread.Sleep(85);
            var h=DolbyWindow();
            if(h==IntPtr.Zero)continue;
            try{
                var root=AutomationElement.FromHandle(h);
                var list=Find(root,"SoundProfileNavigation_pickerItems");
                if(list==null){
                    if(!apply)return null;
                    if(!settings)settings=Select(Find(root,"NavigationPanel_settingsTabLabel"),true);
                    else if(!atmos)atmos=Select(Find(root,"NavigationTarget_dolby_atmos"),true);
                    continue;
                }
                foreach(AutomationElement item in list.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem))){
                    string id=item.Current.AutomationId;
                    string key=Profiles.FirstOrDefault(k=>id=="SoundProfileNavigation_"+k||id=="SoundProfileNavigation_"+k+"_enabled");
                    if(key==null||apply&&key!=requested)continue;
                    if(Select(item,false))return key;
                    if(apply&&!clicked){
                        if(output!=DeviceControls.DefaultOutput()||DolbyWindow()!=h)return null;
                        clicked=true;
                        Select(item,true);break;
                    }
                }
            }catch(ElementNotAvailableException){}catch(Exception){return null;}
        }
        return null;
    }
    static AutomationElement WindowsList(IntPtr h){
        if(h==IntPtr.Zero||Shell.WindowClass(h)!="ControlCenterWindow")return null;
        var root=AutomationElement.FromHandle(h);
        using(var owner=Process.GetProcessById(root.Current.ProcessId)){
            if(!string.Equals(owner.MainModule.FileName,System.IO.Path.Combine(Environment.SystemDirectory,"ShellHost.exe"),StringComparison.OrdinalIgnoreCase))return null;
        }
        AutomationElement result=null;
        Shell.EnumChildWindows(h,delegate(IntPtr child,IntPtr unused){
            if(Shell.WindowClass(child)!="Windows.UI.Input.InputSite.WindowClass")return true;
            try{
                var panel=AutomationElement.FromHandle(child);
                if(panel.Current.ProcessId!=root.Current.ProcessId)return true;
                var title=Find(panel,"SpatialGroupTitle");
                if(title==null||string.IsNullOrWhiteSpace(title.Current.Name))return true;
                result=panel.FindFirst(TreeScope.Descendants,new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.List),
                    new PropertyCondition(AutomationElement.NameProperty,title.Current.Name)));
            }catch{}
            return result==null;
        },IntPtr.Zero);
        return result;
    }
    internal static string Identify(string label){
        if(label=="Kapalı"||label=="Off")return "off";
        if(label=="Windows Sonic for Headphones"||label=="Kulaklıklar için Windows Sonic"||label=="Windows Sonic for headphones")return "sonic";
        if(label.StartsWith("Dolby Atmos",StringComparison.OrdinalIgnoreCase))return "atmos";
        return null;
    }
    // The XAML list uses ItemClick on some Windows builds. Selection alone
    // may only highlight the row. Activate only a verified, focused item.
    static bool Activate(IntPtr window,AutomationElement item,string mode,string output){
        item.SetFocus();
        for(int i=0;i<8;i++){
            Thread.Sleep(24);
            if(Shell.GetForegroundWindow()!=window||Core.Quitting)return false;
            if(!Automation.Compare(item,AutomationElement.FocusedElement))continue;
            if(Identify(item.Current.Name)!=mode||!item.Current.IsEnabled||output!=DeviceControls.DefaultOutput())return false;
            if(Read(output).active==mode)return true;
            if(new[]{16,17,18,91,92,32}.Any(k=>GetAsyncKeyState(k)<0))return false;
            if(Shell.GetForegroundWindow()!=window||!item.Current.HasKeyboardFocus)return false;
            Shell.Keys(32);
            Thread.Sleep(90);
            return true;
        }
        return false;
    }
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    internal static bool Switch(string mode,string output,bool probe=false){
        if(Core.Testing||!(mode=="off"||mode=="sonic"||mode=="atmos"))return false;
        IntPtr own=IntPtr.Zero;
        try{
            if(output!=DeviceControls.DefaultOutput()||Shell.WindowClass(Shell.GetForegroundWindow())=="ControlCenterWindow")return false;
            if(new[]{16,17,18,91,92,86}.Any(k=>GetAsyncKeyState(k)<0))return false;
            DesktopPanels.AllowSoundPicker();
            Shell.Keys(91,17,86);
            for(int i=0;i<23&&!Core.Quitting;i++){
                Thread.Sleep(55);
                var h=Shell.GetForegroundWindow();
                if(own!=IntPtr.Zero&&h!=own)return false;
                var list=WindowsList(h);
                if(list==null)continue;
                own=h;
                foreach(AutomationElement item in list.FindAll(TreeScope.Children,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem))){
                    if(Identify(item.Current.Name)!=mode)continue;
                    if(output!=DeviceControls.DefaultOutput()||Shell.GetForegroundWindow()!=h)return false;
                    if(probe)return Select(item,false)&&Read(output).active==mode;
                    if(Select(item,false)&&Read(output).active==mode)return true;
                    if(!Activate(h,item,mode,output))return false;
                    // Some drivers briefly report the requested format, then revert.
                    // Dismiss only our picker and verify again after the transition.
                    if(Shell.GetForegroundWindow()==own&&Shell.WindowClass(own)=="ControlCenterWindow")Shell.Keys(27);
                    own=IntPtr.Zero;
                    Thread.Sleep(320);
                    int stable=0;
                    for(int n=0;n<18;n++){
                        if(output!=DeviceControls.DefaultOutput())return false;
                        stable=Read(output).active==mode?stable+1:0;
                        if(stable==4)return true;
                        Thread.Sleep(60);
                    }
                    return false;
                }
            }
        }catch{}
        finally{
            if(own!=IntPtr.Zero&&Shell.GetForegroundWindow()==own&&Shell.WindowClass(own)=="ControlCenterWindow")Shell.Keys(27);
        }
        return false;
    }
}
}
