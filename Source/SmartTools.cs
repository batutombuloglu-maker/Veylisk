using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
using Drawing=System.Drawing;
namespace Liquid {
sealed class Arithmetic {
    string input;
    int pos;
    internal static bool Try(string text,out decimal value){
        value=0;if(string.IsNullOrWhiteSpace(text)||text.Length>180)return false;
        try{
            var a=new Arithmetic{input=text.Replace('×','*').Replace('÷','/').Replace(',','.').Replace('−','-')};
            decimal n=a.Sum();if(a.Next()!='\0'||a.pos!=text.Length)return false;value=n;return true;
        }catch{return false;}
    }
    char Next(){while(pos<input.Length&&char.IsWhiteSpace(input[pos]))pos++;return pos<input.Length?input[pos]:'\0';}
    decimal Sum(){
        decimal n=Product();
        while(Next()=='+'||Next()=='-'){char c=input[pos++];decimal other=Product();n=c=='+'?n+other:n-other;}
        return n;
    }
    decimal Product(){
        decimal n=Atom();
        while(Next()=='*'||Next()=='/'){char c=input[pos++];decimal other=Atom();n=c=='*'?n*other:n/other;}
        return n;
    }
    decimal Atom(){
        decimal n;char c=Next();
        if(c=='-'||c=='+'){pos++;return c=='-'?-Atom():Atom();}
        if(c=='('){pos++;n=Sum();if(Next()!=')')throw new FormatException();pos++;}
        else{
            int start=pos;while(pos<input.Length&&(char.IsDigit(input[pos])||input[pos]=='.'))pos++;
            n=decimal.Parse(input.Substring(start,pos-start),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
        }
        if(Next()=='%'){n/=100;pos++;}return n;
    }
}
static class Units {
    internal static string[][] Names={
        new[]{"m","km","cm","mm","in","ft","mi"},new[]{"kg","g","mg","lb","oz"},new[]{"°C","°F","K"},
        new[]{"EUR","TRY","USD","GBP","CHF","JPY","CNY","CAD","AUD","SEK","PLN"}};
    static decimal[][] factors={new[]{1m,1000m,.01m,.001m,.0254m,.3048m,1609.344m},new[]{1m,.001m,.000001m,.45359237m,.028349523125m}};
    static Dictionary<string,decimal> rates;
    internal static string Date;
    internal static decimal? Convert(decimal v,int k,int a,int b){
        try{
            if(k==3)return v/rates[Names[k][a]]*rates[Names[k][b]];
            if(k<2)return v*factors[k][a]/factors[k][b];
            decimal c=a==0?v:a==1?(v-32)*5/9:v-273.15m;
            return b==0?c:b==1?c*9/5+32:c+273.15m;
        }catch{return null;}
    }
    internal static Dictionary<string,decimal> Parse(Stream stream,out string date){
        var values=new Dictionary<string,decimal>{{"EUR",1m}};date=null;
        using(var xml=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=100000})){
            while(xml.Read())if(xml.NodeType==XmlNodeType.Element&&xml.LocalName=="Cube"){
                var day=xml.GetAttribute("time");var currency=xml.GetAttribute("currency");decimal rate;
                if(day!=null)date=DateTime.ParseExact(day,"yyyy-MM-dd",CultureInfo.InvariantCulture).ToString("yyyy-MM-dd");
                if(currency!=null&&decimal.TryParse(xml.GetAttribute("rate"),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out rate)&&rate>0)values[currency]=rate;
            }
        }
        if(date==null||!values.ContainsKey("TRY"))throw new InvalidDataException();return values;
    }
    static bool busy;
    internal static async Task<bool> Fetch(){
        if(busy)return false;busy=true;
        try{
            string day=null;
            rates=await Task.Run(delegate{
                ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
                var req=(HttpWebRequest)WebRequest.Create("https://www.ecb.europa.eu/stats/eurofxref/eurofxref-daily.xml");
                req.AllowAutoRedirect=false;req.Timeout=req.ReadWriteTimeout=9000;
                using(var response=req.GetResponse())using(var s=response.GetResponseStream())return Parse(s,out day);
            });
            Date=day;return true;
        }catch{return false;}finally{busy=false;}
    }
}
sealed class RegionReader:Window {
    internal static RegionReader Current;
    TaskCompletionSource<Drawing.Rectangle> ready=new TaskCompletionSource<Drawing.Rectangle>();
    Drawing.Rectangle selected;
    Point start;
    internal Task<Drawing.Rectangle> Choose(){
        var a=Core.Bounds;Left=a.Left;Top=a.Top;Width=a.Width;Height=a.Height;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;Topmost=true;AllowsTransparency=true;ShowInTaskbar=false;
        Cursor=Cursors.Cross;Background=Surface.B("#44080F22");
        var panel=new Canvas();
        var hint=new TextBlock{Text=Core.L("Alan seç  ·  İptal için Esc","Select a region  ·  Esc to cancel"),Foreground=Brushes.White,
            Background=Surface.B("#101A2D"),Padding=new Thickness(14,8,14,8),FontSize=15};
        panel.Children.Add(hint);Canvas.SetTop(hint,20);Canvas.SetLeft(hint,20);var marker=new Border{BorderThickness=new Thickness(2),BorderBrush=Surface.B("#69F1D3"),Background=Surface.B("#3051D6CD")};
        panel.Children.Add(marker);Content=panel;
        MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){hint.Visibility=Visibility.Hidden;start=e.GetPosition(this);CaptureMouse();};
        MouseMove+=delegate(object o,MouseEventArgs e){
            if(!IsMouseCaptured)return;var r=new Rect(start,e.GetPosition(this));Canvas.SetLeft(marker,r.Left);Canvas.SetTop(marker,r.Top);marker.Width=r.Width;marker.Height=r.Height;
        };
        MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
            if(!IsMouseCaptured)return;
            var r=new Rect(PointToScreen(start),PointToScreen(e.GetPosition(this)));ReleaseMouseCapture();
            if(r.Width>=8&&r.Height>=8)selected=Drawing.Rectangle.Intersect(Core.Monitor.Bounds,new Drawing.Rectangle((int)r.X,(int)r.Y,(int)r.Width,(int)r.Height));
            Close();
        };
        KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape)Close();};
        MouseRightButtonDown+=delegate{Close();};
        Deactivated+=delegate{if(Current==this&&IsVisible)Close();};
        Closed+=delegate{Current=null;ready.TrySetResult(selected);};Current=this;
        Show();Activate();return ready.Task;
    }
    internal static async Task<string> Read(Drawing.Rectangle r){
        if(r.Width<1||r.Height<1||r.Width>OcrEngine.MaxImageDimension||r.Height>OcrEngine.MaxImageDimension||(long)r.Width*r.Height>12000000)throw new ArgumentException();
        using(var bmp=new Drawing.Bitmap(r.Width,r.Height,Drawing.Imaging.PixelFormat.Format32bppArgb)){
            using(var g=Drawing.Graphics.FromImage(bmp))g.CopyFromScreen(r.Location,Drawing.Point.Empty,r.Size);
            return await Recognize(bmp);
        }
    }
    internal static async Task<string> Recognize(Drawing.Bitmap bmp){
        var engine=OcrEngine.TryCreateFromUserProfileLanguages();
        if(engine==null)throw new InvalidOperationException();
        using(var image=new SoftwareBitmap(BitmapPixelFormat.Bgra8,bmp.Width,bmp.Height,BitmapAlphaMode.Ignore))
        using(var writer=new DataWriter()){
            var data=bmp.LockBits(new Drawing.Rectangle(0,0,bmp.Width,bmp.Height),Drawing.Imaging.ImageLockMode.ReadOnly,Drawing.Imaging.PixelFormat.Format32bppArgb);
            try{
                var bytes=new byte[data.Stride*bmp.Height];Marshal.Copy(data.Scan0,bytes,0,bytes.Length);
                writer.WriteBytes(bytes);image.CopyFromBuffer(writer.DetachBuffer());
            }finally{bmp.UnlockBits(data);}
            var result=await Music.Wait(engine.RecognizeAsync(image));return result.Text;
        }
    }
}
}
