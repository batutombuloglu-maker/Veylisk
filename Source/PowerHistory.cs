using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Management;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace Liquid {
sealed class BatteryInfo {
    public double Design,Full;
    public double? Temperature;
    public int? Cycles;
    internal static int? Sensor(string type,string field){
        try{
            using(var q=new ManagementObjectSearcher(@"root\wmi","SELECT "+field+" FROM "+type))
            using(var rows=q.Get()){
                foreach(ManagementObject row in rows)using(row)if(row[field]!=null){int n=Convert.ToInt32(row[field]);if(n>0&&n<1000000)return n;}
            }
        }catch{}
        return null;
    }
    public static BatteryInfo Read(){
        var data=new BatteryInfo();
        try{
            var report=Windows.Devices.Power.Battery.AggregateBattery.GetReport();
            data.Full=report.FullChargeCapacityInMilliwattHours.GetValueOrDefault()/1000d;
            data.Design=report.DesignCapacityInMilliwattHours.GetValueOrDefault()/1000d;
        }catch{}
        if(data.Full<=0)data.Full=(Sensor("BatteryFullChargedCapacity","FullChargedCapacity")??0)/1000d;
        if(data.Design<=0)data.Design=(Sensor("BatteryStaticData","DesignedCapacity")??0)/1000d;
        data.Cycles=Sensor("BatteryCycleCount","CycleCount");
        var t=Sensor("BatteryTemperature","Temperature");
        if(t.HasValue&&t.Value>2200&&t.Value<3800)data.Temperature=t.Value/10d-273.15;
        return data;
    }
    internal double? Health {get{return Design>0&&Full>0?(double?)Math.Min(100,100*Full/Design):null;}}
}
static class Consumption {
    static readonly object gate=new object();
    static readonly SortedDictionary<long,double> readings=new SortedDictionary<long,double>();
    static bool loaded,sampling;
    static DateTime next;
    static string FileName {get{return System.IO.Path.Combine(Core.Dir,"power-24h.tsv");}}
    internal static long Minute {get{return DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute;}}
    static void Load(long stamp){
        if(loaded)return;
        loaded=true;
        try{
            var file=new FileInfo(FileName);
            if(file.Exists&&file.Length<90000)foreach(var line in File.ReadLines(file.FullName)){
                var cols=line.Split('\t');long at;double value;
                if(cols.Length==2&&long.TryParse(cols[0],out at)&&at>stamp-1440&&at<=stamp&&double.TryParse(cols[1],NumberStyles.Float,CultureInfo.InvariantCulture,out value)&&value>=0&&value<1000)readings[at]=value;
            }
        }catch{}
    }
    internal static void Record(long stamp,double? rate){
        lock(gate){
            Load(stamp);
            bool changed=false;
            while(readings.Count>0&&readings.First().Key<=stamp-1440){readings.Remove(readings.First().Key);changed=true;}
            if(readings.Count>0&&readings.Last().Key>stamp){
                foreach(var key in readings.Keys.Where(t=>t>stamp).ToArray())readings.Remove(key);
                changed=true;
            }
            if(rate.HasValue&&rate<0&&rate> -1000){readings[stamp]=-rate.Value;changed=true;}
            if(!changed)return;
            try{
                var path=FileName;var temp=path+".tmp";
                File.WriteAllLines(temp,readings.Select(k=>k.Key+"\t"+k.Value.ToString("F3",CultureInfo.InvariantCulture)));
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
            }catch{}
        }
    }
    internal static async void Tick(){
        if(Core.Testing||sampling||Stats.Battery<0||DateTime.UtcNow<next)return;
        sampling=true;next=DateTime.UtcNow.AddMinutes(1);
        bool discharge=Stats.OnBattery;
        try{await Task.Run(()=>Record(Minute,discharge?new BatterySample().Flow():null));}catch{}finally{sampling=false;}
    }
    internal static KeyValuePair<long,double>[] Snapshot(long now){
        lock(gate){Load(now);return readings.Where(x=>x.Key>now-1440&&x.Key<=now).ToArray();}
    }
}
partial class Island {
    bool powerArchive;
    internal void ShowArchive(){powerDetail=powerArchive=true;Rebuild(false);}
    UIElement PowerArchive(){
        int version=powerGeneration;
        var contents=Col(T(L("Pil bilgileri okunuyor…","Reading battery…"),14,.72));contents.Width=456;
        var header=Row(Glyph("\uE72B",L("Geri","Back"),ShowPower,34,32),T(L("Pil sağlığı","Battery health"),18,1,true),
            Space(204),Glyph("\uE72C",L("Yenile","Refresh"),ShowArchive,34,32));
        LoadArchive(contents,version);
        return Col(header,Space(1,6),contents);
    }
    Border Readout(string title,string text,double width){
        var label=T(title,12,.7);var val=T(text,16,1,true);
        val.ToolTip=text;val.Width=width-24;
        return Tile(Col(label,val),width,57,14);
    }
    async void LoadArchive(StackPanel contents,int ticket){
        try{
        var info=await Task.Run(()=>BatteryInfo.Read());
        long stamp=Consumption.Minute;
        var rows=await Task.Run(()=>Consumption.Snapshot(stamp));
        if(ticket!=powerGeneration||Core.Quitting||!Expanded||!powerArchive)return;
        contents.Children.Clear();
        string health=info.Health.HasValue?info.Health.Value.ToString("0.0",Core.Culture)+"%":"—";
        string lost=info.Health.HasValue?Math.Max(0,info.Design-info.Full).ToString("0.0",Core.Culture)+" Wh":"—";
        string capacities=info.Full>0&&info.Design>0?info.Full.ToString("0.0",Core.Culture)+" / "+info.Design.ToString("0.0",Core.Culture)+" Wh":"—";
        contents.Children.Add(Row(Readout(L("Sağlık","Health"),health,115),Readout(L("Kayıp","Loss"),lost,115),Readout(L("Tam / Tasarım","Full / Design"),capacities,200)));
        double avg=rows.Select(x=>x.Value).DefaultIfEmpty().Average(),peak=rows.Select(x=>x.Value).DefaultIfEmpty().Max();
        contents.Children.Add(Row(Readout(L("Döngü","Cycles"),info.Cycles.HasValue?info.Cycles.Value.ToString():"—",91),
            Readout(L("Sıcaklık","Temperature"),info.Temperature.HasValue?info.Temperature.Value.ToString("0.0",Core.Culture)+" °C":"—",114),
            Readout(L("Ortalama","Average"),rows.Length==0?"—":avg.ToString("0.0",Core.Culture)+" W",112),
            Readout(L("En yüksek","Peak"),rows.Length==0?"—":peak.ToString("0.0",Core.Culture)+" W",105)));
        var chart=new Canvas{Width=415,Height=86};
        for(int k=0;k<3;k++)chart.Children.Add(new Line{X1=0,X2=415,Y1=2+k*41,Y2=2+k*41,Stroke=mist,StrokeThickness=1});
        // Gaps remain blank when the device was charging, asleep or the app was closed.
        foreach(var group in rows.GroupBy(r=>(int)((r.Key-stamp+1439)/20))){
            double watts=group.Average(x=>x.Value),h=Math.Max(3,80*watts/Math.Max(.01,peak));
            var bar=new Border{Width=4,Height=h,CornerRadius=new CornerRadius(2),Background=accent,ToolTip=new DateTime(group.First().Key*TimeSpan.TicksPerMinute,DateTimeKind.Utc).ToLocalTime().ToString("HH:mm")+"   "+watts.ToString("0.00",Core.Culture)+" W"};
            Canvas.SetLeft(bar,group.Key*5.78);Canvas.SetTop(bar,84-h);chart.Children.Add(bar);
        }
        var labels=Row();
        for(int i=0;i<=4;i++){var time=T(DateTime.Now.AddHours(i*6-24).ToString("HH:mm"),11,.74);time.Width=i==4?40:94;labels.Children.Add(time);}
        var title=T(L("Son 24 saat  ·  Pil tüketimi","Last 24 h  ·  Battery drain"),14,1,true);title.Width=302;
        contents.Children.Add(Tile(Col(Row(title,T(rows.Length+L(" ölçüm"," samples"),12,.75)),Space(0,5),chart,labels),446,148));
        var hint=T(L("Dakikalık örnekler yalnızca pil boşalırken alınır. — işareti sensör verisinin gelmediğini gösterir.","Minute samples during discharge only. A dash indicates unavailable sensor data."),12,.72);
        hint.Width=424;hint.TextWrapping=TextWrapping.Wrap;contents.Children.Add(hint);
        if(Core.Testing)Checks.ArchiveLog(health,capacities,info.Cycles.HasValue,info.Temperature.HasValue);
        }catch(Exception e){
            Core.Error(e);
            if(ticket!=powerGeneration||Core.Quitting)return;
            contents.Children.Clear();contents.Children.Add(T(L("Pil verisi okunamadı.","Battery details unavailable.")));
        }
    }
}
}