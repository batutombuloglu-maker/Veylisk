using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Windows.Devices.Radios;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth;

namespace Liquid {
sealed class NetworkRow {
    public string Name,Profile;
    public Guid Adapter;
    public bool Connected,Secure,Available;
    public int Signal;
    public string Identity;
}
static class Wireless {
    const string Lib="wlanapi.dll";
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Adapter {
        public Guid id;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string description;
        public int state;
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Available {
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string profile;
        public uint length;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=32)]public byte[] ssid;
        public int bss,count,connectable,reason,phyCount;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=8)]public int[] types;
        public int more,signal,secure,auth,cipher,flags,reserved;
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Connection {
        public int mode;
        [MarshalAs(UnmanagedType.LPWStr)]public string profile;
        public IntPtr ssid,bssid;
        public int bss,flags;
    }
    [DllImport(Lib)]static extern int WlanOpenHandle(int version,IntPtr reserved,out int actual,out IntPtr handle);
    [DllImport(Lib)]static extern int WlanCloseHandle(IntPtr handle,IntPtr reserved);
    [DllImport(Lib)]static extern int WlanEnumInterfaces(IntPtr h,IntPtr reserved,out IntPtr data);
    [DllImport(Lib)]static extern int WlanGetAvailableNetworkList(IntPtr h,ref Guid adapter,int flags,IntPtr reserved,out IntPtr data);
    [DllImport(Lib)]static extern int WlanScan(IntPtr h,ref Guid adapter,IntPtr ssid,IntPtr extra,IntPtr reserved);
    [DllImport(Lib)]static extern void WlanFreeMemory(IntPtr p);
    [DllImport(Lib)]static extern int WlanConnect(IntPtr h,ref Guid id,ref Connection options,IntPtr reserved);
    [DllImport(Lib)]static extern int WlanDisconnect(IntPtr h,ref Guid id,IntPtr reserved);
    static IntPtr Open(){
        IntPtr h;int version;int code=WlanOpenHandle(2,IntPtr.Zero,out version,out h);
        if(code!=0)throw new System.ComponentModel.Win32Exception(code);
        return h;
    }
    static T[] Read<T>(IntPtr block) where T:struct{
        int n=Marshal.ReadInt32(block);
        if(n<0||n>16384)throw new InvalidOperationException();
        var result=new T[n];int stride=Marshal.SizeOf(typeof(T));
        for(int i=0;i<n;i++)result[i]=(T)Marshal.PtrToStructure(IntPtr.Add(block,8+i*stride),typeof(T));
        return result;
    }
    static Adapter[] Adapters(IntPtr h){
        IntPtr block;int code=WlanEnumInterfaces(h,IntPtr.Zero,out block);
        if(code!=0)throw new System.ComponentModel.Win32Exception(code);
        try{return Read<Adapter>(block);}finally{WlanFreeMemory(block);}
    }
    public static int AdapterCount(){
        var h=Open();try{return Adapters(h).Length;}finally{WlanCloseHandle(h,IntPtr.Zero);}
    }
    public static int NetworkBytes {get{return Marshal.SizeOf(typeof(Available));}}
    public static NetworkRow[] Sort(IEnumerable<NetworkRow> rows){
        return rows.OrderByDescending(r=>r.Connected).ThenByDescending(r=>!string.IsNullOrEmpty(r.Profile)).ThenByDescending(r=>r.Signal)
            .GroupBy(r=>r.Identity).Select(g=>g.First()).OrderByDescending(r=>r.Connected).ThenByDescending(r=>r.Signal).ToArray();
    }
    public static NetworkRow[] Networks(bool scan){
        IntPtr h=Open();
        try{
            var rows=new List<NetworkRow>();var adapters=Adapters(h);
            if(scan){
                foreach(var a in adapters){var id=a.id;WlanScan(h,ref id,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);}
                System.Threading.Thread.Sleep(1800);
            }
            int last=0;
            foreach(var a in adapters){
                IntPtr block;Guid id=a.id;
                int code=WlanGetAvailableNetworkList(h,ref id,0,IntPtr.Zero,out block);
                if(code!=0){last=code;continue;}
                try{
                    foreach(var n in Read<Available>(block)){
                        int len=(int)n.length;if(len<=0||len>32||n.bss!=1)continue;
                        string name=Encoding.UTF8.GetString(n.ssid,0,len);
                        name=new string(name.Where(c=>!char.IsControl(c)&&c!='\u202E').ToArray());
                        if(string.IsNullOrWhiteSpace(name))continue;
                        rows.Add(new NetworkRow{Name=name,Profile=(n.flags&2)!=0?n.profile:null,Adapter=id,
                            Connected=(n.flags&1)!=0,Secure=n.secure!=0,Available=n.connectable!=0,Signal=n.signal,
                            Identity=Convert.ToBase64String(n.ssid,0,len)+"/"+n.auth});
                    }
                }finally{WlanFreeMemory(block);}
            }
            if(rows.Count==0&&last!=0)throw new System.ComponentModel.Win32Exception(last);
            return Sort(rows);
        }finally{WlanCloseHandle(h,IntPtr.Zero);}
    }
    public static bool Switch(NetworkRow row){
        if(Core.Testing||!row.Connected&&string.IsNullOrEmpty(row.Profile))return false;
        var h=Open();
        try{
            var current=Networks(false).FirstOrDefault(r=>r.Identity==row.Identity&&r.Adapter==row.Adapter);
            if(current==null||current.Connected!=row.Connected||current.Profile!=row.Profile)return false;
            if(row.Connected)return WlanDisconnect(h,ref row.Adapter,IntPtr.Zero)==0;
            var profile=new Connection{profile=row.Profile,bss=1};
            return WlanConnect(h,ref row.Adapter,ref profile,IntPtr.Zero)==0;
        }finally{WlanCloseHandle(h,IntPtr.Zero);}
    }
    public static async Task<Radio> Find(RadioKind kind){
        var radios=await Music.Wait(Radio.GetRadiosAsync());
        return radios.FirstOrDefault(r=>r.Kind==kind);
    }
    public static async Task<bool> Toggle(Radio radio,bool enable){
        if(Core.Testing||radio==null||await Music.Wait(Radio.RequestAccessAsync())!=RadioAccessStatus.Allowed)return false;
        var target=enable?RadioState.On:RadioState.Off;
        if(await Music.Wait(radio.SetStateAsync(target))!=RadioAccessStatus.Allowed)return false;
        for(int i=0;i<25&&radio.State!=target;i++)await Task.Delay(100);
        return radio.State==target;
    }
    public static bool Connected(DeviceInformation device){
        const string property="System.Devices.Aep.IsConnected";
        return device.Properties.ContainsKey(property)&&object.Equals(device.Properties[property],true);
    }
    public static async Task<DeviceInformation[]> Bluetooth(bool nearby){
        var rows=new List<DeviceInformation>();
        foreach(bool low in new[]{false,true}){
            var selector=low?BluetoothLEDevice.GetDeviceSelectorFromPairingState(!nearby):BluetoothDevice.GetDeviceSelectorFromPairingState(!nearby);
            var op=DeviceInformation.FindAllAsync(selector,new[]{"System.Devices.Aep.IsConnected","System.Devices.BatteryLife","System.Devices.Aep.DeviceAddress"},DeviceInformationKind.AssociationEndpoint);
            var work=Music.Wait(op);
            if(await Task.WhenAny(work,Task.Delay(nearby?10000:3500))!=work){op.Cancel();continue;}
            rows.AddRange(await work);
        }
        return rows.Where(d=>!string.IsNullOrWhiteSpace(d.Name)).OrderByDescending(Connected).GroupBy(d=>d.Name).Select(g=>g.First()).ToArray();
    }
}
}
