using System;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
using System.Linq;
class Setup {
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls,string name);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    // Ask the existing instance of this product to run its registered Quit
    // handler. Never terminate a process or target an unrelated installation.
    static bool ClosePrevious(string path){
        var h=FindWindow(null,"Veylisk · Island");if(h==IntPtr.Zero)h=FindWindow(null,"Liquid Island · Island");
        if(h==IntPtr.Zero)return true;
        int pid;GetWindowThreadProcessId(h,out pid);
        using(var p=System.Diagnostics.Process.GetProcessById(pid)){
            if(!String.Equals(p.MainModule.FileName,path,StringComparison.OrdinalIgnoreCase))return false;
            return PostMessage(h,0x312,(IntPtr)101,IntPtr.Zero)&&p.WaitForExit(6000);
        }
    }
    // Keep the rollback filename and its hash together. Never replace an existing backup.
    static string BackupPath(string dir,string hash){
        string name=null;
        switch(hash){
            case "BB476B7FADDB00323E0A6433F7F8134FCC821C70CC22616B5BDB9ADF4EBB045C":name="Veylisk-0.23.1.bak";break;
            case "A293CE0FEDB99A72FFC4DA5FEFF872597027362E0287595475EC84B5EBD7F173":name="Veylisk-0.23.0.bak";break;
            case "A596E3122CAE407CAED2AF9238CB9BC11CE2F1F29E9A43ED01B0EE38EEE7585F":name="Veylisk-0.22.1.bak";break;
            case "A7448D326DD262BDA3567891F03D0C470A167E070E625A409364827AFFB858D5":name="Veylisk-0.22.0.bak";break;
            case "E09A1ACC42666CF04CAABAF8BC2E275E3BBF09BE3BAB7D9E3B4A7F54D4FEDA58":name="Veylisk-0.21.1.bak";break;
            case "06EA2AA005732BF657499F05F3FC3FCF5339F7391CC83BF2C49895E43C01481E":name="Veylisk-0.21.0.bak";break;
            case "96DD859F98A9AD95CBD949EB1BE6B7AF33EFF34172D67998E559F4198B17F790":name="Veylisk-0.20.0.bak";break;
            case "57EF3B263A10D30D8E7E47EFD24BF54FF6A6D8303AEDF5BE63C4A91FB976F30A":name="Veylisk-0.19.0.bak";break;
            case "6FCB3B58CEFB88A8702F8B177AE378C333E89FC33EADD5F59A2D1E1FDF03761E":name="Veylisk-0.18.1.bak";break;
            case "1949706EF75BE68CEF67EAAA38420F853C83950741BD25D129D2955746F5F4E1":name="Veylisk-0.18.0.bak";break;
            case "22786860988D749002749B416F5ED6729FC7493D983B37DF5675EF6B88B10B97":name="Veylisk-0.17.0.bak";break;
            case "5CAB0C42E326767321C84EBDD6B55EA2155A715BFFEE4E85C5A05BC7053C2369":name="Veylisk-0.16.0.bak";break;
            case "33C83CD08BACE5D9E6C6A67B2F5842EA9B0FD459E11208B33D30ABD0D2E0BD8E":name="Veylisk-0.15.1.bak";break;
            case "8CC94AD417880F32538A645AD637272587BD383C833E15394F4F1A53231B5031":name="Veylisk-0.15.0.bak";break;
            case "E7CBF4C9B1BFFC3AE9BB75A35022C169A148F173F303B3F72672A9DD6879F98B":name="Veylisk-0.14.1.bak";break;
            case "8EAD064DA4E8877638CA4C4C29F3718F5B8A33BB8C51946EBC6C82E5342BFC6E":name="Veylisk-0.14.0.bak";break;
        }
        if(name==null||File.Exists(Path.Combine(dir,name)))name="Veylisk-prior-"+Guid.NewGuid().ToString("N")+".bak";
        return Path.Combine(dir,name);
    }
    [STAThread] static void Main(string[] args){
        string dest=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","LiquidIsland");
        string app=Path.Combine(dest,"LiquidIsland.exe");
        string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Veylisk.lnk");
        string startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"LiquidIsland.lnk");
        const string title="Veylisk 0.24.0";
        try{
            byte[] payload;
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("LiquidIsland.exe"))
            using(var stream=new MemoryStream()){input.CopyTo(stream);payload=stream.ToArray();}
            if(args.Length==1&&args[0]=="--verify"){Environment.ExitCode=payload.SequenceEqual(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LiquidIsland.exe")))?0:1;return;}
            bool installed=File.Exists(app);
            bool update=false;
            string installedHash="";
            if(installed){
                using(var sha=System.Security.Cryptography.SHA256.Create())
                    {
                    installedHash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(app))).Replace("-","");
                    update=new[]{"BB476B7FADDB00323E0A6433F7F8134FCC821C70CC22616B5BDB9ADF4EBB045C","A293CE0FEDB99A72FFC4DA5FEFF872597027362E0287595475EC84B5EBD7F173","A596E3122CAE407CAED2AF9238CB9BC11CE2F1F29E9A43ED01B0EE38EEE7585F","A7448D326DD262BDA3567891F03D0C470A167E070E625A409364827AFFB858D5","E09A1ACC42666CF04CAABAF8BC2E275E3BBF09BE3BAB7D9E3B4A7F54D4FEDA58","06EA2AA005732BF657499F05F3FC3FCF5339F7391CC83BF2C49895E43C01481E","96DD859F98A9AD95CBD949EB1BE6B7AF33EFF34172D67998E559F4198B17F790","57EF3B263A10D30D8E7E47EFD24BF54FF6A6D8303AEDF5BE63C4A91FB976F30A","6FCB3B58CEFB88A8702F8B177AE378C333E89FC33EADD5F59A2D1E1FDF03761E","1949706EF75BE68CEF67EAAA38420F853C83950741BD25D129D2955746F5F4E1","22786860988D749002749B416F5ED6729FC7493D983B37DF5675EF6B88B10B97","5CAB0C42E326767321C84EBDD6B55EA2155A715BFFEE4E85C5A05BC7053C2369","33C83CD08BACE5D9E6C6A67B2F5842EA9B0FD459E11208B33D30ABD0D2E0BD8E","8CC94AD417880F32538A645AD637272587BD383C833E15394F4F1A53231B5031","E7CBF4C9B1BFFC3AE9BB75A35022C169A148F173F303B3F72672A9DD6879F98B","8EAD064DA4E8877638CA4C4C29F3718F5B8A33BB8C51946EBC6C82E5342BFC6E","DA18EE59B5EEFFDAA917419B8CC80258E9536E1E264CE07EF4A014DD92D08F74","358A6A1955EFEA3FEFBD132820A21282091076E780581EC95BA274575D19286A","FA0B5B77A04176E8ECE1185F77AEFCACF51F007DAF8B62DA9F5BE16191746FCB","13C5F9061D78634D37380B5800EA06EF50A4227F739C49A25912095F7ADE0B22","32BBC0A8736E63375C1699F14389D9F5B860150BFC7DD5A125632CA1CAC20D52","AC94658E9C02DD35BEC88758591881D3A3BC7BB2D45198BF0D5AB62F6303D3F0","1814C43155F242A39F289B92B6828E113CE17FB5CF35036C04AE088AAB3DC0EF","95D75B75CF2EB2137D0799D1BEF6ED9A1CE90AC808D101C4C3A8C5FCCBDC8761","56BE109C001C4D3D6C12A10B78DA3E1D6CC6BDA1C5D5B3FDD9256F121738B3F2","EAC2DEFEB26B16FE2C3EBA739A0113070A838752B13011099DA43C8A0C0CDECD","E3120A3D940B4657FFB1B36ED82E7AD8510FD1FE490DDB3981985D43AA4A31F1","3BE13A6D7E7925C14E13F768E613FEF04DB32CAD0F326C6418D8AB46A9AD7C4A","BDF50F227D8B45D9C055BA506AA900E15E2B3CDD430355DD3300F89717B651FD"}.Contains(installedHash);
                }
            }
            if(args.Length==1&&args[0]=="--prepare-upgrade"){
                Environment.ExitCode=update&&ClosePrevious(app)?0:3;return;
            }
            if(update){
                if(MessageBox.Show("Önce çalışan uygulamayı kapatın. Ayarlarınız korunarak 0.24.0 sürümüne güncellensin mi?\\nUpdate to Veylisk 0.24.0?".Replace("\\n",Environment.NewLine),title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                string stage=Path.Combine(dest,Guid.NewGuid().ToString("N")+".tmp");
                string backup=BackupPath(dest,installedHash);
                try{File.WriteAllBytes(stage,payload);File.Replace(stage,app,backup);}
                finally{if(File.Exists(stage))File.Delete(stage);}
                string oldLink=Path.Combine(Path.GetDirectoryName(link),"Liquid Island.lnk");
                if(File.Exists(oldLink)&&!File.Exists(link)){
                    dynamic legacy=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                    if(string.Equals((string)legacy.CreateShortcut(oldLink).TargetPath,app,StringComparison.OrdinalIgnoreCase))File.Move(oldLink,link);
                }
                MessageBox.Show("Güncellendi. / Updated.",title);return;
            }
            if(installed&&!File.ReadAllBytes(app).SequenceEqual(payload)){
                MessageBox.Show("Hedefte farklı bir dosya var. Önce mevcut sürümü kaldırın.\nA different file already exists at the destination.\n"+app,title);return;
            }
            string prompt=installed?"Uygulama dosyasını ve kısayollarını kaldırmak istiyor musun? Profil kalır.\nRemove the app and its shortcuts? Your profile will be kept.":"Geçerli kullanıcı için yükleyip Başlat menüsüne eklemek istiyor musun?\nInstall for the current user and create a Start menu shortcut?";
            if(MessageBox.Show(prompt+"\n\n"+dest,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            if(installed){
                Liquid.Login.Disable(app);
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
