using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
namespace Liquid {
static partial class Shell {
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]static extern IntPtr GetLastActivePopup(IntPtr h);
    static bool Owns(TaskItem task){
        int pid;GetWindowThreadProcessId(task.H,out pid);
        return pid>0&&pid!=self&&pid==task.Pid&&IsWindow(task.H);
    }
    public static async void RequestClose(TaskItem task){
        if(!Owns(task))return;
        if(IsIconic(task.H))ShowWindowAsync(task.H,9);
        if(!PostMessage(task.H,16,IntPtr.Zero,IntPtr.Zero)){
            Core.Toast(Core.L("Windows kapatma isteğini reddetti","Close request denied"));return;
        }
        await Task.Delay(750);
        if(Core.Quitting||!Owns(task)||!IsWindowVisible(task.H))return;
        var prompt=GetLastActivePopup(task.H);
        if(prompt!=IntPtr.Zero&&prompt!=task.H&&IsWindowVisible(prompt))Switch(prompt,false);
        else Core.Toast(Core.L("Pencere hâlâ açık","Window is still open"));
    }
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool IsProcessCritical(IntPtr h,out bool critical);
    static bool Allowed(TaskItem t,Process p){
        if(!Owns(t)||p.Id!=t.Pid||p.HasExited||p.SessionId!=Process.GetCurrentProcess().SessionId)return false;
        var exe=p.MainModule.FileName;
        var system=Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\')+"\\";
        bool critical;
        return !string.IsNullOrEmpty(t.Path)&&string.Equals(exe,t.Path,StringComparison.OrdinalIgnoreCase)
            &&!exe.StartsWith(system,StringComparison.OrdinalIgnoreCase)
            &&!string.Equals(exe,Core.Binary,StringComparison.OrdinalIgnoreCase)
            &&IsProcessCritical(p.Handle,out critical)&&!critical;
    }
    public static void ConfirmEnd(TaskItem t){
        if(Core.Testing)return;
        try{
            using(var p=Process.GetProcessById(t.Pid)){
                if(!Allowed(t,p)){Core.Toast(Core.L("Korumalı veya kapanmış görev","Protected or closed task"));return;}
                int count=Windows().Count(w=>w.Pid==t.Pid);
                string question=Path.GetFileName(t.Path)+"  ·  "+count+Core.L(" pencere"," windows")+"\n\n"+
                    Core.L("Bu işlemin tüm pencereleri kapanabilir. Kaydedilmemiş değişiklikler kaybolur. Görev sonlandırılsın mı?","This may close every window in the process. Unsaved changes will be lost. End task?");
                if(MessageBox.Show(Core.Top,question,Core.L("Görevi sonlandır","End task"),MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                if(Allowed(t,p))p.Kill();
            }
        }catch(Exception){Core.Toast(Core.L("Görev sonlandırılamadı","Could not end task"));}
    }
}
}
