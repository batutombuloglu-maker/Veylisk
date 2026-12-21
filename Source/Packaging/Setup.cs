using System;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
using System.Linq;
class Setup {
    [STAThread] static void Main(string[] args){
        string dest=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","LiquidIsland");
        string app=Path.Combine(dest,"LiquidIsland.exe");
        string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Liquid Island.lnk");
        string startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"LiquidIsland.lnk");
        const string title="Liquid Island 0.5";
        try{
            byte[] payload;
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("LiquidIsland.exe"))
            using(var stream=new MemoryStream()){input.CopyTo(stream);payload=stream.ToArray();}
            if(args.Length==1&&args[0]=="--verify"){Environment.ExitCode=payload.SequenceEqual(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LiquidIsland.exe")))?0:1;return;}
            bool installed=File.Exists(app);
            if(installed&&!File.ReadAllBytes(app).SequenceEqual(payload)){
                MessageBox.Show("Hedefte farklı bir dosya var. Önce mevcut sürümü kaldırın.\nA different file already exists at the destination.\n"+app,title);return;
            }
            string prompt=installed?"Uygulama dosyasını ve kısayollarını kaldırmak istiyor musun? Profil kalır.\nRemove the app and its shortcuts? Your profile will be kept.":"Geçerli kullanıcı için yükleyip Başlat menüsüne eklemek istiyor musun?\nInstall for the current user and create a Start menu shortcut?";
            if(MessageBox.Show(prompt+"\n\n"+dest,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            if(installed){
                File.Delete(app);
                foreach(var path in new[]{link,startup})if(File.Exists(path)&&string.Equals((string)shell.CreateShortcut(path).TargetPath,app,StringComparison.OrdinalIgnoreCase))File.Delete(path);
                if(!Directory.EnumerateFileSystemEntries(dest).Any())Directory.Delete(dest);
            }else{
                if(File.Exists(link))throw new IOException(link);
                Directory.CreateDirectory(dest);
                using(var output=new FileStream(app,FileMode.CreateNew,FileAccess.Write))output.Write(payload,0,payload.Length);
                dynamic shortcut=shell.CreateShortcut(link);shortcut.TargetPath=app;shortcut.WorkingDirectory=dest;shortcut.Save();
            }
            MessageBox.Show(installed?"Kaldırıldı. / Removed.":"Kuruldu. Başlat menüsünden açabilirsin.\nInstalled. Launch from Start.",title);
        }catch(Exception e){if(args.Length>0){Environment.ExitCode=2;return;}MessageBox.Show(e.Message,title,MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}
