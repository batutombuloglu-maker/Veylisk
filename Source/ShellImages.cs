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
        if(icon==null&&(Shell.Local(name)||app==null&&name.StartsWith("shell:",StringComparison.OrdinalIgnoreCase)))icon=Read(name);
        if(icon==null&&Shell.Local(name))icon=Shell.Icon(name);
        Remember(name,icon);
        return icon;
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr h,int message,IntPtr wp,IntPtr lp,uint flags,uint ms,out IntPtr result);
    [DllImport("user32.dll",EntryPoint="GetClassLongPtrW")]static extern IntPtr ClassIcon(IntPtr h,int index);
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")]static extern IntPtr LoadIcon(IntPtr module,IntPtr name);
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern uint ExtractIconEx(string file,int index,out IntPtr large,out IntPtr small,uint count);
    [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
    static readonly IntPtr generic=LoadIcon(IntPtr.Zero,(IntPtr)32512);
    // Reject transparent placeholders from the shell without caching them.
    internal static bool Visible(BitmapSource pic){
        if(pic==null||pic.PixelWidth<1||pic.PixelHeight<1)return false;
        if(pic.Format!=PixelFormats.Bgra32&&pic.Format!=PixelFormats.Pbgra32)return true;
        int stride=pic.PixelWidth*4;
        var row=new byte[stride];
        for(int y=0;y<pic.PixelHeight;y++){
            pic.CopyPixels(new Int32Rect(0,y,pic.PixelWidth,1),row,stride,0);
            for(int x=3;x<stride;x+=4)if(row[x]>16)return true;
        }
        return false;
    }
    static BitmapSource Compact(BitmapSource pic){
        if(pic.PixelWidth<=64&&pic.PixelHeight<=64)return pic;
        var d=64d/Math.Max(pic.PixelWidth,pic.PixelHeight);
        var small=new TransformedBitmap(pic,new ScaleTransform(d,d));
        // Detach the small bitmap so the cache does not retain its large source.
        var result=new WriteableBitmap(small);
        result.Freeze();return result;
    }
    static BitmapSource Copy(IntPtr icon){
        if(icon==IntPtr.Zero||icon==generic)return null;
        try{
            var pic=Imaging.CreateBitmapSourceFromHIcon(icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            pic.Freeze();
            if(!Visible(pic))return null;
            return Compact(pic);
        }catch{return null;}
    }
    // Window/class handles are borrowed. Only handles returned by ExtractIconEx are ours.
    internal static ImageSource WindowImage(TaskItem task){
        int pid;GetWindowThreadProcessId(task.H,out pid);
        if(pid==0||pid!=task.Pid)return null;
        foreach(int kind in new[]{1,2,0}){
            IntPtr h;
            if(SendMessageTimeout(task.H,0x7F,(IntPtr)kind,IntPtr.Zero,0x22,32,out h)==IntPtr.Zero)break;
            var image=Copy(h);
            if(image!=null)return image;
            if(kind==1&&(image=Copy(ClassIcon(task.H,-14)))!=null)return image;
        }
        return Copy(ClassIcon(task.H,-14))??Copy(ClassIcon(task.H,-34));
    }
    static ImageSource Embedded(string path){
        if(!Shell.Local(path)||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return null;
        IntPtr large=IntPtr.Zero,small=IntPtr.Zero;
        try{
            ExtractIconEx(path,0,out large,out small,1);
            return Copy(large)??Copy(small);
        }finally{
            if(large!=IntPtr.Zero)DestroyIcon(large);
            if(small!=IntPtr.Zero&&small!=large)DestroyIcon(small);
        }
    }
    internal static ImageSource DockImage(string key,TaskItem[] group,out bool live){
        live=false;
        var row=AppCatalog.Find(key);
        // Restore canonical casing before looking up package logos.
        if(AppCatalog.IsApp(key)&&row!=null&&key.Contains("!")){
            var logo=Load(row.Key,true);
            if(logo!=null)return logo;
        }
        foreach(var item in group){
            var image=WindowImage(item);
            if(image!=null){live=true;return image;}
        }
        foreach(var item in group){
            if(!string.IsNullOrEmpty(item.AppId)&&item.AppId.Contains("!")&&item.AppId.IndexOfAny(new[]{'\\','/',':','"'})<0){
                var logo=Read(apps+item.AppId);
                if(logo!=null)return logo;
            }
        }
        var app=Array.Find(AppCatalog.Items,i=>!string.IsNullOrEmpty(i.Target)&&string.Equals(i.Target,key,StringComparison.OrdinalIgnoreCase)&&AppCatalog.IsApp(i.Key));
        if(app!=null){
            var logo=Load(app.Key,true);
            if(logo!=null)return logo;
        }
        if(key.StartsWith("#",StringComparison.Ordinal))return null;
        if(row!=null&&AppCatalog.IsApp(key)&&!key.Contains("!")){
            var image=Load(row.Key,true);
            if(image!=null)return image;
        }
        var file=group.Length==0?key:group[0].Path;
        return Cached(key)??Embedded(file)??Load(key,true)??(row==null?null:Embedded(row.Target));
    }
    static ImageSource Read(string name){
        IntPtr handle=IntPtr.Zero;
        Factory item=null;
        try{
            var iid=typeof(Factory).GUID;
            if(SHCreateItemFromParsingName(name,IntPtr.Zero,ref iid,out item)!=0||item==null)return null;
            if(item.GetImage(new System.Drawing.Size(64,64),5,out handle)!=0||handle==IntPtr.Zero)return null;
            var bmp=Imaging.CreateBitmapSourceFromHBitmap(handle,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            bmp.Freeze();return Visible(bmp)?Compact(bmp):null;
        }catch{return null;}
        finally{if(handle!=IntPtr.Zero)DeleteObject(handle);if(item!=null)Marshal.ReleaseComObject(item);}
    }
}
}
