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
        lock(images)if(images.Count>64)images.Clear();
        Shell.PruneIcons();
    }
    public static void Prepare(string key){
        if(!AppCatalog.IsApp(key))return;
        lock(images)if(images.ContainsKey(key))return;
        var bitmap=Read(key);
        if(bitmap!=null&&bitmap.IsFrozen)lock(images)if(images.Count<96)images[key]=bitmap;
    }
    public static ImageSource Cached(string name){
        ImageSource icon;
        lock(images)return images.TryGetValue(name,out icon)?icon:null;
    }
    public static ImageSource Load(string name,bool background=false){
        if(string.IsNullOrEmpty(name))return null;
        ImageSource icon;
        lock(images)if(images.TryGetValue(name,out icon))return icon;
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
        if(icon!=null&&icon.IsFrozen)lock(images){
            if(images.Count>=96){
                var batch=new List<string>();
                foreach(var key in images.Keys){batch.Add(key);if(batch.Count==24)break;}
                foreach(var key in batch)images.Remove(key);
            }
            images[name]=icon;
        }
        return icon;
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
