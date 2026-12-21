using System;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using Windows.Devices.Enumeration;
using Windows.Media.Devices;

namespace Liquid {
static class DeviceControls {
    public static int Brightness(int value=-1){
        bool write=value>=0;
        if(write&&Core.Testing)return -1;
        using(var search=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM "+(write?"WmiMonitorBrightnessMethods":"WmiMonitorBrightness")+" WHERE Active=TRUE"))
        using(var found=search.Get()){
            foreach(ManagementObject monitor in found)using(monitor){
                if(!write)return Convert.ToInt32(monitor["CurrentBrightness"]);
                var result=monitor.InvokeMethod("WmiSetBrightness",new object[]{0u,(byte)Math.Max(1,Math.Min(100,value))});
                return Convert.ToUInt32(result)==0?value:-1;
            }
        }
        return -1;
    }
    [DllImport("powrprof.dll")]static extern uint PowerGetUserConfiguredACPowerMode(out Guid mode);
    [DllImport("powrprof.dll")]static extern uint PowerGetUserConfiguredDCPowerMode(out Guid mode);
    [DllImport("powrprof.dll")]static extern uint PowerSetUserConfiguredACPowerMode(ref Guid mode);
    [DllImport("powrprof.dll")]static extern uint PowerSetUserConfiguredDCPowerMode(ref Guid mode);
    static readonly Guid[] modes={new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"),Guid.Empty,new Guid("ded574b5-45a0-4f42-8737-46345c09c238")};
    public static int Mode(bool battery,int choose=-1){
        try{
            Guid id;
            if(choose>=0){
                if(Core.Testing||battery!=Stats.OnBattery)return -1;
                id=modes[choose];
                if((battery?PowerSetUserConfiguredDCPowerMode(ref id):PowerSetUserConfiguredACPowerMode(ref id))!=0)return -1;
            }
            if((battery?PowerGetUserConfiguredDCPowerMode(out id):PowerGetUserConfiguredACPowerMode(out id))!=0)return -1;
            return Array.IndexOf(modes,id);
        }catch(EntryPointNotFoundException){return -1;}
    }
    public static async Task<DeviceInformation[]> Outputs(){
        var devices=await Music.Wait(DeviceInformation.FindAllAsync(DeviceClass.AudioRender));
        return devices.Where(d=>d.IsEnabled).ToArray();
    }
    public static string DefaultOutput(){return MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default);}
    [ComImport,Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]class PolicyClient{}
    [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Policy {
        void Mix();void Format();void Reset();void SetFormat();void Period();void SetPeriod();
        void Share();void SetShare();void Property();void SetProperty();
        [PreserveSig]int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
    }
    internal static string Endpoint(string device){
        const string start=@"\\?\SWD#MMDEVAPI#";
        if(string.IsNullOrEmpty(device)||!device.StartsWith(start,StringComparison.OrdinalIgnoreCase))return null;
        int end=device.IndexOf('#',start.Length);
        return end>start.Length?device.Substring(start.Length,end-start.Length):null;
    }
    public static bool SetOutput(string device){
        string endpoint=Endpoint(device);
        if(endpoint==null||Core.Testing)return false;
        var policy=(Policy)new PolicyClient();
        try{
            // Change playback only. Leave the separate communications role alone.
            string old=Endpoint(DefaultOutput());
            if(policy.SetDefaultEndpoint(endpoint,0)!=0)return false;
            if(policy.SetDefaultEndpoint(endpoint,1)==0)return true;
            if(old!=null)policy.SetDefaultEndpoint(old,0);
            return false;
        }finally{Marshal.ReleaseComObject(policy);}
    }
}
// Warm tint is a click-through layer for this session only. It never writes display calibration.
static class Warmth {
    static Window tint;
    public static int Amount=0;
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
    public static void Locate(){
        if(tint==null)return;
        var b=Core.Bounds;
        tint.Left=b.Left;tint.Top=b.Top;tint.Width=b.Width;tint.Height=b.Height;
    }
    public static void Off(){Amount=0;if(tint!=null){tint.Close();tint=null;}}
    public static void Set(int amount){
        if(Core.Testing)return;
        if(amount<=0){Off();return;}
        Amount=Math.Min(100,amount);
        if(tint==null){
            tint=new Window{Title="Liquid Island · Warmth",AllowsTransparency=true,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                ShowInTaskbar=false,ShowActivated=false,Topmost=true,Focusable=false,IsHitTestVisible=false,Background=Brushes.Transparent};
            tint.SourceInitialized+=delegate{
                var h=new WindowInteropHelper(tint).Handle;
                Shell.Tool(h,true);SetWindowLong(h,-20,GetWindowLong(h,-20)|0x20);
            };
            tint.Closed+=delegate{tint=null;Amount=0;};
            Locate();tint.Show();
            if((GetWindowLong(new WindowInteropHelper(tint).Handle,-20)&0x20)==0){Off();return;}
        }
        tint.Background=new SolidColorBrush(Color.FromArgb((byte)(Amount*.53),255,126,27));
    }
}
}
