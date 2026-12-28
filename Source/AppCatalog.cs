using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Liquid {
sealed class CatalogItem {
    public string Key,Name,Target;
}
static class AppCatalog {
    public const string Prefix=@"shell:AppsFolder\";
    static readonly StringComparer Ignore=StringComparer.OrdinalIgnoreCase;
    static Task<CatalogItem[]> pending;
    static DateTime updated;
    static int shellRetries;
    public static CatalogItem[] Items=new CatalogItem[0];
    public static int Registered;
    internal static bool Photos;
    public static bool Ready {get{return updated!=default(DateTime);}}
    public static bool IsApp(string key){
        return !string.IsNullOrWhiteSpace(key)&&key.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase)
            &&key.Length>Prefix.Length&&key.Length<=1024&&!key.Any(c=>c=='"'||char.IsControl(c));
    }
    public static bool CanPin(string key){
        return IsApp(key)||(Shell.Local(key)&&(key.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||key.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)));
    }
    public static CatalogItem Find(string key){return Items.FirstOrDefault(i=>Ignore.Equals(i.Key,key));}
    public static string Title(string key){
        var row=Find(key);
        if(row!=null)return row.Name;
        if(IsApp(key))return key.Substring(Prefix.Length).Split('!').Last();
        return Path.GetFileNameWithoutExtension(key);
    }
    public static string PinKey(string key){
        if(IsApp(key))return key;
        var id=ShellImages.Package(key);
        if(id!=null&&Find(Prefix+id)!=null)return Prefix+id;
        return key;
    }
    public static string Existing(string key){
        var item=Find(key);
        return Core.C.Pins.FirstOrDefault(p=>Ignore.Equals(p,key)||(item!=null&&!string.IsNullOrEmpty(item.Target)&&Ignore.Equals(p,item.Target)));
    }
    public static string WindowKey(string path,string id){
        var pins=Core.C.Pins;
        if(!string.IsNullOrEmpty(path)&&pins.Contains(path,Ignore))return path;
        if(!string.IsNullOrEmpty(id)){
            var identity=Prefix+id;
            var matchingPin=pins.FirstOrDefault(p=>Ignore.Equals(p,identity));
            if(matchingPin!=null)return matchingPin;
            if(Find(identity)!=null)return identity;
        }
        if(!string.IsNullOrEmpty(path)){
            var pin=Items.FirstOrDefault(i=>Ignore.Equals(i.Target,path)&&pins.Contains(i.Key,Ignore));
            if(pin!=null)return pin.Key;
        }
        return path;
    }
    public static async void Warm(){
        if(Ready||pending!=null||Core.Quitting)return;
        await Refresh();
    }
    public static async void Open(string key){
        if(!Ready&&IsApp(key)){await Refresh();if(Core.Quitting)return;}
        if(Ignore.Equals(key,Core.Binary)){Core.OpenSettings();return;}
        if(!IsApp(key)){if(CanPin(key))Shell.Run(key);return;}
        // Only dispatch identifiers that Windows returned for the current account.
        var row=Find(key);
        if(row==null){Core.Toast(Core.L("Uygulama bulunamadı. Başlat’ta F5 ile yenile.","App not found. Refresh Start with F5."));return;}
        if(Ignore.Equals(row.Target,Core.Binary)){Core.OpenSettings();return;}
        Shell.Run(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"\""+row.Key+"\"");
    }
    static void Release(object obj){if(obj!=null&&Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);}
    // Enumerate only known launcher locations, never an arbitrary program tree.
    static void Collect(string dir,List<CatalogItem> rows,HashSet<string> known,bool recurse,int depth=0){
        try{
            if(depth>12||!Shell.Local(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return;
            foreach(var p in Directory.EnumerateFiles(dir)){
                if(!CanPin(p))continue;
                string name=Path.GetFileNameWithoutExtension(p);
                if(string.IsNullOrWhiteSpace(name)||!known.Add(name))continue;
                rows.Add(new CatalogItem{Key=p,Name=name});
            }
            if(recurse)foreach(var child in Directory.EnumerateDirectories(dir))Collect(child,rows,known,true,depth+1);
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
    }
    static void AppPaths(List<CatalogItem> rows,HashSet<string> known){
        var paths=new HashSet<string>(rows.Select(x=>x.Target??x.Key),Ignore);
        foreach(var hive in new[]{Microsoft.Win32.RegistryHive.CurrentUser,Microsoft.Win32.RegistryHive.LocalMachine})
        foreach(var view in new[]{Microsoft.Win32.RegistryView.Registry64,Microsoft.Win32.RegistryView.Registry32}){
            try{
                using(var root=Microsoft.Win32.RegistryKey.OpenBaseKey(hive,view))
                using(var apps=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths")){
                    if(apps==null)continue;
                    foreach(string key in apps.GetSubKeyNames()){
                        if(!key.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))continue;
                        try{
                            using(var app=apps.OpenSubKey(key)){
                                var file=app==null?null:app.GetValue(null) as string;
                                if(string.IsNullOrWhiteSpace(file))continue;
                                file=file.Trim().Trim('"');
                                if(!file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!Shell.Local(file)||!paths.Add(file)||!File.Exists(file))continue;
                                var name=Path.GetFileNameWithoutExtension(file);
                                if(name.StartsWith("unins",StringComparison.OrdinalIgnoreCase)||name.Equals("setup",StringComparison.OrdinalIgnoreCase)||name.Equals("update",StringComparison.OrdinalIgnoreCase))continue;
                                var info=System.Diagnostics.FileVersionInfo.GetVersionInfo(file);
                                var label=info.FileDescription;
                                if(string.IsNullOrWhiteSpace(label)||label.Length>96||label.Any(char.IsControl))label=name;
                                if(known.Contains(name)||!known.Add(label))continue;
                                rows.Add(new CatalogItem{Key=file,Target=file,Name=label});
                            }
                        }catch{}
                    }
                }
            }catch{}
        }
    }
    static object Property(object item,string name,params object[] args){
        return item.GetType().InvokeMember(name,System.Reflection.BindingFlags.GetProperty|System.Reflection.BindingFlags.InvokeMethod,null,item,args);
    }
    static CatalogItem[] Read(){
        var rows=new List<CatalogItem>();
        var ids=new HashSet<string>(Ignore);
        object shell=null,folder=null,entries=null;
        try{
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            folder=Property(shell,"NameSpace","shell:AppsFolder");entries=Property(folder,"Items");
            int count=Convert.ToInt32(Property(entries,"Count"));
            for(int n=0;n<count;n++){
                object item=null;
                try{
                    item=Property(entries,"Item",n);
                    string name=(string)Property(item,"Name"),key=Prefix+(string)Property(item,"Path");
                    if(!IsApp(key)||string.IsNullOrWhiteSpace(name)||!ids.Add(key))continue;
                    var row=new CatalogItem{Key=key,Name=name.Trim()};
                    rows.Add(row);
                    row.Target=Property(item,"ExtendedProperty","System.Link.TargetParsingPath") as string;
                }catch(COMException){}catch(Exception ex){Core.Error(ex);}
                finally{Release((object)item);}
            }
        }catch(Exception ex){Core.Error(ex);}
        finally{Release((object)entries);Release((object)folder);Release((object)shell);}
        var known=new HashSet<string>(rows.Select(r=>r.Name),Ignore);
        Collect(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),rows,known,true);
        Collect(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),rows,known,true);
        Collect(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),rows,known,false);
        Collect(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),rows,known,false);
        AppPaths(rows,known);
        // Include installed Windows utilities without walking arbitrary directories.
        var targets=new HashSet<string>(rows.Select(i=>i.Target??i.Key),Ignore);
        foreach(var tool in new[]{
            "charmap|Karakter Eşlem|Character Map", "magnify|Büyüteç|Magnifier",
            "osk|Ekran Klavyesi|On-Screen Keyboard", "mstsc|Uzak Masaüstü Bağlantısı|Remote Desktop Connection",
            "resmon|Kaynak İzleyicisi|Resource Monitor","msinfo32|Sistem Bilgisi|System Information",
            "dxdiag|DirectX Tanı Aracı|DirectX Diagnostic Tool","winver|Windows Hakkında|About Windows",
            "colorcpl|Renk Yönetimi|Color Management","sndvol|Ses Düzeyi Karıştırıcısı|Volume Mixer",
            "mblctr|Windows Mobility Center|Windows Mobility Center","control|Denetim Masası|Control Panel",
            "cmd|Komut İstemi|Command Prompt","dfrgui|Sürücüleri Birleştir ve İyileştir|Defragment and Optimize Drives",
            "cleanmgr|Disk Temizleme|Disk Cleanup","stikynot|Yapışkan Notlar|Sticky Notes",
            "wfs|Windows Faks ve Tarama|Windows Fax and Scan","cttune|ClearType Metin Ayarlayıcısı|ClearType Text Tuner"}){
            var parts=tool.Split('|');
            string path=Path.Combine(Environment.SystemDirectory,parts[0]+".exe");
            if(!File.Exists(path)||!targets.Add(path)||parts.Any(known.Contains))continue;
            var label=Core.L(parts[1],parts[2]);
            known.Add(label);rows.Add(new CatalogItem{Key=path,Target=path,Name=label});
        }
        foreach(var row in rows)if(Ignore.Equals(row.Name,"Gmail")||Ignore.Equals(row.Name,"Bitwarden")||Ignore.Equals(row.Name,"WhatsApp")||Ignore.Equals(row.Name,"ChatGPT")||Ignore.Equals(row.Name,"Gemini")||Ignore.Equals(row.Name,"Spotify"))
            ShellImages.Prepare(row.Key);
        Photos=ShellImages.Load("ms-photos:",true)!=null;
        return rows.ToArray();
    }
    sealed class CatalogComparer:IEqualityComparer<CatalogItem>{
        public bool Equals(CatalogItem a,CatalogItem b){return a.Key==b.Key&&a.Name==b.Name&&a.Target==b.Target;}
        public int GetHashCode(CatalogItem item){return item.Key.GetHashCode();}
    }
    // Called from the dispatcher. Shell enumeration has its own STA and never blocks typing.
    static async void RetryCatalog(int attempt){
        await Task.Delay(attempt==1?1500:attempt==2?5000:15000);
        if(!Core.Quitting&&attempt==shellRetries&&Registered==0)await Refresh(true);
    }
    public static async Task Refresh(bool force=false){
        if(!force&&Registered>0&&DateTime.UtcNow-updated<TimeSpan.FromSeconds(25))return;
        if(pending==null){
            var source=new TaskCompletionSource<CatalogItem[]>();
            pending=source.Task;
            var worker=new Thread(new ThreadStart(delegate{
                try{source.SetResult(Read());}catch(Exception ex){Core.Error(ex);source.SetResult(new CatalogItem[0]);}
            })){IsBackground=true,Name="Windows apps"};
            worker.SetApartmentState(ApartmentState.STA);worker.Start();
        }
        var request=pending;
        var result=await request;
        if(request!=pending)return;
        pending=null;
        int count=result.Count(i=>IsApp(i.Key));
        if(count==0&&shellRetries<3&&!Core.Testing){
            int attempt=++shellRetries;
            RetryCatalog(attempt);
        }else if(count>0)shellRetries=0;
        if(count==0&&Registered>0)return;

        bool changed=!Items.SequenceEqual(result,new CatalogComparer());
        if(changed)Items=result;
        Registered=count;updated=DateTime.UtcNow;
        if(Core.Quitting||Core.Bar==null)return;

        if(changed){
            if(Core.Bar.IsVisible||Core.Testing||Core.Bar.NeedsPackageRefresh){
                if(Core.Bar.NeedsPackageRefresh||Core.C.Pins.Any(IsApp))Core.Bar.RefreshPackages();
                else Core.Bar.PollTasks();
            }
            Core.Top.RefreshAppIcons();
        }
        Launcher.Schedule();
    }
}
}
