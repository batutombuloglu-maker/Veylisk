using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace Liquid {
static class Mixer {
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class EndpointEnumerator{}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Endpoints{void Skip();void Default(int flow,int role,out Endpoint value);}
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Endpoint {void Activate(ref Guid iid,int context,IntPtr arg,out Sessions manager);}
    [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Sessions {void A();void B();void List(out SessionList list);}
    [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface SessionList {void Count(out int count);void Get(int index,out Control control);}
    [ComImport,Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Control {void State(out int state);}
    [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Control2 {
        void State(out int state);void B();void C();void D();void E();void F();void G();void H();void I();
        void SessionId([MarshalAs(UnmanagedType.LPWStr)]out string id);
        void Instance([MarshalAs(UnmanagedType.LPWStr)]out string id);
        void Pid(out int pid);
    }
    [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Level {void Set(float value,ref Guid ctx);void Read(out float value);void Silence([MarshalAs(UnmanagedType.Bool)]bool value,ref Guid ctx);void Muted([MarshalAs(UnmanagedType.Bool)]out bool value);}
    internal class Item {
        internal string Name,Id;
        internal int Value;
        internal bool Muted;
    }
    static void Release(object obj){if(obj!=null&&Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);}
    internal static Item[] Access(string[] selected=null,int? volume=null,bool? mute=null){
        var items=new List<Item>();
        Endpoints endpoints=null;Endpoint device=null;Sessions manager=null;SessionList list=null;
        try{
            endpoints=(Endpoints)new EndpointEnumerator();endpoints.Default(0,1,out device);
            var guid=typeof(Sessions).GUID;device.Activate(ref guid,23,IntPtr.Zero,out manager);
            manager.List(out list);int count;list.Count(out count);
            for(int i=0;i<Math.Min(160,count);i++){
                Control entry=null;
                try{
                    list.Get(i,out entry);int state;entry.State(out state);if(state==2)continue;
                    var session=(Control2)entry;int pid;session.Pid(out pid);if(pid<=0)continue;
                    string id;session.Instance(out id);
                    if(string.IsNullOrWhiteSpace(id)||selected!=null&&!selected.Contains(id))continue;
                    string name;using(var p=Process.GetProcessById(pid))name=p.ProcessName;
                    var level=(Level)entry;Guid change=Guid.Empty;
                    if(!Core.Testing&&selected!=null){
                        if(volume.HasValue)level.Set(Math.Max(0,Math.Min(100,volume.Value))/100f,ref change);
                        if(mute.HasValue)level.Silence(mute.Value,ref change);
                    }
                    float n;bool off;level.Read(out n);level.Muted(out off);
                    items.Add(new Item{Id=id,Name=name,Value=(int)Math.Round(n*100),Muted=off});
                }catch{}finally{Release(entry);}
            }
        }finally{Release(list);Release(manager);Release(device);Release(endpoints);}
        return items.ToArray();
    }
}
partial class Island {
    async Task MixerRows(int version){
        Mixer.Item[] items;
        try{items=await Task.Run(()=>Mixer.Access());}catch{items=new Mixer.Item[0];}
        if(!Current(version))return;
        if(Core.Testing)Checks.MixerLog(items.Length);
        Note(L("Uygulama sesleri","App volume"));
        if(items.Length==0){Note(L("Bir uygulamada ses başlatıp yenile.","Play sound in an app, then refresh."));return;}
        int order=0;
        foreach(var group in items.GroupBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).OrderBy(g=>g.Key)){
            order++;
            AddChannel(Core.Testing?L("Uygulama ","App ")+order:group.Key,group.ToArray(),version);
        }
    }
    void AddChannel(string name,Mixer.Item[] sessions,int version){
        var ids=sessions.Select(i=>i.Id).ToArray();
        bool muted=sessions.All(x=>x.Muted);
        int last=sessions.Max(x=>x.Value);
        var text=T(name,13,1,true);text.Width=127;text.ToolTip=name;
        var slider=Level(last,0);slider.Width=179;
        var number=T(last+"%",12,.86,true);number.Width=48;number.TextAlignment=TextAlignment.Right;
        var symbol=G(Dock.VolumeGlyph(last,muted),16);
        var button=Btn(symbol,L("Uygulamanın sesini kapat / aç","Mute or unmute app"),null,34,32,true);
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(95)};
        bool writing=false,dirty=false;
        Action write=null;
        write=async delegate{
            timer.Stop();if(Core.Testing||!Current(version))return;
            if(writing){dirty=true;return;}
            writing=true;
            int n=last;bool off=muted;
            try{
                var updated=await Task.Run(()=>Mixer.Access(ids,n,off));
                if(Current(version)&&updated.Length==0)Notice(L("Oturumu yenile","Refresh sessions"));
            }catch{if(Current(version))Notice(L("Ses değişmedi","Volume failed"));}
            finally{writing=false;if(dirty){dirty=false;write();}}
        };
        timer.Tick+=delegate{write();};
        slider.Unloaded+=delegate{timer.Stop();};
        button.Click+=delegate{muted=!muted;symbol.Text=Dock.VolumeGlyph(last,muted);write();};
        slider.ValueChanged+=delegate{
            last=(int)Math.Round(slider.Value);muted=false;
            number.Text=last+"%";symbol.Text=Dock.VolumeGlyph(last,false);
            if(!timer.IsEnabled)timer.Start();
        };
        slider.PreviewMouseLeftButtonUp+=delegate{write();};
        details.Children.Add(Tile(Row(button,Space(9),text,slider,number),430,51,14));
    }
}
}