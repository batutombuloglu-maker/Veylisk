using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
namespace Liquid {
partial class Preferences:Surface {
    int section;
    StackPanel list;
    ScrollViewer current;
    public Preferences():base("Settings",false){
        var a=Core.Area;
        double w=Math.Min(744,a.Width-22),h=Math.Min(541,a.Height-26);
        Place(a.Left+(a.Width-w)/2,a.Top+(a.Height-h)/2,w,h);
        Density=246;Radius=28;Select(0);
    }
    internal void DisplayChanged(){Paint();Select(section);}
    public void Select(int page){
        section=page;Body.Children.Clear();
        var pageNames=new[]{L("Görünüm","Appearance"),L("Kapsül","Capsule"),L("Görev çubuğu","Taskbar"),L("Ses ve medya","Audio & media"),L("Widget’lar","Widgets"),L("Sistem","System"),L("Gizlilik","Privacy"),L("Üst çubuk","Top bar"),L("Güncellemeler","Updates")};
        string[] glyphs={"\uE790","\uE91B","\uE737","\uE8D6","\uECA5","\uE770","\uE72E","\uECAA","\uE895"};
        var nav=Col();nav.VerticalAlignment=VerticalAlignment.Top;
        for(int i=0;i<pageNames.Length;i++){
            int k=i;var name=T(pageNames[k],14,i==section?1:.8,true);name.Width=121;
            var icon=G(glyphs[i],16);if(i==section)icon.Foreground=accent;
            var b=Btn(Row(icon,Island.Space(12),name),pageNames[k],delegate{Select(k);},179,35,i==section);
            b.Margin=new Thickness(0,2,0,2);nav.Children.Add(b);
        }
        var rail=Col(nav,Island.Space(1,17),Btn(L("Uygulamadan çık","Exit Veylisk"),"Ctrl + Shift + F11",delegate{Core.Quit();},179,38,true));
        rail.VerticalAlignment=VerticalAlignment.Top;
        var logo=T("Veylisk",20,1,true);logo.Width=165;
        var heading=T(pageNames[section],20,1,true);heading.Width=435;
        var brand=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0 4 H5 L10 13 L16 1 H21 L11 20 H9Z M6 1 H13 L9.5 7Z"),Fill=accent,Width=21,Height=21,Stretch=Stretch.Uniform};
        var head=Row(brand,Island.Space(10),logo,Island.Space(14),heading,Glyph("\uE711",L("Kapat","Close"),Close));
        head.Background=Brushes.Transparent;head.MouseLeftButtonDown+=delegate{DragMove();};
        list=Col();list.VerticalAlignment=VerticalAlignment.Top;
        var scroller=Scroll(list);current=scroller;scroller.Height=412;scroller.Width=493;
        var layout=Col(head,Island.Space(1,20),Row(rail,Island.Space(22),scroller));
        Body.Children.Add(new Viewbox{Child=layout,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(19)});
        if(page==8)UpdatePage();
        if(page==7){
            Info(L("Bir simgeyi kaldırdığında o uygulamanın paneli de kapanır.","Removing an icon also closes its panel."));
            foreach(int index in new[]{0,1,2,4,3,-1})AppRow(index);
            Info(L("Google girişi engellenirse sağ tıkla ve tarayıcıda aç.","If Google blocks sign-in, right-click to open in your browser."));
        }
        if(page==0){
            var preview=ThemePreview();
            var wrap=new WrapPanel{Width=465};
            for(int i=0;i<Themes.Length;i++){
                int j=i;
                var swatch=new Border{Width=19,Height=19,CornerRadius=new CornerRadius(10),Background=B(i==10?C.Custom:Tints[i]),BorderBrush=B("#99FFFFFF"),BorderThickness=new Thickness(1)};
                var text=T(Themes[i],13,1,true);text.Width=94;
                var b=Btn(Row(swatch,Island.Space(9),text),Themes[i],delegate{
                    if(j==10){
                        using(var d=new System.Windows.Forms.ColorDialog{FullOpen=true}){
                            if(d.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
                            C.Custom="#"+d.Color.R.ToString("X2")+d.Color.G.ToString("X2")+d.Color.B.ToString("X2");
                        }
                    }
                    C.Extras.Wallpaper=false;C.Extras.AutoTheme=false;C.Theme=j;Changed();
                },146,43,true);b.Margin=new Thickness(4);if(i==C.Theme)b.Background=B("#605CA7E1");b.MouseEnter+=delegate{preview(j);};b.MouseLeave+=delegate{preview(Studio.Theme);};wrap.Children.Add(b);
            }
            list.Children.Add(wrap);
            Range(L("Cam opaklığı","Glass opacity"),60,255,C.Opacity,x=>C.Opacity=x);
            Choice(L("Cam motoru","Material"),new[]{L("Yumuşak","Smooth"),"Glass","Acrylic"},C.Blur,x=>C.Blur=x);
            StudioPage();
            Switch(L("Hareketi azalt","Reduce motion"),C.Reduced,x=>C.Reduced=x);
            Switch(L("Düşük RAM modu","Low RAM mode"),C.LowMemoryRendering,x=>C.LowMemoryRendering=x);
            Info(L("Veylisk’in arayüzünü işlemci çizer. Bellek kullanımı azalabilir, animasyonlarda işlemci yükü artabilir. En iyi sonucu yeniden açtığında alırsın.","Uses the CPU to draw Veylisk. This can save memory and increase CPU use during animations. Restart for the full effect."));
            Switch(L("OLED koruması","OLED care"),C.Oled,x=>C.Oled=x);
        }
        if(page==1){
            Choice(L("Konum","Placement"),new[]{L("Üst","Top"),L("Sol","Left"),L("Sağ","Right")},C.Anchor,x=>C.Anchor=x);
            Choice(L("Biçim","Shape"),new[]{"Island","Notch","Slim",L("Gizli","Hidden")},C.Mode,x=>C.Mode=x);
            Range(L("Genişlik","Width"),170,460,C.Width,x=>C.Width=x);
            Range(L("Yükseklik","Height"),30,64,C.Height,x=>C.Height=x);
            Range(L("Köşe yarıçapı","Corner radius"),4,40,C.Radius,x=>C.Radius=x);
            Range(L("Üst boşluk","Top gap"),0,60,C.Gap,x=>C.Gap=x);
            Switch(L("Kompakt görünümde pil","Battery in compact view"),!C.NoBattery,x=>C.NoBattery=!x);
            Switch(L("9 sn’de bir hava durumu","Rotate weather every 9s"),C.CompactWeather,x=>C.CompactWeather=x);
            if(StudyLink.Available)Switch(L("Procats bağlantısı","Procats link"),C.StudyLinkEnabled,x=>{
                C.StudyLinkEnabled=x;if(!x){C.StudyPage=false;StudyLink.Stop();}StudyLink.Check();
            });
            Switch(L("12 saat biçimi","12 hour clock"),C.Clock12,x=>C.Clock12=x);
            Choice(L("Tam ekran","Fullscreen"),new[]{L("Koru","Keep"),L("Gizle","Hide"),L("İnce panel","Strip")},C.Game,x=>C.Game=x);
        }
        if(page==2){
            Switch(L("Veylisk Dock göster","Show Veylisk Dock"),!C.NoDock,x=>C.NoDock=!x);
            Switch(L("Windows çubuğunun yerini al","Replace Windows taskbar"),C.Replace,x=>{C.Replace=x;if(x)C.NoDock=false;});
            Switch(L("Görev çubuğunu otomatik gizle","Auto-hide the dock"),C.AutoHide,x=>{C.AutoHide=x;if(x)C.NoDock=false;});
            Info(L("Fare ekran kenarına gelince çubuk pencerelerin üzerine kayar. Pencere boyutu değişmez.","Move to the screen edge to show the dock over your windows without resizing them."));
            Switch(L("Tam ekranda kenarda bekleyince göster","Reveal on edge dwell in fullscreen"),C.GameEdge,x=>C.GameEdge=x);
            Info(L("Oyunlarda fareyi kenarda kısa süre tut veya tek başına Win tuşuna bas.","Pause at the edge in games or tap the Windows key on its own."));
            Switch(L("Win tuşuyla Veylisk Başlat","Win opens Veylisk Start"),C.WinKey&&!C.Native,x=>{C.WinKey=x;if(x)C.Native=false;});
            Info(L("Dokunmatik yüzey ve Windows kısayolları","Touchpad and Windows shortcuts"));
            Switch(L("Arama · Win + S veya Q","Search · Win + S or Q"),C.PanelSearch,x=>C.PanelSearch=x);
            Switch(L("Bildirimler ve takvim · Win + N","Notifications and calendar · Win + N"),C.PanelAlerts,x=>C.PanelAlerts=x);
            Switch(L("Hızlı ayarlar · Win + A","Quick settings · Win + A"),C.PanelQuick,x=>C.PanelQuick=x);
            Switch(L("Görev görünümü · Win + Tab","Task view · Win + Tab"),C.PanelWindows,x=>C.PanelWindows=x);
            Info(L("Çubuk değişimi açıkken Windows hareketleri bu panellere yönlendirilir. Bildirimlerde Veylisk geçmişi gösterilir. Windows panelini kullanmak için ilgili seçeneği kapat.","While replacing the taskbar, Veylisk handles these gestures. Notifications show Veylisk history. Turn off any switch to use that Windows panel."));
            ActionRow(L("Pencereleri göster","Show windows"),delegate{DesktopPanels.Show(PanelKind.Windows,false);});
            Choice(L("Konum","Position"),new[]{L("Alt","Bottom"),L("Sol","Left"),L("Sağ","Right")},C.Side,x=>C.Side=x);
            Switch("Notch",C.Edge,x=>C.Edge=x);
            Range(L("Boşluk","Gap"),0,60,C.BarGap,x=>C.BarGap=x);
            Range(L("Simge büyütme %","Icon zoom %"),0,40,C.Zoom,x=>C.Zoom=x);
            Switch(L("Görev çubuğunda okunmamış sayısı","Unread badges on dock icons"),C.Extras.Badges,v=>C.Extras.Badges=v);
            Switch(L("Görev çubuğunda indirme durumu","Download progress on the dock"),C.Extras.Progress,v=>C.Extras.Progress=v);
            if(C.Extras.Progress)Info(L("Web panellerinde yüzde, İndirilenler uyarıları açıksa diğer tarayıcılarda dosya boyutu.","Web panels show percentages. Enable Downloads alerts for browser file sizes."));
            Switch(L("Canlı önizlemeler","Live previews"),!C.NoPreview,x=>C.NoPreview=!x);
            Switch(L("Windows Başlat menüsü","Native Start"),C.Native,x=>{C.Native=x;if(x)C.WinKey=false;});
            Info(L("Bölüm sırası ve görünürlük","Section order and visibility"));
            string[] titles={L("Başlat","Start"),L("Sabitlenenler","Pinned"),L("Açık pencereler","Running"),L("Müzik","Music"),L("Tepsi","Tray"),L("Ağ","Network"),L("Ses","Volume"),L("Pil","Battery"),L("Saat","Clock"),L("Bildirimler","Notifications"),L("Masaüstü","Desktop")};
            foreach(int id in C.Sections.ToArray()){
                int s=id,index=C.Sections.IndexOf(s);
                var text=T(titles[s],14,1,true);text.Width=244;
                var up=Glyph("\uE70E",L("Önce","Earlier"),delegate{C.Sections.Remove(s);C.Sections.Insert(index-1,s);Changed();});
                up.IsEnabled=index!=0;
                var down=Glyph("\uE70D",L("Sonra","Later"),delegate{C.Sections.Remove(s);C.Sections.Insert(index+1,s);Changed();});
                down.IsEnabled=index!=10;
                bool off=C.HiddenSections.Contains(s);
                var show=Btn(off?L("Gizli","Hidden"):L("Görünür","Visible"),titles[s],delegate{if(off)C.HiddenSections.Remove(s);else C.HiddenSections.Add(s);Changed();},90,32,true);
                list.Children.Add(Tile(Row(text,up,down,show),455,48));
            }
            ActionRow(L("Çubuğu geri getir","Restore taskbar"),delegate{Recovery.Disable();Changed();});
        }
        if(page==3){
            Switch(L("Windows medya oturumları","Windows media sessions"),C.Media,x=>C.Media=x);
            Switch(L("Canlı video önizlemesi","Live video preview"),C.LiveVideo,x=>C.LiveVideo=x);
            Info(L("Eşleşen oynatıcı görüntüsü yalnızca müzik paneli açıkken görünür. Tarayıcıda videonun yakınındaki içerikler de görünebilir.","Live previews appear only in Music. Nearby content in the player window may also be visible."));
            Switch(L("1 dk boşta kalınca belleği azalt","Reduce memory after 1 min idle"),C.IdleSavings,x=>C.IdleSavings=x);
            Switch(L("Web panellerini hızlı aç","Warm up web panels"),C.FastPanels,x=>{C.FastPanels=x;if(!x)ChatWindow.CancelWarm();});
            Switch(L("Üst panelde Spotify","Spotify in top panel"),C.SpotifyQuick,x=>C.SpotifyQuick=x);
            if(C.SpotifyQuick)Info(L("Spotify panelinden masaüstü uygulamasında ara. Yıldız, kutudaki aramayı veya bağlantıyı bu bilgisayarda saklar. Kaldırmak için yıldıza sağ tıkla.","Search the desktop app in the Spotify panel. The star saves one search or link locally. Right-click it to remove."));
            Switch(L("Mikrofon kısayolu  ·  Ctrl + Alt + M","Microphone  ·  Ctrl + Alt + M"),C.MicKey,x=>C.MicKey=x);
            Info(L("Dalga dekoratiftir. Yerel eşzamanlı şarkı sözleri için çalan parçanın LRC düğmesini kullan.","The wave is decorative. Use LRC on the current track to load synchronized lyrics."));
            ActionRow(L("Giriş ve çıkış cihazları","Input and output devices"),delegate{Shell.Run("ms-settings:sound");});
            ActionRow(L("Ses karıştırıcısı","Volume mixer"),delegate{Shell.Run("ms-settings:apps-volume");});
        }
        if(page==4){
            var note=Field(C.Note,449);note.MaxLength=1200;note.Height=66;note.AcceptsReturn=true;note.TextWrapping=TextWrapping.Wrap;
            note.TextChanged+=delegate{C.Note=note.Text;};note.LostFocus+=delegate{Core.Save();};
            Info(L("Hızlı not","Quick note"));list.Children.Add(note);
            ActionRow(L("Gizli widget’ları göster","Show hidden widgets"),delegate{foreach(var w in C.Widgets)w.Hidden=false;Changed();});
            Info(L("Sürükle, tekerlekle boyutlandır, sağ tıkla ve kilitle.","Drag to move, scroll to resize, right-click to lock."));
            var wpanel=new WrapPanel{Width=462};
            for(int i=0;i<Widget.Names.Length;i++){
                int j=i;var b=Btn("+  "+Widget.Label(j),Widget.Label(j),delegate{Core.Add(new WidgetData{Kind=j,X=Core.Area.Left+35+18*(Core.Widgets.Count%6),Y=Core.Area.Top+100+38*(Core.Widgets.Count%7)});},145,38,true);
                b.Margin=new Thickness(3);wpanel.Children.Add(b);
            }
            list.Children.Add(wpanel);
        }
        if(page==5){
            Choice(L("Dil","Language"),new[]{"English","Türkçe"},C.English?0:1,x=>C.English=x==0);
            Choice(L("Performans","Performance"),new[]{L("Ekonomik","Eco"),L("Dengeli","Balanced"),L("Kalite","Quality")},C.Quality,x=>C.Quality=x);
            Choice(L("Kaydırma hızı","Scroll speed"),new[]{L("Yavaş","Slow"),L("Normal","Normal"),L("Hızlı","Fast")},C.ScrollSpeed,x=>C.ScrollSpeed=x);
            var screens=System.Windows.Forms.Screen.AllScreens;
            Choice(L("Ekran","Display"),new[]{L("Ana","Primary")}.Concat(Enumerable.Range(1,screens.Length).Select(x=>x.ToString())).ToArray(),C.Screen,x=>Displays.Select(x));
            var m=Core.Monitor;
            Info(m.Bounds.Width+" × "+m.Bounds.Height+"   ·   "+Displays.Hz+" Hz   ·   "+L("Animasyon hedefi ","Animation target ")+Displays.MotionRate+" Hz");
            Info(L("Konum, boyut, görünüm, hareket ve görev çubuğu seçtiğin ekrana özel kaydedilir. Tek ekranda etkin olur.","Position, size, appearance, motion and dock settings follow the selected display. One display is active at a time."));
            bool early=!Core.Testing&&Login.Early(Core.Binary);
            bool enabled=early||(!Core.Testing&&Login.Enabled(Core.Binary));
            Switch(L("Windows ile başlat","Start with Windows"),enabled,x=>{
                if(Core.Testing)return;
                try{if(x)Login.Enable(Core.Binary);else Login.Disable(Core.Binary);}
                catch(Exception ex){Core.Error(ex);Core.Toast(L("Başlangıç değiştirilemedi","Startup setting could not be changed"));}
            });
            if(early)Info(L("Hızlı başlangıç açık. Yalnızca kendi oturumunda, yönetici izni olmadan çalışır.","Fast startup is on for your account, without elevation."));
            else if(enabled){
                Info(L("Başlangıç klasörü kullanılıyor. Windows açılışı geciktirebilir.","Using the Startup folder. Windows may delay launch."));
                ActionRow(L("Hızlı başlangıcı dene","Try fast startup"),delegate{
                    try{if(!Login.Enable(Core.Binary))Core.Toast(L("Windows standart başlangıcı kullanıyor","Windows is using standard startup"));}catch(Exception ex){Core.Error(ex);}
                    Select(5);
                });
            }
            ActionRow(L("Ayarları dışa aktar","Export settings"),delegate{
                var d=new SaveFileDialog{Filter="JSON|*.json",FileName="Veylisk.json"};
                if(d.ShowDialog()==true){Core.Save();var export=Core.Read(Core.Settings);
                    File.WriteAllText(d.FileName,new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(export));}
            });
            ActionRow(L("Ayarları içe aktar","Import settings"),delegate{
                var d=new OpenFileDialog{Filter="JSON|*.json"};
                if(d.ShowDialog()==true)try{var p=Core.Read(d.FileName);if(MessageBox.Show(L("Yalnızca güvendiğin dosyaları aç. Sabitlenmiş uygulamalar ve not değişecek.","Use trusted profiles only. Replace pins and note?"),"Veylisk",MessageBoxButton.OKCancel)==MessageBoxResult.OK){p.MicKey=C.MicKey;p.VaultRemember=C.VaultRemember;p.VaultEurope=C.VaultEurope;p.WatchDownloads=C.WatchDownloads;p.RainAlerts=false;p.Extras=C.Extras;p.PrivateAlerts=C.PrivateAlerts;Core.C=p;Displays.Connect(p);Changed();}}catch{MessageBox.Show(L("Geçersiz dosya","Invalid file"));}
            });
            ActionRow(L("Profil varsayılanlarına dön","Reset profile"),delegate{if(MessageBox.Show(L("Not, görev ve widget’lar da silinsin mi?","Remove note and widgets too?"),"Veylisk",MessageBoxButton.YesNo)==MessageBoxResult.Yes){Recovery.Restore();Core.C=new Config();Displays.Connect(C);Changed();}});
        }
        if(page==6){
            Switch(L("Bildirim gizliliği","Notification privacy"),C.PrivateAlerts,AlertHub.Privacy);
            Switch(L("İndirilenler klasörü uyarıları","Downloads folder alerts"),C.WatchDownloads,x=>C.WatchDownloads=x);
            if(C.RainAlerts||!string.IsNullOrEmpty(C.WeatherLocation))Switch(L("Yağmur uyarıları · 15 dakikada bir","Rain alerts · every 15 min"),C.RainAlerts,x=>C.RainAlerts=x);
            Info(L("Gizlilik açıkken mesajlar, dosya adları ve konum gizlenir. Geçmiş ekran kilidinde temizlenir. İndirilenler seçeneği, tarayıcının geçici dosyayı yeniden adlandırmasını izler.","Privacy hides messages, file names and location. History clears on lock. Downloads watches completed browser file renames."));
            Info("Veylisk    0.24.0   /   Windows x64");
            Info(L("Win tuşu ve etkin panel kısayolları Veylisk’i açar. Tuşlar kaydedilmez. Seçenekler Görev çubuğu bölümündedir.","The Win key and enabled panel shortcuts open Veylisk. Keys are not stored. Change these options under Taskbar."));
            Info(L("Pano yalnızca panel açıldığında okunur. Metinler ve görseller diske kopyalanmaz. Pil grafiği için son 24 saatin ölçümleri yerel olarak saklanır.","Clipboard access is limited to the open panel. No text or images are saved to disk. Power samples stay local for 24 hours."));
            Info(L("Ctrl + Alt + I    Ayarlar\nCtrl + Shift + F11    Geri yükle ve çık","Ctrl + Alt + I    Settings\nCtrl + Shift + F11    Restore and exit"));
            ActionRow(L("Yerel veri klasörünü aç","Open local data"),delegate{Shell.Run(Core.Dir);});
            ActionRow(L("Windows çubuğunu geri getir ve çık","Restore taskbar and exit"),Core.Quit);
        }
    }
    internal bool CheckLanguage(string language){
        if(!Core.Testing)return false;
        Select(5);
        foreach(var tile in list.Children.OfType<Border>()){
            var row=tile.Child as StackPanel;
            if(row==null)continue;
            foreach(var button in row.Children.OfType<Button>()){
                if((button.Content as string)!=language)continue;
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                return true;
            }
        }
        return false;
    }
    internal bool CheckSwitch(int page,string label,Func<bool> read){
        if(!Core.Testing)return false;
        bool first=read();
        for(int step=0;step<2;step++){
            Select(page);
            bool found=false;
            foreach(UIElement el in list.Children){
                var tile=el as Border;var row=tile==null?null:tile.Child as StackPanel;
                if(row==null||row.Children.Count!=2)continue;
                var caption=row.Children[0] as TextBlock;var btn=row.Children[1] as Button;
                if(caption==null||caption.Text!=label||btn==null)continue;
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));found=true;break;
            }
            if(!found||read()!=(step==0?!first:first))return false;
        }
        return true;
    }
    void AppRow(int index){
        bool spotify=index<0;
        bool enabled=spotify?C.SpotifyQuick:!C.HiddenApps.Contains(index);
        string title=spotify?"Spotify":Island.ChatNames[index];
        var name=T(title,14,1,true);name.Width=257;
        var icon=spotify?Core.Top.SpotifyMark(23):Island.ChatIcon(index,23);
        var action=Btn(Row(G(enabled?"\uE738":"\uE710",13),Island.Space(8),T(enabled?L("Kaldır","Remove"):L("Ekle","Add"),13,1,true)),title,delegate{
            if(spotify)C.SpotifyQuick=!enabled;
            else if(enabled)C.HiddenApps.Add(index);
            else C.HiddenApps.Remove(index);
            Changed();
        },126,31,true);
        action.Tag=title;action.Background=enabled?mist:B("#6044AAAD");
        var row=Row(icon,Island.Space(14),name,action);
        list.Children.Add(Tile(row,455,48));
    }
    internal bool TestApp(string name){
        if(!Core.Testing)return false;
        Select(7);
        foreach(var tile in list.Children.OfType<Border>()){
            var row=tile.Child as StackPanel;if(row==null)continue;
            var button=row.Children.OfType<Button>().FirstOrDefault(b=>name.Equals(b.Tag));
            if(button!=null){button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return true;}
        }
        return false;
    }
    void Info(string value){var t=T(value,14,.84);t.Width=435;t.TextWrapping=TextWrapping.Wrap;t.Margin=new Thickness(12,7,12,9);list.Children.Add(t);}
    void ActionRow(string text,Action a){var b=Btn(text,text,a,455,40,true);b.Margin=new Thickness(4);list.Children.Add(b);}
    void Changed(){double y=current==null?0:current.VerticalOffset;Core.Apply();Paint();Select(section);if(y>0)current.ScrollToVerticalOffset(y);}
    void Switch(string title,bool state,Action<bool> act){
        var t=T(title,14,1,true);t.Width=340;
        var btn=Btn(state?L("Açık","On"):L("Kapalı","Off"),title,delegate{act(!state);Changed();},82,30,true);if(state)btn.Background=B("#7654AAAB");
        list.Children.Add(Tile(Row(t,btn),455,48));
    }
    void Choice(string title,string[] values,int index,Action<int> act){
        var t=T(title,14,1,true);t.Width=142;var row=Row(t);
        for(int i=0;i<values.Length;i++){int n=i;var b=Btn(values[i],title,delegate{act(n);Changed();},281d/values.Length,30);
            if(index==i)b.Background=B("#7055AAB4");row.Children.Add(b);}
        list.Children.Add(Tile(row,455,48));
    }
    void Range(string title,int min,int max,int value,Action<int> act){
        var t=T(title,14,1,true);t.Width=162;var v=T(value.ToString(),13,.8);v.Width=38;
        var slider=new Slider{Style=SliderStyle.Value,Width=211,Minimum=min,Maximum=max,Value=value,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};
        slider.ValueChanged+=delegate{int n=(int)slider.Value;act(n);v.Text=n.ToString();Core.Top.Layout(false);Core.Bar.Position(false);Core.Top.Paint();Core.Bar.Paint();};
        slider.PreviewMouseLeftButtonUp+=delegate{Core.Apply();};slider.LostKeyboardFocus+=delegate{Core.Save();};
        list.Children.Add(Tile(Row(t,slider,Island.Space(12),v),455,48));
    }
}
}
