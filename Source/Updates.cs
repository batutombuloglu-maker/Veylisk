using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
namespace Liquid {
// Checks report availability only. No executable is downloaded or launched from a feed.
static class Updates {
    internal static readonly Version Current=Version.Parse("0.23.0");
    public static string Local {get{return Path.Combine(Core.Dir,"Updates");}}
    static string Options {get{return Path.Combine(Core.Dir,"updates.txt");}}
    internal static bool Enabled=true,Busy;
    internal static string Repository="",Message="";
    internal static Version Available;
    internal static bool Remote;
    static DispatcherTimer timer;
    static DateTime next;
    static string L(string a,string b){return Core.L(a,b);}
    internal static bool Valid(string repo){
        return repo!=null&&Regex.IsMatch(repo,@"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_][A-Za-z0-9_.-]{0,99}\z")&&!repo.Contains("..");
    }
    internal static Version Parse(string text){
        Version ver;
        if(text==null||!Regex.IsMatch(text,@"\A[vV]?\d{1,5}\.\d{1,5}\.\d{1,5}\z")||!Version.TryParse(text.TrimStart('v','V'),out ver))return null;
        return ver;
    }
    internal static Version LocalVersion(string dir){
        Version top=Current;
        if(!Directory.Exists(dir))return top;
        foreach(string path in Directory.EnumerateFiles(dir,"Veylisk-*-win-x64.zip").Take(500)){
            var m=Regex.Match(Path.GetFileName(path),@"\AVeylisk-(.+)-win-x64\.zip\z",RegexOptions.IgnoreCase);
            var v=Parse(m.Groups[1].Value);
            if(v!=null&&v>top&&new FileInfo(path).Length>0)top=v;
        }
        return top;
    }
    public class Release {public string tag_name{get;set;}public bool prerelease{get;set;}public bool draft{get;set;}}
    internal static Version FromJson(string json){
        var item=new JavaScriptSerializer().Deserialize<Release>(json);
        return item==null||item.draft||item.prerelease?null:Parse(item.tag_name);
    }
    static Version Github(string repo){
        if(!Valid(repo))throw new InvalidDataException();
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/"+repo+"/releases/latest");
        req.UserAgent="Veylisk/0.22";req.AllowAutoRedirect=false;req.Timeout=9000;req.ReadWriteTimeout=9000;
        using(var response=(HttpWebResponse)req.GetResponse())
        using(var reader=new StreamReader(response.GetResponseStream())){
            char[] chars=new char[262144];int n=reader.ReadBlock(chars,0,chars.Length);
            if(n==chars.Length||response.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
            var version=FromJson(new string(chars,0,n));
            if(version==null)throw new InvalidDataException();
            return version;
        }
    }
    internal static void Start(){
        try{
            if(File.Exists(Options)&&new FileInfo(Options).Length<512){
                var lines=File.ReadAllLines(Options);
                Enabled=lines.Length==0||lines[0]!="off";
                if(lines.Length>1&&Valid(lines[1]))Repository=lines[1];
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        timer=new DispatcherTimer(DispatcherPriority.ApplicationIdle){Interval=TimeSpan.FromSeconds(45)};
        timer.Tick+=delegate{
            timer.Interval=TimeSpan.FromHours(1);
            if(Enabled&&!Core.Quitting&&DateTime.UtcNow>=next)Check(false);
        };timer.Start();
    }
    internal static bool Save(bool enabled,string repo){
        if(Busy||repo!=""&&!Valid(repo))return false;
        try{
            File.WriteAllLines(Options,new[]{enabled?"on":"off",repo});
            Enabled=enabled;Repository=repo;Message="";Available=null;next=DateTime.MinValue;return true;
        }catch(Exception e){Core.Error(e);return false;}
    }
    internal static async void Check(bool manual){
        if(Busy||Core.Testing)return;
        Busy=true;Message=L("Kontrol ediliyor…","Checking…");Refresh();
        var repo=Repository;
        Version newest=Current;bool failed=false;Remote=false;
        try{
            newest=await Task.Run(()=>LocalVersion(Local));
            if(repo!=""){
                var remote=await Task.Run(()=>Github(repo));
                if(remote>=newest){newest=remote;Remote=true;}
            }
        }catch{failed=true;}
        Busy=false;next=DateTime.UtcNow.AddHours(failed?1:24);
        if(Core.Quitting)return;
        Available=newest>Current?newest:null;
        Message=Available!=null?L("Yeni sürüm bulundu · ","New version · ")+Available+(Remote?"  ·  GitHub":L("  ·  Yerel paket","  ·  Local package")):
            failed?L("Kontrol tamamlanamadı. Kaynağı denetle.","Check failed. Verify the source."):
            repo==""?L("Klasörde daha yeni paket yok.","No newer local package."):L("En güncel sürümdesin.","Up to date.");
        if(Available!=null&&!manual)Core.Toast("Veylisk "+Available+L(" mevcut"," available"));
        Refresh();
    }
    static void Refresh(){if(Core.Pref!=null)Core.Pref.UpdateStatus();}
    internal static void OpenFolder(){
        if(Core.Testing)return;
        try{Directory.CreateDirectory(Local);Shell.Run(Local);}catch(Exception e){Core.Error(e);}
    }
}
static class Rollback {
    internal const string Patch22="A596E3122CAE407CAED2AF9238CB9BC11CE2F1F29E9A43ED01B0EE38EEE7585F";
    internal const string Build22="A7448D326DD262BDA3567891F03D0C470A167E070E625A409364827AFFB858D5";
    internal const string Patch21="E09A1ACC42666CF04CAABAF8BC2E275E3BBF09BE3BAB7D9E3B4A7F54D4FEDA58";
    internal const string Build21="06EA2AA005732BF657499F05F3FC3FCF5339F7391CC83BF2C49895E43C01481E";
    internal const string Build20="96DD859F98A9AD95CBD949EB1BE6B7AF33EFF34172D67998E559F4198B17F790";
    internal const string Build19="57EF3B263A10D30D8E7E47EFD24BF54FF6A6D8303AEDF5BE63C4A91FB976F30A";
    internal const string Patch18="6FCB3B58CEFB88A8702F8B177AE378C333E89FC33EADD5F59A2D1E1FDF03761E";
    internal const string Build18="1949706EF75BE68CEF67EAAA38420F853C83950741BD25D129D2955746F5F4E1";
    internal const string Build17="22786860988D749002749B416F5ED6729FC7493D983B37DF5675EF6B88B10B97";
    internal const string WinterBuild="5CAB0C42E326767321C84EBDD6B55EA2155A715BFFEE4E85C5A05BC7053C2369";
    internal const string LastBuild="33C83CD08BACE5D9E6C6A67B2F5842EA9B0FD459E11208B33D30ABD0D2E0BD8E";
    internal const string StableBuild="8CC94AD417880F32538A645AD637272587BD383C833E15394F4F1A53231B5031";
    internal const string PublicBuild="E7CBF4C9B1BFFC3AE9BB75A35022C169A148F173F303B3F72672A9DD6879F98B";
    internal const string LocalBuild="8EAD064DA4E8877638CA4C4C29F3718F5B8A33BB8C51946EBC6C82E5342BFC6E";
    internal static string Backup {get{return File.Exists(Path.Combine(Dir,"Veylisk-0.22.1.bak"))?"Veylisk-0.22.1.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.22.0.bak"))?"Veylisk-0.22.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.21.1.bak"))?"Veylisk-0.21.1.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.21.0.bak"))?"Veylisk-0.21.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.20.0.bak"))?"Veylisk-0.20.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.19.0.bak"))?"Veylisk-0.19.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.18.1.bak"))?"Veylisk-0.18.1.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.18.0.bak"))?"Veylisk-0.18.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.17.0.bak"))?"Veylisk-0.17.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.16.0.bak"))?"Veylisk-0.16.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.15.1.bak"))?"Veylisk-0.15.1.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.15.0.bak"))?"Veylisk-0.15.0.bak":File.Exists(Path.Combine(Dir,"Veylisk-0.14.1.bak"))?"Veylisk-0.14.1.bak":"Veylisk-0.14.0.bak";}}
    internal static string Previous {get{return Backup=="Veylisk-0.22.1.bak"?Patch22:Backup=="Veylisk-0.22.0.bak"?Build22:Backup=="Veylisk-0.21.1.bak"?Patch21:Backup=="Veylisk-0.21.0.bak"?Build21:Backup=="Veylisk-0.20.0.bak"?Build20:Backup=="Veylisk-0.19.0.bak"?Build19:Backup=="Veylisk-0.18.1.bak"?Patch18:Backup=="Veylisk-0.18.0.bak"?Build18:Backup=="Veylisk-0.17.0.bak"?Build17:Backup=="Veylisk-0.16.0.bak"?WinterBuild:Backup=="Veylisk-0.15.1.bak"?LastBuild:Backup=="Veylisk-0.15.0.bak"?StableBuild:Backup=="Veylisk-0.14.1.bak"?PublicBuild:LocalBuild;}}
    internal static string PriorVersion {get{return Previous==Patch22?"0.22.1":Previous==Build22?"0.22.0":Previous==Patch21?"0.21.1":Previous==Build21?"0.21.0":Previous==Build20?"0.20.0":Previous==Build19?"0.19.0":Previous==Patch18?"0.18.1":Previous==Build18?"0.18.0":Previous==Build17?"0.17.0":Previous==WinterBuild?"0.16.0":Previous==LastBuild?"0.15.1":Previous==StableBuild?"0.15.0":Previous==PublicBuild?"0.14.1":"0.14.0";}}
    static string Dir {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","LiquidIsland");}}
    static string ProgramPath {get{return Path.Combine(Dir,"LiquidIsland.exe");}}
    static string Prior {get{return Path.Combine(Dir,Backup);}}
    internal static string Digest(string path){
        using(var hash=SHA256.Create())using(var stream=File.OpenRead(path))
            return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","");
    }
    internal static bool Matches(string path,string hash){
        var file=new FileInfo(path);
        return file.Exists&&file.Length<16000000&&(file.Attributes&FileAttributes.ReparsePoint)==0&&Digest(path)==hash;
    }
    internal static bool CanRestore(){
        try{return !Core.Testing&&string.Equals(Core.Binary,ProgramPath,StringComparison.OrdinalIgnoreCase)&&Matches(Prior,Previous);}catch{return false;}
    }
    // Use an immutable copy as the helper because Windows locks a running EXE.
    internal static void Request(){
        if(!CanRestore()||MessageBox.Show(Core.L("Veylisk kapatılıp "+PriorVersion+" ile yeniden açılsın mı? Ekran profillerinin kopyası saklanır.","Restart Veylisk with "+PriorVersion+"? Display profiles will be backed up."),"Veylisk",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        try{
            Core.Save();
            if(File.Exists(Core.Settings))File.Copy(Core.Settings,Path.Combine(Core.Dir,"profile-015-"+DateTime.UtcNow.Ticks+".bak"));
            var file=Path.Combine(Dir,"Veylisk-rollback-"+Guid.NewGuid().ToString("N")+".exe");
            File.Copy(ProgramPath,file);
            if(!Matches(file,Digest(ProgramPath)))throw new InvalidDataException();
            using(var proc=Process.Start(new ProcessStartInfo(file,"--finish-rollback "+Process.GetCurrentProcess().Id){UseShellExecute=false,WorkingDirectory=Dir})){
                if(proc!=null)Core.Quit();
            }
        }catch(Exception e){Core.Error(e);MessageBox.Show(Core.L("Geri dönüş başlatılamadı.","Rollback could not start."),"Veylisk");}
    }
    internal static void Replace(string current,string previous,string expected,string oldHash,string saved){
        if(!Matches(current,expected)||!Matches(previous,oldHash)||File.Exists(saved))throw new InvalidDataException();
        string stage=current+"."+Guid.NewGuid().ToString("N")+".new";
        File.Copy(previous,stage);
        if(!Matches(stage,oldHash))throw new InvalidDataException();
        File.Replace(stage,current,saved);
        if(!Matches(current,oldHash))throw new InvalidDataException();
    }
    internal static void Finish(string value){
        int pid;
        if(!int.TryParse(value,out pid)||!string.Equals(Path.GetDirectoryName(Core.Binary),Dir,StringComparison.OrdinalIgnoreCase)||
            !Regex.IsMatch(Path.GetFileName(Core.Binary),@"^Veylisk-rollback-[a-f0-9]{32}\.exe$"))return;
        string expected=Digest(Core.Binary);
        try{
            try{
                using(var parent=Process.GetProcessById(pid)){
                    if(!string.Equals(parent.MainModule.FileName,ProgramPath,StringComparison.OrdinalIgnoreCase)||!parent.WaitForExit(12000))return;
                }
            }catch(ArgumentException){}
            Replace(ProgramPath,Prior,expected,Previous,Path.Combine(Dir,"Veylisk-0.23.0-"+DateTime.UtcNow.Ticks+".bak"));
            Process.Start(ProgramPath);
        }catch(Exception ex){
            Core.Error(ex);
            MessageBox.Show("Geri dönüş tamamlanamadı. / Rollback failed.","Veylisk");
            if(Matches(ProgramPath,expected))Process.Start(ProgramPath);
        }
    }
}
partial class Preferences {
    TextBlock statusLine;
    Button check,release;
    internal void UpdateStatus(){
        if(section!=8||statusLine==null)return;
        statusLine.Text=Updates.Message==""?L("Kontrol için hazır","Ready to check"):Updates.Message;
        check.IsEnabled=!Updates.Busy;
        release.Visibility=Updates.Available==null?Visibility.Collapsed:Visibility.Visible;
        release.Content=Updates.Remote?L("GitHub sürüm sayfası","GitHub releases"):L("Paket klasörünü aç","Open package folder");
    }
    void UpdatePage(){
        statusLine=T("",13,.86);statusLine.Width=284;
        check=Btn(L("Şimdi denetle","Check now"),L("Güncellemeleri denetle","Check updates"),delegate{Updates.Check(true);},136,34,true);
        check.Background=B(Studio.Theme==4?"#32669A97":"#4056D7C9");
        list.Children.Add(Tile(Row(Col(T("Veylisk  "+Updates.Current,16,1,true),statusLine),check),455,65));
        release=Btn("","",delegate{
            if(Core.Testing)return;
            if(Updates.Remote&&Updates.Valid(Updates.Repository))Shell.Run("https://github.com/"+Updates.Repository+"/releases/latest");
            else Updates.OpenFolder();
        },455,38,true);
        release.Margin=new Thickness(4);list.Children.Add(release);UpdateStatus();
        Switch(L("Günlük sürüm kontrolü","Daily checks"),Updates.Enabled,value=>Updates.Save(value,Updates.Repository));
        Info(L("Yerel klasörde sürüm numaralı ZIP dosyaları aranır. İstersen herkese açık GitHub deponu da ekle. Dosyalar otomatik kurulmaz.","Checks versioned ZIP names locally. You may also add a public GitHub repository. Nothing installs automatically."));
        var input=Field(Updates.Repository,291);input.MaxLength=140;
        var save=Btn(L("Kaydet","Save"),"GitHub",delegate{
            if(!Updates.Save(Updates.Enabled,input.Text.Trim())){statusLine.Text=L("Depo biçimini kontrol et veya tekrar dene.","Check repository name or retry.");return;}
            Updates.Check(true);
        },112,32,true);
        list.Children.Add(Tile(Col(T("GitHub  ·  "+L("kullanıcı/depo (isteğe bağlı)","owner/repository (optional)"),12,.78),Island.Space(1,5),Row(input,Island.Space(12),save)),455,77));
        ActionRow(L("Yerel paket klasörünü aç","Open local package folder"),Updates.OpenFolder);
        var back=Btn(L("Önceki sürüme dön  ·  ","Roll back to ")+Rollback.PriorVersion,Rollback.PriorVersion,Rollback.Request,455,40,true);
        back.IsEnabled=Rollback.CanRestore();back.Margin=new Thickness(4);list.Children.Add(back);
        if(!back.IsEnabled)Info(L("Geri dönüş için kurulumda doğrulanmış bir 0.14.x–0.19.0 yedeği gerekir.","Requires a verified 0.14.x–0.19.0 installation backup."));
    }
}
}