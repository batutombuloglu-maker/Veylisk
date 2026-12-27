using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Threading.Tasks;
using System.IO;
using System.Linq;

namespace Liquid {
public sealed class Modules {
    public bool Wallpaper,AutoTheme,StartWatch,PhoneCalls,PhoneBattery,Badges,Progress,DailyReport,Translate;
    public bool GameLight,GameStats,GameQuiet,GameSummary;
    public int Motion,Speed=100;
    public string PhoneKey="";
    internal void Validate(){
        Speed=Math.Max(50,Math.Min(180,Speed)); Motion=Math.Max(0,Math.Min(2,Motion));
        if(PhoneKey==null||PhoneKey.Length!=64||!PhoneKey.All(Uri.IsHexDigit))PhoneKey="";
    }
    internal static void Tick(int n){
        var options=Core.C.Extras;
        Studio.Refresh(n);
        bool strip=Sessions.Strip;
        Sessions.Poll(options);
        if(strip!=Sessions.Strip&&!Core.Top.Expanded)Core.Top.Rebuild(false);
        Daily.Sample(options.DailyReport);
        if(AlertHub.Locked)return;
        Protection.Watch(options.StartWatch);
        Phone.Poll(options);
        Transfers.Poll(options.Progress);
    }
}
static class Studio {
    static Config C {get{return Core.C;}}
    static string shade;
    static DateTime next;
    static bool busy,wasDay=IsDay(DateTime.Now.Hour);
    internal static bool IsDay(int hour){return hour>=7&&hour<19;}
    internal static int Theme {get{
        if(C.Extras.AutoTheme&&wasDay)return 4;
        if(C.Extras.Wallpaper&&shade!=null)return 10;
        return C.Extras.AutoTheme&&C.Theme==4?5:C.Theme;
    }}
    internal static string Color {get{return C.Extras.Wallpaper&&shade!=null?shade:C.Custom;}}
    internal static TimeSpan Duration(double ms){return Displays.Duration(ms*100/C.Extras.Speed);}
    internal static IEasingFunction Ease(IEasingFunction standard){
        return C.Extras.Motion==1?new SineEase{EasingMode=EasingMode.EaseInOut}:C.Extras.Motion==2?null:standard;
    }
    internal static string Status {get{return shade;}}
    internal static string Tint(byte[] pixels){
        long r=0,g=0,b=0,w=0;
        for(int i=0;i+3<pixels.Length;i+=4){
            int x=pixels[i+2],y=pixels[i+1],z=pixels[i],weight=1+Math.Max(x,Math.Max(y,z))-Math.Min(x,Math.Min(y,z));
            r+=x*weight;g+=y*weight;b+=z*weight;w+=weight;
        }
        return w==0?null:string.Format("#{0:X2}{1:X2}{2:X2}",16+r/w/4,18+g/w/4,24+b/w/4);
    }
    static string Sample(string file){
        try{
            if(string.IsNullOrWhiteSpace(file)||!Shell.Local(file)||new FileInfo(file).Length>32000000)return null;
            using(var stream=File.OpenRead(file)){
                var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.StreamSource=stream;bitmap.CacheOption=BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth=72;bitmap.DecodePixelHeight=48;bitmap.EndInit();
                var src=new FormatConvertedBitmap(bitmap,PixelFormats.Bgra32,null,0);
                var data=new byte[72*48*4];src.CopyPixels(data,288,0);return Tint(data);
            }
        }catch{return null;}
    }
    internal static async void Refresh(int tick){
        if(busy)return;
        bool day=IsDay(DateTime.Now.Hour),change=C.Extras.AutoTheme&&day!=wasDay;
        wasDay=day;
        if(!C.Extras.Wallpaper){shade=null;next=DateTime.MinValue;}
        else if(DateTime.UtcNow>=next){
            busy=true;next=DateTime.UtcNow.AddMinutes(3);
            try{
                var path=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop","WallPaper","") as string;
                var color=await Task.Run(()=>Sample(path));
                if(C.Extras.Wallpaper&&shade!=color){shade=color;change=true;}
            }catch{}finally{busy=false;}
        }
        if(!change||Core.Quitting)return;
        await Core.Top.Dispatcher.InvokeAsync(new Action(delegate{
            if(Core.Quitting)return;
            Core.Apply();if(Core.Pref!=null)Core.Pref.DisplayChanged();
        }));
    }
}
partial class Preferences {
    Action<int> ThemePreview(){
        var title=T("Veylisk",14,1,true);var time=T(Core.Clock,14);
        var icon=G("\uE8D6");var chip=new Border{Width=438,Height=53,Margin=new Thickness(4,4,0,9),CornerRadius=new CornerRadius(24),
            Child=Row(Island.Space(23),icon,Island.Space(12),title,Island.Space(227),time)};
        list.Children.Add(chip);
        Action<int> show=delegate(int index){
            chip.Background=B(index==10?Studio.Color:Tints[index]);
            title.Foreground=time.Foreground=icon.Foreground=B(index==4?"#152641":"#FFFFFF");
            title.Text=Themes[index];title.Width=95;
        };show(Studio.Theme);return show;
    }
    void StudioPage(){
        var x=C.Extras;
        Switch(L("Duvar kâğıdından renk al","Use wallpaper color"),x.Wallpaper,v=>x.Wallpaper=v);
        if(x.Wallpaper)Info(Studio.Status??L("Yerel duvar kâğıdı bekleniyor","Waiting for local wallpaper"));
        Switch(L("07.00 – 19.00 arası açık tema","Light theme from 07:00 to 19:00"),x.AutoTheme,v=>x.AutoTheme=v);
        Choice(L("Geçiş","Transition"),new[]{L("Klasik","Classic"),L("Yumuşak","Smooth"),L("Doğrusal","Linear")},x.Motion,v=>x.Motion=v);
        Range(L("Animasyon hızı %","Motion speed %"),50,180,x.Speed,v=>x.Speed=v);
    }
    void ModulesPage(){
        var x=C.Extras;
        ActionRow(L("Araç merkezini aç","Open tools hub"),delegate{Center.Open(0);});
        Info(L("İki çubuğu çağırmak için Ctrl + Shift + F10. Tüm izleyiciler başlangıçta kapalıdır.","Press Ctrl + Shift + F10 to bring both bars forward. Background features are off by default."));
        Switch(L("Görev çubuğunda okunmamış sayısı","Unread badges on dock icons"),x.Badges,v=>x.Badges=v);
        Switch(L("Görev çubuğunda indirme durumu","Download progress on the dock"),x.Progress,v=>x.Progress=v);
        if(x.Progress)Info(L("Web panellerinde yüzde, İndirilenler uyarıları açıksa diğer tarayıcılarda dosya boyutu.","Web panels show percentages. Enable Downloads alerts for browser file sizes."));
        Switch(L("Seçimi çevir · Ctrl + Shift + Y","Translate selection · Ctrl + Shift + Y"),x.Translate,v=>x.Translate=v);
        Switch(L("Oyunda Veylisk belleğini azalt","Reduce Veylisk memory in games"),x.GameLight,v=>x.GameLight=v);
        Switch(L("Oyun göstergeleri","Game indicators"),x.GameStats,v=>x.GameStats=v);
        Switch(L("Oyunda Veylisk bildirimlerini sustur","Mute Veylisk alerts in games"),x.GameQuiet,v=>x.GameQuiet=v);
        Switch(L("Oyun kapanınca özet göster","Summary on game exit"),x.GameSummary,v=>x.GameSummary=v);
        Switch(L("Yeni başlangıç uygulaması uyarısı","New startup app alerts"),x.StartWatch,v=>x.StartWatch=v);
        Switch(L("Telefon pilini göster","Show phone battery"),x.PhoneBattery,v=>x.PhoneBattery=v);
        if(x.PhoneBattery)ActionRow(L("Eşleştirilmiş telefon seç","Choose paired phone"),delegate{Center.Open(3);});
        Switch(L("Telefon Bağlantısı arama uyarıları","Phone Link call alerts"),x.PhoneCalls,v=>x.PhoneCalls=v);
        Switch(L("Günlük rapor · 7 gün yerel saklama","Daily report · 7 days on device"),x.DailyReport,v=>x.DailyReport=v);
    }
}
}
