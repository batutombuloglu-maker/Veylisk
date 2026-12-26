using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Liquid {
// A 160 x 80 drawing scales to both the small date tile and the detail card.
// The left third is quiet so day numbers stay legible at any display scale.
sealed class Postcard {
    const string cream="#FFF4DA",gold="#FFCB66",rose="#FF6474",ink="#14213D",white="#FFFCF6";
    static readonly Dictionary<string,DrawingBrush> cache=new Dictionary<string,DrawingBrush>();
    DrawingContext g;
    internal static DrawingBrush For(Occasion e,DateTime day){
        int k=day.Month*100+day.Day;
        string id=e.Icon+(e.Year>0||e.Icon=="heart"||e.Icon=="spark"||e.Icon=="book"||e.Icon=="sun"||e.Icon=="flower"?k.ToString():"");
        DrawingBrush brush;
        if(cache.TryGetValue(id,out brush))return brush;
        var scene=new DrawingGroup();
        using(var dc=scene.Open()){
            dc.PushClip(new RectangleGeometry(new Rect(0,0,160,80)));
            new Postcard{g=dc}.Draw(id);
            dc.Pop();
        }
        scene.Freeze();
        brush=new DrawingBrush(scene){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,160,80),Stretch=Stretch.Fill};
        brush.Freeze();cache[id]=brush;return brush;
    }
    static Color C(string hex){return (Color)ColorConverter.ConvertFromString(hex);}
    static SolidColorBrush B(string hex){return new SolidColorBrush(C(hex));}
    void Sky(string a,string b){
        g.DrawRectangle(new LinearGradientBrush(C(a),C(b),62),null,new Rect(0,0,160,80));
    }
    void Fill(string c,string path){g.DrawGeometry(B(c),null,Geometry.Parse(path));}
    void Box(string c,double x,double y,double w,double h){g.DrawRectangle(B(c),null,new Rect(x,y,w,h));}
    void Dot(string c,double x,double y,double r){g.DrawEllipse(B(c),null,new Point(x,y),r,r);}
    void Line(string c,double w,double x,double y,double u,double v){
        g.DrawLine(new Pen(B(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},new Point(x,y),new Point(u,v));
    }
    void Spark(double x,double y,double r,string c=cream){
        g.PushTransform(new TranslateTransform(x,y));
        g.PushTransform(new ScaleTransform(r,r));
        Fill(c,"M0 -1 L.22 -.22 1 0 .22 .22 0 1 -.22 .22 -1 0 -.22 -.22Z");g.Pop();g.Pop();
    }
    void Lights(){
        Spark(19,26,4);Spark(54,14,3);Spark(144,18,5);Spark(70,33,2);
        for(int i=0;i<15;i++)Dot("#AFFFFAF0",(i*41+8)%158,(i*13+5)%49,1);
    }
    void Moon(double x,double y,double r){
        var a=new EllipseGeometry(new Point(x,y),r,r);
        var b=new EllipseGeometry(new Point(x+r*.39,y-r*.22),r*.85,r*.85);
        g.DrawGeometry(B(cream),null,new CombinedGeometry(GeometryCombineMode.Exclude,a,b));
    }
    void Hills(){
        Fill("#524773","M0,46 Q30,25 78,56 L125,36 160,48 V80 H0Z");
        Fill("#292D56","M0,55 L45,40 105,67 160,42 V80 H0Z");
        Fill(ink,"M0,69 Q70,52 109,68 L160,55 V80 H0Z");
    }
    void Sea(){
        Box("#155078",0,57,160,24);
        for(int i=0;i<16;i++)Line(i%3==0?gold:"#6DD8D8",1.5,7+i*31%143,60+i*7%19,18+i*31%143,60+i*7%19);
    }
    void Flag(double x,double y,double scale){
        g.PushTransform(new TranslateTransform(x,y));g.PushTransform(new ScaleTransform(scale,scale));
        Line(cream,2,0,0,0,58);Dot(gold,0,0,2);
        Fill("#E61D45","M1,1 C25,-8 32,13 59,3 V39 C35,49 22,28 1,37Z");
        Moon(22,18,12);
        Fill(white,"M38 12 L40 18 47 18 41 22 43 29 38 25 32 29 34 22 29 18 36 18Z");
        g.Pop();g.Pop();
    }
    void City(){
        for(int i=0;i<17;i++){
            int top=39+(i*47)%22;
            Box(ink,i*10,top,11,42);
            for(int j=0;j<3;j++)Box(gold,i*10+3,top+4+j*7,3,3);
        }
    }
    void Temple(int x){
        Box(ink,x-6,62,83,12);Box(gold,x-2,59,75,4);Box("#974D43",x,31,71,28);
        for(int i=0;i<8;i++)Box(cream,x+2+i*9,31,4,28);
        Box(gold,x-3,25,77,6);Box(cream,x-4,21,79,5);
    }
    void Ship(){
        Fill(ink,"M53 44 L148 40 135 57 68 57Z");Box(cream,72,34,56,9);
        Box(ink,92,16,9,19);Box(rose,92,19,9,6);
        Line(ink,2,119,15,119,40);Fill(rose,"M119 13 L139 19 119 23Z");
        for(int i=0;i<6;i++)Dot(ink,78+8*i,38,1.8);
        Sea();
    }
    void Draw(string id){
        switch(id){
        case "spark101":
            Sky("#0D1E52","#794F9C");Lights();City();
            for(int j=0;j<3;j++)for(int i=0;i<12;i++){
                double a=i*Math.PI/6+j,x=38+j*39,y=j==2?28:20,r=j==2?24:13;
                Line(j==1?rose:gold,2,x+5*Math.Cos(a),y+5*Math.Sin(a),x+r*Math.Cos(a),y+r*Math.Sin(a));
                Dot(cream,x+r*1.2*Math.Cos(a),y+r*1.2*Math.Sin(a),1);
            }break;
        case "flower308":
            Sky("#49265F","#DE6F99");Lights();
            Fill("#73DEBB","M108 80 Q110 48 154 46 Q149 75 108 80 M103 80 Q77 77 61 50 Q95 48 103 80");
            for(int i=0;i<8;i++){
                g.PushTransform(new RotateTransform(i*45,107,36));
                g.DrawEllipse(B(i%2==0?"#FFAACB":"#F684AD"),null,new Point(107,19),10,15);g.Pop();
            }Dot(gold,107,36,13);Dot(cream,107,36,6);break;
        case "flag312":
            Sky("#6C1D3D","#F97954");
            for(int i=0;i<5;i++)Line("#AAFFE0AD",1.3,0,32+i*7,160,14+i*7);
            Dot(cream,91,53,9);Dot(cream,125,42,9);
            Fill(cream,"M96 54 V17 L131 9 V43 H126 V21 L101 27 V54Z");
            Flag(33,17,.63);break;
        case "flag318":
            Sky("#562D52","#FEA262");Dot(gold,101,37,28);Sea();
            Fill(ink,"M78 64 L82 18 H142 L146 64 H128 L125 32 H99 L96 64Z");Box("#EA6A55",77,15,70,5);Flag(46,30,.5);break;
        case "balloon423":
            Sky("#207798","#93E2E4");Lights();
            for(int i=0;i<3;i++){
                int x=74+29*i,y=i==1?22:36;
                Line(cream,1.5,x,y,104,81);
                g.DrawEllipse(B(i==0?gold:i==1?"#FC365E":"#A577EB"),null,new Point(x,y),15,18);
                Dot(white,x-6,y-7,3);
            }Moon(102,21,8);Spark(110,21,3);break;
        case "sun501":
            Sky("#6C283D","#FF8843");Dot(gold,108,39,32);City();
            Fill(cream,"M81 41 Q81 18 100 16 L103 35 107 34 105 10 H116 L113 35 118 34 121 16 Q138 21 139 41 L147 45 V50 H73 V45Z");break;
        case "flag519":
            Sky("#493970","#F57C65");Dot(gold,69,33,24);
            g.PushTransform(new TranslateTransform(-45,0));Ship();g.Pop();Box("#155078",115,57,45,23);break;
        case "tower529":
            Sky("#722E40","#FFB74E");Dot(cream,115,35,24);Hills();
            for(int i=0;i<5;i++){int x=i*34;Box("#BF7650",x,46,28,37);for(int j=0;j<3;j++)Box(gold,x+2+j*10,40,6,8);Box(ink,x+10,52,6,13);}
            Flag(91,8,.86);break;
        case "flag715":
            Sky("#221B51","#B94660");Lights();Sea();
            for(int i=0;i<2;i++){int x=44+87*i;Box(cream,x,23,5,42);Dot(rose,x+2,21,3);}
            Fill(cream,"M0 48 Q23 44 45 22 Q87 68 134 22 L160 42 V46 L134 27 Q87 72 45 27 Q23 48 0 51Z");
            Box("#FF4860",0,51,160,5);Moon(93,16,11);Spark(105,15,4);break;
        case "arrows826":
            Sky("#653C49","#F2B554");Dot(cream,110,39,30);Hills();
            for(int i=-1;i<=1;i+=2){
                g.PushTransform(new RotateTransform(i*38,109,41));
                Line(ink,4,109,15,109,71);Fill(ink,"M109 3 L98 25 109 20 120 25Z M109 62 L99 55 99 67 109 76 119 67 119 55Z");g.Pop();
            }break;
        case "flag826":
            Sky("#273654","#FF8462");Dot(gold,80,42,25);Hills();Flag(98,13,.93);break;
        case "flag830":
            Sky("#681633","#EE5159");Lights();Flag(52,14,.89);Hills();break;
        case "tower909":
            Sky("#22689C","#7AD9C8");Dot(gold,106,29,23);Sea();
            Fill(cream,"M79 71 V58 H88 V50 H95 V28 H90 L103 16 108 3 113 16 126 28 H121 V50 H128 V58 H137 V71Z");
            Dot(ink,108,31,9);Dot(cream,108,31,7);Line(ink,2,108,31,108,26);Line(ink,2,108,31,112,33);
            Box("#995846",91,54,34,3);Box("#995846",84,63,48,3);break;
        case "tower1006":
            Sky("#15507B","#EE9E79");Dot(gold,105,35,25);City();Sea();
            Box(cream,98,37,23,28);Fill(ink,"M91 36 L110 7 129 36Z");Box("#BA7448",92,36,35,5);
            for(int i=0;i<3;i++)Box(ink,101+i*7,43,3,9);break;
        case "city1013":
            Sky("#4F4073","#FC9964");Dot(gold,113,36,24);Hills();Temple(68);Flag(45,16,.52);break;
        case "flag1028":
            Sky("#232843","#BC405D");Lights();City();Flag(86,12,.96);break;
        case "flag1029":
            Sky("#630F32","#F43D51");Lights();Moon(95,36,29);
            Fill(cream,"M130 18 L135 30 149 31 138 40 141 54 130 46 118 54 122 40 111 31 125 30Z");
            Fill("#990D2D","M0 65 Q49 43 94 65 T160 62 V80 H0Z");break;
        case "flower1110":
            Sky("#111827","#666D7D");Dot("#94A1B2",72,38,34);Temple(24);
            Line(rose,3,0,73,160,73);break;
        case "book1124":
            Sky("#17474A","#34958C");Lights();
            Fill(cream,"M66 25 Q89 20 105 33 Q127 19 146 24 V62 Q129 58 105 70 Q84 59 66 62Z");
            Line("#A26C4A",2,105,33,105,68);
            for(int i=0;i<3;i++){Line("#AF8462",2,75,34+i*8,97,39+i*8);Line("#AF8462",2,113,39+i*8,136,34+i*8);}
            Line(gold,6,125,43,146,12);break;
        case "heart1203":
            Sky("#10436B","#35AA9C");Lights();
            g.DrawEllipse(null,new Pen(B("#72E7D5"),3),new Point(108,38),32,32);
            Dot(gold,108,21,7);
            Fill(white,"M81 25 Q108 36 135 25 L136 31 114 39 114 45 125 61 118 64 108 50 98 64 91 61 102 45 102 39 80 31Z");break;
        case "heart1210":
            Sky("#153078","#639ECA");Lights();
            Fill("#7CD7DF","M115 42 Q112 14 81 9 Q79 37 101 51Z");
            Fill(cream,"M62 57 L86 45 Q77 32 64 24 Q96 23 108 41 Q120 39 125 24 Q134 17 142 25 L152 26 140 31 Q128 65 94 58 L72 70 77 59Z");
            Dot(ink,134,26,2);break;
        case "heart1220":
            Sky("#39214E","#B6658D");Lights();
            Fill("#FF8A94","M106 52 Q61 27 86 13 Q96 7 106 20 Q117 7 128 14 Q150 29 106 52Z");
            Fill(gold,"M47 54 L72 39 94 51 Q101 57 89 56 L78 53 104 67 93 75Z");
            Fill(cream,"M165 54 L140 39 118 51 Q111 57 123 56 L134 53 108 67 119 75Z");break;
        case "city1227":
            Sky("#273B68","#FAAE67");Dot(gold,67,34,24);Hills();City();
            Box(cream,38,42,57,27);Fill("#AE4137","M30 43 L65 24 102 43Z");
            for(int i=0;i<5;i++)Box(ink,43+i*10,49,5,13);Flag(65,6,.42);break;
        default: Festival(id);break;
        }
    }
    void Festival(string id){
        bool sweet=id.StartsWith("fitr"),feast=id.StartsWith("adha");
        string[] nights={"night115","night202","night219","night316","night625","night824","night1210"};
        int phase=sweet||feast?id[id.Length-1]-'0':Array.IndexOf(nights,id);
        string[] tones={"#6755A2","#229185","#4D8FB9","#A05A8D","#C9754F","#41867E","#6345A8"};
        Sky(feast?"#472E53":sweet?"#163861":"#182A52",tones[(phase+(feast?2:0))%7]);Lights();
        Moon(55,20,12);Spark(68,18,4);
        if(sweet&&phase>0){
            for(int i=0;i<phase;i++){
                int x=106-(phase-1)*11+i*22;
                g.PushTransform(new RotateTransform((i-1)*22,x,42));
                Fill(cream,"M"+(x-9)+" 36 l-10 -6 v23 l10 -6Z M"+(x+9)+" 36 l10 -6 v23 l-10 -6Z");
                Dot(i==0?rose:i==1?gold:"#48E1BC",x,42,12);Dot(white,x-3,38,3);g.Pop();
            }
        }else if(feast&&phase>0){
            Hills();
            for(int i=0;i<phase;i++)Spark(26+14*i,46+i%2*8,5,gold);
            Dot(cream,108,42,29);
            Dot(gold,87,32,13);Dot(gold,129,32,13);Dot("#875242",88,33,7);Dot("#875242",128,33,7);
            g.DrawEllipse(B(ink),null,new Point(108,47),15,20);
            for(int i=0;i<4;i++)Dot(cream,96+8*i,27,7);
            Dot(cream,102,44,2);Dot(cream,114,44,2);Line("#F7BA93",3,106,54,110,54);
        }else if(id=="night625"){
            Fill(cream,"M71 37 H146 Q138 68 109 68 Q78 66 71 37Z");Box(gold,72,36,74,6);
            for(int i=0;i<8;i++)Dot(i%2==0?rose:gold,84+7*i,32-i%3*4,5);
        }else if(id=="night824"){
            for(int i=0;i<6;i++){
                g.PushTransform(new RotateTransform(i*60,106,40));Dot(rose,106,25,14);g.Pop();
            }Dot("#B12A56",106,40,16);Moon(106,40,10);
        }else if(id=="night115"){
            Hills();Moon(106,36,25);Spark(120,30,11,gold);Spark(134,21,4);Spark(88,10,3);
        }else if(id=="night316"){
            Fill(gold,"M65 37 Q88 32 106 45 Q127 31 148 37 V60 L106 71 65 60Z");
            Fill(cream,"M68 31 Q90 29 106 41 Q123 30 145 31 V54 Q124 54 106 65 Q85 54 68 54Z");
            Line("#BC7B37",2,106,41,106,63);Spark(106,21,13,gold);
        }else if(id=="night1210"){
            City();Moon(105,27,19);Spark(116,28,6);
            for(int i=0;i<4;i++){int x=52+i*29;Line(cream,1,x,0,x,12);Dot(gold,x,12,4);}
        }else if(id=="night202"){
            Hills();Fill(cream,"M81 71 V38 Q81 27 110 10 Q139 27 139 38 V71Z");
            Fill("#305A74","M88 71 V40 Q88 32 110 18 Q132 32 132 40 V71Z");
            Spark(110,44,15,gold);Spark(110,44,8);Line(gold,4,79,70,142,70);
        }else if(sweet){
            Line(gold,2,109,0,109,21);
            Fill(ink,"M109 10 L131 29 123 61 109 72 95 61 87 29Z");
            Fill(gold,"M93 30 H125 L119 58 H99Z");Box(cream,104,31,10,26);Line(gold,3,89,26,129,26);
        }else{
            if(feast){Hills();Moon(91,24,18);Spark(112,22,5);}
            else{Dot(gold,105,29,19);City();}
            Fill("#152143","M73 70 V47 Q74 33 100 22 Q126 33 127 47 V70Z");
            for(int i=0;i<3;i++)Box(gold,87+11*i,47,5,12);
            for(int i=0;i<2;i++){int x=69+65*i;Box(ink,x,25,7,49);Box(gold,x-2,36,11,3);Line(ink,3,x+3,24,x+3,12);}
        }
    }
}
}
