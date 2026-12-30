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
    internal bool Personal,Read;
    internal string Icon {get{switch(Kind){
        case "whatsapp":return "\uE8F2";case "gmail":return "\uE715";case "download":return "\uE896";
        case "power":return "\uEBA0";case "usb":return "\uE88E";case "audio":return "\uE7F6";
        case "reminder":return "\uE916";case "rain":return "\uE753";default:return "\uE7ED";
    }}}
}
static class AlertHub {
    internal static readonly List<AlertRecord> History=new List<AlertRecord>();
    static readonly Queue<AlertRecord> pending=new Queue<AlertRecord>();
    static bool locked;
    internal static bool Locked {get{return locked;}}
    internal static bool Quiet;
    internal static bool Unread {get{return History.Any(a=>!a.Read);}}
    static void Changed(){
        DesktopPanels.RefreshAlerts();
        if(Core.Bar!=null)Core.Bar.RefreshBell();
        if(Core.Top!=null)Core.Top.ActivityChanged();
    }
    internal static void MarkRead(){
        foreach(var item in History)item.Read=true;
        pending.Clear();
        if(Core.Top!=null)Core.Top.HideBanner();
    }
    internal static void Mute(){
        Quiet=!Quiet;pending.Clear();
        if(Core.Top!=null)Core.Top.HideBanner();
        Changed();
    }
    internal static void Remove(AlertRecord record){
        History.Remove(record);
        var keep=pending.Where(x=>x!=record).ToArray();pending.Clear();
        foreach(var item in keep)pending.Enqueue(item);
        if(Core.Top!=null)Core.Top.DismissBanner(record);
        Changed();
    }
    static int notified=101;
    static FileSystemWatcher watcher;
    static string L(string a,string b){return Core.L(a,b);}
    static string Short(string text,int max){
        return new string((text??"").Take(max).Select(c=>char.IsControl(c)||char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format?' ':c).ToArray()).Trim();
    }
    internal static void Add(string kind,string title,string text,bool personal=false){
        if(locked||Core.Quitting)return;
        var line=new AlertRecord{Kind=kind,Title=Short(title,72),Text=personal&&Core.C.PrivateAlerts?L("İçerik gizli","Content hidden"):Short(text,180),Personal=personal};
        if(kind!="reminder"&&History.Take(6).Any(e=>e.Kind==kind&&e.Title==line.Title&&e.Text==line.Text&&(line.When-e.When).TotalSeconds<4))return;
        History.Insert(0,line);
        if(History.Count>32)History.RemoveAt(32);
        if(!Core.Testing&&!Quiet){
            if(pending.Count==4)pending.Dequeue();
            pending.Enqueue(line);
        }
        Changed();Pump();
    }
    internal static bool Allowed(string host,string origin){
        Uri uri;
        return (host=="web.whatsapp.com"||host=="mail.google.com")&&ChatWindow.SecureAddress(origin,out uri)&&uri.IdnHost==host;
    }
    internal static void Clear(){
        History.Clear();pending.Clear();if(Core.Top!=null)Core.Top.HideBanner();Changed();
    }
    internal static void Privacy(bool enabled){
        Core.C.PrivateAlerts=enabled;
        if(enabled){
            pending.Clear();History.RemoveAll(item=>item.Personal);
            if(Core.Top!=null)Core.Top.HideBanner();
        }
        Core.Save();Changed();
    }
    internal static void Session(bool hidden){
        locked=hidden;
        if(hidden){if(Core.Bar!=null)Core.Bar.CloseFlyout();Clear();if(Core.Top!=null)Core.Top.HidePrivatePages();}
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
        Transfers.Folder=null;
        if(watcher!=null){watcher.Dispose();watcher=null;}
        if(!Core.C.WatchDownloads||Core.Testing||Core.Quitting)return;
        IntPtr ptr=IntPtr.Zero;
        try{
            var id=new Guid("374DE290-123F-4565-9164-39C4925E467B");
            if(SHGetKnownFolderPath(ref id,0,IntPtr.Zero,out ptr)!=0)return;
            var dir=Marshal.PtrToStringUni(ptr);
            if(!Shell.Local(dir)||!Directory.Exists(dir))return;
            Transfers.Folder=dir;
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
    internal void DismissBanner(AlertRecord record){if(banner==record)HideBanner();}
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
        if(Expanded&&(Page==2||Page==7||Page==4&&(quickPage==6||quickPage==7)))Collapse();
    }
    internal void ActivityChanged(){
        if(Expanded&&Page==4&&quickPage==6&&details!=null)Fetch(false);
    }
    void ShowAlerts(){
        AlertHub.MarkRead();
        if(Core.Bar!=null)Core.Bar.RefreshBell();
        Notice(AlertHub.History.Count+L(" bildirim"," notifications"));
        details.Children.Add(NoticeList.Toolbar(428));
        details.Children.Add(Space(1,9));
        details.Children.Add(NoticeList.Cards(428,null));
    }
    internal void VisitAlert(string kind){
        if(kind=="power"){Open(5,true);ShowPower();}
        else if(kind=="rain")Open(14,true);
        else if(kind=="whatsapp")SelectTab(8);
        else if(kind=="gmail")SelectTab(12);
        else if(kind=="audio")OpenQuick(2);
        else if(kind=="reminder")Open(7,true);
    }
}
// Share the same themed controls in the dock and the top panel.
abstract class NoticeList:Surface {
    NoticeList():base("Notifications"){}
    internal static UIElement Toolbar(double width){
        var privacy=Btn(Row(G(C.PrivateAlerts?"\uE72E":"\uE785",15),Island.Space(6),
            T(C.PrivateAlerts?L("Gizlilik açık","Privacy on"):L("Gizlilik kapalı","Privacy off"),12,1,true)),
            L("Özel içerikleri gizle","Hide private content"),delegate{AlertHub.Privacy(!C.PrivateAlerts);},width-178,34,true);
        if(C.PrivateAlerts)privacy.Background=B("#4842BFB3");
        var quiet=Btn(Row(G(AlertHub.Quiet?"\uE7ED":"\uE74F",14),Island.Space(5),
            T(AlertHub.Quiet?L("Sesi aç","Resume"):L("Sessiz","Mute"),12)),
            L("Veylisk uyarılarını duraklat veya sürdür","Pause or resume Veylisk alerts"),AlertHub.Mute,86,34,true);
        if(AlertHub.Quiet)quiet.Background=B("#56DA9634");
        var clear=Btn(L("Temizle","Clear"),L("Tümünü temizle","Clear all"),AlertHub.Clear,78,34,true);
        clear.IsEnabled=AlertHub.History.Count>0;
        return Row(privacy,Island.Space(7),quiet,Island.Space(7),clear);
    }
    internal static StackPanel Cards(double width,Action close,Dictionary<AlertRecord,Border> cache=null){
        var list=Col();list.VerticalAlignment=VerticalAlignment.Top;
        if(AlertHub.History.Count==0){
            var icon=G("\uEA8F",29);icon.Foreground=accent;
            var empty=T(L("Yeni bildirim yok","You're all caught up"),16,1,true);
            empty.HorizontalAlignment=HorizontalAlignment.Center;
            var hint=T(L("Veylisk uyarıları ve hatırlatmalar burada görünür.","Veylisk alerts and reminders appear here."),13,.76);
            hint.Width=width-36;hint.TextWrapping=TextWrapping.Wrap;hint.TextAlignment=TextAlignment.Center;
            list.Children.Add(Col(Island.Space(1,57),icon,Island.Space(1,12),empty,Island.Space(1,6),hint));
            return list;
        }
        DateTime last=DateTime.MinValue;
        foreach(var item in AlertHub.History){
            if(last!=item.When.Date){
                last=item.When.Date;
                var date=T(last==DateTime.Today?L("Bugün","Today"):last.ToString("d MMMM",Core.Culture),12,.8,true);
                date.Margin=new Thickness(4,3,0,7);list.Children.Add(date);
            }
            Border saved;
            if(cache!=null&&cache.TryGetValue(item,out saved)){list.Children.Add(saved);continue;}
            var color=B(item.Kind=="gmail"?"#53EB6D56":item.Kind=="whatsapp"?"#4930BA89":item.Kind=="reminder"?"#609871E9":"#55528BD9");
            var badge=Tile(G(item.Icon,17),35,35,12);badge.Padding=new Thickness(0);badge.Margin=new Thickness(0);badge.Background=color;
            var title=T(item.Title,13,1,true);title.Width=width-149;
            var time=T(item.When.ToString("HH:mm"),11,.76);time.Width=44;time.TextAlignment=TextAlignment.Right;
            var text=T(item.Text,12,.85);text.Width=width-105;text.TextWrapping=TextWrapping.Wrap;text.MaxHeight=35;
            var line=Row(badge,Island.Space(11),Col(Row(title,time),Island.Space(1,3),text));
            var kind=item.Kind;
            bool actionable=kind=="rain"||kind=="audio"||kind=="power"||kind=="reminder"||
                kind=="whatsapp"&&!C.HiddenApps.Contains(0)||kind=="gmail"&&!C.HiddenApps.Contains(4);
            var main=Btn(line,item.Text,actionable?(Action)delegate{if(close!=null)close();Core.Top.VisitAlert(kind);}:null,width-41,66);
            if(!actionable)main.Cursor=Cursors.Arrow;
            var remove=Glyph("\uE711",L("Bildirimi kaldır","Dismiss"),delegate{AlertHub.Remove(item);},29,30);
            var card=Tile(Row(main,remove),width,66,15);
            card.Margin=new Thickness(0,0,0,7);card.Padding=new Thickness(0);list.Children.Add(card);
            if(cache!=null)cache[item]=card;
        }
        return list;
    }
}
}
