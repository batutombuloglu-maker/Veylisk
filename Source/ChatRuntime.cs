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
    public static void Register(){
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs args){
            return new AssemblyName(args.Name).Name=="Microsoft.Web.WebView2.Core"?Assembly.Load(Payload("Microsoft.Web.WebView2.Core.dll")):null;
        };
    }
    public static string Extract(){
        string path=Path.Combine(Core.Dir,"WebView2-1.0.4402.50");
        Directory.CreateDirectory(path);
        foreach(var file in new[]{"WebView2Loader.dll","LICENSE.txt","NOTICE.txt"}){
            var dest=Path.Combine(path,file);byte[] content=Payload(file);
            if(!File.Exists(dest))File.WriteAllBytes(dest,content);
            if(!File.ReadAllBytes(dest).SequenceEqual(content))throw new InvalidDataException("WebView2");
        }
        return path;
    }
}
}
