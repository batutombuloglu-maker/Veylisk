using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
namespace Liquid {
class TaskItem {
    public IntPtr H;
    public int Pid;
    public string Key,Title,Path,AppId;
}
static partial class Shell {
    const string U="user32", D="dwmapi";
    [StructLayout(LayoutKind.Sequential)] public struct Box {public int L,T,R,B;}
    [StructLayout(LayoutKind.Sequential)] struct Policy { public int state,flags,color,animation; }
    [StructLayout(LayoutKind.Sequential)] struct Data {public int attribute; public IntPtr ptr;public int length;}
    [DllImport(U)] static extern bool SetWindowCompositionAttribute(IntPtr h,ref Data d);
    [DllImport(U)] static extern int GetWindowLong(IntPtr h,int n);
    [DllImport(U)] static extern int SetWindowLong(IntPtr h,int n,int v);
    [DllImport(U)] static extern int SetWindowRgn(IntPtr h,IntPtr region,bool repaint);
    [DllImport("gdi32")] static extern IntPtr CreateRoundRectRgn(int l,int t,int r,int b,int x,int y);
    [DllImport("gdi32")] static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
    [DllImport("gdi32")] static extern int CombineRgn(IntPtr target,IntPtr a,IntPtr b,int op);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr o);
    [DllImport(U)] public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport(U)] public static extern IntPtr GetForegroundWindow();
    [DllImport(U)] static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport(U)] static extern bool GetWindowRect(IntPtr h,out Box rect);
    [DllImport(U)] static extern bool IsWindowVisible(IntPtr h);
    [DllImport(U)] public static extern bool IsIconic(IntPtr h);
    [DllImport(U)] static extern bool ShowWindowAsync(IntPtr h,int cmd);
    [DllImport(U)] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport(U)] static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
    [DllImport(U,CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder b,int size);
    [DllImport(U,CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder b,int size);
    [DllImport(U)] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("kernel32")] static extern IntPtr OpenProcess(int rights,bool inherit,int pid);
    [DllImport("kernel32",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p,int flags,[Out] char[] path,ref int size);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport(D)] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int val,int size);
    internal delegate bool EnumProc(IntPtr h,IntPtr p);
    [DllImport(U)] static extern bool EnumWindows(EnumProc f,IntPtr p);
    [DllImport(U)] static extern void keybd_event(byte key,byte scan,int flags,IntPtr extra);
    [DllImport(U)] public static extern bool LockWorkStation();
    [DllImport(U)] public static extern bool RegisterHotKey(IntPtr h,int id,int mods,int key);
    [DllImport(U)] public static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport(U)] static extern bool GetLastInputInfo(ref LastInput l);
    struct LastInput {public int size;public uint tick;}
    [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
    internal static uint IdleSeconds(uint now,uint last){
        // LASTINPUTINFO uses the low 32 bits of the Windows boot clock.
        uint elapsed=unchecked(now-last);
        return elapsed>int.MaxValue?0:elapsed/1000;
    }
    public static uint Idle(){
        var l=new LastInput{size=8};
        return GetLastInputInfo(ref l)?IdleSeconds(unchecked((uint)GetTickCount64()),l.tick):0;
    }
    public static void Keys(params byte[] k){
        foreach(var x in k)keybd_event(x,0,0,IntPtr.Zero);
        foreach(var x in k.Reverse())keybd_event(x,0,2,IntPtr.Zero);
    }
    public static void Tool(IntPtr h,bool passive){
        SetWindowLong(h,-20,(GetWindowLong(h,-20)|128|(passive?0x08000000:0))&~0x40000);
    }
    public static bool Glass(IntPtr h,int state){
        var p=new Policy{state=state,flags=2,color=0x32191410};
        var d=new Data{attribute=19,length=Marshal.SizeOf(p)};
        d.ptr=Marshal.AllocHGlobal(d.length);
        try { Marshal.StructureToPtr(p,d.ptr,false); return SetWindowCompositionAttribute(h,ref d); }
        catch {return false;} finally{Marshal.FreeHGlobal(d.ptr);}
    }
    // Coordinates of the compositor clip are physical pixels.
    public static void Unclip(IntPtr h){SetWindowRgn(h,IntPtr.Zero,true);}
    public static void Clip(IntPtr h,int w,int t,int r,int edge){
        if(w<2||t<2)return;
        r=Math.Min(Math.Min(w,t)/2,r);
        IntPtr a=CreateRoundRectRgn(0,0,w+1,t+1,2*r,2*r);
        if(edge!=0){
            var b=CreateRectRgn(edge==4?w-r:0,edge==2?t-r:0,edge==3?r:w,edge==1?r:t);
            CombineRgn(a,a,b,2);DeleteObject(b);
        }
        if(SetWindowRgn(h,a,true)==0)DeleteObject(a);
    }
    static int self=Process.GetCurrentProcess().Id;
    [DllImport(U)] static extern bool IsZoomed(IntPtr h);
    public static bool Full(Forms.Screen screen){
        return FullWindow(GetForegroundWindow(),screen,false);
    }
    internal static bool FullWindow(IntPtr h,Forms.Screen screen,bool fixture){
        int pid;Box b;
        GetWindowThreadProcessId(h,out pid);
        if(pid==0||pid==self&&!(fixture&&Core.Testing)||IsIconic(h)||!IsWindowVisible(h)||!GetWindowRect(h,out b))return false;
        var s=new StringBuilder(128);GetClassName(h,s,128);
        if(new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd","XamlExplorerHostIslandWindow","MultitaskingViewFrame","NotifyIconOverflowWindow","TopLevelWindowForOverflowXamlIsland"}.Contains(s.ToString()))return false;
        if(!Covers(screen.Bounds,b,GetWindowLong(h,-16),IsZoomed(h)))return false;
        // Frameless chat windows can fill the work area with no resize border.
        if(s.ToString().StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)){
            string id;string path=Exe(pid,out id);
            if(IsChatShell(System.IO.Path.GetFileName(path)))return false;
        }
        return true;
    }
    internal static bool IsChatShell(string name){
        return string.Equals(name,"ChatGPT.exe",StringComparison.OrdinalIgnoreCase)||string.Equals(name,"Codex.exe",StringComparison.OrdinalIgnoreCase);
    }
    internal static bool Covers(System.Drawing.Rectangle r,Box b,int style,bool zoomed){
        // Frameless browsers and desktop clients can be exactly monitor-sized
        // when maximized. Their minimize/maximize boxes survive custom chrome.
        const int caption=0xc00000,windowButtons=0x30000,resizeBorder=0x40000;
        if((style&caption)!=0||zoomed&&(style&windowButtons)==windowButtons)return false;
        if(zoomed&&(style&resizeBorder)!=0&&
            (b.L<r.Left-1||b.T<r.Top-1||b.R>r.Right+1||b.B>r.Bottom+1))return false;
        return b.L<=r.Left+1&&b.R>=r.Right-1&&b.B>=r.Bottom-1&&b.T<=r.Top+1;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetApplicationUserModelId(IntPtr process,ref int length,[Out] char[] id);
    static string Exe(int pid,out string id,char[] buffer=null){
        id=null;
        var h=OpenProcess(0x1000,false,pid);if(h==IntPtr.Zero)return "";
        try{
            var b=buffer??new char[2048];int n=b.Length;
            // AppUserModelId includes its null terminator. The path length excludes it.
            if(GetApplicationUserModelId(h,ref n,b)==0&&n>1&&n<=b.Length)id=new string(b,0,n-1);
            n=b.Length;
            return QueryFullProcessImageName(h,0,b,ref n)&&n>0&&n<=b.Length?new string(b,0,n):"";
        }
        finally {CloseHandle(h);}
    }
    [DllImport(U)]internal static extern bool EnumChildWindows(IntPtr window,EnumProc callback,IntPtr param);
    internal static string WindowClass(IntPtr h){
        var cls=new StringBuilder(128);GetClassName(h,cls,128);return cls.ToString();
    }
    // Keep the host PID for window actions. Only the child supplies the package identity.
    internal static string WindowAppId(IntPtr h){
        int pid;GetWindowThreadProcessId(h,out pid);
        string id;Exe(pid,out id);
        if(WindowClass(h)!="ApplicationFrameWindow")return id;
        string hosted=null;
        EnumChildWindows(h,delegate(IntPtr child,IntPtr arg){
            if(WindowClass(child)!="Windows.UI.Core.CoreWindow")return true;
            int client;GetWindowThreadProcessId(child,out client);
            if(client==0||client==pid)return true;
            string app;Exe(client,out app);
            if(string.IsNullOrEmpty(app)||!app.Contains("!"))return true;
            hosted=app;return false;
        },IntPtr.Zero);
        return hosted;
    }
    public static List<TaskItem> Windows(Func<string,bool> accept=null,bool resolveKeys=true){
        var items=new List<TaskItem>();
        // Scratch storage belongs to this enumeration only. Concurrent scans
        // must not share title buffers or retain them between calls.
        var title=new StringBuilder(512);
        var cls=new StringBuilder(128);
        char[] process=null;
        EnumWindows(delegate(IntPtr h,IntPtr arg){
            if(!IsWindowVisible(h))return true;
            int style=GetWindowLong(h,-20),pid,cloaked;
            if((style&0x80)!=0||((style&0x40000)==0&&GetWindow(h,4)!=IntPtr.Zero))return true;
            GetWindowThreadProcessId(h,out pid);
            if(pid==self||pid==0||DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return true;
            title.Clear();GetWindowText(h,title,title.Capacity);
            string label=title.ToString();
            if(accept!=null&&(label.Length==0||!accept(label)))return true;
            cls.Clear();GetClassName(h,cls,cls.Capacity);
            string name=cls.ToString();
            if(name=="Progman"||name=="WorkerW"||name=="Shell_TrayWnd"||name=="Shell_SecondaryTrayWnd")return true;
            if(process==null)process=new char[2048];
            string id;string path=Exe(pid,out id,process);
            if(name=="ApplicationFrameWindow"||path.EndsWith("ApplicationFrameHost.exe",StringComparison.OrdinalIgnoreCase)){
                id=WindowAppId(h);path="";
            }
            if(title.Length==0){
                // Some games create an untitled main window before the renderer is ready.
                if((style&0x40000)==0||string.IsNullOrEmpty(path))return true;
                label=Path.GetFileNameWithoutExtension(path);
            }
            string key=resolveKeys?AppCatalog.WindowKey(path,id):path;
            items.Add(new TaskItem{H=h,Pid=pid,Title=label,Path=path,AppId=id,Key=string.IsNullOrEmpty(key)?"#"+h:key.ToLowerInvariant()});
            return true;
        },IntPtr.Zero);
        return items;
    }
    public static void RestoreWidget(IntPtr h){ShowWindowAsync(h,4);}
    public static void Switch(IntPtr h,bool toggle){
        if(h==GetForegroundWindow()&&toggle){ShowWindowAsync(h,6);return;}
        if(IsIconic(h)){
            ShowWindowAsync(h,9);
            // SW_RESTORE is asynchronous. Retry once after the source has processed it.
            var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
            var original=GetForegroundWindow();
            timer.Tick+=delegate{timer.Stop();if(GetForegroundWindow()==original&&!IsIconic(h))SetForegroundWindow(h);};
            timer.Start();
        }
        SetForegroundWindow(h);
    }
    public static void Close(IntPtr h){PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);}
    public static bool Local(string file){return !string.IsNullOrEmpty(file)&&file.Length>3&&((file[0]>='A'&&file[0]<='Z')||(file[0]>='a'&&file[0]<='z'))&&file[1]==':'&&file[2]=='\\'&&new System.IO.DriveInfo(file.Substring(0,1)).DriveType==DriveType.Fixed;}
    public static void Run(string file,string args=""){
        if(file=="explorer.exe")file=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),file);
        else if(file=="mspaint.exe")file=System.IO.Path.Combine(Environment.SystemDirectory,file);
        try { Process.Start(new ProcessStartInfo(file,args){UseShellExecute=true}); }
        catch(Exception ex){Core.Error(ex); Core.Toast(Core.L("Açılamadı","Could not open"));}
    }
    internal static void PruneIcons(){lock(cache)if(cache.Count>12)cache.Clear();}
    static Dictionary<string,ImageSource> cache=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
    public static ImageSource Icon(string path){
        if(!Local(path))return null;
        ImageSource img;
        lock(cache)if(cache.TryGetValue(path,out img))return img;
        try{
            using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(path)){
                if(icon!=null){img=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());img.Freeze();}
            }
        }catch{}
        if(img!=null)lock(cache){if(cache.Count>=32)cache.Clear();cache[path]=img;}
        return img;
    }
    [StructLayout(LayoutKind.Sequential)] struct Props {public int flags;public Box dest,src;public byte alpha;public int visible,client;}
    [DllImport(D)] static extern int DwmRegisterThumbnail(IntPtr dest,IntPtr src,out IntPtr token);
    [DllImport(D)] static extern int DwmQueryThumbnailSourceSize(IntPtr token,out System.Drawing.Size size);
    [DllImport(D)] static extern int DwmUpdateThumbnailProperties(IntPtr token,ref Props p);
    [DllImport(D)] public static extern int DwmUnregisterThumbnail(IntPtr token);
    public static IntPtr Thumb(IntPtr host,IntPtr src,int x,int y,int w,int h){
        IntPtr token;System.Drawing.Size size;
        if(DwmRegisterThumbnail(host,src,out token)!=0)return IntPtr.Zero;
        if(DwmQueryThumbnailSourceSize(token,out size)==0&&size.Width>0&&size.Height>0){
            double scale=Math.Min(w/(double)size.Width,h/(double)size.Height);
            int dx=(int)(size.Width*scale),dy=(int)(size.Height*scale);
            x+=(w-dx)/2;y+=(h-dy)/2;
            var p=new Props{flags=13,alpha=255,visible=1,dest=new Box{L=x,R=x+dx,T=y,B=y+dy}};
            if(DwmUpdateThumbnailProperties(token,ref p)==0)return token;
        }
        DwmUnregisterThumbnail(token);return IntPtr.Zero;
    }
}
}
