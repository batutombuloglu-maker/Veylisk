using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
namespace Liquid {
sealed class AlertRecord {
    internal string Kind,Title,Text;
    internal DateTime When=DateTime.Now;
    internal bool Personal;
    internal string Icon {get{switch(Kind){
        case "whatsapp":return "\uE8F2";case "gmail":return "\uE715";case "download":return "\uE896";
        case "power":return "\uEBA0";case "usb":return "\uE88E";case "audio":return "\uE7F6";
        case "rain":return "\uE753";default:return "\uE7ED";
    }}}
}
static class AlertHub {
    internal static readonly List<AlertRecord> History=new List<AlertRecord>();
    static readonly Queue<AlertRecord> pending=new Queue<AlertRecord>();
    static bool locked;
    static int notified=101;
    static FileSystemWatcher watcher;
    static string L(string a,string b){return Core.L(a,b);}
    static string Short(string text,int max){
        return new string((text??"").Take(max).Select(c=>char.IsControl(c)||char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format?' ':c).ToArray()).Trim();
    }
    internal static void Add(string kind,string title,string text,bool personal=false){
        if(locked||Core.Quitting)return;
        var line=new AlertRecord{Kind=kind,Title=Short(title,72),Text=personal&&Core.C.PrivateAlerts?L("İçerik gizli","Content hidden"):Short(text,180),Personal=personal};
        if(History.Take(6).Any(e=>e.Kind==kind&&e.Title==line.Title&&e.Text==line.Text&&(line.When-e.When).TotalSeconds<4))return;
        History.Insert(0,line);
        if(History.Count>32)History.RemoveAt(32);
        if(!Core.Testing){
            if(pending.Count==4)pending.Dequeue();
            pending.Enqueue(line);
            Core.Top.ActivityChanged();Pump();
        }
    }
    internal static bool Allowed(string host,string origin){
        Uri uri;
        return (host=="web.whatsapp.com"||host=="mail.google.com")&&ChatWindow.SecureAddress(origin,out uri)&&uri.IdnHost==host;
    }
    internal static void Clear(){
        History.Clear();pending.Clear();if(Core.Top!=null)Core.Top.HideBanner();
    }
    internal static void Privacy(bool enabled){
        Core.C.PrivateAlerts=enabled;
        if(enabled){
            pending.Clear();History.RemoveAll(item=>item.Personal);
            if(Core.Top!=null)Core.Top.HideBanner();
        }
        Core.Save();if(Core.Top!=null)Core.Top.ActivityChanged();
    }
    internal static void Session(bool hidden){
        locked=hidden;
        if(hidden){Clear();if(Core.Top!=null)Core.Top.HidePrivatePages();}
    }
    internal static int Threshold(int percent){
        return percent<0?101:percent<=5?5:percent<=10?10:percent<=20?20:101;
    }
    internal static void Pump(){
        if(Core.Testing||Core.Quitting||locked||Core.Top==null)return;
        if(!Stats.OnBattery||Stats.Battery>23)notified=101;
        int level=Threshold(Stats.Battery);
        if(Stats.OnBattery&&level<notified){
            notified=level;
            Add("power",L("Pil seviyesi düşük","Low battery"),Stats.Power+L("  ·  Güç kaynağını bağlayabilirsin.","  ·  Connect a charger."));
        }
        if(!Core.Top.CanAlert)return;
        while(pending.Count>0){
            var item=pending.Dequeue();
            if((DateTime.Now-item.When).TotalSeconds<=35){Core.Top.Banner(item);break;}
        }
    }
    internal static bool CompletedName(string before,string after){
        return !string.IsNullOrEmpty(before)&&!string.IsNullOrEmpty(after)&&
            new[]{".crdownload",".part",".download"}.Contains(Path.GetExtension(before).ToLowerInvariant())&&
            !new[]{".tmp",".crdownload",".part",".download"}.Contains(Path.GetExtension(after).ToLowerInvariant());
    }
    [DllImport("shell32.dll")]static extern int SHGetKnownFolderPath(ref Guid id,uint flags,IntPtr user,out IntPtr path);
    internal static void SyncDownloads(){
        if(watcher!=null){watcher.Dispose();watcher=null;}
        if(!Core.C.WatchDownloads||Core.Testing||Core.Quitting)return;
        IntPtr ptr=IntPtr.Zero;
        try{
            var id=new Guid("374DE290-123F-4565-9164-39C4925E467B");
            if(SHGetKnownFolderPath(ref id,0,IntPtr.Zero,out ptr)!=0)return;
            var dir=Marshal.PtrToStringUni(ptr);
            if(!Shell.Local(dir)||!Directory.Exists(dir))return;
            watcher=new FileSystemWatcher(dir){NotifyFilter=NotifyFilters.FileName,IncludeSubdirectories=false};
            watcher.Renamed+=async delegate(object sender,RenamedEventArgs e){
                try{
                    if(!CompletedName(e.OldName,e.Name))return;
                    await Task.Delay(1200);
                    if(!File.Exists(e.FullPath)||Core.Quitting)return;
                    await Core.Top.Dispatcher.InvokeAsync(new Action(delegate{
                        if(sender==watcher&&Core.C.WatchDownloads)Download(e.Name);
                    }));
                }catch{}
            };
            watcher.EnableRaisingEvents=true;
        }catch{if(watcher!=null)watcher.Dispose();watcher=null;}
        finally{if(ptr!=IntPtr.Zero)Marshal.FreeCoTaskMem(ptr);}
    }
    internal static void Download(string name){
        Add("download",L("İndirme tamamlandı","Download finished"),Core.C.PrivateAlerts?"":Path.GetFileName(name??""),true);
    }
}
partial class Island {
    AlertRecord banner;
    DispatcherTimer bannerEnd;
    internal bool CanAlert {get{return !Expanded&&IsVisible&&!Core.Game&&message==null&&banner==null;}}
    internal void Banner(AlertRecord item){
        if(!CanAlert)return;
        banner=item;Rebuild(false);
        bannerEnd=Later(4600,HideBanner);
    }
    internal void HideBanner(){
        if(bannerEnd!=null)bannerEnd.Stop();
        if(banner==null)return;
        banner=null;if(!Expanded)Rebuild(false);
    }
    UIElement BannerContent(){
        var title=T(banner.Title,14,1,true);title.Width=315;
        var below=T(banner.Text,13,.85);below.Width=315;
        var symbol=G(banner.Icon,21);symbol.Foreground=accent;
        var content=Row(Tile(symbol,50,42,15),Space(8),Col(title,below));
        return Btn(content,L("Bildirimleri aç","Open notifications"),delegate{OpenQuick(6);},393,62);
    }
    internal void HidePrivatePages(){
        if(Expanded&&Page==4&&(quickPage==6||quickPage==7))Collapse();
    }
    internal void ActivityChanged(){
        if(Expanded&&Page==4&&quickPage==6&&details!=null&&!details.IsMouseOver)Fetch(false);
    }
    void ShowAlerts(){
        Notice(AlertHub.History.Count+L(" bildirim"," notifications"));
        var privacy=Btn(Row(G(C.PrivateAlerts?"\uE72E":"\uE785",15),Space(6),T(C.PrivateAlerts?L("Gizlilik açık","Privacy on"):L("Gizlilik kapalı","Privacy off"),13,1,true)),
            L("Özel bildirim içeriklerini gizle","Hide sensitive notification text"),delegate{AlertHub.Privacy(!C.PrivateAlerts);if(details!=null&&details.IsMouseOver)Fetch(false);},154,34,true);
        if(C.PrivateAlerts)privacy.Background=B("#4842BFB3");
        details.Children.Add(Row(Space(3),privacy,Space(9),Btn(L("Temizle","Clear"),L("Geçmişi temizle","Clear history"),delegate{AlertHub.Clear();Fetch(false);},98,34,true),Space(9),
            Btn("Windows",L("Bildirim merkezi","Notification center"),delegate{Collapse();if(!Core.Testing)Shell.Keys(91,(byte)(Environment.OSVersion.Version.Build>=22000?78:65));},110,34,true)));
        details.Children.Add(Space(1,6));
        if(AlertHub.History.Count==0)Note(L("Yeni bildirimler burada görünür. WhatsApp ve Gmail için ilgili panelde site bildirimlerine izin ver.","New alerts appear here. Allow notifications in the WhatsApp and Gmail panels."));
        foreach(var item in AlertHub.History){
            var record=item;
            var icon=G(item.Icon,18);icon.Foreground=accent;icon.Width=32;
            var title=T(item.Title,14,1,true);title.Width=303;
            var text=T(item.Text,12,.81);text.Width=303;text.ToolTip=item.Text;
            var content=Row(icon,Space(9),Col(title,text),T(item.When.ToString("HH:mm"),12,.75));
            var btn=Btn(content,item.Text,delegate{
                if(record.Kind=="power"){Open(5,true);ShowPower();}
                else if(record.Kind=="rain")Open(14,true);
                else if(record.Kind=="whatsapp")SelectTab(8);
                else if(record.Kind=="gmail")SelectTab(12);
                else if(record.Kind=="audio")OpenQuick(2);
            },428,54,true);
            btn.Margin=new Thickness(2,3,2,3);details.Children.Add(btn);
        }
        Note(L("Son 32 bildirim bellekte tutulur. Ekran kilitlendiğinde geçmiş silinir.","The last 32 alerts remain in memory until screen lock."));
    }
}
}