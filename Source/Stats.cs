using System;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using Forms=System.Windows.Forms;
namespace Liquid {
static class Stats {
    [DllImport("kernel32")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [StructLayout(LayoutKind.Sequential)]struct Mem {public uint size,load;public ulong total,avail,a,b,c,d,e;}
    [DllImport("kernel32")]static extern bool GlobalMemoryStatusEx(ref Mem mem);
    static long lastIdle,lastTotal,rx=-1,tx;
    static DateTime at;
    public static string Cpu="—",Ram="—",Power="",Down="—",Up="—",Disk="—";
    public static bool Online,OnBattery,Charging,Plugged,Saver;
    public static int Battery=-1;
    [StructLayout(LayoutKind.Sequential)]struct PowerInfo {
        public byte AC,Flags,Percent,EnergySaver;
        public int Remaining,Full;
    }
    [DllImport("kernel32.dll")]static extern bool GetSystemPowerStatus(out PowerInfo status);
    public static void ReadPower(){
        PowerInfo p;
        if(!GetSystemPowerStatus(out p))return;
        OnBattery=p.AC==0;Plugged=p.AC==1;
        Battery=p.Flags!=255&&(p.Flags&128)!=0||p.Percent>100?-1:p.Percent;
        Power=Battery<0?"":Battery+"%";
        Charging=Battery>=0&&p.Flags!=255&&(p.Flags&8)!=0&&!OnBattery;
        Saver=p.EnergySaver==1;
    }
    public static string PowerLabel {
        get{
            var state=Charging?Core.L("Şarj oluyor","Charging"):Plugged?Core.L("Prize takılı","Plugged in"):Core.L("Pilde","On battery");
            return state+(Saver?Core.L("  ·  Pil tasarrufu","  ·  Energy saver"):"");
        }
    }
    public static int Connection;
    public static Queue<double> Graph=new Queue<double>();
    static string Rate(double n){return n<0?"—":n>1048576?(n/1048576).ToString("0.0")+" MB/s":(n/1024).ToString("0")+" KB/s";}
    public static void Update(bool full=true){
        long idle,k,u;
        if(GetSystemTimes(out idle,out k,out u)){
            long delta=k+u-lastTotal;
            if(delta>0&&lastTotal>0){
                double v=Math.Max(0,Math.Min(100,100.0*(delta-idle+lastIdle)/delta));
                Cpu=v.ToString("0")+"%";Graph.Enqueue(v);if(Graph.Count>52)Graph.Dequeue();
            }
            lastTotal=k+u;lastIdle=idle;
        }
        var mem=new Mem{size=64};if(GlobalMemoryStatusEx(ref mem))Ram=mem.load+"%";
        ReadPower();
        if(!full)return;
        try{
            var d=new System.IO.DriveInfo(Environment.SystemDirectory.Substring(0,1));
            Disk=(1.0-d.TotalFreeSpace/(double)d.TotalSize).ToString("0%");
            var net=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.NetworkInterfaceType!=NetworkInterfaceType.Loopback&&n.OperationalStatus==OperationalStatus.Up).ToList();
            var links=net.Where(n=>n.GetIPProperties().GatewayAddresses.Count>0).ToList();
            Online=links.Count>0;
            Connection=links.Any(n=>n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211)?2:
                links.Any(n=>n.NetworkInterfaceType==NetworkInterfaceType.Ethernet||n.NetworkInterfaceType==NetworkInterfaceType.GigabitEthernet)?1:Online?3:0;
            long r=0,t=0;foreach(var n in net){var x=n.GetIPStatistics();r+=x.BytesReceived;t+=x.BytesSent;}
            var now=DateTime.UtcNow;double seconds=(now-at).TotalSeconds;
            if(rx>=0&&seconds>0){Down=Rate((r-rx)/seconds);Up=Rate((t-tx)/seconds);}
            rx=r;tx=t;at=now;
        }catch{}
    }
}
static class Sound {
    public static bool Muted,MicMuted,Zero;
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Enumerator{}
    [ComImport,InterfaceType(ComInterfaceType.InterfaceIsIUnknown),Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    interface IEnum { void Unused(); void Get(int flow,int role,out IDev device); }
    [ComImport,InterfaceType(ComInterfaceType.InterfaceIsIUnknown),Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    interface IDev {void Activate(ref Guid id,int ctx,IntPtr param,[MarshalAs(UnmanagedType.Interface)]out IVol v);}
    [ComImport,InterfaceType(ComInterfaceType.InterfaceIsIUnknown),Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    interface IVol {
        void A();void B();void C();void D();void Set(float v,ref Guid id);void E();void Read(out float v);
        void F();void G();void H();void I();void Mute(bool v,ref Guid id);void Muted(out bool v);
    }
    public static int Change(int value=-1,bool mic=false,bool mute=false){
        IEnum e=null;IDev d=null;IVol v=null;
        try{
            e=(IEnum)new Enumerator();e.Get(mic?1:0,1,out d);
            Guid id=typeof(IVol).GUID,z=Guid.Empty;d.Activate(ref id,23,IntPtr.Zero,out v);
            bool off;v.Muted(out off);
            if(mute){off=!off;v.Mute(off,ref z);}
            if(value>=0){v.Set(Math.Min(100,value)/100f,ref z);if(off)v.Mute(false,ref z);off=false;}
            float now;v.Read(out now);if(!mic){Muted=off;Zero=now<.001f;}else MicMuted=off;return off?0:(int)Math.Round(now*100);
        }catch{return -1;}
        finally{if(v!=null)Marshal.ReleaseComObject(v);if(d!=null)Marshal.ReleaseComObject(d);if(e!=null)Marshal.ReleaseComObject(e);}
    }
    static readonly WheelSteps volumeSteps=new WheelSteps();
    public static void Wheel(int delta){
        int steps=volumeSteps.Take(delta);
        if(steps==0)return;
        int vol=Change();
        if(vol>=0){int n=Change(Math.Max(0,Math.Min(100,vol+steps*3)));Core.Toast(Loud(n));}
        else Shell.Keys((byte)(delta>0?175:174));
    }
    public static string Loud(int n){return Core.L("Ses  ","Volume  ")+n+"%";}
}
}
