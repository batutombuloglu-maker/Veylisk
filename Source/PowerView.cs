using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Management;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace Liquid {
sealed class BatterySample {
    public double? Watts;
    public Dictionary<int,Tuple<string,long>> Cpu=new Dictionary<int,Tuple<string,long>>();
    public long Stamp;
    public double FullWh,RemainingWh;
    internal double? Flow(){
        try{
            var report=Windows.Devices.Power.Battery.AggregateBattery.GetReport();
            FullWh=report.FullChargeCapacityInMilliwattHours.GetValueOrDefault()/1000d;
            RemainingWh=(report.RemainingCapacityInMilliwattHours??-1)/1000d;
            int? mw=report.ChargeRateInMilliwatts;
            if(mw.HasValue&&mw.Value!=0&&Math.Abs((long)mw.Value)<1000000)return mw.Value/1000d;
        }catch{}
        try{
            using(var q=new ManagementObjectSearcher(@"root\wmi","SELECT Active, DischargeRate, ChargeRate FROM BatteryStatus"))
            using(var data=q.Get()){
                bool ok=false;double value=0;
                foreach(ManagementObject row in data)using(row){
                    if(!Convert.ToBoolean(row["Active"]))continue;
                    long input=Convert.ToInt64(row["ChargeRate"]),output=Convert.ToInt64(row["DischargeRate"]);
                    if(input<0||output<0||input>=1000000||output>=1000000)continue;
                    ok=true;value+=(input-output)/1000d;
                }
                if(ok)return value;
            }
        }catch{}
        return null;
    }
    public static BatterySample Read(){
        var sample=new BatterySample();
        sample.Watts=sample.Flow();sample.Stamp=Stopwatch.GetTimestamp();
        try{
            int sid;using(var self=Process.GetCurrentProcess())sid=self.SessionId;
            foreach(var p in Process.GetProcesses())using(p){
                try{
                    if(p.SessionId!=sid||p.Id==0)continue;
                    sample.Cpu[p.Id]=Tuple.Create(p.ProcessName,p.TotalProcessorTime.Ticks);
                }catch{}
            }
        }catch{}
        return sample;
    }
    internal int? Minutes(double averageW,int target){
        if(!(FullWh>0&&RemainingWh>=0&&RemainingWh<=FullWh*1.02&&Math.Abs(averageW)>=.2))return null;
        double change=FullWh*target/100d-RemainingWh;
        double minutes=60*change/averageW;
        if(minutes<=0)return 0;
        return minutes>10080?(int?)null:(int)Math.Ceiling(minutes-1e-7);
    }
    public IEnumerable<KeyValuePair<string,double>> Top(BatterySample old){
        double span=(double)(Stamp-old.Stamp)/Stopwatch.Frequency*TimeSpan.TicksPerSecond*Environment.ProcessorCount;
        var sums=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
        if(span>0)foreach(var p in Cpu){
            Tuple<string,long> before;
            if(!old.Cpu.TryGetValue(p.Key,out before)||before.Item1!=p.Value.Item1||before.Item2>=p.Value.Item2)continue;
            double other;sums.TryGetValue(before.Item1,out other);
            sums[before.Item1]=other+100*(p.Value.Item2-before.Item2)/span;
        }
        return sums.OrderByDescending(pair=>pair.Value).Take(3);
    }
}
partial class Island {
    bool powerDetail,powerBusy;
    int powerGeneration;
    DateTime sampleAfter,chartAfter;
    BatterySample previousSample;
    TextBlock[] metrics;
    Border chartBox;
    TextBlock powerSummary,powerState,etaFirst,etaSecond,etaHint,etaEmpty;
    readonly Queue<Tuple<long,double>> flows=new Queue<Tuple<long,double>>();
    string TimeTo(BatterySample sample,double watts,int target){
        int? minutes=sample.Minutes(watts,target);
        string prefix=L("%"+target+"  ·  ",target+"%  ·  ");
        if(!minutes.HasValue)return prefix+"—";
        if(minutes==0)return prefix+L("Geçildi","Reached");
        return prefix+"≈ "+minutes.Value+L(" dk"," min");
    }
    void UpdateEstimates(BatterySample sample){
        double rate=sample.Watts??0;
        if(previousSample==null||Math.Sign(previousSample.Watts??0)!=Math.Sign(rate)||
            sample.Stamp-previousSample.Stamp>Stopwatch.Frequency*8)flows.Clear();
        while(flows.Count>0&&sample.Stamp-flows.Peek().Item1>=Stopwatch.Frequency*60)flows.Dequeue();
        flows.Enqueue(Tuple.Create(sample.Stamp,rate));
        double mean=flows.Average(x=>x.Item2);
        bool charging=rate>0;
        etaFirst.Text=TimeTo(sample,mean,charging?80:20);
        etaSecond.Text=TimeTo(sample,mean,charging?100:10);
        etaEmpty.Text=charging?L("Şarj oluyor","Charging"):TimeTo(sample,mean,0);
        etaHint.Text=!sample.Minutes(mean,charging?100:10).HasValue?L("Süre için yeterli sensör verisi yok.","Not enough sensor data for an estimate."):
            charging?L("Tahmini süre · Şarj yavaşladıkça değişebilir.","Estimated time · Charging may slow down."):
            L("Tahmini süre · Son tüketim ortalamasına göre","Estimated time · Based on recent usage");
    }
    internal string Estimates {get{return etaFirst.Text+" / "+etaSecond.Text+" / "+etaEmpty.Text;}}
    StackPanel usage;
    UIElement Metric(string title,int i){
        metrics[i]=T("—",18,1,true);
        var box=Tile(Col(T(title,12,.73),metrics[i]),137,65,15);
        if(i!=5)return box;
        var arrow=G("\uE76C",13);arrow.Foreground=accent;arrow.HorizontalAlignment=HorizontalAlignment.Right;
        var both=new Grid();var content=box.Child;box.Child=null;
        both.Children.Add(content);both.Children.Add(arrow);box.Child=both;
        box.Cursor=Cursors.Hand;box.ToolTip=L("Pil akışını ve işlemci kullanımını gör","Battery flow and CPU usage");
        box.MouseLeftButtonUp+=delegate{ShowPower();};
        return box;
    }
    internal void ShowPower(){powerArchive=false;powerDetail=true;Rebuild(false);}
    internal string Measurement {get{return powerSummary==null?"":powerSummary.Text;}}
    UIElement Performance(){
        if(!powerDetail){
            metrics=new TextBlock[6];chartBox=new Border{Width=425,Height=42};chartAfter=DateTime.MinValue;
            var panel=Col(Row(Metric("CPU",0),Metric("RAM",1),Metric(L("Disk doluluğu","Disk space used"),2)),
                Row(Metric("↓",3),Metric("↑",4),Metric(L("Pil","Battery"),5)),chartBox);
            return panel;
        }
        if(powerArchive)return PowerArchive();
        previousSample=null;sampleAfter=DateTime.MinValue;
        powerSummary=T("— W",24,1,true);powerSummary.Width=166;powerSummary.Foreground=accent;
        powerState=T(Stats.PowerLabel,14,1,true);powerState.Width=252;
        etaFirst=T("—",14,1,true);etaSecond=T("—",14,1,true);etaEmpty=T("—",14,1,true);
        etaEmpty.HorizontalAlignment=etaFirst.HorizontalAlignment=etaSecond.HorizontalAlignment=HorizontalAlignment.Center;
        etaHint=T("",12,.78);
        usage=Col(T(L("İşlemci kullanımı ölçülüyor…","Sampling CPU usage…"),13,.7));usage.Height=92;
        return Col(Row(Glyph("\uE72B",L("Geri","Back"),delegate{Open(5,pinned);},33,29),T(L("Pil ve güç","Battery and power"),17,1,true),Space(60),Btn(L("Pil sağlığı ve 24 saat","Health and 24 hours"),"24 h",ShowArchive,175,31,true)),
            Tile(Row(powerSummary,powerState),450,56,14),Space(1,3),etaHint,
            Row(Tile(etaFirst,145,43,13),Tile(etaSecond,145,43,13),Tile(etaEmpty,145,43,13)),Space(1,8),
            T(L("En yüksek işlemci kullanımı  ·  Son örnek","Highest CPU use  ·  Latest sample"),14,1,true),
            T(L("Watt değeri yalnızca pilin net enerji akışıdır.","Watts measure only net battery power."),12,.72),Space(1,7),usage,
            Btn(L("Windows’ta pil kullanım geçmişi","Battery usage in Windows"),L("Geçmiş","History"),delegate{if(!Core.Testing)Shell.Run("ms-settings:batterysaver-usagedetails");},260,30,true));
    }
    async void UpdatePerformance(){
        if(metrics!=null){
            metrics[0].Text=Stats.Cpu;metrics[1].Text=Stats.Ram;metrics[2].Text=Stats.Disk;
            metrics[3].Text=Stats.Down;metrics[4].Text=Stats.Up;metrics[5].Text=Stats.Power==""?"—":Stats.Power;
            if(chartAfter<DateTime.UtcNow){chartBox.Child=Widget.Chart(425,42);chartAfter=DateTime.UtcNow.AddMilliseconds(1700);}
            return;
        }
        if(powerSummary==null||powerBusy||DateTime.UtcNow<sampleAfter)return;
        int ticket=powerGeneration;powerBusy=true;
        try{
            var next=await Task.Run(()=>BatterySample.Read());
            if(ticket!=powerGeneration||!Expanded||Page!=5||Core.Quitting)return;
            double? w=next.Watts;
            powerSummary.Text=w.HasValue?Math.Abs(w.Value).ToString("0.00",Core.Culture)+" W":"— W";
            powerState.Text=!w.HasValue?L("Sensör verisi yok","No sensor data"):
                (w>0?L("Pile giren","Into battery"):w<0?L("Pilden çekilen","From battery"):L("Net akış yok","No net flow"))+"   ·   "+Stats.Power;
            UpdateEstimates(next);
            if(previousSample!=null){
                usage.Children.Clear();
                foreach(var item in next.Top(previousSample)){
                    var name=T(item.Key,13);name.Width=191;
                    var bar=new Border{Height=5,Width=170,Background=mist,CornerRadius=new CornerRadius(3),Child=new Border{Height=5,Width=Math.Min(170,1.7*item.Value),HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(3),Background=accent}};
                    var label=T(item.Value.ToString("0.0",Core.Culture)+"%",13,1,true);label.Width=67;label.TextAlignment=TextAlignment.Right;
                    var line=Row(Space(7),name,bar,label);line.Height=29;usage.Children.Add(line);
                }
                if(usage.Children.Count==0)usage.Children.Add(T(L("Ölçülen etkinlik yok.","No measurable activity.")));
            }
            previousSample=next;sampleAfter=DateTime.UtcNow.AddMilliseconds(1450);
        }catch(Exception e){Core.Error(e);}finally{powerBusy=false;}
    }
}
}