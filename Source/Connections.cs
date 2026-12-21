using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Devices.Enumeration;
namespace Liquid {
static class Connections {
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_List_SizeW(out uint n,string filter,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_ListW(string filter,[Out]char[] list,uint n,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Locate_DevNodeW(out uint dev,string id,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_DevNode_PropertyW(uint dev,ref Property key,out uint type,byte[] data,ref uint len,uint flags);
    [StructLayout(LayoutKind.Sequential)]struct Property {public Guid guid;public uint id;}
    static string[] Present(string bus){
        const uint flags=0x101;uint length;
        if(CM_Get_Device_ID_List_SizeW(out length,bus,flags)!=0||length==0||length>512*1024)return new string[0];
        var list=new char[length];
        if(CM_Get_Device_ID_ListW(bus,list,length,flags)!=0)return new string[0];
        return new string(list).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
    }
    static byte[] Read(uint device,string guid,uint key,out uint type){
        var property=new Property{guid=new Guid(guid),id=key};
        uint length=1024;
        byte[] buf=new byte[length];
        return CM_Get_DevNode_PropertyW(device,ref property,out type,buf,ref length,0)==0?buf.Take((int)length).ToArray():null;
    }
    public static Dictionary<string,int> Levels(){
        var result=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        try{
            foreach(string bus in new[]{"BTHENUM","BTHLEDEVICE","BTHLE"}){
                foreach(string id in Present(bus)){
                    uint dev,type;
                    if(CM_Locate_DevNodeW(out dev,id,0)!=0)continue;
                    var value=Read(dev,"104EA319-6EE2-4701-BD47-8DDBF425BBE5",2,out type);
                    if(value==null||value.Length!=1||value[0]>100)continue;
                    result[id]=value[0];
                    var label=Read(dev,"a45c254e-df1c-4efd-8020-67d146a850e0",14,out type);
                    if(label!=null&&type==18)result[Encoding.Unicode.GetString(label).TrimEnd('\0')]=value[0];
                }
            }
        }catch{}
        return result;
    }
    internal static int? Battery(DeviceInformation device,Dictionary<string,int> found){
        object value;
        if(device.Properties.TryGetValue("System.Devices.BatteryLife",out value)&&value!=null){
            int n;if(int.TryParse(value.ToString(),out n)&&n>=0&&n<=100)return n;
        }
        int pct;if(found.TryGetValue(device.Name,out pct))return pct;
        if(device.Properties.TryGetValue("System.Devices.Aep.DeviceAddress",out value)&&value!=null){
            string address=value.ToString().Replace(":","").Replace("-","");
            if(address.Length==12)foreach(var entry in found)if(entry.Key.IndexOf(address,StringComparison.OrdinalIgnoreCase)>=0)return entry.Value;
        }
        return null;
    }
    internal static bool IsHeadphones(string name){
        return new[]{"kulaklık","kulaklik","headphone","headset","airpods","earphone","earbud","buds","hands-free","mikrofonlu kulaklık"}.Any(n=>name.IndexOf(n,StringComparison.OrdinalIgnoreCase)>=0);
    }
    static HashSet<string> usb,headsets;
    static DispatcherTimer delay;
    static bool scanning;
    internal static void Changed(){
        if(Core.Quitting||Core.Testing)return;
        if(delay==null){
            delay=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(1600)};
            delay.Tick+=delegate{delay.Stop();Inspect();};
        }
        delay.Stop();delay.Start();
    }
    static void Compare(HashSet<string> before,HashSet<string> after,bool audio){
        if(before==null)return;
        bool connected=after.Except(before).Any(),removed=before.Except(after).Any();
        string name=audio?Core.L("Kulaklık","Headphones"):"USB";
        if(connected||removed)AlertHub.Add(audio?"audio":"usb",name,connected?Core.L("Bağlandı","Connected"):Core.L("Bağlantı kesildi","Disconnected"));
    }
    static async void Inspect(){
        if(Core.Quitting)return;
        if(scanning){Changed();return;}
        scanning=true;
        try{
            var nodes=await Task.Run(()=>new HashSet<string>(Present("USB").Where(x=>x.StartsWith(@"USB\VID_",StringComparison.OrdinalIgnoreCase)&&x.IndexOf("&MI_",StringComparison.OrdinalIgnoreCase)<0)));
            Compare(usb,nodes,false);usb=nodes;
            var devices=await DeviceControls.Outputs();
            var current=new HashSet<string>(devices.Where(x=>IsHeadphones(x.Name)).Select(x=>x.Id));
            Compare(headsets,current,true);headsets=current;
        }catch{}finally{scanning=false;}
    }
}
}