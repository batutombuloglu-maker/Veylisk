using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Media.Devices;

namespace Liquid {
[ComVisible(true),Guid("657804FA-D6AD-4496-8A60-352752AF4F89"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IVolumeEvents {
    [PreserveSig]int OnNotify(IntPtr data);
}
static partial class Sound {
    static readonly Guid context=Guid.NewGuid();
    static readonly object endpointLock=new object();
    static volatile Listener current;
    static IVol endpoint;
    static bool stopped,recheck;
    static volatile int writes;
    static Dispatcher ui;
    // Only the fixed header of AUDIO_VOLUME_NOTIFICATION_DATA is required.
    [StructLayout(LayoutKind.Sequential)]
    struct Header {internal Guid source;internal int muted;internal float scalar;}
    [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
    sealed class Listener:IVolumeEvents {
        internal string id;
        int sequence;
        public int OnNotify(IntPtr data){
            if(data==IntPtr.Zero)return 0;
            try{
                var h=(Header)Marshal.PtrToStructure(data,typeof(Header));
                if(h.source!=context)Post(h);
            }catch(Exception){return 0;}
            return 0;
        }
        // No endpoint calls, waiting or UI work on the audio callback thread.
        internal void Post(Header h){
            if(!(h.scalar>=0&&h.scalar<=1))return;
            int token=Interlocked.Increment(ref sequence),ticket=writes;
            ui.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
                if(Core.Quitting||current!=this||token!=Volatile.Read(ref sequence)||ticket!=writes)return;
                revision++;
                Publish(Reading(h.scalar,h.muted!=0),true);
            }));
        }
    }
    static VolumeReading Reading(float scalar,bool muted){
        return new VolumeReading{off=muted,silent=scalar<.001f,level=muted?0:(int)Math.Round(scalar*100)};
    }
    static void Publish(VolumeReading value,bool external){
        bool changed=Last!=value.level||Muted!=value.off||Zero!=value.silent;
        bool announce=external&&changed&&Last>=0&&value.level>=0;
        Apply(value,false);
        if(!changed)return;
        if(Core.Bar!=null)Core.Bar.VolumeChanged();
        if(Core.Top==null)return;
        Core.Top.VolumeChanged();
        if(announce&&!Core.Game&&!AlertHub.Locked&&Core.Top.IsVisible&&!Core.Top.Expanded&&Core.Bar!=null&&!Core.Bar.HasFlyout)
            Core.Toast(Loud(Last));
    }
    static void Detach(){
        var old=current;current=null;
        if(endpoint==null)return;
        try{if(old!=null)endpoint.Unsubscribe(old);}catch(COMException){}
        finally{Marshal.ReleaseComObject(endpoint);endpoint=null;}
    }
    // The low-frequency check also recovers after endpoint changes or a driver restart.
    static VolumeReading Sample(){
        lock(endpointLock){
            IEnum enumerator=null;IDev device=null;
            try{
                if(stopped)return new VolumeReading{level=-1};
                enumerator=(IEnum)new Enumerator();enumerator.Get(0,1,out device);
                string id;device.GetId(out id);
                if(current==null||current.id!=id){
                    Detach();
                    Guid iid=typeof(IVol).GUID;
                    device.Activate(ref iid,23,IntPtr.Zero,out endpoint);
                    var next=new Listener{id=id};
                    endpoint.Subscribe(next);current=next;
                }
                bool off;float scalar;
                endpoint.Muted(out off);endpoint.Read(out scalar);
                return Reading(scalar,off);
            }catch{
                Detach();
                return Read(-1,false,false);
            }finally{
                if(device!=null)Marshal.ReleaseComObject(device);
                if(enumerator!=null)Marshal.ReleaseComObject(enumerator);
            }
        }
    }
    static void DeviceChanged(object sender,DefaultAudioRenderDeviceChangedEventArgs args){
        var dispatcher=ui;
        if(dispatcher!=null&&!dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(new Action(delegate{
            if(polling)recheck=true;else Poll();
        }));
    }
    internal static async Task<bool> TestNotifications(){
        if(!Core.Testing)return false;
        ui=Dispatcher.CurrentDispatcher;
        var actual=await Task.Run(()=>Sample());
        var listener=current;
        Checks.LauncherLog("Audio notifications registered="+(listener!=null));
        if(listener==null)listener=current=new Listener();
        try{
            // Exercise the callback without writing to the user's endpoint.
            Action<float,bool> send=delegate(float value,bool mute){
                var data=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Header)));
                try{
                    Marshal.StructureToPtr(new Header{muted=mute?1:0,scalar=value},data,false);
                    listener.OnNotify(data);
                }finally{Marshal.FreeHGlobal(data);}
            };
            var watch=System.Diagnostics.Stopwatch.StartNew();
            send(.48f,true);
            await ui.InvokeAsync(new Action(delegate{}),DispatcherPriority.Input);
            if(!Muted||Last!=0||!Core.Bar.HasSound(0,true)||!Core.Top.HasSound(0,true))return false;
            send(.48f,false);send(.61f,false);send(.83f,false);
            await ui.InvokeAsync(new Action(delegate{}),DispatcherPriority.Input);
            Checks.LauncherLog("Two simulated audio updates ms="+watch.ElapsedMilliseconds);
            return !Muted&&Last==83&&Core.Bar.HasSound(83,false)&&Core.Top.HasSound(83,false);
        }finally{
            lock(endpointLock)Detach();
            Publish(actual,false);ui=null;
        }
    }
    internal static void Listen(){
        ui=Dispatcher.CurrentDispatcher;
        try{MediaDevice.DefaultAudioRenderDeviceChanged+=DeviceChanged;}catch(Exception){}
        Poll();
    }
    internal static void Stop(){
        if(ui==null)return;
        try{MediaDevice.DefaultAudioRenderDeviceChanged-=DeviceChanged;}catch(Exception){}
        lock(endpointLock){stopped=true;Detach();}
    }
    internal static async void Poll(){
        if(ui==null||Core.Testing||polling||Core.Quitting)return;
        polling=true;
        int ticket=revision;
        var previous=current;
        try{
            var reading=await Task.Run(()=>Sample());
            if(!Core.Quitting&&revision==ticket&&!recheck)Publish(reading,previous==current);
        }catch(Exception ex){Core.Error(ex);}
        finally{polling=false;if(recheck){recheck=false;Poll();}}
    }
}
}
