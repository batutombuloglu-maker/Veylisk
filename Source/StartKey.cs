using System;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace Liquid {
// Retain only a pending Windows-key tap and the current panel chord.
// No text conversion, keystroke history or log.
internal static class StartKey {
    const int Left=0x5b,Right=0x5c;
    delegate IntPtr Callback(int n,IntPtr msg,IntPtr data);
    static readonly Callback handler=Filter;
    static IntPtr handle;
    static int waiting;
    static PanelKind consumed;
    public static bool Installed {get{return handle!=IntPtr.Zero;}}
    [DllImport("user32.dll")]static extern IntPtr SetWindowsHookEx(int type,Callback callback,IntPtr module,uint tid);
    [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int vk);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
    [StructLayout(LayoutKind.Explicit,Size=40)]
    struct Input {
        [FieldOffset(0)]public uint type;
        [FieldOffset(8)]public ushort key;
        [FieldOffset(12)]public uint flags;
    }
    [DllImport("user32.dll")]static extern uint SendInput(uint count,Input[] input,int size);
    internal static bool ModifiersHeld {get{return WinHeld||Down(16)||Down(17)||Down(18)||Down(1)||Down(2);}}
    internal static bool WinHeld {get{return Down(Left)||Down(Right);}}
    static bool Down(int key){return (GetAsyncKeyState(key)&0x8000)!=0;}
    // Low-level keyboard callbacks must be serviced even while the UI thread is
    // measuring Start, preparing graphics or waiting for Windows shell services.
    static Dispatcher input,ui;
    static bool starting;
    static volatile bool enabled;
    static readonly object state=new object();
    internal static bool NeedsHandler(Config c){
        return c.WinKey&&!c.Native||c.Replace&&!c.NoDock&&(c.PanelSearch||c.PanelWindows||c.PanelQuick||c.PanelAlerts);
    }
    public static void Sync(){
        if(Core.Testing||!NeedsHandler(Core.C)||Core.Quitting){Stop();return;}
        ui=Application.Current.Dispatcher;
        enabled=true;
        waiting=0;
        lock(state){
            if(input!=null){input.BeginInvoke(new Action(Install));return;}
            if(starting)return;
            starting=true;
        }
        var worker=new Thread(new ThreadStart(delegate{
            var loop=Dispatcher.CurrentDispatcher;
            lock(state){input=loop;starting=false;}
            try{
                Install();
                if(!Core.Quitting&&enabled)Dispatcher.Run();
            }finally{
                Remove();
                lock(state){input=null;}
                if(enabled&&!Core.Quitting)ui.BeginInvoke(new Action(Sync));
            }
        })){IsBackground=true,Name="Windows key"};
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }
    static void Install(){
        if(Core.Quitting||!enabled||Installed)return;
        handle=SetWindowsHookEx(13,handler,GetModuleHandle(null),0);
        if(!Installed)ui.BeginInvoke(new Action(delegate{
            if(enabled&&!Core.Quitting)Core.Toast(Core.L("Win tuşu Windows’ta kaldı","Windows handles the Win key"));
        }));
    }
    static void Remove(){
        if(Installed)UnhookWindowsHookEx(handle);
        handle=IntPtr.Zero;waiting=0;consumed=PanelKind.None;
    }
    internal static void Resume(){
        if(Core.Testing||Core.Quitting||!enabled)return;
        lock(state){
            if(input!=null&&!input.HasShutdownStarted)input.BeginInvoke(new Action(delegate{Remove();Install();}));
        }
    }
    public static void Stop(){
        enabled=false;
        lock(state){
            if(input!=null&&!input.HasShutdownStarted)input.BeginInvokeShutdown(DispatcherPriority.Send);
        }
    }
    internal static bool Tap(ref int held,int win,bool up,bool modified){
        if(win==0||modified){held=0;return false;}
        if(!up){held=win;return false;}
        bool single=held==win;held=0;return single;
    }
    static IntPtr Filter(int n,IntPtr msg,IntPtr data){
        if(n>=0&&enabled&&!Core.Quitting&&handle!=IntPtr.Zero){
            try{
                int vk=Marshal.ReadInt32(data);
                if(vk!=Left&&vk!=Right){
                    waiting=0;
                    if(vk==86&&Down(17)&&(Down(Left)||Down(Right)))DesktopPanels.AllowSoundPicker();
                    var target=DesktopPanels.Shortcut(vk);
                    if(target!=PanelKind.None){
                        bool released=msg.ToInt32()==0x101||msg.ToInt32()==0x105;
                        if(consumed==target){
                            if(released)consumed=PanelKind.None;
                            return new IntPtr(1);
                        }
                        if(!released&&(Down(Left)||Down(Right))&&!Down(16)&&!Down(17)&&!Down(18)&&DesktopPanels.Enabled(target)){
                            // A neutral key tells Windows that this was a chord, not a Start tap.
                            var mask=new[]{new Input{type=1,key=0xe8},new Input{type=1,key=0xe8,flags=2}};
                            if(SendInput(2,mask,40)==2){
                                consumed=target;
                                ui.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
                                    if(enabled&&DesktopPanels.Enabled(target))DesktopPanels.Show(target,true);
                                }));
                                return new IntPtr(1);
                            }
                        }
                    }
                }
                else if((Marshal.ReadInt32(data,8)&0x10)==0){
                    bool up=msg.ToInt32()==0x101||msg.ToInt32()==0x105;
                    if(up)consumed=PanelKind.None;
                    bool chord=Down(16)||Down(17)||Down(18)||Down(1)||Down(2)||Down(vk==Left?Right:Left);
                    if(Core.C.WinKey&&!Core.C.Native&&Tap(ref waiting,vk,up,chord)){
                        // Windows already saw the real key down, so Win+E etc.
                        // still work. Mark only a solo release as handled, and
                        // send the matching release to avoid a stuck modifier.
                        var end=new[]{new Input{type=1,key=0xe8},new Input{type=1,key=0xe8,flags=2},
                            new Input{type=1,key=(ushort)vk,flags=3}};
                        if(SendInput(3,end,40)==3){
                            ui.BeginInvoke(DispatcherPriority.Input,new Action(delegate{
                                if(!Core.Quitting&&Installed&&Core.C.WinKey&&!Core.C.Native)Core.Launch();
                            }));
                            return new IntPtr(1);
                        }
                    }
                }
            }catch{waiting=0;}
        }else waiting=0;
        return CallNextHookEx(handle,n,msg,data);
    }
}
}
