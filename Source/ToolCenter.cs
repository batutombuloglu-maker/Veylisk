using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Automation;
using System.Threading.Tasks;
using System.Linq;
using System.Globalization;
using Microsoft.Win32;
namespace Liquid {
sealed partial class Center:Surface {
    static Center instance;
    int version,page;
    StackPanel cards;
    string selection="";
    string[] names={L("Hızlı araçlar","Quick tools"),L("Güvenlik","Security"),L("Oyun","Gaming"),L("Telefon","Phone"),L("Günlük rapor","Daily report")};
    string[] icons={"\uE90F","\uEA18","\uE7FC","\uE8EA","\uE9D9"};
    internal static void Open(int page,string selected=""){
        if(AlertHub.Locked||Core.Quitting)return;
        if(instance==null)instance=new Center();
        instance.selection=selected;instance.Navigate(page);
        instance.Show();instance.Activate();
    }
    internal static void LockScreen(){
        if(instance!=null)instance.Close();
        if(RegionReader.Current!=null)RegionReader.Current.Close();
    }
    internal Center():base(L("Araç merkezi","Tools hub"),false){
        Radius=30;Density=252;var a=Core.Area;
        double w=Math.Min(746,a.Width-24),h=Math.Min(560,a.Height-30);
        Place(a.Left+(a.Width-w)/2,a.Top+(a.Height-h)/2,w,h);
        Closed+=delegate{version++;selection="";if(instance==this)instance=null;};
    }
    static UIElement Gap(double x=1,double y=10){return Island.Space(x,y);}
    static TextBlock Label(string s,double width,double size=14,bool bold=false,double opacity=1){
        var t=T(s,size,opacity,bold);t.Width=width;return t;
    }
    static Button ActionButton(string s,Action action,double width=136,bool primary=false){
        var b=Btn(T(s,13,1,true),s,action,width,36,true);
        if(primary)b.Background=B("#534AC2B1");return b;
    }
    static TextBlock Detail(string s,double width=430){
        var t=Label(s,width,13,false,.8);t.TextWrapping=TextWrapping.Wrap;t.LineHeight=19;return t;
    }
    void Card(string glyph,string title,params UIElement[] elements){
        var icon=G(glyph,17);icon.Foreground=accent;
        var stack=Col(Row(icon,Gap(10,1),T(title,15,1,true)));
        foreach(var e in elements){stack.Children.Add(Gap(1,9));stack.Children.Add(e);}
        var box=Tile(stack,477);box.Padding=new Thickness(17,11,15,11);cards.Children.Add(box);
    }
    void Settings(){Close();Core.OpenSettings();Core.Pref.Select(9);}
    internal void Navigate(int index){
        version++;page=index;Body.Children.Clear();
        var nav=Col(T("  Veylisk",23,1,true),Gap(1,23));nav.VerticalAlignment=VerticalAlignment.Top;
        for(int i=0;i<names.Length;i++){
            int k=i;var icon=G(icons[i],17);if(page==k)icon.Foreground=accent;
            var b=Btn(Row(icon,Gap(11,1),Label(names[i],114,14,k==page)),names[i],delegate{Navigate(k);},174,44,k==page);
            if(k==page)b.Background=B("#4543ACAC");
            nav.Children.Add(b);nav.Children.Add(Gap(1,5));
        }
        nav.Children.Add(Gap(1,115));
        nav.Children.Add(ActionButton(L("Araç ayarları","Tool settings"),Settings,174));
        var head=Row(Label(names[page],411,21,true),Glyph("\uE72C",L("Yenile","Refresh"),delegate{Navigate(page);}),Glyph("\uE8BB",L("Kapat","Close"),Close));
        cards=Col();cards.VerticalAlignment=VerticalAlignment.Top;
        var pane=Scroll(cards);pane.Width=506;pane.Height=466;
        var content=Row(nav,Gap(19,1),Col(head,Gap(1,11),pane));
        Body.Children.Add(new Viewbox{Child=content,Margin=new Thickness(20),StretchDirection=StretchDirection.DownOnly});
        if(page==0)Tools();else selection="";
        if(page==1)Security();
        if(page==2)Gaming();
        if(page==3)Mobile();
        if(page==4)Report();
    }
    internal static async void Selection(){
        if(AlertHub.Locked||Core.Testing||Core.Top.ActivePanel!=null&&Core.Top.ActivePanel.Vault)return;
        var h=Shell.GetForegroundWindow();
        string text=await Task.Run(delegate{
            try{
                var el=AutomationElement.FocusedElement;object obj;
                if(el==null||el.Current.IsPassword||!el.TryGetCurrentPattern(TextPattern.Pattern,out obj))return "";
                var ranges=((TextPattern)obj).GetSelection();
                return ranges.Length==1?ranges[0].GetText(1000):"";
            }catch{return "";}
        });
        if(!Core.Quitting&&C.Extras.Translate&&h==Shell.GetForegroundWindow())Open(0,text);
    }
    void Tools(){
        var expr=Field("",286);expr.MaxLength=180;
        var result=Detail(L("Örnek   (48 + 12) × 1,2","Try   (48 + 12) × 1.2"));
        Action calculate=delegate{
            decimal answer;
            result.Text=Arithmetic.Try(expr.Text,out answer)?"=  "+answer.ToString("G15",Core.Culture):L("İşlemi kontrol et.","Check the expression.");
        };
        expr.KeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter)calculate();};
        Card("\uE8EF",L("Hesap makinesi","Calculator"),Row(expr,Gap(9,1),ActionButton(L("Hesapla","Calculate"),calculate,142,true)),result);
        var status=Detail(L("OCR seçilen alanı yerel olarak okur. Kaydı Windows aracıyla sen başlatırsın.","OCR reads a region locally. Choose the recording area and press Start in Windows."));
        Card("\uE722",L("Ekran araçları","Screen tools"),Row(ActionButton(L("Yazıyı kopyala","Copy screen text"),delegate{Capture(status);},213,true),Gap(9,1),
            ActionButton(L("Ekran kaydı","Record screen"),async delegate{
                if(Core.Testing)return;Close();await Task.Delay(250);
                if(!Core.Quitting&&!AlertHub.Locked)Shell.Keys(91,16,82);
            },214)),status);
        var field=Field(selection,436);field.MaxLength=1000;field.Height=46;field.TextWrapping=TextWrapping.Wrap;field.VerticalContentAlignment=VerticalAlignment.Top;
        var hint=Detail(L("Metni yapıştır veya Ctrl + Shift + Y’yi ayarlardan aç. Dil seçimi metni Google Çeviri’ye gönderir. Özel veri girme.","Paste text or enable Ctrl + Shift + Y. Selecting a language sends this text to Google Translate in your browser. Avoid private data."));
        Action<string> translate=delegate(string target){
            string text=field.Text.Trim();
            if(text.Length==0||Core.Testing)return;
            string url="https://translate.google.com/?sl=auto&tl="+target+"&text="+Uri.EscapeDataString(text)+"&op=translate";
            if(url.Length>2000){hint.Text=L("Daha kısa bir metin seç.","Choose a shorter passage.");return;}
            Shell.Run(url);field.Clear();selection="";
        };
        Card("\uE8C1",L("Seçimi çevir","Translate selection"),field,hint,Row(ActionButton("Türkçe",()=>translate("tr")),Gap(10,1),ActionButton("English",()=>translate("en")),Gap(10,1),ActionButton("Deutsch",()=>translate("de"))));
        if(selection.Length!=0)Dispatcher.BeginInvoke(new Action(delegate{field.BringIntoView();field.Focus();}));
        selection="";
        Converter();
    }
    void Converter(){
        var amount=Field("1",115);amount.MaxLength=28;
        var from=new ComboBox{Width=104,Height=34};var to=new ComboBox{Width=104,Height=34};
        var text=Detail("");int kind=0;
        Action conversion=delegate{
            if(from.SelectedIndex<0||to.SelectedIndex<0)return;
            decimal input;
            if(!Arithmetic.Try(amount.Text,out input)){text.Text=L("Sayı gir.","Enter a value.");return;}
            var answer=Units.Convert(input,kind,from.SelectedIndex,to.SelectedIndex);
            text.Text=answer.HasValue?answer.Value.ToString("G10",Core.Culture)+" "+to.SelectedItem+(kind==3?"    ·    ECB   "+Units.Date:""):L("Güncel kuru al.","Fetch rates first.");
        };
        Action<int> change=delegate(int k){
            kind=k;from.ItemsSource=to.ItemsSource=Units.Names[k];from.SelectedIndex=0;to.SelectedIndex=1;conversion();
        };
        from.SelectionChanged+=delegate{conversion();};to.SelectionChanged+=delegate{conversion();};amount.TextChanged+=delegate{conversion();};
        var row=Row();
        string[] labels={L("Uzunluk","Length"),L("Kütle","Mass"),L("Sıcaklık","Temperature"),L("Döviz","Currency")};
        for(int i=0;i<4;i++){int k=i;row.Children.Add(ActionButton(labels[k],delegate{change(k);},105));row.Children.Add(Gap(5,1));}
        change(0);
        var request=ActionButton(L("ECB kurlarını al","Fetch ECB rates"),async delegate{
            if(Core.Testing)return;change(3);text.Text=L("Alınıyor…","Fetching…");
            if(await Units.Fetch())conversion();else text.Text=L("Kur alınamadı.","Rates unavailable.");
        },160);
        Card("\uE8AB",L("Birim ve döviz","Units and currency"),row,Row(amount,Gap(12,1),from,Glyph("\uE8AB",L("Ters çevir","Swap"),delegate{int old=from.SelectedIndex;from.SelectedIndex=to.SelectedIndex;to.SelectedIndex=old;},60),to),text,request);
    }
    async void Capture(TextBlock hint){
        if(Core.Testing||RegionReader.Current!=null)return;
        int token=version;Hide();string output=null;bool empty=false;
        try{
            await Task.Delay(250);
            if(token!=version||AlertHub.Locked)return;
            var overlay=new RegionReader();var bounds=await overlay.Choose();
            if(!bounds.IsEmpty&&token==version&&!AlertHub.Locked){
                await Task.Delay(160);
                if(token!=version||AlertHub.Locked)return;
                output=await Task.Run(()=>RegionReader.Read(bounds));empty=string.IsNullOrWhiteSpace(output);
                if(!empty&&token==version&&!AlertHub.Locked)Clipboard.SetText(output);
            }
            hint.Text=output==null?L("İptal edildi.","Cancelled."):empty?L("Yazı bulunamadı.","No text found."):L("Metin panoya kopyalandı.","Copied to the clipboard.");
        }catch{hint.Text=L("Okunamadı. Dil paketini ve pano erişimini kontrol et.","Could not copy. Check the OCR language pack and clipboard access.");}
        finally{if(token==version&&!Core.Quitting&&!AlertHub.Locked){Show();Activate();}}
    }
}
}
