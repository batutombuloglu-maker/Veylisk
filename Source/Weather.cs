using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace Liquid {
static class Forecast {
    public class Place {
        public string name{get;set;} public string admin1{get;set;} public string admin2{get;set;}
        public double latitude{get;set;} public double longitude{get;set;}
        public string Label {get{return string.Join(" · ",new[]{name,admin2,admin1}.Where(t=>!string.IsNullOrWhiteSpace(t)).Distinct());}}
    }
    class Places { public Place[] results{get;set;} }
    public class Current { public double temperature_2m{get;set;} public int weather_code{get;set;} public int is_day{get;set;} public string time{get;set;} }
    public class Series {
        public string[] time{get;set;} public double[] temperature_2m{get;set;} public int[] weather_code{get;set;}
        public int?[] precipitation_probability{get;set;} public double[] temperature_2m_max{get;set;} public double[] temperature_2m_min{get;set;}
    }
    public class Report {public Current current{get;set;} public Series hourly{get;set;} public Series daily{get;set;}}
    static T Read<T>(string url){
        // The legacy Framework host otherwise requests older TLS defaults.
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=9500;req.ReadWriteTimeout=9500;
        req.AllowAutoRedirect=false;req.UserAgent="Veylisk/0.12";req.AutomaticDecompression=DecompressionMethods.GZip;
        using(var resp=(HttpWebResponse)req.GetResponse())
        using(var reader=new StreamReader(resp.GetResponseStream(),Encoding.UTF8)){
            var buf=new char[131072];int n=reader.ReadBlock(buf,0,buf.Length);
            if(n==buf.Length||resp.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
            return new JavaScriptSerializer().Deserialize<T>(new string(buf,0,n));
        }
    }
    internal static Place[] Search(string district){
        var list=Read<Places>("https://geocoding-api.open-meteo.com/v1/search?count=10&language=tr&countryCode=TR&name="+Uri.EscapeDataString(district)).results;
        return (list??new Place[0]).Where(x=>x.latitude>=35&&x.latitude<=43&&x.longitude>=25&&x.longitude<=46&&x.Label.Length<=140).GroupBy(x=>x.Label).Select(g=>g.First()).ToArray();
    }
    internal static string Key(double lat,double lon){return string.Format(CultureInfo.InvariantCulture,"latitude={0:F3}&longitude={1:F3}",lat,lon);}
    internal static Report Get(string key){
        var data=Read<Report>("https://api.open-meteo.com/v1/forecast?"+key+"&current=temperature_2m,weather_code,is_day&hourly=temperature_2m,weather_code,precipitation_probability&daily=weather_code,temperature_2m_max,temperature_2m_min&forecast_days=4&timezone=Europe%2FIstanbul");
        var d=data.daily;var h=data.hourly;
        if(data.current.time.Length<16||d.time.Length<4||d.weather_code.Length<4||d.temperature_2m_min.Length<4||d.temperature_2m_max.Length<4||h.time.Length<24||h.weather_code.Length<24||h.temperature_2m.Length<24||h.precipitation_probability.Length<24)throw new InvalidDataException();
        for(int i=0;i<4;i++)DateTime.ParseExact(d.time[i],"yyyy-MM-dd",CultureInfo.InvariantCulture);
        return data;
    }
    internal static DateTime Now {get{return DateTime.UtcNow.AddHours(3);}}
}
partial class Island {
    internal bool HasForecast {get{return forecast!=null;}}
    TextBox weatherField;
    bool choosing,fetching;
    string weatherError="",weatherKey="";
    Forecast.Report forecast;
    DateTime forecastAt,retryAt;
    int hourStart=-1;
    static string SkyText(int c){
        if(c==0)return L("Açık","Clear");
        if(c<=2)return L("Parçalı bulutlu","Partly cloudy");
        if(c==3)return L("Bulutlu","Cloudy");
        if(c<=48)return L("Sisli","Fog");
        if(c<=57)return L("Çisenti","Drizzle");
        if(c<70)return L("Yağmurlu","Rain");
        if(c<80||c==85||c==86)return L("Kar yağışlı","Snow");
        if(c<=82)return L("Sağanak","Showers");
        return L("Gök gürültülü","Thunderstorms");
    }
    static UIElement SkyIcon(int c,int size,bool day){
        bool snow=c>=71&&c<=77||c==85||c==86;
        bool light=C.Theme==4;
        var cloud=B(light?"#5488BC":"#D3EBFF");
        var sun=B(light?"#E18017":"#FFD074");
        var blue=B(light?"#1777B3":"#6ACEFF");
        var sky=new Grid{Width=32,Height=32};
        Action<string,Brush> draw=(path,fill)=>sky.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Fill=fill});
        if(c<=2){
            var group=new Grid{Width=28,Height=28,RenderTransformOrigin=new Point(.5,.5)};
            if(day){
                group.Children.Add(new System.Windows.Shapes.Ellipse{Fill=sun,Margin=new Thickness(6)});
                group.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M14 1V3 M14 25V27 M1 14H3 M25 14H27 M4.8 4.8L6.4 6.4 M21.6 21.6L23.2 23.2 M4.8 23.2L6.4 21.6 M21.6 6.4L23.2 4.8"),Stroke=sun,StrokeThickness=2.3,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
            }else group.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M13 2A12 12 0 1 0 26 16A11 11 0 0 1 13 2Z"),Fill=sun});
            if(c!=0)group.RenderTransform=new MatrixTransform(.72,0,0,.72,-5,-5);
            sky.Children.Add(group);
        }
        if(c>0){
            draw("M8 23A6 6 0 0 1 8 11A9 9 0 0 1 25 12A5.5 5.5 0 0 1 25 23Z",cloud);
            if(c>=95)draw("M16 17H22L17 23H20L11 32L14 25H10Z",sun);
            else if(snow)draw("M7 25H10V28H7Z M14 28H17V31H14Z M21 25H24V28H21Z",cloud);
            else if(c>=50)draw("M8 24H11L9 29H6Z M15 25H18L16 31H13Z M22 24H25L23 29H20Z",blue);
            else if(c>3)draw("M4 25H23V27H4Z M10 29H29V31H10Z",blue);
        }
        return new Viewbox{Width=size,Height=size,Child=sky};
    }
    async void FetchWeather(){
        if(fetching||string.IsNullOrEmpty(C.WeatherLocation))return;
        var key=Forecast.Key(C.Latitude,C.Longitude);fetching=true;weatherError="";
        try{
            var result=await Task.Run(()=>Forecast.Get(key));
            if(key==Forecast.Key(C.Latitude,C.Longitude)){forecast=result;weatherKey=key;forecastAt=DateTime.UtcNow;hourStart=-1;}
        }catch{weatherError=L("Tahmin alınamadı. Bağlantını kontrol et.","Forecast unavailable. Check your connection.");retryAt=DateTime.UtcNow.AddMinutes(2);}
        finally{fetching=false;if(!Core.Quitting&&Expanded&&Page==14&&!choosing)Rebuild(false);}
    }
    async void Lookup(TextBox field,StackPanel results){
        string term=field.Text.Trim();if(!field.IsEnabled||term.Length<2)return;
        results.Children.Clear();results.Children.Add(T(L("Aranıyor…","Searching…")));field.IsEnabled=false;
        try{
            var list=await Task.Run(()=>Forecast.Search(term));
            results.Children.Clear();
            if(list.Length==0)results.Children.Add(T(L("Sonuç yok. İlçe veya il adını tek başına dene.","No results. Try just the city or district.")));
            foreach(var item in list){
                var p=item;
                var label=T(p.Label,14);label.Width=388;
                var button=Btn(Row(label,G("\uE76C",13)),p.Label,delegate{Choose(p);},442,40,true);
                button.Margin=new Thickness(0,2,0,2);results.Children.Add(button);
            }
        }catch{results.Children.Clear();results.Children.Add(T(L("Konum aranamadı. Yeniden dene.","Location search failed. Please retry.")));}
        finally{field.IsEnabled=true;}
    }
    void Choose(Forecast.Place p){
        C.WeatherLocation=p.Label;C.Latitude=p.latitude;C.Longitude=p.longitude;Core.Save();
        choosing=false;weatherError="";hourStart=-1;forecast=null;Rebuild(false);
    }
    static string Deg(double v){return Math.Round(v).ToString("0")+"°";}
    UIElement WeatherPage(){
        var body=Col();body.Width=502;body.HorizontalAlignment=HorizontalAlignment.Center;body.Height=314;
        var note=T("Open-Meteo  ·  CC BY 4.0     /     GeoNames",11,.69);
        var source=Btn(note,L("Veri kaynağı","Data provider"),delegate{if(!Core.Testing)Shell.Run("https://open-meteo.com/");},255,23);
        source.HorizontalAlignment=HorizontalAlignment.Center;
        if(choosing||string.IsNullOrEmpty(C.WeatherLocation)){
            var results=Col();var field=weatherField=Field("",364);field.MaxLength=64;
            field.Background=Brushes.Transparent;
            var input=new Border{Child=field,Background=mist,CornerRadius=new CornerRadius(12)};
            var hint=T(L("Örn. Çankaya","e.g. Çankaya"),14,.58);hint.Margin=new Thickness(12,0,0,0);hint.IsHitTestVisible=false;
            field.TextChanged+=delegate{hint.Visibility=field.Text.Length>0?Visibility.Hidden:Visibility.Visible;};
            var area=new Grid();area.Children.Add(input);area.Children.Add(hint);
            var intro=Col(SkyIcon(2,48,true),Space(1,7),T(L("Saatlik tahmin  ·  Yağış ihtimali  ·  Sonraki 3 gün","Hourly forecast  ·  Rain chance  ·  Next 3 days"),13,.75));
            intro.HorizontalAlignment=HorizontalAlignment.Center;intro.Margin=new Thickness(0,37,0,0);results.Children.Add(intro);
            field.PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;Lookup(field,results);}};
            var back=Glyph("\uE72B",L("Geri","Back"),delegate{choosing=false;Rebuild(false);},34,30);
            if(string.IsNullOrEmpty(C.WeatherLocation))back.Visibility=Visibility.Collapsed;
            body.Children.Add(Col(Row(back,T(L("Hava durumu","Weather"),20,1,true)),Space(1,8),
                T(L("Türkiye’de bir ilçe veya il ara. Seçimin bu cihazda hatırlanır.","Search a district or city in Türkiye. Your choice is saved locally."),13,.84),
                Space(1,12),Row(area,Space(10),Btn(L("Ara","Search"),"Enter",delegate{Lookup(field,results);},82,36,true)),Space(1,9),ScrollHeight(results,176)));
        }else{
            if(weatherKey!=Forecast.Key(C.Latitude,C.Longitude))forecast=null;
            if(!fetching&&(weatherError==""||DateTime.UtcNow>=retryAt)&&(forecast==null||DateTime.UtcNow-forecastAt>TimeSpan.FromMinutes(15)||forecastAt.AddHours(3).Date!=Forecast.Now.Date))FetchWeather();
            var place=T(C.WeatherLocation,17,1,true);place.Width=310;place.ToolTip=C.WeatherLocation;
            var reload=Glyph("\uE72C",L("Yenile","Refresh"),delegate{FetchWeather();Rebuild(false);},34,32);
            reload.IsEnabled=!fetching;
            body.Children.Add(Row(G("\uE707",17),Space(7),place,reload,Space(8),Btn(L("Konum seç","Change"),L("Konumu değiştir","Change location"),delegate{choosing=true;Rebuild(false);},107,31,true)));
            if(forecast==null)body.Children.Add(Col(Space(1,94),T(fetching?L("Tahmin alınıyor…","Loading forecast…"):weatherError,15)));
            else{
                var c=forecast.current;var d=forecast.daily;var h=forecast.hourly;
                string noteTime=weatherError!=""?L("Çevrimdışı · ","Offline · ")+c.time.Replace("T"," "):fetching?L("Güncelleniyor…","Updating…"):c.time.Substring(11,5)+"  ·  UTC+3";
                var current=Row(SkyIcon(c.weather_code,34,c.is_day==1),Space(13),T(Deg(c.temperature_2m)+"C",32,1,true),Space(18),Col(T(SkyText(c.weather_code),16,1,true),T(noteTime,11,.74)),Space(24),T("↑ "+Deg(d.temperature_2m_max[0])+"   ↓ "+Deg(d.temperature_2m_min[0]),15,.85));
                body.Children.Add(Tile(current,490,67,18));
                if(hourStart<0)hourStart=Forecast.Now.Hour/6*6;
                var hours=Row();
                for(int j=hourStart;j<hourStart+6;j++){
                    var label=T(j.ToString("00")+":00",12,.85,true);if(j==Forecast.Now.Hour)label.Foreground=accent;
                    var b=Col(label,Space(1,5),Row(SkyIcon(h.weather_code[j],16,j>=7&&j<19),Space(4),T(Deg(h.temperature_2m[j]),14,1,true)),T(h.precipitation_probability[j].HasValue?h.precipitation_probability[j]+"%":"—",11,.72));
                    b.ToolTip=SkyText(h.weather_code[j])+L(" · Yağış olasılığı"," · Precipitation probability");b.Width=71;hours.Children.Add(b);
                }
                body.Children.Add(Row(Glyph("\uE76B","−6 h",delegate{hourStart=(hourStart+18)%24;Rebuild(false);},32),hours,Glyph("\uE76C","+6 h",delegate{hourStart=(hourStart+6)%24;Rebuild(false);},32)));
                body.Children.Add(Space(1,10));
                body.Children.Add(T(L("Sonraki 3 gün","Next 3 days"),13,.84,true));
                var days=Row();
                for(int j=1;j<=3;j++){
                    var day=DateTime.ParseExact(d.time[j],"yyyy-MM-dd",CultureInfo.InvariantCulture);
                    days.Children.Add(Tile(Col(T(day.ToString("ddd d MMM",Core.Culture),13,.86,true),Space(1,5),Row(SkyIcon(d.weather_code[j],17,true),Space(7),T(Deg(d.temperature_2m_max[j])+" / "+Deg(d.temperature_2m_min[j]),16,1,true)),T(SkyText(d.weather_code[j]),12,.8)),156,82,15));
                }
                body.Children.Add(days);
            }
        }
        return Col(body,source);
    }
}
}