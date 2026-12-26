using System;
using System.Linq;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
namespace Liquid {
sealed class Occasion {
    public string Text,Icon,Category,Color;
    public int Year;
    public Occasion(string text,string icon,string category,string color,int year=0){
        Text=text;Icon=icon;Category=category;Color=color;Year=year;
    }
    static string L(string a,string b){return Core.L(a,b);}
    static readonly int[,] dates={
        {2025,330,606},{2026,320,527},{2027,309,516},{2028,227,505},{2029,215,424},{2030,204,413}};
    public static List<Occasion> On(DateTime d){
        var items=new List<Occasion>();
        int k=d.Month*100+d.Day;
        string national=L("Resmî tatil","Public holiday"),memory=L("Yıl dönümü","Anniversary"),day=L("Özel gün","Observance"),half=L("13.00’ten sonra tatil","Holiday after 13.00");
        const string red="#DE4B68",gold="#E9AC48",blue="#638DDB",mint="#29AE9D",violet="#AD82DD";
        switch(k){
            case 101:items.Add(new Occasion(L("Yılbaşı","New Year’s Day"),"spark",national,blue));break;
            case 308:items.Add(new Occasion(L("Dünya Kadınlar Günü","International Women’s Day"),"flower",day,violet));break;
            case 312:items.Add(new Occasion(L("İstiklâl Marşı’nın kabulü","Adoption of the national anthem"),"flag",memory,red,1921));break;
            case 318:items.Add(new Occasion(L("Çanakkale Zaferi ve Şehitleri Anma Günü","Çanakkale Victory and Remembrance Day"),"flag",memory,red,1915));break;
            case 423:items.Add(new Occasion(L("Ulusal Egemenlik ve Çocuk Bayramı","National Sovereignty and Children’s Day"),"balloon",national,red,1920));break;
            case 501:items.Add(new Occasion(L("Emek ve Dayanışma Günü","Labour and Solidarity Day"),"sun",national,gold));break;
            case 519:items.Add(new Occasion(L("Atatürk’ü Anma, Gençlik ve Spor Bayramı","Atatürk, Youth and Sports Day"),"flag",national,red,1919));break;
            case 529:items.Add(new Occasion(L("İstanbul’un Fethi","Conquest of Istanbul"),"tower",memory,gold,1453));break;
            case 715:items.Add(new Occasion(L("Demokrasi ve Millî Birlik Günü","Democracy and National Unity Day"),"flag",national,red,2016));break;
            case 826:items.Add(new Occasion(L("Malazgirt Zaferi","Battle of Manzikert"),"arrows",memory,gold,1071));items.Add(new Occasion(L("Büyük Taarruz’un başlangıcı","Start of the Great Offensive"),"flag",memory,red,1922));break;
            case 830:items.Add(new Occasion(L("Zafer Bayramı","Victory Day"),"flag",national,red,1922));break;
            case 909:items.Add(new Occasion(L("İzmir’in kurtuluşu","Liberation of İzmir"),"tower",memory,blue,1922));break;
            case 1006:items.Add(new Occasion(L("İstanbul’un kurtuluşu","Liberation of Istanbul"),"tower",memory,blue,1923));break;
            case 1013:items.Add(new Occasion(L("Ankara’nın başkent oluşu","Ankara becomes the capital"),"city",memory,gold,1923));break;
            case 1028:items.Add(new Occasion(L("Cumhuriyet Bayramı başlangıcı","Republic Day eve"),"flag",half,red,1923));break;
            case 1029:items.Add(new Occasion(L("Cumhuriyet Bayramı","Republic Day"),"flag",national,red,1923));break;
            case 1110:items.Add(new Occasion(L("Atatürk’ü Anma Günü","Atatürk Remembrance Day"),"flower",day,blue,1938));break;
            case 1124:items.Add(new Occasion(L("Öğretmenler Günü","Teachers’ Day"),"book",day,violet));break;
            case 1203:items.Add(new Occasion(L("Dünya Engelliler Günü","International Day of Persons with Disabilities"),"heart",day,mint));break;
            case 1210:items.Add(new Occasion(L("Dünya İnsan Hakları Günü","Human Rights Day"),"heart",day,blue));break;
            case 1220:items.Add(new Occasion(L("Uluslararası İnsani Dayanışma Günü","International Human Solidarity Day"),"heart",day,violet));break;
            case 1227:items.Add(new Occasion(L("Atatürk’ün Ankara’ya gelişi","Atatürk arrives in Ankara"),"city",memory,gold,1919));break;
        }
        items.RemoveAll(i=>i.Year>d.Year);
        for(int i=0;i<dates.GetLength(0);i++)if(dates[i,0]==d.Year){
            for(int j=1;j<=2;j++){
                int m=dates[i,j],offset=(d.Date-new DateTime(d.Year,m/100,m%100)).Days;
                if(offset< -1||offset>=(j==1?3:4))continue;
                string name=j==1?L("Ramazan Bayramı","Eid al-Fitr"):L("Kurban Bayramı","Eid al-Adha");
                name+=offset<0?L(" arifesi"," eve"):L(" · "+(offset+1)+". gün"," · Day "+(offset+1));
                items.Add(new Occasion(name,"moon",(offset<0?half:L("Dinî bayram · Tatil","Religious holiday"))+(d.Year>=2028?L(" · Ön takvim"," · Provisional"):""),mint));
            }
        }
        if(d.Year==2026){
            string name=k==115?L("Miraç Kandili","Isra and Mi’raj"):k==202?L("Berat Kandili","Mid-Sha’ban"):k==219?L("Ramazan başlangıcı","Start of Ramadan"):k==316?L("Kadir Gecesi","Night of Power"):k==625?L("Aşure Günü","Ashura"):k==824?L("Mevlid Kandili","Mawlid"):k==1210?L("Regaib Kandili","Raghaib"):null;
            if(name!=null)items.Add(new Occasion(name,"moon",L("Dinî gün","Religious observance"),mint));
        }
        return items;
    }
    public int Illustration(DateTime day){
        int k=day.Month*100+day.Day;
        if(Icon=="moon")return Text.Contains("Kurban")||Text.Contains("Adha")?5:4;
        if(Icon=="city")return 0;
        if(Icon=="tower")return k==909?15:2;
        if(Icon=="arrows")return 3;
        if(Icon=="balloon")return 6;
        if(k==1110)return 7;
        if(k==318)return 8;
        if(k==826||k==519)return 9;
        if(Icon=="flag")return 1;
        if(Icon=="spark")return 12;
        if(Icon=="flower")return 13;
        if(Icon=="book")return 14;
        return k==1210?11:10;
    }
}
partial class Island {
    static BitmapSource scenes,portrait;
    static BitmapSource ReadScene(string name,int size){
        using(var stream=typeof(Island).Assembly.GetManifestResourceStream(name)){
            var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
            image.DecodePixelWidth=size;image.StreamSource=stream;image.EndInit();image.Freeze();return image;
        }
    }
    static Brush EventInk(Occasion e){
        if(C.Theme==4)return B(e.Color=="#E9AC48"?"#92580E":e.Color=="#DE4B68"?"#AE2644":"#245588");
        return B(e.Color=="#E9AC48"?"#FFD690":e.Color=="#DE4B68"?"#FF9CAF":e.Color=="#29AE9D"?"#7EEAD1":e.Color=="#AD82DD"?"#DDB7FF":"#A7CDFF");
    }
    // Tint the date edge only. Preserve the subject and its colors on the right.
    static Grid Scene(Occasion e,DateTime day,double width,double height){
        var scene=new Grid{Width=width,Height=height};
        var picture=Illustration(e,day,width,height);
        scene.Children.Add(picture);
        var c=ColorOf(e.Color);
        var shade=Color.FromRgb((byte)(c.R*.23),(byte)(c.G*.23),(byte)(c.B*.27));
        var fade=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
        fade.GradientStops.Add(new GradientStop(shade,0));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(214,shade.R,shade.G,shade.B),.25));
        fade.GradientStops.Add(new GradientStop(Color.FromArgb(0,shade.R,shade.G,shade.B),.68));
        scene.Children.Add(new Border{CornerRadius=new CornerRadius(9),Background=fade});
        return scene;
    }
    static Border Illustration(Occasion e,DateTime d,double w,double h){
        if(d.Month==12&&d.Day==3&&e.Icon=="heart"){
            var illustration=new Canvas{Width=104,Height=56};
            Action<string,string> layer=delegate(string points,string color){
                illustration.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(points),Fill=B(color)});
            };
            layer("M0 39Q28 18 59 36T104 31V47Q104 56 95 56H9Q0 56 0 47Z","#449FA9");
            layer("M0 44Q26 36 47 45T104 43V47Q104 56 95 56H9Q0 56 0 47Z","#226B81");
            layer("M77 7A5 5 0 1 0 77 17A5 5 0 1 0 77 7Z","#FFD782");
            layer("M61 14Q77 24 93 14L94 18 81 25 81 31 90 45 84 47 77 35 70 47 64 45 73 31 73 25 60 18Z","#EAFFF7");
            layer("M54 4L56 9 61 11 56 13 54 18 52 13 47 11 52 9Z M94 3L95 6 98 7 95 8 94 11 93 8 90 7 93 6Z","#FFF3BD");
            return new Border{Width=w,Height=h,CornerRadius=new CornerRadius(9),Child=new Viewbox{Child=illustration,Stretch=Stretch.Fill},
                Background=new LinearGradientBrush(ColorOf("#12436D"),ColorOf("#5CCDB9"),30)};
        }
        if(scenes==null)scenes=ReadScene("Calendar.png",896);
        int i=e.Illustration(d),x=scenes.PixelWidth/4,y=scenes.PixelHeight/4;
        var art=new CroppedBitmap(scenes,new Int32Rect(i%4*x+3,i/4*y+3,x-6,y-6));art.Freeze();
        var b=new Border{Width=w,Height=h,CornerRadius=new CornerRadius(9),Background=new ImageBrush(art){Stretch=Stretch.UniformToFill}};
        if(i==0&&d.Day==27||i==7){
            if(portrait==null)portrait=ReadScene("Ataturk.jpg",180);
            var photo=new Border{Width=h*.84,Height=h,CornerRadius=new CornerRadius(0,9,9,0),OpacityMask=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0),GradientStops={new GradientStop(Colors.Transparent,0),new GradientStop(Colors.Black,.32)}},HorizontalAlignment=HorizontalAlignment.Right,
                Background=new ImageBrush(portrait){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Top}};
            b.Child=photo;
        }
        return b;
    }
    DateTime selectedDay=DateTime.Today;
    internal void CalendarTest(DateTime d){if(!Core.Testing)return;selectedDay=month=d;Open(2,true);}
    void Pick(DateTime d){month=selectedDay=d.Date;Rebuild(false);}
    UIElement CalendarPage(){
        var tasks=C.Tasks.Where(t=>t.CalendarUtc>0).ToLookup(t=>t.LocalTime.Date);
        var head=T(month.ToString("MMMM yyyy",Core.Culture),19,1,true);head.Width=260;
        var add=Glyph("\uE710",L("Seçili güne hatırlatma ekle","Add a reminder for this date"),delegate{EditReminder(selectedDay);},34,31);
        add.Background=mist;
        var nav=Row(Space(7),head,add,Space(9),Btn(L("Bugün","Today"),L("Bugün","Today"),delegate{Pick(DateTime.Today);},80,31,true),Space(13),
            Glyph("\uE76B",L("Önceki ay","Previous month"),delegate{if(month.Year>2)Pick(new DateTime(month.Year,month.Month,1).AddMonths(-1));},38),
            Glyph("\uE76C",L("Sonraki ay","Next month"),delegate{if(month.Year<9998)Pick(new DateTime(month.Year,month.Month,1).AddMonths(1));},38));
        var grid=new UniformGrid{Columns=7,Rows=7,Width=511,Height=285};
        var first=new DateTime(month.Year,month.Month,1);
        var origin=first.AddDays(-(((int)first.DayOfWeek+6)%7));
        var weekend=B(C.Theme==4?"#8D4323":"#FFC6A1");
        for(int i=-7;i<42;i++){
            DateTime d=origin.AddDays(i);
            bool end=(i+7)%7>=5;
            if(i<0){
                var day=T(d.ToString("ddd",Core.Culture),12,.82,true);day.HorizontalAlignment=HorizontalAlignment.Center;
                if(end)day.Foreground=weekend;
                grid.Children.Add(day);continue;
            }
            var entries=Occasion.On(d);
            var stack=new Grid{Width=67,Height=36};
            var number=T(d.Day.ToString(),14,1,d==DateTime.Today||entries.Count>0);
            number.HorizontalAlignment=HorizontalAlignment.Center;
            if(end)number.Foreground=weekend;
            stack.Children.Add(number);
            var back=new Border{Width=67,Height=36,CornerRadius=new CornerRadius(10),Background=end?B("#1ACB896B"):mist,Child=stack};
            if(entries.Count>0){
                var e=entries[0];
                back.Background=B("#FF182137");
                stack.Children.Insert(0,Scene(e,d,64,33));
                number.HorizontalAlignment=HorizontalAlignment.Left;number.Foreground=Brushes.White;
                number.Margin=new Thickness(7,0,0,0);
                if(entries.Count>1)stack.Children.Add(new Border{Width=4,Height=4,Background=B(entries[1].Color),CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,5,3),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right});
            }
            if(tasks.Contains(d)){
                stack.Children.Add(new Border{Width=13,Height=3,CornerRadius=new CornerRadius(2),
                    Background=entries.Count>0?Brushes.White:accent,Margin=new Thickness(entries.Count>0?8:0,0,0,3),
                    HorizontalAlignment=entries.Count>0?HorizontalAlignment.Left:HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom});
            }
            if(d==DateTime.Today){if(entries.Count==0)number.Foreground=accent;back.BorderBrush=accent;back.BorderThickness=new Thickness(1);}
            if(d==selectedDay){back.BorderBrush=entries.Count>0?EventInk(entries[0]):ink;back.BorderThickness=new Thickness(1.4);}
            stack.Width=64;stack.Height=33;
            var btn=Btn(back,d.ToString("D",Core.Culture)+string.Concat(entries.Select(e=>"\n"+e.Text)),delegate{Pick(d);},70,39);
            btn.ToolTip=btn.ToolTip+"\n"+L("Sağ tık · Hatırlatma ekle","Right-click · Add reminder");
            if(Core.Testing&&d==selectedDay)testDay=btn;
            btn.MouseRightButtonUp+=delegate(object sender,System.Windows.Input.MouseButtonEventArgs args){
                args.Handled=true;EditReminder(d);
            };
            if(d.Month!=month.Month)btn.Opacity=.35;
            grid.Children.Add(btn);
        }
        var chosen=Occasion.On(selectedDay);
        var info=Col();info.VerticalAlignment=VerticalAlignment.Top;
        bool hasTasks=tasks.Contains(selectedDay);
        if(chosen.Count==0){
            bool off=selectedDay.DayOfWeek==DayOfWeek.Saturday||selectedDay.DayOfWeek==DayOfWeek.Sunday;
            var label=T(selectedDay.ToString("d MMMM dddd",Core.Culture)+(off?L("  ·  Hafta sonu","  ·  Weekend"):""),14,1,true);
            label.Margin=new Thickness(6,3,0,5);info.Children.Add(label);
        }else foreach(var e in chosen){
            bool pair=chosen.Count>1||hasTasks;
            var name=T(e.Text,pair?13:16,1,true);name.Width=pair?366:295;
            if(!pair)name.TextWrapping=TextWrapping.Wrap;
            var tag=T(selectedDay.ToString("d MMMM",Core.Culture)+"  ·  "+e.Category+(e.Year>0?"  ·  "+e.Year:""),pair?11:12,1,true);
            tag.Width=name.Width;tag.Foreground=EventInk(e);
            var item=Row(Illustration(e,selectedDay,pair?84:163,pair?39:80),Space(14),Col(tag,Space(1,pair?1:5),name));
            item.Margin=new Thickness(0,pair?2:5,0,2);item.ToolTip=e.Text;
            info.Children.Add(item);
        }
        foreach(var t in tasks[selectedDay].OrderBy(t=>t.LocalTime)){
            var when=T(t.LocalTime.ToString("HH:mm"),13,1,true);when.Foreground=accent;when.Width=53;
            var text=T(t.Text,13,t.Done?.58:1,true);text.Width=331;
            var row=Row(G(t.Done?"\uE73E":"\uE916",15),Space(12),when,text,G("\uE70F",13));
            var link=Btn(row,L("Hatırlatmayı düzenle","Edit reminder"),delegate{EditReminder(selectedDay,t);},468,39,true);
            link.Margin=new Thickness(0,3,0,0);info.Children.Add(link);
        }
        if(chosen.Count==0&&!hasTasks){
            var next=Enumerable.Range(1,365).Select(n=>selectedDay.AddDays(n)).FirstOrDefault(d=>Occasion.On(d).Count>0);
            if(next!=default(DateTime)){
                var e=Occasion.On(next)[0];
                var title=T(e.Text,13,1,true);title.Width=334;
                var upcoming=T(L("Yaklaşan","Coming up")+"  ·  "+next.ToString("d MMMM",Core.Culture),11,.96,true);
                upcoming.Foreground=EventInk(e);
                var preview=Row(Illustration(e,next,88,48),Space(13),Col(upcoming,Space(1,3),title),G("\uE76C",12));
                info.Children.Add(Btn(preview,e.Text,delegate{Pick(next);},469,59));
            }
        }
        var footer=Tile(ScrollHeight(info,92),511,105,16);
        if(chosen.Count>0){
            var tint=ColorOf(chosen[0].Color);
            footer.Background=new LinearGradientBrush(Color.FromArgb(68,tint.R,tint.G,tint.B),ColorOf(C.Theme==4?"#100C2852":"#0DFFFFFF"),0);
        }
        nav.HorizontalAlignment=HorizontalAlignment.Center;
        return Col(nav,grid,Space(1,2),footer);
    }
}
}
