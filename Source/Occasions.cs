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
    static Border Illustration(Occasion e,DateTime d,double w,double h){
        if(scenes==null)scenes=ReadScene("Calendar.png",768);
        int i=e.Illustration(d),x=scenes.PixelWidth/4,y=scenes.PixelHeight/4;
        var art=new CroppedBitmap(scenes,new Int32Rect(i%4*x+3,i/4*y+3,x-6,y-6));art.Freeze();
        var b=new Border{Width=w,Height=h,CornerRadius=new CornerRadius(9),Background=new ImageBrush(art){Stretch=Stretch.UniformToFill}};
        if(i==0&&d.Day==27||i==7){
            if(portrait==null)portrait=ReadScene("Ataturk.jpg",180);
            var photo=new Border{Width=h*.65,Height=h,CornerRadius=new CornerRadius(8),HorizontalAlignment=HorizontalAlignment.Right,
                Background=new ImageBrush(portrait){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Top}};
            b.Child=photo;
        }
        return b;
    }
    DateTime selectedDay=DateTime.Today;
    internal void CalendarTest(DateTime d){if(!Core.Testing)return;selectedDay=month=d;Open(2,true);}
    void Pick(DateTime d){month=selectedDay=d.Date;Rebuild(false);}
    UIElement CalendarPage(){
        var head=T(month.ToString("MMMM yyyy",Core.Culture),19,1,true);head.Width=305;
        var nav=Row(Space(7),head,Btn(L("Bugün","Today"),L("Bugün","Today"),delegate{Pick(DateTime.Today);},80,31,true),Space(13),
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
                var art=Illustration(e,d,64,33);
                if(d!=selectedDay)art.Opacity=.74;
                stack.Children.Insert(0,art);
                stack.Children.Insert(1,new Border{CornerRadius=new CornerRadius(9),Background=new LinearGradientBrush(ColorOf("#FB091428"),ColorOf("#00091428"),0),Width=64,Height=33});
                number.HorizontalAlignment=HorizontalAlignment.Left;number.Foreground=Brushes.White;
                number.Margin=new Thickness(7,0,0,0);
                if(entries.Count>1)stack.Children.Add(new Border{Width=4,Height=4,Background=B(entries[1].Color),CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,5,3),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right});
            }
            if(d==DateTime.Today){if(entries.Count==0)number.Foreground=accent;back.BorderBrush=accent;back.BorderThickness=new Thickness(1);}
            if(d==selectedDay){back.BorderBrush=ink;back.BorderThickness=new Thickness(1.4);}
            stack.Width=64;stack.Height=33;
            var btn=Btn(back,d.ToString("D",Core.Culture)+string.Concat(entries.Select(e=>"\n"+e.Text)),delegate{Pick(d);},70,39);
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
            var name=T(e.Text,chosen.Count>1?13:15,1,true);name.Width=342;name.TextWrapping=TextWrapping.Wrap;
            var tag=T(selectedDay.ToString("d MMMM",Core.Culture)+"  ·  "+e.Category+(e.Year>0?"  ·  "+e.Year:""),11,.82);tag.Width=342;
            var item=Row(Illustration(e,selectedDay,chosen.Count>1?68:115,chosen.Count>1?39:80),Space(13),Col(name,tag));
            item.Margin=new Thickness(0,2,0,4);info.Children.Add(item);
        }
        var footer=Tile(ScrollHeight(info,92),511,105,16);
        nav.HorizontalAlignment=HorizontalAlignment.Center;
        return Col(nav,grid,Space(1,2),footer);
    }
}
}
