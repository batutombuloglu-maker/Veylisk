using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Windows.Devices.Radios;
using Windows.Devices.Enumeration;
using ClipboardAPI=Windows.ApplicationModel.DataTransfer.Clipboard;

namespace Liquid {
partial class Island {
    internal string QuickResult {get{return quickPage+" "+(statusLine==null?"":statusLine.Text)+" rows="+(details==null?0:details.Children.Count);}}
    int quickPage=-1,quickVersion;
    StackPanel details;
    TextBlock statusLine,quickMic,quickBattery;
    Button[] quickTiles;
    TextBlock[] quickLabels;
    bool? wifiOn,btOn;
    int light=-1;
    string powerSignature;
    DateTime nextCheck;
    bool checking;
    async void RefreshReadings(int v){
        if(checking||DateTime.UtcNow<nextCheck)return;
        nextCheck=DateTime.UtcNow.AddSeconds(5);
        checking=true;
        try{
            if(quickPage<0)await FillQuick(v);
            else if(quickPage==3&&details!=null&&!details.IsMouseOver&&DateTime.UtcNow>lastLightChange.AddSeconds(2)){
                int actual=await Task.Run(()=>DeviceControls.Brightness());
                if(Current(v)&&actual>=0&&actual!=light&&!details.IsMouseOver)Fetch(false);
            }
        }catch{}finally{checking=false;}
    }
    DateTime lastLightChange;
    string[] QuickTitles {get{return new[]{"Wi-Fi","Bluetooth",L("Ses çıkışı","Audio output"),L("Parlaklık","Brightness"),L("Gece ışığı","Night light"),L("Güç","Power"),L("Bildirimler","Notifications"),L("Pano","Clipboard"),L("Ekran alıntısı","Snip")};}}
    static readonly string[] quickGlyphs={"\uE701","\uE702","\uE767","\uE706","\uE708","\uE7E8","\uE7ED","\uE77F","\uE8C8"};
    public void OpenQuick(int page){
        nextCheck=DateTime.MinValue;
        if(enter!=null)enter.Stop();if(leave!=null)leave.Stop();
        quickPage=page;Expanded=true;HideBanner();pinned=true;Page=4;Paint();Rebuild();
    }
    bool Current(int v){return v==quickVersion&&Expanded&&Page==4&&!Core.Quitting;}
    async void ShowQuick(int i){
        if(i==8){
            Collapse();
            if(!Core.Testing){
                await Task.Delay(C.Reduced?50:265);if(!Core.Quitting&&!Expanded)Shell.Keys(91,16,83);
            }
            return;
        }
        OpenQuick(i);
    }
    UIElement Quick(){
        if(quickPage>=0)return Detail();
        now=T(Core.Clock,14,.97,true);now.Width=100;
        quickMic=G("\uE720",16);quickBattery=T("",12,.96,true);quickBattery.Width=64;quickBattery.TextAlignment=TextAlignment.Right;
        var mic=Btn(quickMic,L("Mikrofonu aç / kapat","Toggle microphone"),delegate{if(!Core.Testing)Core.Mic();QuickTick();Dock.Pulse(quickMic);},36,32);
        var top=Row(Space(10),now,AudioRow(),Space(14),mic,Space(16),quickBattery);
        var titles=QuickTitles;
        var wrap=new WrapPanel{Width=462};quickTiles=new Button[9];quickLabels=new TextBlock[9];
        for(int i=0;i<9;i++){
            int k=i;
            var label=T(titles[i],13,1,true);label.Width=93;
            var sub=quickLabels[i]=T("",11,.74);sub.Width=93;
            var arrow=G(i==8?"\uE8A7":"\uE76C",10);arrow.Opacity=.63;
            var b=quickTiles[i]=Btn(Row(G(quickGlyphs[i],16),Space(9),Col(label,sub),arrow),titles[i],delegate{ShowQuick(k);},146,54,true);
            b.Margin=new Thickness(4);wrap.Children.Add(b);
        }
        return Col(top,Space(1,9),wrap);
    }
    async Task FillQuick(int v){
        bool? wireless=null,bluetooth=null;
        int brightness=-1;
        try{var wifi=await Wireless.Find(RadioKind.WiFi);if(wifi!=null)wireless=wifi.State==RadioState.On;}catch{}
        if(!Current(v)){nextCheck=DateTime.MinValue;return;}
        try{var bt=await Wireless.Find(RadioKind.Bluetooth);if(bt!=null)bluetooth=bt.State==RadioState.On;}catch{}
        if(!Current(v)){nextCheck=DateTime.MinValue;return;}
        try{brightness=await Task.Run(()=>DeviceControls.Brightness());}catch{}
        if(!Current(v)){nextCheck=DateTime.MinValue;return;}
        wifiOn=wireless;btOn=bluetooth;light=brightness;
        QuickTick();
    }
    string StateName(bool? on){return !on.HasValue?L("Cihazlar","Devices"):on.Value?L("Açık","On"):L("Kapalı","Off");}
    void QuickTick(){
        if(!Expanded)return;
        if(quickPage==0)Stats.RefreshNetwork();
        if(quickPage==7&&details!=null&&DateTime.UtcNow>=clipExpiry)Fetch(false);
        if(quickPage==5&&details!=null&&powerSignature!=null&&powerSignature!=Stats.PowerLabel+Stats.Power)Fetch(false);
        if(quickPage<0||quickPage==3)RefreshReadings(quickVersion);
        if(quickTiles==null||quickPage!=-1)return;
        int mic=Sound.Change(-1,true);
        quickMic.Text=mic<0||Sound.MicMuted?"\uEC54":"\uE720";
        quickMic.Foreground=Sound.MicMuted?B(Studio.Theme==4?"#8C253A":"#FF9FB0"):ink;
        quickBattery.Text=Stats.Power;quickBattery.Foreground=Stats.Saver?BatteryIcon.Gold:Stats.Charging?accent:ink;
        string[] text={Stats.Connection==2?L("Bağlı","Connected"):StateName(wifiOn),StateName(btOn),
            L("Cihaz seç","Choose device"),light>=0?light+"%":L("Ekran","Display"),Warmth.Amount==0?L("Kapalı","Off"):Warmth.Amount+"%",
            Stats.Saver?L("Tasarruf","Saver"):Stats.Charging?L("Şarj oluyor","Charging"):Stats.Power==""?L("Mod seç","Mode"):Stats.Power,
            AlertHub.History.Count+L(" bildirim"," alerts"),L("Geçmiş","History"),L("Alan seç","Select area")};
        for(int i=0;i<9;i++){
            string signature=text[i]+(i==5?Stats.PowerLabel:"");
            if((string)quickLabels[i].Tag==signature)continue;
            quickLabels[i].Tag=signature;
            bool changed=quickLabels[i].Text!="";
            quickLabels[i].Text=text[i];
            bool active=i==0&&(Stats.Connection==2||wifiOn==true)||i==1&&btOn==true||i==4&&Warmth.Amount>0||i==5&&Stats.Charging;
            quickTiles[i].Background=i==5&&Stats.Saver?B("#49EABD47"):i==4&&active?B("#52F89050"):active?B("#6045BEB3"):mist;
            if(changed)Dock.Pulse(quickLabels[i]);
        }
    }
    public void PowerUpdated(){
        if(!Expanded||Page!=4)return;
        if(quickPage==5&&details!=null)Fetch(false);else if(quickPage<0)QuickTick();
    }
    TextBlock download,upload;
    internal void WifiSpeed(){
        if(!Expanded||Page!=4||quickPage!=0||download==null)return;
        download.Text=Core.Testing?"2.4 MB/s":Stats.WirelessSpeed.Down;
        upload.Text=Core.Testing?"186 KB/s":Stats.WirelessSpeed.Up;
    }
    internal bool SpeedTest {get{return download!=null&&download.Text=="2.4 MB/s"&&upload.Text=="186 KB/s";}}
    UIElement Detail(){
        int v=quickVersion;
        var title=T(QuickTitles[quickPage],17,1,true);title.Width=202;
        var back=Glyph("\uE72B",L("Geri","Back"),delegate{Open(4,true);},36,32);back.Background=mist;
        statusLine=T("",12,.83,true);statusLine.Width=150;statusLine.TextAlignment=TextAlignment.Right;
        powerSignature=null;
        var refresh=Glyph("\uE72C",L("Yenile","Refresh"),delegate{Fetch(true);},34,32);
        StackPanel head;
        if(quickPage==0){
            title.Width=72;statusLine.Width=104;
            download=T("—",12,1,true);upload=T("—",12,1,true);
            download.Width=upload.Width=76;
            var down=G("\uE74B",12);down.Foreground=accent;
            var up=G("\uE74A",12);up.Foreground=Studio.Theme==4?accent:B("#AACBFF");
            var speed=Row(down,Space(4),download,Space(5),up,Space(4),upload);
            speed.ToolTip=L("Wi-Fi üzerinden anlık indirme ve yükleme","Current Wi-Fi download and upload rates");
            head=Row(back,Space(10),title,speed,statusLine,Space(7),refresh);
            WifiSpeed();
        }else head=Row(back,Space(10),title,statusLine,Space(10),refresh);
        details=Col();details.VerticalAlignment=VerticalAlignment.Top;
        var scroll=ScrollHeight(details,quickPage==6||quickPage==7||quickPage==2?316:229);scroll.Width=463;
        scroll.Margin=new Thickness(3,0,0,0);
        var panel=Col(head,Space(1,9),scroll);
        Dispatcher.BeginInvoke(new Action(delegate{if(Current(v))Fetch(false);}));
        return panel;
    }
    void Note(string value){
        var t=T(value,13,.8);t.Width=410;t.TextWrapping=TextWrapping.Wrap;t.Margin=new Thickness(9,7,5,7);
        details.Children.Add(t);
    }
    Button Line(string icon,string name,string hint,string action,Action run,bool active=false){
        var art=G(icon,18);art.Width=25;art.Foreground=active?accent:ink;
        var label=T(name,14,1,true);label.Width=229;
        var sub=T(hint,11,.73);sub.Width=229;
        var end=T(action,12,.94,true);end.Width=124;end.TextAlignment=TextAlignment.Right;
        if(active)end.Foreground=accent;
        var b=Btn(Row(art,Space(10),Col(label,sub),end),name,run,428,49,true);
        b.Margin=new Thickness(2,3,2,3);
        if(active)b.Background=B("#463BB4A4");
        b.Cursor=run==null?Cursors.Arrow:Cursors.Hand;details.Children.Add(b);
        return b;
    }
    void WindowsLink(string title,string uri){
        Line("\uE8A7",title,"Windows",L("Aç","Open"),delegate{Collapse();if(!Core.Testing)Shell.Run(uri);});
    }
    void NetworkPanel(){
        WindowsLink(L("Windows ağ listesi","Windows network list"),"ms-availablenetworks:");
    }
    void Notice(string text){if(statusLine==null)return;statusLine.Text=text;statusLine.ToolTip=text;Dock.Pulse(statusLine);}
    async void Fetch(bool rescan){
        if(!Expanded||Page!=4||details==null)return;
        int v=++quickVersion;
        details.Children.Clear();Notice(L("Yükleniyor…","Loading…"));
        try{
            switch(quickPage){
                case 0:case 1:await Radios(v,rescan);break;
                case 2:await AudioDevices(v);break;
                case 3:await Brightness(v);break;
                case 4:Night();break;
                case 5:PowerPanel();break;
                case 6:ShowAlerts();break;
                case 7:await History(v);break;
            }
        }catch(Exception ex){
            if(!Current(v))return;
            if(Core.Testing)Core.Error(ex);
            Notice(L("Kullanılamıyor","Unavailable"));
            if(quickPage==0){
                Note(L("Ağları listelemek için Windows’un konum izni gerekebilir. İzin vermeden de Windows ağ listesini kullanabilirsin.","Windows may require location permission. You can still use its network list."));
                NetworkPanel();WindowsLink(L("Konum izni","Location permission"),"ms-settings:privacy-location");
            }else if(quickPage==1)WindowsLink(L("Bluetooth cihazları","Bluetooth devices"),"ms-settings:bluetooth");
            else if(quickPage==2)AudioFallback();
            else if(quickPage==3)WindowsLink(L("Ekran denetimleri","Display controls"),"ms-settings:display");
            else if(quickPage==7)NativeHistory();
            else Note(L("Windows bu denetime izin vermedi.","This control is not available."));
        }
    }
    async void ActionAsync(int v,Func<Task<bool>> action,int delay=350){
        if(!Current(v)||!details.IsEnabled||Core.Testing)return;
        var panel=details;panel.IsEnabled=false;
        Notice(L("Uygulanıyor…","Applying…"));
        bool success=false;
        try{success=await action();}catch{}
        finally{panel.IsEnabled=true;}
        if(!Current(v))return;
        if(!success){
            Notice(L("Uygulanamadı","Could not apply"));
            if(quickPage==2)AudioFallback();
            else if(quickPage==0)Note(L("Ağ erişimini veya kablosuz bağlantı iznini kontrol et.","Check wireless permission or network access."));
            else if(quickPage==1)Note(L("Windows iznini ve cihazın durumunu kontrol et.","Check Windows permission and device status."));
            return;
        }
        Notice(L("Güncelleniyor…","Updating…"));await Task.Delay(delay);
        if(Current(v))Fetch(false);
    }
    async Task Radios(int v,bool rescan){
        bool wifi=quickPage==0;
        var radio=await Wireless.Find(wifi?RadioKind.WiFi:RadioKind.Bluetooth);
        if(!Current(v))return;
        if(radio!=null){
            bool on=radio.State==RadioState.On;
            bool blocked=radio.State==RadioState.Disabled;
            Line(quickGlyphs[quickPage],QuickTitles[quickPage],blocked?L("Windows tarafından kapalı","Disabled by Windows"):StateName(on),
                blocked?"—":on?L("Kapat","Turn off"):L("Aç","Turn on"),blocked?null:(Action)delegate{ActionAsync(v,()=>Wireless.Toggle(radio,!on));},on);
            if(!on){Notice(StateName(false));if(blocked)Note(L("Uçak modunu ve donanım anahtarını kontrol et.","Check airplane mode and the hardware switch."));return;}
        }
        if(wifi){
            Notice(L("Ağlar aranıyor…","Scanning…"));
            NetworkRow[] networks;
            if(Core.Testing)networks=Wireless.Sort(new[]{
                new NetworkRow{Name="Studio",Connected=true,Profile="test",Secure=true,Signal=92,Identity="1",Available=true},
                new NetworkRow{Name="Studio",Signal=43,Identity="1"},
                new NetworkRow{Name="Office",Profile="test2",Secure=true,Signal=75,Identity="2",Available=true},
                new NetworkRow{Name="Guest",Signal=58,Identity="3",Available=true}});
            else networks=await Task.Run(()=>Wireless.Networks(rescan));
            if(!Current(v))return;
            Notice(networks.Length+L(" ağ"," networks"));
            foreach(var net in networks){
                bool known=!string.IsNullOrEmpty(net.Profile);
                string hint=(net.Connected?L("Bağlı","Connected"):net.Secure?L("Güvenli","Secured"):L("Açık ağ","Open network"))+"   ·   "+net.Signal+"%";
                string action=net.Connected?L("Bağlantıyı kes","Disconnect"):known?L("Bağlan","Connect"):L("Windows’ta aç","Open in Windows");
                if(known&&!net.Available&&!net.Connected)action=L("Kullanılamıyor","Unavailable");
                Line(net.Signal>75?"\uE701":net.Signal>48?"\uE874":"\uE873",net.Name,hint,action,delegate{
                    if(Core.Testing||known&&!net.Available&&!net.Connected)return;
                    if(net.Connected||known)ActionAsync(v,()=>Task.Run(()=>Wireless.Switch(net)),net.Connected?800:2600);
                    else{Collapse();Shell.Run("ms-availablenetworks:");}
                },net.Connected);
            }
            if(networks.Length==0)Note(L("Ağ bulunamadı. Yenile düğmesiyle yeniden tara.","No networks found. Refresh to scan again."));
            NetworkPanel();
        }else{
            Notice(L("Cihazlar…","Devices…"));
            var devices=await Wireless.Bluetooth(false);
            var levels=await Task.Run(()=>Connections.Levels());
            if(!Current(v))return;
            Notice(devices.Length+L(" eşleşmiş"," paired"));
            Line("\uE710",L("Yeni cihaz eşleştir","Pair new device"),L("Yakındaki cihazları ara","Find nearby devices"),L("Tara","Scan"),delegate{FindBluetooth(v);});
            foreach(var d in devices){
                bool connected=Wireless.Connected(d);
                int? charge=connected?Connections.Battery(d,levels):null;
                string batteryText=charge.HasValue?L("Pil ","Battery ")+charge.Value+"%":connected&&Connections.IsHeadphones(d.Name)?L("Pil verisi yok","No battery data"):connected?"✓":"";
                Line("\uE702",Core.Testing?"Bluetooth":d.Name,connected?L("Bağlı","Connected"):L("Eşleşmiş","Paired"),batteryText,null,connected);
            }
            if(devices.Length==0)Note(L("Eşleşmiş cihaz yok.","No paired devices."));
            WindowsLink(L("Diğer cihaz seçenekleri","Other device options"),"ms-settings:bluetooth");
        }
    }
    async void FindBluetooth(int previous){
        if(!Current(previous)||Core.Testing)return;
        int v=++quickVersion;details.Children.Clear();Notice(L("Taranıyor…","Scanning…"));
        Note(L("Cihazını eşleştirme moduna al. İşlem birkaç saniye sürebilir.","Make your device discoverable. Scanning can take a few seconds."));
        try{
            var rows=await Wireless.Bluetooth(true);
            if(!Current(v))return;
            Notice(rows.Length+L(" cihaz"," devices"));
            foreach(var d in rows.Where(x=>x.Pairing.CanPair)){
                Line("\uE702",d.Name,"Bluetooth",L("Eşleştir","Pair"),delegate{
                    ActionAsync(v,async delegate{
                        var result=await Music.Wait(d.Pairing.PairAsync());
                        return result.Status==DevicePairingResultStatus.Paired||result.Status==DevicePairingResultStatus.AlreadyPaired;
                    });
                });
            }
        }catch{if(Current(v))Notice(L("Tarama başarısız","Scan failed"));}
        if(Current(v))WindowsLink(L("Windows eşleştirme","Windows pairing"),"ms-settings:bluetooth");
    }
    void AudioFallback(){
        Line("\uE767",L("Windows ses çıkışı","Windows audio output"),"Windows",L("Seç","Select"),delegate{
            Collapse();if(!Core.Testing)Shell.Keys(91,17,86);
        });
    }
    async Task AudioDevices(int v){
        var devices=await DeviceControls.Outputs();
        string current=DeviceControls.DefaultOutput();
        if(!Current(v))return;
        Notice(devices.Length+L(" çıkış",devices.Length==1?" output":" outputs"));
        foreach(var d in devices){
            bool active=string.Equals(d.Id,current,StringComparison.OrdinalIgnoreCase);
            Line("\uE767",Core.Testing?L("Ses aygıtı","Playback device"):d.Name,active?L("Varsayılan","Default"):L("Kullanılabilir","Available"),active?"✓":L("Seç","Select"),
                active?null:(Action)delegate{ActionAsync(v,()=>Task.Run(()=>DeviceControls.SetOutput(d.Id)));},active);
        }
        if(devices.Length==0)AudioFallback();
        details.Children.Add(Space(1,10));details.Children.Add(AudioRow());
        await EffectRows(v,current);
        if(Current(v))await MixerRows(v);
    }
    Slider Level(int value,int min){
        return new Slider{Style=SliderStyle.Value,Width=309,Maximum=100,Minimum=min,Value=Math.Max(min,value),IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};
    }
    int brightnessRequest;
    readonly System.Threading.SemaphoreSlim lightLock=new System.Threading.SemaphoreSlim(1,1);
    async void SetLight(int v,int value){
        if(Core.Testing)return;
        lastLightChange=DateTime.UtcNow;
        int token=++brightnessRequest;
        if(Current(v))statusLine.Text=value+"%";
        await Task.Delay(75);
        if(token!=brightnessRequest||Core.Quitting)return;
        await lightLock.WaitAsync();
        try{
            if(token!=brightnessRequest||Core.Quitting)return;
            int applied=await Task.Run(()=>DeviceControls.Brightness(value));
            if(applied<0)throw new InvalidOperationException();
            light=applied;
            if(Current(v))Notice(light+"%");
            else if(!Expanded)Toast(L("Parlaklık  ","Brightness  ")+light+"%");
        }catch{if(Current(v))Notice(L("Uygulanamadı","Failed"));}
        finally{lightLock.Release();}
    }
    async Task Brightness(int v){
        int value=await Task.Run(()=>DeviceControls.Brightness());
        if(!Current(v))return;
        if(value<0)throw new InvalidOperationException();
        light=value;Notice(value+"%");
        Note(L("Dahili ekran","Built-in display"));
        var slider=Level(value,1);
        slider.ValueChanged+=delegate{SetLight(v,(int)Math.Round(slider.Value));};
        details.Children.Add(Tile(Row(G("\uE706",14),Space(15),slider,Space(15),G("\uE706",22)),425,60));
        var presets=Row();presets.HorizontalAlignment=HorizontalAlignment.Center;
        foreach(int n in new[]{20,40,60,80,100}){
            var b=Btn(n+"%",n+"%",delegate{slider.Value=n;},74,37,true);b.Margin=new Thickness(4);presets.Children.Add(b);
        }
        details.Children.Add(presets);
    }
    void Night(){
        bool on=Warmth.Amount>0;
        Notice(StateName(on));
        Line("\uE708",L("Sıcak ekran","Warm screen"),L("Veylisk filtresi","Veylisk filter"),on?L("Kapat","Turn off"):L("Aç","Turn on"),
            delegate{Warmth.Set(on?0:38);Fetch(false);},on);
        var slider=Level(Warmth.Amount,0);
        slider.ValueChanged+=delegate{Warmth.Set((int)slider.Value);statusLine.Text=Warmth.Amount+"%";};
        slider.PreviewMouseLeftButtonUp+=delegate{Dispatcher.BeginInvoke(new Action(delegate{if(quickPage==4&&Expanded&&Page==4)Fetch(false);}));};
        slider.PreviewKeyUp+=delegate{if(quickPage==4)Fetch(false);};
        details.Children.Add(Tile(Row(G("\uE706",16),Space(14),slider,Space(14),G("\uE708",17)),425,46));
        Note(L("Bu ekranı ısıtır. Uygulamadan çıkınca kapanır. Windows’un gece ışığı ayarı korunur.","Tints this screen until you exit. Windows Night light stays unchanged."));
    }
    void PowerPanel(){
        powerSignature=Stats.PowerLabel+Stats.Power;
        bool battery=Stats.OnBattery;
        int current=DeviceControls.Mode(battery);
        Notice(Stats.Power==""?L("Güç modu","Power mode"):Stats.Power);
        var cell=new BatteryIcon();
        cell.Read(Stats.Battery,Stats.Charging,Stats.Plugged,Stats.Saver);
        var desc=T(Stats.Power==""?L("Prize takılı","Plugged in"):Stats.PowerLabel,14,.96,true);
        details.Children.Add(Row(Space(13),cell,Space(12),desc));
        details.Children.Add(Space(1,5));
        if(current<0){Note(L("Windows bu güç planında mod değişimine izin vermiyor.","Power mode is unavailable for this plan."));WindowsLink(L("Güç seçenekleri","Power options"),"ms-settings:powersleep");return;}
        var names=new[]{L("En iyi enerji verimliliği","Best power efficiency"),L("Dengeli","Balanced"),L("En iyi performans","Best performance")};
        var icons=new[]{"\uEC0A","\uE9D9","\uE945"};
        for(int i=0;i<3;i++){
            int k=i;
            Line(icons[k],names[k],battery?L("Pil kullanırken","On battery"):L("Prize takılıyken","Plugged in"),k==current?"✓":L("Seç","Select"),
              k==current?null:(Action)delegate{ActionAsync(quickVersion,()=>Task.Run(()=>DeviceControls.Mode(battery,k)==k));},k==current);
        }
    }
    void NativeHistory(){
        Line("\uE77F",L("Windows panosu","Windows clipboard"),"Win + V",L("Aç","Open"),delegate{Collapse();if(!Core.Testing)Shell.Keys(91,86);});
    }
}
}
