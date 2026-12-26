using System;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Linq;
using System.Threading.Tasks;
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
    static string Rate(double n){return n<0?"—":n>=1048576?(n/1048576).ToString("0.0")+" MB/s":(n/1024).ToString("0")+" KB/s";}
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
        if(full)RefreshNetwork();
    }
    internal sealed class WirelessMeter {
        long received,sent;
        double last;
        string id;
        internal string Down="—",Up="—";
        internal void Sample(string key,long receive,long send,double now){
            double dt=now-last;
            if(string.IsNullOrEmpty(key)||key!=id||dt>4||receive<received||send<sent)Down=Up="—";
            else if(dt<.25)return;
            else{Down=Rate((receive-received)/dt);Up=Rate((send-sent)/dt);}
            id=key;received=receive;sent=send;last=now;
        }
    }
    internal static readonly WirelessMeter WirelessSpeed=new WirelessMeter();
    static bool sampling;
    sealed class Reading {
        public string disk;
        public int connection;
        public long received,sent,radioDown,radioUp;
        public string radios;
    }
    internal static async void RefreshNetwork(){
        if(sampling)return;
        sampling=true;
        try{
            var sample=await Task.Run(()=>ReadNetwork());
            if(Core.Quitting)return;
            var timestamp=System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
            if(sample==null){WirelessSpeed.Sample(null,0,0,timestamp);return;}
            WirelessSpeed.Sample(sample.radios,sample.radioDown,sample.radioUp,timestamp);
            if(Core.Top!=null)Core.Top.WifiSpeed();
            Disk=sample.disk;Connection=sample.connection;Online=Connection!=0;
            long r=sample.received,t=sample.sent;
            var now=DateTime.UtcNow;double seconds=(now-at).TotalSeconds;
            if(rx>=0&&seconds>0){Down=Rate((r-rx)/seconds);Up=Rate((t-tx)/seconds);}
            rx=r;tx=t;at=now;
        }catch(Exception e){Core.Error(e);}finally{sampling=false;}
    }
    static Reading ReadNetwork(){
        try{
            var d=new System.IO.DriveInfo(Environment.SystemDirectory.Substring(0,1));
            string disk=(1.0-d.TotalFreeSpace/(double)d.TotalSize).ToString("0%");
            var net=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.NetworkInterfaceType!=NetworkInterfaceType.Loopback&&n.OperationalStatus==OperationalStatus.Up).ToList();
            var links=net.Where(n=>n.GetIPProperties().GatewayAddresses.Count>0).ToList();
            int link=links.Any(n=>n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211)?2:
                links.Any(n=>n.NetworkInterfaceType==NetworkInterfaceType.Ethernet||n.NetworkInterfaceType==NetworkInterfaceType.GigabitEthernet)?1:links.Count>0?3:0;
            var sample=new Reading{disk=disk,connection=link};
            foreach(var n in net.OrderBy(x=>x.Id)){
                var x=n.GetIPStatistics();sample.received+=x.BytesReceived;sample.sent+=x.BytesSent;
                if(n.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211||!links.Contains(n))continue;
                sample.radios+=n.Id;sample.radioDown+=x.BytesReceived;sample.radioUp+=x.BytesSent;
            }
            return sample;
        }catch{return null;}
    }
}
static class Sound {
    internal static int Last=-1;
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
    struct VolumeReading { public int level; public bool off,silent; }
    static int revision;
    static bool polling;
    static int Apply(VolumeReading v,bool mic){
        if(!mic)Last=v.level;
        if(v.level>=0){
            if(mic)MicMuted=v.off;
            else{Muted=v.off;Zero=v.silent;}
        }
        return v.level;
    }
    // The periodic endpoint query must not delay input or override a more recent click.
    internal static async void Poll(Action<int> callback){
        if(polling||Core.Quitting)return;
        polling=true;
        int ticket=revision;
        try{
            var v=await Task.Run(()=>Read(-1,false,false));
            if(ticket==revision&&!Core.Quitting)callback(Apply(v,false));
        }catch(Exception ex){Core.Error(ex);}finally{polling=false;}
    }
    public static int Change(int value=-1,bool mic=false,bool mute=false){
        if(!mic)revision++;
        return Apply(Read(value,mic,mute),mic);
    }
    static VolumeReading Read(int value,bool mic,bool mute){
        IEnum e=null;IDev d=null;IVol v=null;
        try{
            e=(IEnum)new Enumerator();e.Get(mic?1:0,1,out d);
            Guid id=typeof(IVol).GUID,z=Guid.Empty;d.Activate(ref id,23,IntPtr.Zero,out v);
            bool off;v.Muted(out off);
            if(mute){off=!off;v.Mute(off,ref z);}
            if(value>=0){v.Set(Math.Min(100,value)/100f,ref z);if(off)v.Mute(false,ref z);off=false;}
            float now;v.Read(out now);
            return new VolumeReading{off=off,silent=now<.001f,level=off?0:(int)Math.Round(now*100)};
        }catch{return new VolumeReading{level=-1};}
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
