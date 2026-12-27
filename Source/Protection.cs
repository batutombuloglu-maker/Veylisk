using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Management;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Win32;
using Windows.Networking.Connectivity;
namespace Liquid {
static class Protection {
    static string L(string tr,string en){return Core.L(tr,en);}
    static string Unknown {get{return L("Bilgi yok","Unavailable");}}
    internal static string Fingerprint(string key){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","");
    }
    internal static bool Active(object start,object stop){
        return start is long&&stop is long&&(long)start>0&&(long)stop==0;
    }
    static void Collect(RegistryKey key,List<string> apps,bool classic){
        foreach(string n in key.GetSubKeyNames()){
            using(var item=key.OpenSubKey(n)){
                if(item==null)continue;
                if(!classic&&n=="NonPackaged"){Collect(item,apps,true);continue;}
                if(Active(item.GetValue("LastUsedTimeStart"),item.GetValue("LastUsedTimeStop")))
                    apps.Add(classic?n.Split('#').Last():n.Split('_')[0]);
            }
        }
    }
    internal static string Devices(string type){
        try{
            using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\"+type)){
                if(k!=null){
                    var names=new List<string>();Collect(k,names,false);
                    return names.Count==0?L("Etkin kayıt yok","No active entries"):string.Join(", ",names.Distinct().Take(10));
                }
            }
        }catch{}
        return Unknown;
    }
    static string State(bool? value){return !value.HasValue?Unknown:value.Value?L("Açık","On"):L("Kapalı","Off");}
    internal static string Defense(){
        bool? antivirus=null,realtime=null,firewall=null;
        try{
            using(var q=new ManagementObjectSearcher(@"root\Microsoft\Windows\Defender","SELECT AntivirusEnabled,RealTimeProtectionEnabled FROM MSFT_MpComputerStatus"))
            using(var results=q.Get())foreach(ManagementObject item in results)using(item){
                antivirus=item["AntivirusEnabled"] as bool?;realtime=item["RealTimeProtectionEnabled"] as bool?;break;
            }
        }catch{}
        try{
            dynamic policy=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2"));
            try{
                int flags=policy.CurrentProfileTypes;
                var list=new[]{1,2,4}.Where(n=>(flags&n)!=0).ToArray();
                if(list.Length>0)firewall=list.All(n=>(bool)policy.FirewallEnabled[n]);
            }finally{System.Runtime.InteropServices.Marshal.ReleaseComObject(policy);}
        }catch{}
        return "Defender    "+State(antivirus)+"     ·     "+L("Gerçek zamanlı","Real-time")+"    "+State(realtime)+"\n"+L("Tüm etkin ağlarda güvenlik duvarı","Firewall on all active profiles")+"    "+State(firewall);
    }
    internal static async Task<string> Traffic(){
        try{
            var profile=NetworkInformation.GetInternetConnectionProfile();
            if(profile!=null){
                var now=DateTimeOffset.UtcNow;
                var usage=await Music.Wait(profile.GetAttributedNetworkUsageAsync(now.AddDays(-1),now,new NetworkUsageStates()));
                var rows=usage.GroupBy(u=>u.AttributionName).Select(group=>new{Name=group.Key,Amount=group.Sum(u=>(double)u.BytesReceived+u.BytesSent)})
                    .Where(x=>x.Amount>0).OrderByDescending(x=>x.Amount).Take(20).Select(x=>
                        (string.IsNullOrWhiteSpace(x.Name)?"—":x.Name.Split('\\').Last())+"    ·    "+(x.Amount/1048576).ToString("0.00")+" MiB").ToArray();
                if(rows.Length>0)return string.Join("\n",rows);
            }
        }catch{}
        return L("Windows bu bağlantıda uygulama verisi sağlamadı.","Windows did not return app usage on this connection.");
    }
    static HashSet<string> previous;
    static string StatePath {get{return Path.Combine(Core.Dir,"startup-fingerprints.txt");}}
    static bool checkedState;
    static HashSet<string> LoadState(){
        try{
            if(File.Exists(StatePath)&&new FileInfo(StatePath).Length<=140000){
                var lines=File.ReadAllLines(StatePath);
                if(lines.All(s=>s.Length==64&&s.All(Uri.IsHexDigit)))return new HashSet<string>(lines);
            }
        }catch{}
        return null;
    }
    static void SaveState(HashSet<string> set){
        try{
            if(set.Count>2000)return;
            string tmp=StatePath+"."+Guid.NewGuid().ToString("N");
            File.WriteAllLines(tmp,set);
            if(File.Exists(StatePath))File.Replace(tmp,StatePath,null);else File.Move(tmp,StatePath);
        }catch{}
    }
    static DateTime next;
    static bool watching;
    static int generation;
    internal static HashSet<string> Startup(){
        var set=new HashSet<string>();
        foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
        foreach(var view in new[]{RegistryView.Registry32,RegistryView.Registry64})
        using(var parent=RegistryKey.OpenBaseKey(hive,view))
        using(var key=parent.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
            if(key==null)continue;
            foreach(string name in key.GetValueNames())
                set.Add(Fingerprint(hive+"|"+name+"|"+key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames)));
        }
        foreach(var root in new[]{Environment.SpecialFolder.Startup,Environment.SpecialFolder.CommonStartup}){
            string dir=Environment.GetFolderPath(root);
            if(Shell.Local(dir)&&Directory.Exists(dir))foreach(var file in Directory.EnumerateFiles(dir))
                if(!file.EndsWith("desktop.ini",StringComparison.OrdinalIgnoreCase))set.Add(Fingerprint(file));
        }
        return set;
    }
    internal static async void Watch(bool enabled){
        if(!enabled){
            if(!checkedState||previous!=null||watching){
                checkedState=true;previous=null;generation++;next=DateTime.MinValue;
                try{if(File.Exists(StatePath))File.Delete(StatePath);}catch{}
            }
            return;
        }
        if(watching||DateTime.UtcNow<next)return;
        int id=generation;watching=true;next=DateTime.UtcNow.AddSeconds(45);
        try{
            var set=await Task.Run(()=>Startup());
            if(id!=generation||Core.Quitting||!Core.C.Extras.StartWatch)return;
            if(previous==null)previous=LoadState();
            int count=previous==null?0:set.Except(previous).Count();
            if(previous==null||!set.SetEquals(previous))SaveState(set);
            previous=set;
            if(count>0)AlertHub.Add("startup",L("Başlangıç değişti","Startup changed"),count+L(" yeni veya değişmiş kayıt. Başlangıç uygulamalarını incele."," new or changed entries. Review startup apps."));
        }catch{}finally{watching=false;}
    }
    internal static bool SafeFile(string file){
        try{return Shell.Local(file)&&file.IndexOf('"')<0&&file.IndexOf(':',2)<0&&File.Exists(file)&&(File.GetAttributes(file)&(FileAttributes.ReparsePoint|FileAttributes.Directory))==0;}
        catch{return false;}
    }
    internal static string Scan(string file){
        try{
            if(Core.Testing||!SafeFile(file))return L("Yerel bir dosya seç.","Choose a local file.");
            string cmd=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Windows Defender","MpCmdRun.exe");
            using(var p=Process.Start(new ProcessStartInfo(cmd,"-Scan -ScanType 3 -File \""+file+"\" -DisableRemediation"){
                WorkingDirectory=Path.GetDirectoryName(cmd),UseShellExecute=false,CreateNoWindow=true})){
                if(!p.WaitForExit(180000))return L("Tarama hâlâ sürüyor. Windows Güvenliği’ni kontrol et.","Still scanning. Check Windows Security.");
                return p.ExitCode==0?L("Tarama tamamlandı · Kod 0","Scan complete · Code 0"):L("Tehdit veya tarama hatası. Windows Güvenliği’ni kontrol et. Kod ","Detection or scan error. Check Windows Security. Code ")+p.ExitCode;
            }
        }catch{return L("Defender başlatılamadı.","Could not start Defender.");}
    }
}
sealed partial class Center {
    async void Security(){
        int id=version;string pending=L("Kontrol ediliyor…","Checking…");
        var state=Detail(pending);var sensors=Detail(pending);var traffic=Detail(pending);
        var note=Detail(L("Yalnızca seçtiğin yerel dosya. Otomatik düzeltme istenmez.","Only the local file you select. No automatic remediation requested."));
        Card("\uEA18",L("Windows koruması","Windows protection"),state,ActionButton(L("Windows Güvenliği","Windows Security"),()=>Shell.Run("windowsdefender:"),187));
        Card("\uE714",L("Kamera ve mikrofon","Camera and microphone"),sensors,Detail(L("Windows kullanım kayıtları eksik veya gecikmeli olabilir.","Windows activity records may be delayed or incomplete.")));
        var scan=ActionButton(L("Dosya seç ve tara","Choose file and scan"),null,195,true);
        scan.Click+=async delegate{
            var d=new OpenFileDialog{CheckFileExists=true,Multiselect=false};
            if(Core.Testing||d.ShowDialog(this)!=true)return;
            scan.IsEnabled=false;note.Text=L("Taranıyor…","Scanning…");
            string file=d.FileName;
            note.Text=await Task.Run(()=>Protection.Scan(file));scan.IsEnabled=true;
        };
        Card("\uE8B7",L("Defender taraması","Defender scan"),note,scan);
        Card("\uE770",L("Etkin ağ · 24 saat · Alınan + gönderilen","Active network · 24h · Received + sent"),traffic,ActionButton(L("Windows veri kullanımı","Windows data usage"),()=>Shell.Run("ms-settings:datausage"),201));
        Card("\uE7E8",L("Başlangıç uygulamaları","Startup apps"),Detail(C.Extras.StartWatch?L("Run kayıtları ve başlangıç klasörleri izleniyor.","Watching Run entries and startup folders."):L("Uyarılar kapalı. Araç ayarlarından açabilirsin.","Alerts are off. Enable in Tool settings.")),ActionButton(L("Uygulamaları incele","Review startup apps"),()=>Shell.Run("ms-settings:startupapps"),195));
        if(Core.Testing)return;
        var network=Task.Run(()=>Protection.Traffic());var check=Task.Run(()=>Protection.Defense());
        sensors.Text=await Task.Run(()=>L("Kamera","Camera")+"    ·    "+Protection.Devices("webcam")+"\n"+L("Mikrofon","Microphone")+"    ·    "+Protection.Devices("microphone"));
        if(id!=version)return;
        state.Text=await check;traffic.Text=await network;
        while(id==version&&IsVisible&&!AlertHub.Locked){
            await Task.Delay(5000);
            if(id!=version||!IsVisible||AlertHub.Locked)return;
            sensors.Text=await Task.Run(()=>L("Kamera","Camera")+"    ·    "+Protection.Devices("webcam")+"\n"+L("Mikrofon","Microphone")+"    ·    "+Protection.Devices("microphone"));
        }
    }
}
}
