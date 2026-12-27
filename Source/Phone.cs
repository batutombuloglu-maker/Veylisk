using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Automation;
using System.Threading.Tasks;
using Windows.Devices.Enumeration;

namespace Liquid {
static partial class Shell {
    internal static List<IntPtr> PhoneWindows(){
        var list=new List<IntPtr>();
        var pids=new HashSet<int>();
        foreach(var process in System.Diagnostics.Process.GetProcessesByName("PhoneExperienceHost"))using(process)pids.Add(process.Id);
        if(pids.Count==0)return list;
        EnumWindows(delegate(IntPtr h,IntPtr ignored){
            if(!IsWindowVisible(h)||IsIconic(h))return true;
            int pid;GetWindowThreadProcessId(h,out pid);
            if(!pids.Contains(pid))return true;
            if((WindowAppId(h)??"").StartsWith("Microsoft.YourPhone_8wekyb3d8bbwe!",StringComparison.OrdinalIgnoreCase))list.Add(h);
            return true;
        },IntPtr.Zero);
        return list;
    }
}
static class Phone {
    static bool ringing,callsBusy,batteryBusy;
    static int? charge;
    static DateTime callAt,batteryAt;
    internal static string Percent {get{return !AlertHub.Locked&&charge.HasValue&&Core.C.Extras.PhoneBattery?Core.L("Telefon ","Phone ")+charge+"%":null;}}
    internal static void Reset(){charge=null;batteryAt=DateTime.MinValue;}
    static bool Has(AutomationElement window,string[] names){
        var alternatives=names.Select(n=>(System.Windows.Automation.Condition)new PropertyCondition(AutomationElement.NameProperty,n,PropertyConditionFlags.IgnoreCase)).ToArray();
        return window.FindFirst(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new OrCondition(alternatives)))!=null;
    }
    internal static bool Incoming(){
        try{
            foreach(var h in Shell.PhoneWindows()){
                var el=AutomationElement.FromHandle(h);
                if(Has(el,new[]{"Accept","Answer","Accept call","Answer call","Yanıtla","Aramayı yanıtla","Kabul et"})&&
                    Has(el,new[]{"Reject","Decline","Decline call","Reject call","Reddet","Aramayı reddet"}))return true;
            }
        }catch{}
        return false;
    }
    internal static async void Poll(Modules x){
        if(!x.PhoneBattery||x.PhoneKey=="")Reset();
        else if(!batteryBusy&&DateTime.UtcNow>=batteryAt){
            batteryBusy=true;batteryAt=DateTime.UtcNow.AddSeconds(60);
            string key=x.PhoneKey;
            try{
                var device=(await Wireless.Bluetooth(false)).FirstOrDefault(d=>Protection.Fingerprint(d.Id)==key&&Wireless.Connected(d));
                int? level=device==null?null:Connections.Battery(device,await Task.Run(()=>Connections.Levels()));
                if(key==x.PhoneKey&&x.PhoneBattery)charge=level;
            }catch{charge=null;}finally{batteryBusy=false;}
        }
        if(!x.PhoneCalls){ringing=false;return;}
        if(callsBusy||Core.Quitting||AlertHub.Locked||DateTime.UtcNow<callAt)return;
        callsBusy=true;callAt=DateTime.UtcNow.AddSeconds(3);
        try{
            bool now=await Task.Run(()=>Incoming());
            if(now&&!ringing&&x.PhoneCalls&&!AlertHub.Locked&&!Core.Quitting)
                AlertHub.Add("call",Core.L("Gelen arama","Incoming call"),Core.L("Telefon Bağlantısı","Phone Link"));
            ringing=now;
        }catch{}finally{callsBusy=false;}
    }
}
sealed partial class Center {
    async void Mobile(){
        int id=version;var x=C.Extras;
        Card("\uE717",L("Gelen arama","Incoming call"),Detail(x.PhoneCalls?L("Telefon Bağlantısı’nda Türkçe veya İngilizce yanıtla ve reddet düğmeleri görünürse uyarır. Arayan bilgisi okunmaz.","Detects visible English or Turkish answer and decline buttons in Phone Link. No caller details collected."):L("Araç ayarlarından arama uyarılarını açabilirsin.","Turn on call alerts in Tool settings.")),ActionButton(L("Telefon Bağlantısı","Open Phone Link"),()=>Shell.Run("ms-phone:"),176));
        var rows=Col();var info=Detail(!x.PhoneBattery?L("Araç ayarlarından telefon pilini aç.","Enable phone battery in Tool settings."):L("Eşleştirilmiş cihazlar okunuyor…","Checking paired devices…"));
        Card("\uE8EA",L("Telefon pili","Phone battery"),info,rows);
        if(!x.PhoneBattery||Core.Testing)return;
        try{
            var devices=await Wireless.Bluetooth(false);
            var found=await Task.Run(()=>Connections.Levels());
            if(id!=version)return;
            info.Text=L("Telefonunu seç. Yalnızca bağlı cihaz Windows’a pil verisi gönderirse kapsülde gösterilir.","Choose your phone. The capsule shows a percentage only if the connected device reports it to Windows.");
            if(devices.Length==0)info.Text=L("Eşleşmiş cihaz yok.","No paired devices.");
            foreach(var d in devices){
                var key=Protection.Fingerprint(d.Id);var selected=x.PhoneKey==key;
                int? level=Wireless.Connected(d)?Connections.Battery(d,found):null;
                rows.Children.Add(Row(Label(d.Name,220),Label(level.HasValue?level+"%":"—",63),ActionButton(selected?L("Kaldır","Remove"):L("Seç","Select"),delegate{
                    x.PhoneKey=selected?"":key;Phone.Reset();Core.Save();Phone.Poll(x);Navigate(3);
                },134,selected)));
                rows.Children.Add(Gap(1,5));
            }
        }catch{info.Text=L("Bluetooth bilgisi alınamadı.","Bluetooth is unavailable.");}
    }
}
}
