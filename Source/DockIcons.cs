using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Liquid {
partial class Dock {
    sealed class IconSlot {
        internal string Key;
        internal TaskItem[] Tasks;
        internal Border Host;
        internal ImageSource Image;
        internal DateTime Next;
        internal int Attempts;
        internal bool Busy;
    }
    // Retain only the icons of the current strip. A PID/HWND change invalidates the entry.
    Dictionary<string,IconSlot> slots=new Dictionary<string,IconSlot>();
    Dictionary<string,IconSlot> prior;
    readonly Queue<Action> jobs=new Queue<Action>();
    int readers;
    volatile int revision;
    void BeginIcons(){
        revision++;
        lock(jobs)jobs.Clear();
        prior=slots;slots=new Dictionary<string,IconSlot>();
    }
    void FinishIcons(){
        prior=null;
        RetryIcons();
    }
    static void SetImage(Border host,ImageSource image){
        int tone=ShellImages.Contrast(image);
        host.Background=tone<0&&Studio.Theme!=4?B("#DFDBE7F3"):tone>0&&Studio.Theme==4?B("#D735465B"):null;
        host.Child=new Image{Source=image,Width=host.Width,Height=host.Height,Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(host.Child,BitmapScalingMode.HighQuality);
    }
    Border IconTile(string key,TaskItem[] items,double size){
        var host=new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size*.27),Background=B(Studio.Theme==4?"#D7E6FA":"#394C68")};
        var slot=new IconSlot{Key=key,Host=host,Tasks=items,Image=ShellImages.Cached(key)};
        IconSlot old;
        if(prior!=null&&prior.TryGetValue(key,out old)&&items.Length==old.Tasks.Length&&
            items.Zip(old.Tasks,(x,y)=>x.H==y.H&&x.Pid==y.Pid&&x.AppId==y.AppId&&x.Path==y.Path).All(same=>same)){
            slot.Image=old.Image??slot.Image;
            slot.Next=old.Next;slot.Attempts=old.Attempts;
        }
        if(slot.Image!=null)SetImage(host,slot.Image);
        else{
            string label=NameFor(key)??"";
            var ch=label.FirstOrDefault(char.IsLetterOrDigit);
            var text=T(ch==0?"•":char.ToUpperInvariant(ch).ToString(),size*.54,1,true);
            text.HorizontalAlignment=HorizontalAlignment.Center;host.Child=text;
        }
        if(prior!=null)slots.Add(key,slot);
        else QueueIcon(slot);
        return host;
    }
    ContextMenu MoreMenu(IEnumerable<string> keys){
        return Menu(keys.Select(k=>{
            var item=Item(NameFor(k),delegate{Select(k);});
            item.Icon=IconTile(k,tasks.Where(t=>t.Key==k).ToArray(),22);
            return item;
        }).ToArray());
    }
    void RetryIcons(){
        var now=DateTime.UtcNow;
        foreach(var slot in slots.Values)if(!slot.Busy&&slot.Next<=now)QueueIcon(slot);
    }
    internal static bool Settled(bool running,bool package,bool live,int attempts){
        // Some loaders reuse the same HWND for the final game. Probe once more
        // after the short splash period even when the first image was valid.
        return !running||package&&attempts>=2||live&&attempts>=4;
    }
    void QueueIcon(IconSlot slot){
        int version=revision;
        slot.Busy=true;
        Action read=delegate{
            if(version!=revision||Core.Quitting)return;
            bool live=false;
            ImageSource result=null;
            try{result=ShellImages.DockImage(slot.Key,slot.Tasks,out live);}
            catch(Exception ex){Core.Error(ex);}
            if(version!=revision||Dispatcher.HasShutdownStarted)return;
            Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
                if(version!=revision||Core.Quitting)return;
                slot.Busy=false;
                if(result!=null&&(live||slot.Image==null||slot.Attempts==0||AppCatalog.IsApp(slot.Key))){
                    if(result!=slot.Image)SetImage(slot.Host,result);
                    slot.Image=result;
                }
                // Games often publish their real icon only after the splash window.
                slot.Attempts++;
                bool package=AppCatalog.IsApp(slot.Key)&&slot.Key.Contains("!")&&result!=null;
                bool settled=result!=null&&Settled(slot.Tasks.Length>0,package,live,slot.Attempts);
                slot.Next=settled?DateTime.MaxValue:DateTime.UtcNow.AddSeconds(
                    slot.Attempts==1?.45:slot.Attempts==2?2:slot.Attempts==3?8:slot.Attempts==4?25:90);
            }));
        };
        lock(jobs){
            jobs.Enqueue(read);
            if(readers>=2)return;
            readers++;
        }
        var worker=new Thread(new ThreadStart(delegate{
            while(true){
                Action action;
                lock(jobs){
                    if(jobs.Count==0){readers--;return;}
                    action=jobs.Dequeue();
                }
                try{action();}catch(Exception ex){Core.Error(ex);}
            }
        })){IsBackground=true,Name="Dock images",Priority=ThreadPriority.BelowNormal};
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }
}
}
