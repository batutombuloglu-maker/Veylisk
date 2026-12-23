using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Windows.Storage.Streams;
using Windows.ApplicationModel.DataTransfer;
using ClipboardAPI=Windows.ApplicationModel.DataTransfer.Clipboard;

namespace Liquid {
static class ClipPolicy {
    // Ignore copies during a vault session even when Windows attributes them to WebView2.
    static DateTime vaultStart=DateTime.MaxValue;
    static readonly Queue<Tuple<DateTime,DateTime>> protectedTimes=new Queue<Tuple<DateTime,DateTime>>();
    internal static void Vault(bool open){
        if(open){if(vaultStart==DateTime.MaxValue)vaultStart=DateTime.UtcNow.AddSeconds(-1);return;}
        if(vaultStart==DateTime.MaxValue)return;
        if(protectedTimes.Count>=64)protectedTimes.Dequeue();
        protectedTimes.Enqueue(Tuple.Create(vaultStart,DateTime.UtcNow.AddSeconds(2)));
        vaultStart=DateTime.MaxValue;
    }
    internal static bool Protected(DateTime stamp){
        return stamp>=vaultStart||protectedTimes.Any(x=>stamp>=x.Item1&&stamp<=x.Item2);
    }
    static readonly string[] blocked={"bitwarden","1password","keepass","lastpass","dashlane","protonpass","nordpass","roboform","enpass","keeper","password","parola","şifre","vault","confidential","excludeclipboardcontentfrommonitorprocessing","canincludeinclipboardhistory","canuploadtocloudclipboard","clipboardviewerignore","concealed","sensitive","protonagprotonpass","safeincloud","passbolt","passwordsafe","sticky password","nortonpasswordmanager","kaspersky","strongbox"};
    internal static bool Allow(string source,IEnumerable<string> formats){
        return !new[]{source}.Concat(formats).Any(s=>{
            string clean=new string((s??"").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            return blocked.Any(clean.Contains);
        });
    }
    internal static string Key(string id){
        using(var h=System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(id))).Replace("-","");
    }
    internal static bool Keep(DateTime stamp,DateTime now,int hours,bool pin){
        return pin||stamp.AddHours(hours)>now;
    }
    internal static string FileName {get{return Path.Combine(Core.Dir,"clipboard-pins.txt");}}
    internal static HashSet<string> Pins(){
        try{
            var f=new FileInfo(FileName);
            if(f.Exists&&f.Length<4096)return new HashSet<string>(File.ReadLines(FileName).Where(x=>x.Length==64&&x.All(Uri.IsHexDigit)).Take(25));
        }catch{}
        return new HashSet<string>();
    }
}
partial class Island {
    DateTime clipExpiry=DateTime.MaxValue;
    async Task<BitmapSource> Thumbnail(ClipboardHistoryItem item){
        var source=await Music.Wait(item.Content.GetBitmapAsync());
        using(var input=await Music.Wait(source.OpenReadAsync())){
            if(input.Size==0||input.Size>4194304)return null;
            using(var reader=new DataReader(input.GetInputStreamAt(0))){
                uint n=await Music.Wait(reader.LoadAsync((uint)input.Size));
                byte[] data=new byte[n];reader.ReadBytes(data);
                return await Task.Run(()=>DecodePreview(data));
            }
        }
    }
    internal static BitmapSource DecodePreview(byte[] data){
        using(var stream=new MemoryStream(data)){
            var frame=BitmapFrame.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            if((long)frame.PixelWidth*frame.PixelHeight>16000000)return null;
            stream.Position=0;
            var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
            if(frame.PixelWidth>=frame.PixelHeight)image.DecodePixelWidth=88;else image.DecodePixelHeight=88;
            image.StreamSource=stream;image.EndInit();image.Freeze();return (BitmapSource)image;
        }
    }
    void ClipRow(ClipboardHistoryItem item,string key,HashSet<string> pins,string label,BitmapSource image,bool bitmap){
        bool pin=pins.Contains(key);
        var copy=Btn(L("Kopyala","Copy"),L("Panoya kopyala","Copy to clipboard"),delegate{
            if(item==null)return;
            try{
                if(ClipboardAPI.SetHistoryItemAsContent(item)==SetHistoryItemAsContentStatus.Success){Collapse();return;}
            }catch{}
            Notice(L("Kopyalanamadı","Copy failed"));
        },82,36,true);
        var star=Glyph(pin?"\uE77A":"\uE718",pin?L("Sabitlemeyi kaldır","Unpin"):L("Sabitle","Pin"),delegate{
            try{
                if(!pins.Remove(key))pins.Add(key);
                File.WriteAllLines(ClipPolicy.FileName,pins);Fetch(false);
            }catch{Notice(L("Kaydedilemedi","Save failed"));}
        },36,36);
        if(pin)star.Background=B("#6045BEB3");
        var title=T(label,13,1,true);title.Width=224;
        var time=T((item==null?DateTime.Now:item.Timestamp.LocalDateTime).ToString("dd MMM  HH:mm",Core.Culture)+(pin?L("  ·  Sabit","  ·  Pinned"):""),11,.76);time.Width=224;
        var icon=new Border{Width=46,Height=38,Child=image==null?(UIElement)G(bitmap?"\uE91B":"\uE8C8",18):new Image{Source=image}};
        var line=Row(icon,Space(8),Col(title,time),Space(12),copy,Space(6),star);
        line.Margin=new Thickness(2,6,2,6);details.Children.Add(line);
    }
    async Task History(int v){
        clipExpiry=DateTime.MaxValue;
        int hours=C.ClipboardHours==1?1:C.ClipboardHours==168?168:24;
        Line("\uE823",L("Otomatik temizleme","Auto clear"),L("Veylisk’te sabitlenmeyenler","Unpinned in Veylisk"),hours==168?L("7 gün","7 days"):hours+L(" saat"," hours"),delegate{
            C.ClipboardHours=hours==1?24:hours==24?168:1;Core.Save();Fetch(false);
        });
        if(!Core.Testing&&!ClipboardAPI.IsHistoryEnabled()){
            Notice(L("Geçmiş kapalı","History off"));
            Note(L("Metin ve görseller için Windows pano geçmişini aç.","Enable Windows clipboard history for text and images."));
            NativeHistory();WindowsLink(L("Pano ayarları","Clipboard settings"),"ms-settings:clipboard");return;
        }
        var pins=ClipPolicy.Pins();
        if(Core.Testing){
            Notice(L("Örnek öğeler","Sample items"));pins.Add("sample");
            ClipRow(null,"sample",pins,"Veylisk  ·  0.16",null,false);
            var sample=Path.Combine(Core.Dir,"weather.png");
            ClipRow(null,"picture",pins,L("Görsel","Image"),File.Exists(sample)?DecodePreview(File.ReadAllBytes(sample)):null,true);
        }else{
            Activate();
            var history=await Music.Wait(ClipboardAPI.GetHistoryItemsAsync());
            if(!Current(v))return;
            if(history.Status!=ClipboardHistoryItemsResultStatus.Success){NativeHistory();Notice("Windows");return;}
            int count=0,images=0;
            var items=history.Items.Take(25).Where(x=>!string.IsNullOrEmpty(x.Id)).ToArray();
            pins.IntersectWith(items.Select(x=>ClipPolicy.Key(x.Id)));
            foreach(var item in items.OrderByDescending(x=>pins.Contains(ClipPolicy.Key(x.Id)))){
                if(!Current(v))return;
                try{
                    string key=ClipPolicy.Key(item.Id);
                    bool pin=pins.Contains(key);
                    DateTime stamp=item.Timestamp.UtcDateTime;
                    if(ClipPolicy.Protected(stamp)||!ClipPolicy.Keep(stamp,DateTime.UtcNow,hours,pin))continue;
                    var view=item.Content;
                    if(!ClipPolicy.Allow(view.Properties.ApplicationName,view.AvailableFormats.Concat(view.Properties.Keys)))continue;
                    bool bitmap=view.Contains(StandardDataFormats.Bitmap);
                    BitmapSource image=null;
                    string label=L("Görsel","Image");
                    if(bitmap){
                        if(images++<4)try{image=await Thumbnail(item);}catch{}
                    }else if(view.Contains(StandardDataFormats.Text)){
                        var value=await Music.Wait(view.GetTextAsync());
                        if(string.IsNullOrWhiteSpace(value))continue;
                        label=new string(value.Take(70).Select(c=>char.IsControl(c)?' ':c).ToArray());
                    }else continue;
                    if(!Current(v))return;
                    if(!pin&&stamp.AddHours(hours)<clipExpiry)clipExpiry=stamp.AddHours(hours);
                    ClipRow(item,key,pins,label,image,bitmap);count++;
                }catch{}
            }
            if(!Current(v))return;
            Notice(count+L(" öğe"," items"));
        }
        Note(L("Sabitler Windows geçmişinde kaldığı sürece görünür. Temizleme yalnızca bu listeyi etkiler.","Pins last while Windows retains the item. Auto clear applies only to this list."));
        NativeHistory();
    }
}
}
