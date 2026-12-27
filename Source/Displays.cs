using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;
using System.Text;
using System.IO;
using System.Windows.Threading;
using System.Windows.Forms;
namespace Liquid {
public class DisplayOptions {
    public int Anchor;
    public List<int> Sections=Enumerable.Range(0,11).ToList();
    public List<int> HiddenSections=new List<int>();
    public int Theme,Opacity=183,Blur,Mode,Side,Gap=8,BarGap=10,Radius=25,Width=244,Height=39,Zoom,Quality=1,Game=1;
    public string Custom="#214956";
    public bool Oled,Reduced,Edge,NoDock,NoPreview,NoBattery;
    public bool Replace=true,AutoHide=true,GameEdge=true;
    internal bool ValidLayout(){
        if(Sections==null||Sections.Count!=11||!Sections.OrderBy(x=>x).SequenceEqual(Enumerable.Range(0,11))||HiddenSections==null||HiddenSections.Count>11||HiddenSections.Any(i=>i<0||i>10))return false;
        return Anchor>=0&&Anchor<=2&&Theme>=0&&Theme<=10&&Opacity>=60&&Opacity<=255&&Blur>=0&&Blur<=2&&Mode>=0&&Mode<=3&&Side>=0&&Side<=2&&Gap>=0&&Gap<=60&&BarGap>=0&&BarGap<=60&&Radius>=4&&Radius<=40&&Width>=170&&Width<=460&&Height>=30&&Height<=64&&Zoom>=0&&Zoom<=80&&Quality>=0&&Quality<=2&&Game>=0&&Game<=2&&System.Text.RegularExpressions.Regex.IsMatch(Custom??"","^#[A-Fa-f0-9]{6}$");
    }
    internal void WriteTo(DisplayOptions d){
        d.Anchor=Anchor;d.Sections=new List<int>(Sections);d.HiddenSections=new List<int>(HiddenSections);
        d.Theme=Theme;d.Custom=Custom;d.Opacity=Opacity;d.Blur=Blur;d.Mode=Mode;d.Side=Side;d.Gap=Gap;
        d.BarGap=BarGap;d.Radius=Radius;d.Width=Width;d.Height=Height;d.Zoom=Zoom;d.Quality=Quality;d.Game=Game;
        d.Oled=Oled;d.Reduced=Reduced;d.Edge=Edge;d.NoDock=NoDock;d.NoPreview=NoPreview;d.NoBattery=NoBattery;
        d.GameEdge=GameEdge;d.Replace=Replace;d.AutoHide=AutoHide;
    }
}
static class Displays {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Device {
        public int size;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string description;
        public int flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string id;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string path;
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string name,uint number,ref Device result,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettings(string device,int mode,IntPtr data);
    static string active;
    static Config owner;
    static DispatcherTimer reconnect;
    internal static int Hz=60;
    internal static int Target(int quality,int hz){return quality==0?30:Math.Min(quality==1?144:240,Math.Max(30,hz));}
    internal static int Rate {get{return Target(Core.C.Quality,Hz);}}
    // Short transitions follow the selected monitor. Continuous visuals retain their own budget.
    internal static int MotionRate {get{return Core.Low?Math.Min(Hz,30):Math.Min(Hz,240);}}
    internal static TimeSpan Duration(double milliseconds){
        double rate=MotionRate;
        return TimeSpan.FromTicks((long)Math.Round(Math.Max(1,Math.Round(milliseconds*rate/1000))*TimeSpan.TicksPerSecond/rate));
    }
    static string Id(Screen screen){
        var d=new Device{size=Marshal.SizeOf(typeof(Device))};
        var key=EnumDisplayDevices(screen.DeviceName,0,ref d,1)&&!string.IsNullOrEmpty(d.id)?d.id:screen.DeviceName;
        using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","");
    }
    internal static void RefreshHz(){
        var p=Marshal.AllocHGlobal(220);
        try{
            Marshal.Copy(new byte[220],0,p,220);Marshal.WriteInt16(p,68,220);
            int hz=EnumDisplaySettings(Core.Monitor.DeviceName,-1,p)?Marshal.ReadInt32(p,184):60;
            Hz=hz>=24&&hz<=1000?hz:60;
        }finally{Marshal.FreeHGlobal(p);}
    }
    internal static void Remember(Config config){
        if(config!=owner||string.IsNullOrEmpty(active))return;
        DisplayOptions snapshot;
        if(!config.Displays.TryGetValue(active,out snapshot)){
            if(config.Displays.Count>=32)return;
            config.Displays[active]=snapshot=new DisplayOptions();
        }
        config.WriteTo(snapshot);
    }
    internal static void Activate(Config config,string id,int index){
        if(config==owner&&active!=id)Remember(config);
        DisplayOptions target;
        if((config!=owner||active!=id)&&config.Displays.TryGetValue(id,out target))target.WriteTo(config);
        config.Screen=index;owner=config;active=id;
    }
    internal static void Select(int index){
        var screens=Screen.AllScreens;
        if(index<0||index>screens.Length)return;
        var c=Core.C;
        c.PreferredDisplay=index==0?"":Id(screens[index-1]);
        Activate(c,index==0?Id(Screen.PrimaryScreen):c.PreferredDisplay,index);
    }
    internal static void Connect(Config config){
        var screens=Screen.AllScreens;
        if(config.PreferredDisplay==""&&config.Screen>0&&config.Screen<=screens.Length)config.PreferredDisplay=Id(screens[config.Screen-1]);
        int idx=config.PreferredDisplay==""?0:Array.FindIndex(screens,s=>Id(s)==config.PreferredDisplay)+1;
        Activate(config,Id(idx==0?Screen.PrimaryScreen:screens[idx-1]),idx);
    }
    internal static void RequestReconnect(){
        if(Core.Testing||Core.Quitting)return;
        if(reconnect==null){
            reconnect=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(320)};
            reconnect.Tick+=delegate{
                reconnect.Stop();if(Core.Quitting)return;
                Connect(Core.C);Core.Apply();
                if(Core.Pref!=null)Core.Pref.DisplayChanged();
            };
        }
        reconnect.Stop();reconnect.Start();
    }
}
}