using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Storage.Streams;

namespace Liquid {
static partial class ShellImages {
    [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr window);
    [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore {
        [PreserveSig]int GetCount(out uint count);
        [PreserveSig]int GetAt(uint slot,out Key key);
        [PreserveSig]int GetValue(ref Key key,out Variant value);
    }
    [StructLayout(LayoutKind.Sequential,Pack=4)]struct Key {internal Guid fmt;internal uint id;}
    [StructLayout(LayoutKind.Explicit,Size=24)]struct Variant {
        [FieldOffset(0)]internal ushort type;
        [FieldOffset(8)]internal IntPtr value;
    }
    [DllImport("shell32.dll")]static extern int SHGetPropertyStoreForWindow(IntPtr window,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IPropertyStore store);
    [DllImport("ole32.dll")]static extern int PropVariantClear(ref Variant value);
    internal static bool ValidIdentity(string s){
        return !string.IsNullOrWhiteSpace(s)&&s.Length<=256&&s.IndexOfAny(new[]{'\\','/',':','"'})<0&&!s.Any(char.IsControl)&&s!="."&&s!="..";
    }
    static string WindowIdentity(TaskItem item){
        int pid;GetWindowThreadProcessId(item.H,out pid);
        if(pid==0||pid!=item.Pid)return null;
        IPropertyStore store=null;Variant value=new Variant();
        try{
            Guid iid=typeof(IPropertyStore).GUID;
            if(SHGetPropertyStoreForWindow(item.H,ref iid,out store)!=0||store==null)return null;
            var key=new Key{fmt=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),id=5};
            if(store.GetValue(ref key,out value)!=0||value.type!=31||value.value==IntPtr.Zero)return null;
            return Marshal.PtrToStringUni(value.value);
        }catch{return null;}
        finally{if(value.type!=0)PropVariantClear(ref value);if(store!=null)Marshal.ReleaseComObject(store);}
    }
    // Runs only on the icon workers. Never interpret a window property as a path.
    internal static ImageSource PackageLogo(string id){
        if(!ValidIdentity(id)||!id.Contains("!"))return null;
        var fromShell=Read(apps+id);
        if(fromShell!=null)return fromShell;
        try{
            var pending=System.Threading.Tasks.Task.Run(()=>ManifestLogo(id));
            return pending.Wait(800)?pending.Result:null;
        }catch{return null;}
    }
    internal static async System.Threading.Tasks.Task<ImageSource> ManifestLogo(string id){
        try{
            var app=Windows.ApplicationModel.AppInfo.GetFromAppUserModelId(id);
            var logo=app.DisplayInfo.GetLogo(new Windows.Foundation.Size(64,64));
            using(var stream=await Music.Wait(logo.OpenReadAsync())){
                if(stream.Size<1||stream.Size>2097152)return null;
                using(var reader=new DataReader(stream.GetInputStreamAt(0))){
                    uint n=await Music.Wait(reader.LoadAsync((uint)stream.Size));
                    var data=new byte[n];reader.ReadBytes(data);
                    using(var source=new MemoryStream(data)){
                        var pic=new BitmapImage();pic.BeginInit();pic.CacheOption=BitmapCacheOption.OnLoad;
                        pic.StreamSource=source;pic.DecodePixelWidth=64;pic.EndInit();pic.Freeze();
                        return Visible(pic)?Compact(pic):null;
                    }
                }
            }
        }catch{return null;}
    }
    // Keep the real artwork, with a backing only for low-contrast monochrome logos.
    internal static int Contrast(ImageSource image){
        var pic=image as BitmapSource;
        if(pic==null||pic.PixelWidth>64||pic.PixelHeight>64)return 0;
        try{
            if(pic.Format!=PixelFormats.Bgra32)pic=new FormatConvertedBitmap(pic,PixelFormats.Bgra32,null,0);
            int stride=pic.PixelWidth*4;
            var bytes=new byte[stride*pic.PixelHeight];pic.CopyPixels(bytes,stride,0);
            int pixels=0,light=0,dark=0;
            for(int i=0;i<bytes.Length;i+=4){
                if(bytes[i+3]<70)continue;
                pixels++;int l=(bytes[i]+6*bytes[i+1]+3*bytes[i+2])/10;
                if(l<62)dark++;else if(l>208)light++;
            }
            return pixels==0?0:dark*10>pixels*9?-1:light*10>pixels*9?1:0;
        }catch{return 0;}
    }
}
}
