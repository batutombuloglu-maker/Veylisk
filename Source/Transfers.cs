using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
namespace Liquid {
static class Transfers {
    internal static string Folder;
    static DateTime next;
    static bool busy;
    static readonly List<CoreWebView2DownloadOperation> live=new List<CoreWebView2DownloadOperation>();
    static long external=-1;
    static string current;
    internal static string Text {get{return Core.C.Extras.Progress?current:null;}}
    internal static void Track(CoreWebView2DownloadOperation op){
        if(!Core.C.Extras.Progress||live.Count>=32)return;
        live.Add(op);EventHandler<object> changed=null;
        changed=delegate{
            try{if(op.State==CoreWebView2DownloadState.InProgress)return;op.StateChanged-=changed;}catch{}
            live.Remove(op);
        };
        op.StateChanged+=changed;
    }
    internal static bool Partial(string file){
        string ext=Path.GetExtension(file).ToLowerInvariant();
        return ext==".crdownload"||ext==".part"||ext==".download";
    }
    static long BrowserBytes(string dir){
        long total=-1;
        try{
            foreach(string file in Directory.EnumerateFiles(dir).Where(Partial).Take(32)){
                var f=new FileInfo(file);
                if((f.Attributes&FileAttributes.ReparsePoint)==0&&DateTime.UtcNow-f.LastWriteTimeUtc<TimeSpan.FromMinutes(2))total=Math.Max(0,total)+f.Length;
            }
        }catch{}
        return total;
    }
    internal static string Progress(long done,long size){
        if(done<0)return null;
        if(size>0)return Math.Min(99,Math.Floor(100d*done/size))+"%";
        return done>=1048576?(done/1048576d).ToString("0.#")+" MB":done/1024+" KB";
    }
    internal static async void Poll(bool enabled){
        if(!enabled){external=-1;current=null;live.Clear();return;}
        if(!busy&&Folder!=null&&DateTime.UtcNow>=next){
            busy=true;var dir=Folder;
            try{long amount=await Task.Run(()=>BrowserBytes(dir));if(Folder==dir)external=amount;}
            finally{busy=false;next=DateTime.UtcNow.AddSeconds(external>=0?2:6);}
        }
        if(Folder==null)external=-1;
        if(Core.Quitting||!Core.C.Extras.Progress)return;
        long done=-1,size=0;bool unknown=false;
        for(int i=live.Count-1;i>=0;i--){
            try{
                var item=live[i];if(item.State!=CoreWebView2DownloadState.InProgress){live.RemoveAt(i);continue;}
                long total=System.Convert.ToInt64(item.TotalBytesToReceive);
                if(total<=0)unknown=true;else size+=total;
                done=Math.Max(0,done)+item.BytesReceived;
            }catch{live.RemoveAt(i);}
        }
        current=done>=0?Progress(done,unknown?0:size):Progress(external,0);
    }
}
partial class Dock {
    readonly List<Action> badges=new List<Action>();
    TextBlock progress;
    void TransferChip(){
        progress=null;if(Transfers.Text==null)return;
        progress=T(Transfers.Text,11,1,true);progress.Foreground=accent;progress.MaxWidth=vertical?42:60;
        var down=G("\uE896",14);down.Foreground=accent;
        Push(Btn(Col(down,progress),L("İndirme · İndirilenler’i aç","Downloading · Open Downloads"),delegate{Shell.Run("explorer.exe","shell:Downloads");}),vertical?44:61);
    }
    internal static int CountPrefix(string title){
        if(string.IsNullOrWhiteSpace(title)||(title[0]!='('&&title[0]!='['))return 0;
        int end=title.IndexOf(title[0]=='('?')':']'),n;
        return end>1&&end<=4&&int.TryParse(title.Substring(1,end-1),out n)&&n>0?n:0;
    }
    void Badge(Grid grid,string key){
        var text=T("",10,1,true);text.Foreground=Brushes.White;text.TextAlignment=TextAlignment.Center;
        var dot=new Border{Background=B("#C83452"),CornerRadius=new CornerRadius(9),VerticalAlignment=VerticalAlignment.Top,
            HorizontalAlignment=HorizontalAlignment.Right,MinWidth=17,Height=17,Padding=new Thickness(3,0,3,0),Child=text,Visibility=Visibility.Collapsed};
        grid.Children.Add(dot);
        string identity=(AppCatalog.Title(key)+" "+key).ToLowerInvariant();
        string source=identity.Contains("whatsapp")?"whatsapp":identity.Contains("gmail")?"gmail":null;
        badges.Add(delegate{
            int count=0;
            if(!AlertHub.Locked){
                foreach(var task in tasks)if(task.Key==key)count=Math.Max(count,CountPrefix(task.Title));
                if(source!=null)count=Math.Max(count,AlertHub.History.Count(x=>!x.Read&&x.Kind==source));
            }
            string label=count>99?"99+":count.ToString();
            if(text.Text!=label){text.Text=label;dot.Visibility=count>0?Visibility.Visible:Visibility.Collapsed;}
        });
    }
    void UpdateExtras(){
        foreach(var badge in badges)badge();
        if((progress==null)!=(Transfers.Text==null)){Build();return;}
        if(progress!=null&&progress.Text!=Transfers.Text)progress.Text=Transfers.Text;
    }
}
}
