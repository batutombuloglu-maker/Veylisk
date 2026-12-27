using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
namespace Liquid {
public sealed class DailyRow {
    public int Day,Count,PeakMB,Games;
    public double Cpu,Ram;
    public void Add(double cpu,double ram,int mb,bool game){
        if(Count>=10000)return;
        Cpu+=(cpu-Cpu)/(Count+1);Ram+=(ram-Ram)/(Count+1);
        PeakMB=Math.Max(PeakMB,mb);if(game)Games++;Count++;
    }
}
static class Daily {
    static string FileName {get{return Path.Combine(Core.Dir,"performance-week.json");}}
    static List<DailyRow> list;
    static DateTime at;
    static bool dirty,checkedAge;
    static void Expire(){
        if(checkedAge)return;checkedAge=true;
        if(!File.Exists(FileName))return;
        Rows();if(dirty)Flush();
    }
    internal static bool Failed;
    static int Id(DateTime date){return int.Parse(date.ToString("yyyyMMdd",CultureInfo.InvariantCulture));}
    internal static IEnumerable<DailyRow> Rows(){
        if(list==null){
            list=new List<DailyRow>();
            try{
                if(File.Exists(FileName)&&new FileInfo(FileName).Length<16384){
                    var data=new JavaScriptSerializer().Deserialize<DailyRow[]>(File.ReadAllText(FileName));
                    if(data!=null)list.AddRange(data.Where(r=>r!=null&&r.Count>0&&r.Count<=10000&&r.Cpu>=0&&r.Cpu<=100&&r.Ram>=0&&r.Ram<=100));
                }
            }catch{Failed=true;}
        }
        var allowed=Enumerable.Range(0,7).Select(i=>Id(DateTime.Today.AddDays(-i))).ToArray();
        if(list.RemoveAll(r=>!allowed.Contains(r.Day))>0)dirty=true;
        return list.OrderByDescending(r=>r.Day).Take(7);
    }
    internal static void Sample(bool enabled){
        Expire();
        if(!enabled){if(dirty)Flush();return;}
        if(DateTime.UtcNow<at||Stats.Graph.Count==0)return;
        at=DateTime.UtcNow.AddMinutes(1);
        try{
            int day=Id(DateTime.Today);int ram;
            if(!int.TryParse(Stats.Ram.TrimEnd('%'),out ram))return;
            var item=Rows().FirstOrDefault(r=>r.Day==day);
            if(item==null){item=new DailyRow{Day=day};list.Add(item);}
            using(var p=Process.GetCurrentProcess())item.Add(Stats.Graph.Last(),ram,(int)(p.PrivateMemorySize64/1048576),Sessions.Active);
            dirty=true;if(item.Count%5==1)Flush();
        }catch{Failed=true;}
    }
    internal static void Clear(){
        try{
            if(File.Exists(FileName))File.Delete(FileName);
            list=new List<DailyRow>();Failed=dirty=false;
        }catch{Failed=true;}
    }
    internal static void Flush(){
        if(!dirty||list==null||Core.Testing)return;
        try{
            string tmp=FileName+"."+Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(Rows().ToArray()));
            if(File.Exists(FileName))File.Replace(tmp,FileName,null);else File.Move(tmp,FileName);
            dirty=Failed=false;
        }catch{Failed=true;dirty=false;}
    }
}
sealed partial class Center {
    void Report(){
        var data=Daily.Rows().ToArray();
        Card("\uE9D9",L("Son 7 gün","Last 7 days"),Detail(C.Extras.DailyReport?
            L("Dakikada bir örnek. Sistem CPU ve RAM ortalamaları, Veylisk ana işleminin en yüksek özel belleği.","One sample per minute. System CPU and RAM averages, peak private memory of the Veylisk main process."):
            L("Örnekleme kapalı. Açarsan yalnızca günlük toplamlar bu cihazda tutulur.","Sampling is off. When enabled, only daily aggregates stay on this device.")),
            Row(ActionButton(L("Ayarlar","Settings"),Settings,122,true),Gap(10,1),ActionButton(L("Raporları sil","Delete reports"),delegate{
                if(MessageBox.Show(this,L("Tüm raporları sil?","Delete all reports?"),"Veylisk",MessageBoxButton.YesNo)==MessageBoxResult.Yes){Daily.Clear();Navigate(4);}
            },154)));
        if(Daily.Failed)cards.Children.Add(Detail(L("Dosya okunamadı veya yazılamadı.","Could not read or write report.")));
        if(data.Length==0)Card("\uE916",L("Veri bekleniyor","No samples yet"),Detail(L("Uygulama adları, dosyalar ve tuşlar rapora eklenmez.","Reports exclude app names, files and keystrokes.")));
        foreach(var r in data){
            DateTime date;if(!DateTime.TryParseExact(r.Day.ToString(),"yyyyMMdd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))continue;
            var graph=new Grid{Width=429,Height=5,Background=mist};
            graph.Children.Add(new Border{Background=accent,HorizontalAlignment=HorizontalAlignment.Left,Width=429*r.Cpu/100,CornerRadius=new CornerRadius(4)});
            Card("\uE787",date.ToString("dd MMMM",Core.Culture)+"   ·   "+r.Count+L(" örnek"," samples"),
                T("CPU   "+r.Cpu.ToString("0.#")+"%         RAM   "+r.Ram.ToString("0.#")+"%         Veylisk   "+r.PeakMB+" MiB",14,1,true),graph);
        }
    }
}
}
