using System;
using System.Globalization;
using System.Diagnostics;
using System.Collections.Generic;
using System.Management;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32;
namespace Liquid {
static class Sessions {
    sealed class Session {
        internal int Pid;
        internal long Start,Last;
        internal double Seconds,Cpu,Gpu,Fps;
        internal int N,GpuN,FpsN;
        internal string Metrics="GPU —    FPS —    °C —";
    }
    static Session game;
    static bool busy;
    static int skip;
    static long due;
    static string feed;
    static DateTime tempRetry;
    internal static string Summary;
    internal static bool Active {get;private set;}
    internal static bool Quiet {get{return Active&&Core.C.Extras.GameQuiet;}}
    internal static bool Strip {get{return Active&&Core.C.Extras.GameStats;}}
    internal static string Line {get{return "CPU "+Stats.Cpu+"    "+(game==null?"":game.Metrics);}}
    internal static bool Eligible(string name){
        return !new[]{"explorer","chrome","msedge","firefox","zen","brave","opera","vivaldi","msedgewebview2","vlc","mpv","photos","chatgpt","codex","video.ui","powerpnt","spotify","applicationframehost","windowsterminal","mstsc","obs64","discord"}.Contains(name,StringComparer.OrdinalIgnoreCase);
    }
    static bool Alive(Session s){
        try{using(var p=Process.GetProcessById(s.Pid))return !p.HasExited&&p.StartTime.ToUniversalTime().Ticks==s.Start;}
        catch(ArgumentException){return false;}catch{return true;}
    }
    internal static void Poll(Modules x){
        if(!x.GameLight&&!x.GameSummary&&!x.GameStats&&!x.GameQuiet){game=null;Active=false;Summary=null;feed=null;return;}
        if(!x.GameSummary)Summary=null;
        bool was=Active;Active=false;
        long now=Stopwatch.GetTimestamp();
        int pid=(Core.Game||Core.C.Game==0&&Shell.Full(Core.Monitor))&&!AlertHub.Locked?Shell.ForegroundPid():0;
        if(game!=null&&game.Pid!=pid&&!Alive(game)){
            if(x.GameSummary&&game.Seconds>=3){
                Summary=TimeSpan.FromSeconds(game.Seconds).ToString(@"hh\:mm\:ss")+
                    (game.N>0?"   ·   CPU "+Math.Round(game.Cpu/game.N)+"%":"")+
                    (game.GpuN>0?"   ·   GPU "+Math.Round(game.Gpu/game.GpuN)+"%":"")+
                    (game.FpsN>0?"   ·   "+Math.Round(game.Fps/game.FpsN)+" FPS":"");
                AlertHub.Add("game",Core.L("Oyun özeti","Game summary"),Summary);
            }
            game=null;
        }
        if(pid==0){skip=0;return;}
        if(game==null||game.Pid!=pid){
            if(pid==skip)return;
            try{
                using(var p=Process.GetProcessById(pid)){
                    if(!Eligible(p.ProcessName)){skip=pid;return;}
                    game=new Session{Pid=pid,Start=p.StartTime.ToUniversalTime().Ticks,Last=now};due=0;was=false;
                }
            }catch{return;}
        }
        Active=true;
        if(!was&&x.GameLight){
            Launcher.InvalidateReady();ChatWindow.CancelWarm();ShellImages.Prune();Core.Top.RestPanels();
        }

        if(was)game.Seconds+=Math.Min(2,(now-game.Last)/(double)Stopwatch.Frequency);
        game.Last=now;
        if(!(x.GameSummary||x.GameStats)||busy||now<due)return;
        if(Stats.Graph.Count!=0){game.Cpu+=Stats.Graph.Last();game.N++;}
        due=now+Stopwatch.Frequency*3;Measure(game);
    }
    static async void Measure(Session s){
        busy=true;
        try{
            var path=feed;
            var metrics=await Task.Run(delegate{
                int gpu=-1,temp=-1,fps=-1;
                try{
                    using(var query=new ManagementObjectSearcher("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine WHERE Name LIKE 'pid_"+s.Pid+"[_]%'"))
                    using(var all=query.Get()){
                        foreach(ManagementObject o in all)using(o){
                            string n=o["Name"] as string;
                            if(n!=null&&n.StartsWith("pid_"+s.Pid+"_")&&n.EndsWith("_3D"))gpu=Math.Max(gpu,Math.Min(100,Convert.ToInt32(o["UtilizationPercentage"])));
                        }
                    }
                }catch{}
                if(DateTime.UtcNow>=tempRetry)try{
                    using(var q=new ManagementObjectSearcher(@"root\LibreHardwareMonitor","SELECT Identifier,Value FROM Sensor WHERE SensorType='Temperature'"))
                    using(var all=q.Get())foreach(ManagementObject o in all)using(o){
                        string id=(o["Identifier"]??"").ToString().ToLowerInvariant();int v=Convert.ToInt32(o["Value"]);
                        if((id.Contains("cpu")||id.Contains("gpu"))&&v>0&&v<150)temp=Math.Max(temp,v);
                    }
                }catch{tempRetry=DateTime.UtcNow.AddMinutes(2);}
                if(path!=null)fps=ReadFps(path,s.Pid);
                return new[]{gpu,temp,fps};
            });
            if(game!=s||Core.Quitting)return;
            int g=metrics[0],t=metrics[1],f=metrics[2];
            s.Metrics="GPU "+(g<0?"—":g+"%")+"    FPS "+(f<0?"—":f.ToString())+"    "+(t<0?"—":t.ToString())+" °C";
            if(g>=0){s.Gpu+=g;s.GpuN++;}
            if(f>0){s.Fps+=f;s.FpsN++;}
        }catch{}finally{busy=false;}
    }
    internal static int Fps(string header,string[] rows,int pid){
        var columns=header.Replace("\"","").Split(',');
        int proc=Array.IndexOf(columns,"ProcessID"),frame=Array.IndexOf(columns,"MsBetweenPresents");
        if(frame<0)frame=Array.IndexOf(columns,"FrameTime");
        if(proc<0||frame<0)return -1;
        int count=0;double elapsed=0;
        for(int i=rows.Length-1;i>=0&&elapsed<1500;i--){
            var row=rows[i].Split(',');double dt;
            if(row.Length!=columns.Length||row[proc].Trim('"')!=pid.ToString()||
               !double.TryParse(row[frame].Trim('"'),NumberStyles.Float,CultureInfo.InvariantCulture,out dt)||!(dt>0&&dt<3000))continue;
            elapsed+=dt;count++;
        }
        return count<3?-1:(int)Math.Min(9999,Math.Round(count*1000/elapsed));
    }
    static int ReadFps(string path,int pid){
        try{
            if(!Protection.SafeFile(path)||DateTime.UtcNow-File.GetLastWriteTimeUtc(path)>TimeSpan.FromSeconds(6))return -1;
            using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                var data=new byte[131072];int n=stream.Read(data,0,4096);
                string header=System.Text.Encoding.UTF8.GetString(data,0,n).Split('\n')[0].Trim('\r','\uFEFF');
                stream.Seek(Math.Max(0,stream.Length-data.Length),SeekOrigin.Begin);
                n=stream.Read(data,0,data.Length);
                return Fps(header,System.Text.Encoding.UTF8.GetString(data,0,n).Split('\n'),pid);
            }
        }catch{return -1;}
    }
    internal static string Feed {get{return feed;}set{feed=value;}}
}
sealed partial class Center {
    void Gaming(){
        var x=C.Extras;
        Card("\uE7FC",L("Tam ekran oturumu","Fullscreen session"),Detail(Sessions.Active?Sessions.Line:L("Uygun bir tam ekran süreç algılanmadı.","No eligible fullscreen process in focus.")),
            Detail(L("Yaygın tarayıcı ve oynatıcılar hariç tam ekran pencereler kullanılır. Alt + Tab süresi sayılmaz. Özet işlem kapanınca oluşur.","Uses fullscreen windows except common browsers and players. Time away is excluded. Summary appears when the process exits.")),
            ActionButton(L("Oyun ayarları","Game settings"),Settings,165,true));
        Card("\uE9D9",L("Ölçüm kaynakları","Measurement sources"),Detail(L("Sistem CPU’su, oyunun en yoğun 3B motoru ve LibreHardwareMonitor üzerinden en yüksek CPU/GPU sıcaklığı. Desteksiz ölçümler — görünür.","System CPU, busiest game 3D engine, highest CPU/GPU temperature via LibreHardwareMonitor. Missing readings show —.")),
            Detail(L("FPS için çalışan PresentMon’un yerel CSV dosyasını seç. Yalnızca bu oturumda okunur.","For FPS choose a live local PresentMon CSV file. The selection lasts for this session.")),
            ActionButton(Sessions.Feed==null?L("FPS kaynağı seç","Choose FPS source"):L("Kaynağı bırak","Disconnect source"),delegate{
                if(Sessions.Feed!=null)Sessions.Feed=null;
                else{
                    var d=new OpenFileDialog{Filter="PresentMon |*.csv",CheckFileExists=true};
                    if(d.ShowDialog(this)!=true||!Protection.SafeFile(d.FileName)||!d.FileName.EndsWith(".csv",StringComparison.OrdinalIgnoreCase))return;
                    Sessions.Feed=d.FileName;
                    if(!x.GameStats){x.GameStats=true;Core.Save();if(Core.Pref!=null)Core.Pref.DisplayChanged();}
                }
                Navigate(2);
            },201));
        Card("\uE916",L("Son oturum","Last session"),Detail(Sessions.Summary??L("Henüz özet yok.","No summary yet.")));
    }
}
}
