using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace Liquid {
static class ShellImages {
    [ComImport,Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Factory {
        [PreserveSig]int GetImage(System.Drawing.Size size,uint flags,out IntPtr bitmap);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=true)]
    static extern int SHCreateItemFromParsingName(string name,IntPtr context,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out Factory factory);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr bitmap);
    static Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
    static readonly LinkedList<string> recent=new LinkedList<string>();
    static void Trim(int count){
        while(recent.Count>count){
            images.Remove(recent.Last.Value);recent.RemoveLast();
        }
    }
    static void Remember(string name,ImageSource icon){
        if(icon==null||!icon.IsFrozen)return;
        lock(images){
            if(images.ContainsKey(name))return;
            images[name]=icon;recent.AddFirst(name);Trim(64);
        }
    }
    const string apps=@"shell:AppsFolder\";
    public static string Package(string path){
        if(AppCatalog.IsApp(path))return path.Substring(AppCatalog.Prefix.Length);
        switch(path.ToLowerInvariant()){
            case "ms-settings:":return "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
            case "ms-screenclip:":return "Microsoft.ScreenSketch_8wekyb3d8bbwe!App";
            case "mspaint.exe":return "Microsoft.Paint_8wekyb3d8bbwe!App";
            case "ms-windows-store:":return "Microsoft.WindowsStore_8wekyb3d8bbwe!App";
            case "ms-photos:":return "Microsoft.Windows.Photos_8wekyb3d8bbwe!App";
            case "ms-clock:":return "Microsoft.WindowsAlarms_8wekyb3d8bbwe!App";
        }
        switch(System.IO.Path.GetFileName(path).ToLowerInvariant()){
            case "paintapp.exe":case "mspaint.exe":return "Microsoft.Paint_8wekyb3d8bbwe!App";
            case "notepad.exe":return "Microsoft.WindowsNotepad_8wekyb3d8bbwe!App";
            case "calculatorapp.exe":case "calc.exe":return "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App";
            case "snippingtool.exe":return "Microsoft.ScreenSketch_8wekyb3d8bbwe!App";
            case "photos.exe":return "Microsoft.Windows.Photos_8wekyb3d8bbwe!App";
            case "systemsettings.exe":return "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
        }
        return null;
    }
    internal static void Prune(){
        lock(images)Trim(24);
        Shell.PruneIcons();
    }
    public static void Prepare(string key){
        if(!AppCatalog.IsApp(key))return;
        lock(images)if(images.ContainsKey(key))return;
        var bitmap=Read(key);
        Remember(key,bitmap);
    }
    public static ImageSource Cached(string name){
        ImageSource icon;
        lock(images){
            if(!images.TryGetValue(name,out icon))return null;
            // Preserve the stored casing of the key in the eviction queue.
            for(var p=recent.First;p!=null;p=p.Next){
                if(!string.Equals(p.Value,name,StringComparison.OrdinalIgnoreCase))continue;
                if(p!=recent.First){recent.Remove(p);recent.AddFirst(p);}
                break;
            }
            return icon;
        }
    }
    public static ImageSource Load(string name,bool background=false){
        if(string.IsNullOrEmpty(name))return null;
        var icon=Cached(name);
        if(icon!=null)return icon;
        if(AppCatalog.IsApp(name)){
            var row=AppCatalog.Find(name);
            if(row==null)return null;
            name=row.Key;
        }
        var app=Package(name);
        if(app!=null)icon=Read(apps+app);
        if(icon==null&&name=="mspaint.exe")icon=Read(System.IO.Path.Combine(Environment.SystemDirectory,name));
        if(icon==null&&(Shell.Local(name)||name.StartsWith("shell:",StringComparison.OrdinalIgnoreCase)))icon=Read(name);
        if(icon==null&&!background&&Shell.Local(name))icon=Shell.Icon(name);
        Remember(name,icon);
        return icon;
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr h,int message,IntPtr wp,IntPtr lp,uint flags,uint ms,out IntPtr result);
    [DllImport("user32.dll",EntryPoint="GetClassLongPtrW")]static extern IntPtr ClassIcon(IntPtr h,int index);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    // Borrow a live HICON only long enough to copy it. Never destroy an application's icon.
    internal static ImageSource WindowImage(TaskItem task){
        int pid;GetWindowThreadProcessId(task.H,out pid);
        if(pid==0||pid!=task.Pid)return null;
        try{
            IntPtr icon;
            if(SendMessageTimeout(task.H,0x7F,(IntPtr)1,IntPtr.Zero,0x22,35,out icon)==IntPtr.Zero||icon==IntPtr.Zero)
                icon=ClassIcon(task.H,-14);
            if(icon==IntPtr.Zero)SendMessageTimeout(task.H,0x7F,IntPtr.Zero,IntPtr.Zero,0x22,35,out icon);
            if(icon==IntPtr.Zero)icon=ClassIcon(task.H,-34);
            if(icon==IntPtr.Zero)return null;
            var pic=Imaging.CreateBitmapSourceFromHIcon(icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            pic.Freeze();return pic;
        }catch{return null;}
    }
    static ImageSource Read(string name){
        IntPtr handle=IntPtr.Zero;
        Factory item=null;
        try{
            var iid=typeof(Factory).GUID;
            if(SHCreateItemFromParsingName(name,IntPtr.Zero,ref iid,out item)!=0||item==null)return null;
            if(item.GetImage(new System.Drawing.Size(64,64),5,out handle)!=0||handle==IntPtr.Zero)return null;
            var bmp=Imaging.CreateBitmapSourceFromHBitmap(handle,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            bmp.Freeze();return bmp;
        }catch{return null;}
        finally{if(handle!=IntPtr.Zero)DeleteObject(handle);if(item!=null)Marshal.ReleaseComObject(item);}
    }
}
}
