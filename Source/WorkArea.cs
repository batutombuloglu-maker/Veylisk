using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
namespace Liquid {
// The appbar reserves the full strip. Only the smaller, independently animated
// dock is painted. Never adjust a global work area through SystemParametersInfo.
static class WorkArea {
    [StructLayout(LayoutKind.Sequential)]struct Data {
        public int size;public IntPtr h;public uint callback,edge;public Shell.Box r;public IntPtr lp;
    }
    [DllImport("shell32.dll")]static extern UIntPtr SHAppBarMessage(uint msg,ref Data d);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string name);
    static readonly int restarted=RegisterWindowMessage("TaskbarCreated");
    static HwndSource window;
    static Data data;
    static bool active,placing,pending;
    public static bool Active {get{return active;}}
    static Rect? reserved;
    public static Rect DockBounds {
        get{
            if(Core.C.AutoHide&&Core.C.Replace&&Recovery.Active)return Core.Bounds;
            Rect a=Core.Area;
            if(reserved.HasValue){
                var b=reserved.Value;
                if(Core.C.Side==0)a.Height=Math.Max(1,b.Bottom-a.Top);
                else if(Core.C.Side==1)a=new Rect(b.Left,a.Top,Math.Max(1,a.Right-b.Left),a.Height);
                else a.Width=Math.Max(1,b.Right-a.Left);
            }
            return a;
        }
    }
    public static void Release(){
        if(active){active=false;SHAppBarMessage(1,ref data);}
        reserved=null;
        if(window!=null){window.RemoveHook(Hook);window.Dispose();window=null;}
    }
    public static void Sync(){
        if(Core.Testing||Core.Quitting||Core.C.NoDock||Core.C.AutoHide||!Recovery.Active){Release();return;}
        if(window==null){
            var options=new HwndSourceParameters("Liquid Island AppBar"){
                Width=1,Height=1,WindowStyle=unchecked((int)0x80000000),ExtendedWindowStyle=0x08000080
            };
            window=new HwndSource(options);window.AddHook(Hook);
        }
        if(!active){
            data=new Data{size=Marshal.SizeOf(typeof(Data)),h=window.Handle,callback=0x8124};
            active=SHAppBarMessage(0,ref data)!=UIntPtr.Zero;
        }
        if(!active||placing)return;
        placing=true;
        try{
            int side=Core.C.Side;
            var b=Core.Monitor.Bounds;
            double scale=Surface.Scale;
            int span=(int)Math.Ceiling((60+(Core.C.Edge?0:Core.C.BarGap))*scale);
            data.edge=side==0?3u:side==1?0u:2u;
            data.r=new Shell.Box{L=b.Left,T=b.Top,R=b.Right,B=b.Bottom};
            if(side==0)data.r.T=b.Bottom-span;
            if(side==1)data.r.R=b.Left+span;
            if(side==2)data.r.L=b.Right-span;
            if(SHAppBarMessage(2,ref data)==UIntPtr.Zero)return;
            int shellInset=side==0?b.Bottom-data.r.B:side==1?data.r.L-b.Left:b.Right-data.r.R;
            span=Math.Max(1,span-Math.Max(0,shellInset));
            if(side==0)data.r.T=data.r.B-span;
            if(side==1)data.r.R=data.r.L+span;
            if(side==2)data.r.L=data.r.R-span;
            if(SHAppBarMessage(3,ref data)==UIntPtr.Zero)return;
            var r=data.r;
            // The shell may retain Explorer's old reservation after SW_HIDE.
            // Anchor the visible dock to the display edge, never to that empty strip.
            if(side==0)r.B=b.Bottom;else if(side==1)r.L=b.Left;else r.R=b.Right;
            if(r.R<=r.L||r.B<=r.T)return;
            reserved=new Rect(r.L/scale,r.T/scale,(r.R-r.L)/scale,(r.B-r.T)/scale);
            Shell.SetWindowPos(window.Handle,IntPtr.Zero,r.L,r.T,r.R-r.L,r.B-r.T,0x14);
            Core.Bar.Position(false);
        }finally{placing=false;}
    }
    static IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==restarted)active=false;
        if(active&&msg==0x47&&!placing)SHAppBarMessage(9,ref data);
        if(active&&msg==6)SHAppBarMessage(6,ref data);
        if((msg==restarted||msg==126||msg==0x8124&&w.ToInt32()==1)&&!placing&&!pending&&!Core.Quitting){
            pending=true;
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{pending=false;Sync();}));
        }
        return IntPtr.Zero;
    }
}
}
