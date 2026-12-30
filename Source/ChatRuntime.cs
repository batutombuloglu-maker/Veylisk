using System;
using System.Reflection;
using System.IO;
using System.Linq;
namespace Liquid {
static class ChatRuntime {
    static byte[] Payload(string part){
        using(var input=typeof(ChatRuntime).Assembly.GetManifestResourceStream(part))
        using(var output=new MemoryStream()){input.CopyTo(output);return output.ToArray();}
    }
    static readonly Lazy<Assembly> webAssembly=new Lazy<Assembly>(
        ()=>Assembly.Load(Payload("Microsoft.Web.WebView2.Core.dll")));
    public static void Register(){
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs args){
            return new AssemblyName(args.Name).Name=="Microsoft.Web.WebView2.Core"?webAssembly.Value:null;
        };
    }
    public static string Extract(){
        string path=Path.Combine(Core.Dir,"WebView2-1.0.4402.50");
        Directory.CreateDirectory(path);
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("WebView2 path");
        foreach(var file in new[]{"WebView2Loader.dll","LICENSE.txt","NOTICE.txt"}){
            var dest=Path.Combine(path,file);byte[] content=Payload(file);
            if(!File.Exists(dest))using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None))output.Write(content,0,content.Length);
            var info=new FileInfo(dest);
            if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Length!=content.Length)throw new InvalidDataException("WebView2 file");
            if(!File.ReadAllBytes(dest).SequenceEqual(content))throw new InvalidDataException("WebView2");
        }
        return path;
    }
}
}
