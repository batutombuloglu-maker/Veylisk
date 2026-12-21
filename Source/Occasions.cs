using System;
using System.Linq;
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
    public static UIElement Draw(string icon,Brush brush,double size){
        string path;
        switch(icon){
            case "tower":path="M12 0L18 8H6Z M5 9H19V12H5Z M7 13H17V23H14V18H10V23H7Z M1 17H5V23H1ZM19 15H23V23H19Z";break;
            case "city":path="M1 7L12 2L23 7V9H1Z M3 10H6V19H3ZM8 10H11V19H8ZM13 10H16V19H13ZM18 10H21V19H18ZM1 20H23V23H1Z";break;
            case "heart":path="M12 22L3 13C-4 5 6 -2 12 6C18 -2 28 5 21 13Z";break;
            case "moon":path="M15 2A10 10 0 1 0 22 16A9 9 0 0 1 15 2ZM19 4L20 7L23 8L20 9L19 12L18 9L15 8L18 7Z";break;
            case "book":path="M1 3Q6 1 11 5V22Q6 18 1 20ZM13 5Q18 1 23 3V20Q18 18 13 22Z";break;
            case "arrows":path="F1 M1 1L9 3L7 5L23 21L21 23L5 7L3 9Z M23 1L21 9L19 7L3 23L1 21L17 5L15 3Z";break;
            case "flag":path="M2 1H4V23H2Z M5 2C11 -2 16 7 23 3V15C16 19 11 10 5 14Z";break;
            case "balloon":path="M12 1C0 1 2 14 11 17L9 19H11V24H13V19H15L13 17C22 14 24 1 12 1Z";break;
            case "flower":path="F1 M12 20C-1 12 1 5 7 8C5 -2 19 -2 17 8C24 5 25 13 12 20Z M11 16H13V24H11Z";break;
            default:path="M12 0L15 8L24 12L15 15L12 24L9 15L0 12L9 8Z";break;
        }
        return new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Fill=brush,Width=size,Height=size,Stretch=Stretch.Uniform};
    }
}
partial class Island {
    DateTime selectedDay=DateTime.Today;
    internal void CalendarTest(DateTime d){if(!Core.Testing)return;selectedDay=month=d;Open(2,true);}
    void Pick(DateTime d){month=selectedDay=d.Date;Rebuild(false);}
    UIElement CalendarPage(){
        var head=T(month.ToString("MMMM yyyy",Core.Culture),19,1,true);head.Width=261;
        var nav=Row(Space(7),head,Btn(L("Bugün","Today"),L("Bugün","Today"),delegate{Pick(DateTime.Today);},80,31,true),Space(13),
            Glyph("\uE76B",L("Önceki ay","Previous month"),delegate{if(month.Year>2)Pick(new DateTime(month.Year,month.Month,1).AddMonths(-1));},38),
            Glyph("\uE76C",L("Sonraki ay","Next month"),delegate{if(month.Year<9998)Pick(new DateTime(month.Year,month.Month,1).AddMonths(1));},38));
        var grid=new UniformGrid{Columns=7,Rows=7,Width=464,Height=250};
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
            var stack=new Grid{Width=60,Height=30};
            var number=T(d.Day.ToString(),14,1,d==DateTime.Today||entries.Count>0);
            number.HorizontalAlignment=HorizontalAlignment.Center;
            if(end)number.Foreground=weekend;
            stack.Children.Add(number);
            var back=new Border{Width=60,Height=30,CornerRadius=new CornerRadius(10),Background=end?B("#1ACB896B"):mist,Child=stack};
            if(entries.Count>0){
                var e=entries[0];
                back.Background=new LinearGradientBrush(ColorOf("#66"+e.Color.Substring(1)),ColorOf("#21"+e.Color.Substring(1)),35);
                var mark=(FrameworkElement)Occasion.Draw(e.Icon,B(C.Theme==4?"#603632":e.Color),13);
                mark.HorizontalAlignment=HorizontalAlignment.Right;mark.Margin=new Thickness(0,0,6,0);stack.Children.Add(mark);
                number.Margin=new Thickness(0,0,14,0);
                if(entries.Count>1)stack.Children.Add(new Border{Width=4,Height=4,Background=B(entries[1].Color),CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,5,3),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right});
            }
            if(d==DateTime.Today){number.Foreground=accent;back.BorderBrush=accent;back.BorderThickness=new Thickness(1);}
            if(d==selectedDay){back.BorderBrush=ink;back.BorderThickness=new Thickness(1.4);}
            stack.Width=56;stack.Height=26;
            var btn=Btn(back,d.ToString("D",Core.Culture)+string.Concat(entries.Select(e=>"\n"+e.Text)),delegate{Pick(d);},63,33);
            if(d.Month!=month.Month)btn.Opacity=.35;
            grid.Children.Add(btn);
        }
        var chosen=Occasion.On(selectedDay);
        var info=Col();info.VerticalAlignment=VerticalAlignment.Top;
        if(chosen.Count==0){
            bool off=selectedDay.DayOfWeek==DayOfWeek.Saturday||selectedDay.DayOfWeek==DayOfWeek.Sunday;
            var next=Enumerable.Range(1,365).Select(n=>selectedDay.AddDays(n)).FirstOrDefault(d=>Occasion.On(d).Count>0);
            var label=T(selectedDay.ToString("d MMMM dddd",Core.Culture)+(off?L("  ·  Hafta sonu","  ·  Weekend"):""),14,1,true);
            info.Children.Add(label);
            if(next!=default(DateTime)){
                var upcoming=T(next.ToString("d MMM",Core.Culture)+"   ·   "+Occasion.On(next)[0].Text,13,.85);
                upcoming.Width=394;info.Children.Add(Btn(Row(upcoming,G("\uE76C",11)),upcoming.Text,delegate{Pick(next);},421,32));
            }
        }else foreach(var e in chosen){
            var name=T(e.Text,13,1,true);name.Width=375;
            var tag=T(selectedDay.ToString("d MMMM",Core.Culture)+"  ·  "+e.Category+(e.Year>0?"  ·  "+e.Year:""),11,.82);tag.Width=377;
            var item=Row(Occasion.Draw(e.Icon,B(C.Theme==4?"#803B34":e.Color),21),Space(13),Col(name,tag));
            item.Margin=new Thickness(0,2,0,4);info.Children.Add(item);
        }
        var footer=Tile(ScrollHeight(info,74),464,88,16);
        return Col(nav,grid,Space(1,2),footer);
    }
}
}
