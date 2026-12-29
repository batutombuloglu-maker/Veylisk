using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace Liquid {
static partial class ShellImages {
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
        if(icon==null||!icon.IsFrozen||icon is BitmapSource&&!Visible((BitmapSource)icon))return;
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
        if(app!=null)icon=background&&app.Contains("!")?PackageLogo(app):Read(apps+app);
        if(icon==null&&name=="mspaint.exe")icon=Read(System.IO.Path.Combine(Environment.SystemDirectory,name));
        if(icon==null&&(Shell.Local(name)||app==null&&name.StartsWith("shell:",StringComparison.OrdinalIgnoreCase)))icon=Read(name);
        if(icon==null&&Shell.Local(name))icon=Shell.Icon(name);
        if(icon is BitmapSource&&!Visible((BitmapSource)icon))return null;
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
        if(pic==null||pic.PixelWidth<1||pic.PixelHeight<1||pic.PixelWidth>4096||pic.PixelHeight>4096)return false;
        if(pic.Format!=PixelFormats.Bgra32&&pic.Format!=PixelFormats.Pbgra32)return true;
        int stride=pic.PixelWidth*4;
        int remaining=Math.Max(1,pic.PixelWidth*pic.PixelHeight/200);
        var row=new byte[stride];
        for(int y=0;y<pic.PixelHeight;y++){
            pic.CopyPixels(new Int32Rect(0,y,pic.PixelWidth,1),row,stride,0);
            for(int x=3;x<stride;x+=4)if(row[x]>16&&--remaining==0)return true;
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
        uint dpi=0;
        try{dpi=GetDpiForWindow(task.H);}catch(EntryPointNotFoundException){}
        foreach(int kind in new[]{1,2,0}){
            IntPtr h;
            if(SendMessageTimeout(task.H,0x7F,(IntPtr)kind,(IntPtr)dpi,0x22,32,out h)==IntPtr.Zero)break;
            var image=Copy(h);
            if(image!=null)return image;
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
        bool packaged=AppCatalog.IsApp(key)&&key.Contains("!");
        if(packaged){
            // Dock keys are normalized for grouping. Preserve original casing for package APIs.
            var canonical=row!=null?row.Key:group.Select(t=>t.AppId).Where(ValidIdentity)
                .Select(id=>apps+id).FirstOrDefault(k=>string.Equals(k,key,StringComparison.OrdinalIgnoreCase))??key;
            var image=Cached(canonical)??PackageLogo(Package(canonical));
            if(image!=null){Remember(canonical,image);return image;}
        }
        foreach(var item in group){
            var image=WindowImage(item);
            if(image!=null){live=true;return image;}
        }
        foreach(var item in group){
            var id=WindowIdentity(item);
            foreach(var candidate in new[]{id,item.AppId}){
                if(!ValidIdentity(candidate))continue;
                var entry=AppCatalog.Find(AppCatalog.Prefix+candidate);
                var image=entry!=null?Load(entry.Key,true):candidate.Contains("!")?PackageLogo(candidate):null;
                if(image!=null)return image;
            }
        }
        var cached=Cached(key);
        if(cached!=null&&!key.StartsWith("#",StringComparison.Ordinal))return cached;
        if(row!=null&&AppCatalog.IsApp(key)&&!packaged){
            var image=Load(row.Key,true);
            if(image!=null)return image;
        }
        // Try every executable in a grouped button, including a late game window
        // behind a loader whose executable is unavailable.
        foreach(string file in group.Select(t=>t.Path).Concat(new[]{row==null?null:row.Target,key}).Distinct(StringComparer.OrdinalIgnoreCase)){
            if(string.IsNullOrEmpty(file)||!Shell.Local(file))continue;
            var image=Embedded(file)??Load(file,true);
            if(image!=null){if(!key.StartsWith("#",StringComparison.Ordinal))Remember(key,image);return image;}
        }
        var app=Array.Find(AppCatalog.Items,i=>!string.IsNullOrEmpty(i.Target)&&string.Equals(i.Target,key,StringComparison.OrdinalIgnoreCase)&&AppCatalog.IsApp(i.Key));
        return app==null?null:Load(app.Key,true);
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
