using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;
namespace Liquid {
partial class Island {
    internal static readonly string[] ChatNames={"WhatsApp","ChatGPT","Gemini","Bitwarden","Gmail","Spotify"};
    static readonly string[] ChatUrls={"https://web.whatsapp.com/","https://chatgpt.com/","https://gemini.google.com/app","https://vault.bitwarden.com/","https://mail.google.com/mail/","https://open.spotify.com/"};
    static CatalogItem Client(int index){
        if(index==5)return Spotify.Installed;
        return AppCatalog.Items.FirstOrDefault(i=>i.Name.Equals(ChatNames[index],StringComparison.OrdinalIgnoreCase));
    }
    internal static UIElement ChatIcon(int i,int side){
        if(i==5)return ServiceSymbol("Spotify",side);
        var app=Client(i);
        var img=app==null?null:ShellImages.Cached(app.Key);
        if(img!=null)return new Image{Source=img,Width=side,Height=side};
        if(i==4){
            var logo=new Grid{Width=24,Height=18};
            string[] pieces={"M0 4L5 7V18H2Q0 18 0 16Z","M19 7L24 4V16Q24 18 22 18H19Z","M0 4V2Q1 -1 4 1L12 7L20 1Q23 -1 24 2V4L12 13Z","M19 2L21 0Q24 -1 24 2V5L19 9Z","M0 2Q0 -1 3 0L5 2V9L0 5Z"};
            string[] colors={"#4285F4","#34A853","#EA4335","#FBBC04","#C5221F"};
            for(int k=0;k<pieces.Length;k++)logo.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(pieces[k]),Fill=B(colors[k])});
            return new Viewbox{Width=side,Height=side,Child=logo};
        }
        if(i==3){
            var shield=new System.Windows.Shapes.Path{Data=Geometry.Parse("F0 M12 1 L22 5 V12 Q22 19 12 24 Q2 19 2 12 V5 Z M12 4 V20 Q19 16 19 12 V7 Z"),Stretch=Stretch.Uniform,Fill=Brushes.White,Width=side*.62,Height=side*.72};
            return new Border{Child=shield,Background=B("#1965DC"),Width=side,Height=side,CornerRadius=new CornerRadius(side*.25)};
        }
        var icon=G(i==0?"\uE8F2":i==1?"\uE8BD":"\uE735",side*.85);
        icon.Foreground=B(i==0?"#43DD93":i==1?"#80DFD8":"#91ACFF");return icon;
    }
    const int Vault=3;
    const string Europe="https://vault.bitwarden.eu/";
    readonly ChatWindow[] panels=new ChatWindow[ChatNames.Length];
    ChatWindow chat;
    int chatIndex=-1;
    bool europe {get{return C.VaultEurope;}}
    UIElement ChatTab(int i){
        var tile=new Grid{Width=23,Height=24};
        tile.Children.Add(ChatIcon(i,18));
        if(panels[i]!=null&&panels[i]!=chat)
            tile.Children.Add(new Border{Height=3,Width=11,Background=accent,CornerRadius=new CornerRadius(2),VerticalAlignment=VerticalAlignment.Bottom});
        return tile;
    }
    ContextMenu AppOptions(int i){
        var app=Client(i);
        return Menu(
            Item(L("Panelde aç","Open in panel"),delegate{if(chatIndex==8+i&&chat!=null)chat.Activate();else SelectTab(8+i);}),
            app==null?null:Item(L("Masaüstü uygulaması","Desktop app"),delegate{Collapse();if(!Core.Testing)AppCatalog.Open(app.Key);}),
            Item(L("Tarayıcıda aç","Open in browser"),delegate{Collapse();if(!Core.Testing)Shell.Run(ChatUrls[i]);}),
            i!=0?null:Item(L("Bildirim merkezi","Notification center"),delegate{ShowQuick(6);}),
            panels[i]==null?null:Item(L("Paneli kapat","Close panel"),delegate{ReleasePanel(i);if(Expanded)Rebuild(false);}));
    }
    void ReleasePanel(int i){
        var pane=panels[i];
        if(pane==null)return;
        panels[i]=null;
        if(chat==pane){chat=null;chatIndex=-1;}
        pane.Close();
    }
    internal void EndVault(){
        var active=chat!=null&&chat.Vault;
        ReleasePanel(Vault);
        if(active&&!Core.Quitting)Collapse();
    }
    void ReleaseRemoved(){
        for(int i=0;i<panels.Length;i++){
            var p=panels[i];if(p==null)continue;
            if(AppHidden(i)||i==Vault&&(p.Remember!=C.VaultRemember||p.Home!=(europe?Europe:ChatUrls[Vault])))ReleasePanel(i);
        }
    }
    void ParkChat(){
        var old=chat;chat=null;chatIndex=-1;
        if(old!=null)old.Park();
    }
    internal void CheckPanelFocus(){
        var active=chat;
        if(active==null||Core.Testing||Core.Quitting)return;
        Later(180,delegate{
            if(Core.Quitting||active!=chat||!Expanded||IsActive||active.IsActive)return;
            var foreground=Shell.GetForegroundWindow();
            if(foreground!=Handle&&foreground!=active.Handle)Collapse();
        });
    }
    bool AppHidden(int i){return i==5?!C.SpotifyQuick:C.HiddenApps.Contains(i);}
    internal void SelectTab(int page){
        if(page==14){Open(14,pinned);return;}
        if(page>=8&&AppHidden(page-8))return;
        if(page>=8&&page==chatIndex&&chat!=null){Collapse();return;}
        if(page>=8&&(page!=8+Vault||panels[Vault]!=null)){
            if(enter!=null)enter.Stop();if(leave!=null)leave.Stop();
            ParkChat();quickPage=-1;Expanded=true;Opacity=1;HideBanner();pinned=true;Page=page;powerDetail=false;
            Paint();ChatWeb(page-8);
        }else Open(page,page>=8||pinned);
    }
    internal ChatWindow TestPanel(int i){
        if(!Core.Testing)throw new InvalidOperationException();
        SelectTab(i+8);
        if(i!=Vault&&chat==null)throw new InvalidOperationException("Direct open");
        if(chat==null)ChatWeb(i);
        return chat;
    }
    internal ChatWindow ActivePanel {get{return chat;}}
    void ChatWeb(int i){
        if(!Expanded||Page!=8+i||AppHidden(i))return;
        if(chat!=null){chat.Activate();return;}
        bool vault=i==Vault;
        var pane=panels[i];
        if(pane==null){
            var home=vault&&europe?Europe:ChatUrls[i];
            pane=new ChatWindow(ChatNames[i],home,this,Core.Testing,vault);
            panels[i]=pane;
            pane.Closed+=delegate{
                if(panels[i]==pane)panels[i]=null;
                if(chat==pane){
                    chat=null;chatIndex=-1;
                    if(!Core.Quitting&&IsLoaded&&Expanded){if(!vault)Collapse();else Rebuild(false);}
                }
            };
        }
        chat=pane;chatIndex=Page;pinned=true;Rebuild(false);
        pane.Present();
    }
    UIElement VaultPage(){
        if(C.FastPanels&&!Core.Testing&&!Core.Low&&!Stats.Saver&&panels[Vault]==null)ChatWindow.WarmVault();
        var app=Client(Vault);
        var title=Row(ChatIcon(Vault,39),Space(12),Col(T("Bitwarden",21,1,true),T(C.VaultRemember?L("Ayrı cihaz profili","Separate device profile"):L("Özel oturum","Private session"),12,.82)));
        title.HorizontalAlignment=HorizontalAlignment.Center;
        var hint=T(L("Küçültünce kasa kilitlenir. X ile kapatırsan tekrar giriş gerekir.","Minimizing locks the vault. Closing it requires signing in again."),13,.9);
        hint.HorizontalAlignment=HorizontalAlignment.Center;
        var regions=Row();
        for(int j=0;j<2;j++){
            bool eu=j==1;
            var host=eu?"vault.bitwarden.eu":"vault.bitwarden.com";
            var b=Btn(Row(G(europe==eu?"\uE73E":"\uEA3A",13),Space(7),T(host,13,1,true)),host,delegate{C.VaultEurope=eu;Core.Save();Rebuild(false);},201,35,true);
            if(europe==eu)b.Background=B("#6044AAAD");
            regions.Children.Add(b);if(!eu)regions.Children.Add(Space(8));
        }
        regions.HorizontalAlignment=HorizontalAlignment.Center;
        var open=Btn(Row(G("\uE72E",15),Space(7),T(L("Kasayı aç","Open vault"),14,1,true)),"Bitwarden",delegate{ChatWeb(Vault);},201,40,true);
        open.Background=B("#802966DD");
        var link=europe?Europe:ChatUrls[Vault];
        var browser=Btn(L("Tarayıcıda aç","Open in browser"),link,delegate{Collapse();if(!Core.Testing)Shell.Run(link);},201,40,true);
        var buttons=Row(open,Space(8),browser);buttons.HorizontalAlignment=HorizontalAlignment.Center;
        var remember=Btn(Row(G(C.VaultRemember?"\uE73D":"\uE739",16),Space(9),T(L("Bitwarden bu cihazı hatırlayabilsin","Allow Bitwarden to remember this device"),13)),L("Ayrı yerel profil kullanır. Parolanı kaydetmez.","Uses a separate local profile without saving the password."),delegate{C.VaultRemember=!C.VaultRemember;Core.Save();Rebuild(false);},410,31);
        remember.HorizontalAlignment=HorizontalAlignment.Center;
        var result=Col(Space(1,4),title,Space(1,10),hint,Space(1,10),regions,Space(1,4),remember,Space(1,6),buttons);
        if(app!=null){var native=Btn(L("Bitwarden masaüstü","Bitwarden desktop"),"Bitwarden",delegate{Collapse();if(!Core.Testing)AppCatalog.Open(app.Key);},202,30);native.HorizontalAlignment=HorizontalAlignment.Center;result.Children.Add(native);}
        return result;
    }
    UIElement ChatPage(int i){
        if(i==Vault)return VaultPage();
        var label=Row(ChatIcon(i,30),Space(10),T(ChatNames[i],19,1,true));
        label.HorizontalAlignment=HorizontalAlignment.Center;
        return Col(Space(1,58),label);
    }
}
sealed class ChatWindow:Surface {
    CoreWebView2Controller controller;
    // Only the UI dispatcher enters Init. The loaded DLL outlives every
    // environment and controller, including those closed during navigation.
    internal static bool BrowserRequested {get{return loader!=null;}}
    internal static bool HasSpare {get{return BrowserPool.spare!=null;}}
    bool connecting;
    readonly Island anchor;
    readonly string url;
    readonly TextBlock status,domain;
    readonly bool test;
    public readonly bool Vault,Remember;
    internal string Home {get{return url;}}
    bool reloadingVault;
    ulong lockNavigation;
    int lockGeneration;
    System.Windows.Threading.DispatcherTimer sleepTimer;
    int sleepGeneration;
    internal static bool KeepReceiving(string home){
        return home=="https://web.whatsapp.com/"||home=="https://mail.google.com/mail/";
    }
    void SleepLater(){
        bool spotify=url=="https://open.spotify.com/";
        if(Vault)return;
        bool messaging=KeepReceiving(url);
        int ticket=++sleepGeneration;
        if(sleepTimer!=null)sleepTimer.Stop();
        int fast=C.FastPanels&&!Core.Low&&!Stats.Saver&&!Core.Game?12000:2000;
        sleepTimer=Later(test?75:fast,delegate{
            if(ticket!=sleepGeneration||!parked||closed||controller==null||!Ready)return;
            try{
                var view=controller.CoreWebView2;
                try{view.MemoryUsageTargetLevel=CoreWebView2MemoryUsageTargetLevel.Low;}catch(NotImplementedException){}
                if(messaging)return;
                if(test)Suspend(ticket);
                else sleepTimer=Later(fast==2000?8000:spotify?18000:33000,delegate{Suspend(ticket);});
            }catch(Exception e){if(!closed)Core.Error(e);}
        });
    }
    async void Suspend(int ticket,bool retry=true){
        if(closed||!parked||ticket!=sleepGeneration||controller==null||!Ready)return;
        try{
            var view=controller.CoreWebView2;
            if(view.IsDocumentPlayingAudio||KeepReceiving(url)||Vault)return;
            var owner=controller;
            bool ok=await view.TrySuspendAsync();
            if(closed||controller!=owner)return;
            if(ok&&(!parked||view.IsDocumentPlayingAudio))view.Resume();
            if(!ok&&retry&&parked&&ticket==sleepGeneration&&!test)
                sleepTimer=Later(10000,delegate{Suspend(ticket,false);});
            if(test)SleepAttempted=true;
        }catch(NotImplementedException){}catch(Exception e){if(!closed)Core.Error(e);}
    }
    internal bool SleepAttempted;
    bool parked;
    int headerHeight=44;
    public bool Released {get{return closed&&controller==null;}}
    public bool IsPrivate {get{return controller!=null&&controller.CoreWebView2.Profile.IsInPrivateModeEnabled;}}
    public int Completed {get;private set;}
    bool closed;
    public bool Ready,Failed;
    public ChatWindow(string title,string home,Island owner,bool local,bool vault):base("Chat",false){
        test=local;Vault=vault;Remember=vault&&C.VaultRemember;url=home;anchor=owner;Owner=owner;
        AllowsTransparency=false;Background=B("#141F33");Radius=20;
        var body=new DockPanel();
        domain=T(new Uri(url).Host,12,.79);domain.Width=207;
        var titleBlock=T(title,15,1,true);titleBlock.Width=99;
        var bar=Row(Island.Space(12),titleBlock,domain,
            Glyph("\uE72C",L("Yenile","Reload"),Retry,33),
            Glyph("\uE8A7",L("Tarayıcıda aç","Open in browser"),delegate{if(!test)Shell.Run(url);},33),
            Glyph("\uE711",L("Kapat","Close"),Close,33));
        bar.Children.Insert(bar.Children.Count-1,Glyph(Vault?"\uE72E":"\uE921",Vault?L("Kilitle ve küçült","Lock and minimize"):L("Küçült","Minimize"),MinimizePanel,33));
        bar.Height=44;bar.HorizontalAlignment=HorizontalAlignment.Center;
        DockPanel.SetDock(bar,System.Windows.Controls.Dock.Top);body.Children.Add(bar);
        if(title=="Spotify"&&Spotify.Installed!=null){
            headerHeight=89;
            var tools=owner.SpotifyTools();DockPanel.SetDock(tools,System.Windows.Controls.Dock.Top);body.Children.Add(tools);
        }
        status=T(L("Bağlanıyor…","Connecting…"),14,.9);status.HorizontalAlignment=HorizontalAlignment.Center;
        body.Children.Add(status);Body.Children.Add(body);
        Locate();
        Deactivated+=delegate{anchor.CheckPanelFocus();};
        Loaded+=delegate{Connect();};SizeChanged+=delegate{Fit();};LocationChanged+=delegate{if(controller!=null&&!closed)controller.NotifyParentWindowPositionChanged();};
        Closed+=delegate{if(Vault&&!test)ClipPolicy.Vault(false);closed=true;if(sleepTimer!=null)sleepTimer.Stop();ReleaseController();if(title=="Spotify")anchor.DropSpotifyField();};
    }
    public void MinimizePanel(){if(anchor.ActivePanel==this)anchor.Collapse();}
    protected override void Escape(){MinimizePanel();}
    internal void Present(){
        if(Vault&&!test)ClipPolicy.Vault(true);
        if(sleepTimer!=null){sleepTimer.Stop();sleepTimer=null;}
        sleepGeneration++;parked=false;Locate();
        if(!IsVisible)Show();
        ApplyVisibility();
        if(controller!=null&&!Failed&&!reloadingVault){
            try{controller.CoreWebView2.Resume();}catch(NotImplementedException){}catch(Exception ex){Core.Error(ex);}
        }
        Activate();
    }
    internal void Park(){
        if(Vault&&!test)ClipPolicy.Vault(false);
        parked=true;ApplyVisibility();Hide();SleepLater();
        if(!Vault||closed||reloadingVault)return;
        // Bitwarden documents refresh as a lock, while tab closure logs out.
        // Never show the previous document while a new navigation is pending.
        if(controller==null||!Ready||Failed){Close();return;}
        reloadingVault=true;lockNavigation=0;Ready=false;
        int generation=++lockGeneration;
        status.Text=L("Kasa kilitleniyor…","Locking vault…");
        try{
            controller.IsVisible=false;
            controller.CoreWebView2.Reload();
            Later(15000,delegate{if(!closed&&reloadingVault&&lockGeneration==generation)Close();});
        }catch(Exception ex){Core.Error(ex);Close();}
    }
    void ApplyVisibility(){
        if(controller==null||closed)return;
        try{
            controller.IsVisible=!parked&&!Failed&&!reloadingVault;
            controller.CoreWebView2.MemoryUsageTargetLevel=parked&&(!C.FastPanels||Vault||Stats.Saver)?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
        }catch(NotImplementedException){}catch(Exception ex){Core.Error(ex);}
    }
    public void Locate(){
        var a=Core.Area;var b=anchor.Box;
        double w=Math.Min(856,a.Width-28),h=Math.Min(660,a.Height-110);
        double x=Math.Max(a.Left+10,Math.Min(a.Right-w-10,b.Left+(b.Width-w)/2));
        double y=Math.Min(a.Bottom-h-10,b.Top+56);
        Place(x,Math.Max(a.Top+8,y),w,h);
    }
    void Fit(){
        if(controller==null||closed||!IsLoaded)return;
        var s=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
        controller.Bounds=new System.Drawing.Rectangle((int)(s.M11*5),(int)(s.M22*headerHeight),Math.Max(1,(int)((ActualWidth-10)*s.M11)),Math.Max(1,(int)((ActualHeight-headerHeight-7)*s.M22)));
        controller.ZoomFactor=Math.Max(.52,Math.Min(1,(ActualWidth-12)/1040d));
    }
    internal static bool SecureAddress(string address,out Uri target){
        return Uri.TryCreate(address,UriKind.Absolute,out target)&&target.Scheme==Uri.UriSchemeHttps&&
            target.IsDefaultPort&&target.UserInfo.Length==0&&!target.IsLoopback&&target.HostNameType==UriHostNameType.Dns;
    }
    internal static bool CanNavigate(string host,string address){
        Uri u;
        if(!SecureAddress(address,out u))return false;
        string name=u.IdnHost.ToLowerInvariant();
        switch(host){
            case "vault.bitwarden.com":case "vault.bitwarden.eu":return name==host;
            case "open.spotify.com":return name==host||name=="accounts.spotify.com"||name=="accounts.google.com";
            case "web.whatsapp.com":return name==host;
            case "chatgpt.com":return name==host||name=="auth.openai.com"||name=="auth0.openai.com"||name=="accounts.google.com"||name=="login.live.com"||name=="login.microsoftonline.com"||name=="appleid.apple.com";
            case "mail.google.com":return name==host||name=="accounts.google.com"||name=="consent.google.com"||(name=="workspace.google.com"&&u.AbsolutePath.IndexOf("gmail",StringComparison.OrdinalIgnoreCase)>=0);
            case "gemini.google.com":return name==host||name=="accounts.google.com"||name=="consent.google.com";
            default:return false;
        }
    }
    // One speculative blank controller for ordinary tabs only. The vault always
    // creates its own controller with an explicit, separate profile on demand.
    static class BrowserPool {
        internal static Task<CoreWebView2Environment> shared,vaultEnvironment;
        internal static Task<CoreWebView2Controller> spare;
    }
    static System.Windows.Threading.DispatcherTimer expiry;
    static int ordinary;
    static Task loader;
    static async Task ConfigureLoader(){
        string folder=await Task.Run(()=>ChatRuntime.Extract());
        CoreWebView2Environment.SetLoaderDllFolderPath(folder);
    }
    static async Task<CoreWebView2Environment> CreateEnvironment(bool vault){
        // Share the entire configuration, including the UI-thread loader call,
        // when the vault and a regular tab start at the same time.
        if(loader==null||loader.IsFaulted||loader.IsCanceled)loader=ConfigureLoader();
        await loader;
        return await CoreWebView2Environment.CreateAsync(null,Path.Combine(Core.Dir,vault?"VaultBrowser":"ChatBrowser"),null);
    }
    static Task<CoreWebView2Environment> EnvironmentFor(bool vault){
        var current=vault?BrowserPool.vaultEnvironment:BrowserPool.shared;
        if(current==null||current.IsFaulted||current.IsCanceled){
            current=CreateEnvironment(vault);
            if(vault)BrowserPool.vaultEnvironment=current;else BrowserPool.shared=current;
        }
        return current;
    }
    internal static async void WarmVault(){
        try{await EnvironmentFor(true);}catch{BrowserPool.vaultEnvironment=null;}
    }
    static async Task<CoreWebView2Controller> Blank(IntPtr owner){
        var env=await EnvironmentFor(false);
        if(Core.Quitting)return null;
        var view=await env.CreateCoreWebView2ControllerAsync(owner);
        try{view.IsVisible=false;return view;}catch{view.Close();throw;}
    }
    internal static async Task Warm(IntPtr owner){
        if(ordinary>0||BrowserPool.spare!=null||Core.Quitting||owner==IntPtr.Zero||!C.FastPanels||Core.Low||Stats.Saver&&!Core.Testing)return;
        var request=BrowserPool.spare=Blank(owner);
        expiry=Later(Core.Testing?5000:12000,CancelWarm);
        try{await request;}catch{if(BrowserPool.spare==request)CancelWarm();}
    }
    internal static async void CancelWarm(){
        if(expiry!=null){expiry.Stop();expiry=null;}
        var request=BrowserPool.spare;BrowserPool.spare=null;
        if(request!=null)try{var ctrl=await request;if(ctrl!=null)ctrl.Close();}catch{}
    }
    internal bool WarmHit;
    static Task<CoreWebView2Controller> Claim(){
        var request=BrowserPool.spare;BrowserPool.spare=null;
        if(expiry!=null){expiry.Stop();expiry=null;}
        return request;
    }
    async Task<CoreWebView2Controller> Acquire(){
        if(!Vault){
            var request=Claim();
            if(request!=null){
                CoreWebView2Controller blank=null;
                try{
                    blank=await request;
                    if(blank!=null){
                        if(!closed){blank.ParentWindow=Handle;WarmHit=true;}
                        return blank;
                    }
                }catch{if(blank!=null)blank.Close();}
            }
        }
        var env=await EnvironmentFor(Vault);
        if(closed)return null;
        if(!Vault)return await env.CreateCoreWebView2ControllerAsync(Handle);
        var options=env.CreateCoreWebView2ControllerOptions();
        options.ProfileName=Remember?"DeviceVault":"PrivateVault";options.IsInPrivateModeEnabled=!Remember;
        return await env.CreateCoreWebView2ControllerAsync(Handle,options);
    }
    void ReleaseController(){
        var old=controller;
        controller=null;
        if(old!=null&&!Vault)ordinary--;
        if(old!=null)try{old.Close();}catch(Exception ex){Core.Error(ex);}
    }
    internal void Retry(){
        if(closed||connecting||reloadingVault)return;
        if(controller!=null){
            try{controller.CoreWebView2.Reload();return;}
            catch(Exception ex){Core.Error(ex);ReleaseController();}
        }
        Connect();
    }
    async void Connect(){
        if(closed||connecting||controller!=null)return;
        connecting=true;Failed=false;Ready=false;
        status.Text=L("Bağlanıyor…","Connecting…");
        try{
            var ctrl=await Acquire();
            if(ctrl==null)return;
            if(closed){ctrl.Close();return;}
            if(!Vault)ordinary++;
            controller=ctrl;Fit();ApplyVisibility();
            var web=controller.CoreWebView2;
            if(!Vault&&!KeepReceiving(url))web.IsDocumentPlayingAudioChanged+=delegate{
                if(!parked||closed||controller!=ctrl)return;
                try{
                    if(!web.IsDocumentPlayingAudio)SleepLater();
                    else{
                        sleepGeneration++;
                        if(sleepTimer!=null){sleepTimer.Stop();sleepTimer=null;}
                    }
                }catch(System.Runtime.InteropServices.COMException){/* Browser shutdown. */}
            };
            web.Settings.AreHostObjectsAllowed=false;web.Settings.IsWebMessageEnabled=false;
            web.Settings.IsPasswordAutosaveEnabled=false;web.Settings.IsGeneralAutofillEnabled=false;
            web.Settings.AreDevToolsEnabled=false;web.Settings.IsStatusBarEnabled=true;
            web.Settings.AreBrowserAcceleratorKeysEnabled=false;
            ctrl.AllowExternalDrop=false;
            string origin=new Uri(url).IdnHost;
            if(Vault){
                if(IsPrivate==Remember)throw new InvalidOperationException("Unexpected vault profile");
                web.Settings.AreDefaultContextMenusEnabled=false;
                web.Settings.IsBuiltInErrorPageEnabled=false;
            }
            if(!Vault&&(origin=="web.whatsapp.com"||origin=="mail.google.com")){
                try{
                    web.NotificationReceived+=delegate(object sender,CoreWebView2NotificationReceivedEventArgs e){
                        try{
                        if(!AlertHub.Allowed(origin,e.SenderOrigin)||closed||controller!=ctrl)return;
                        e.Handled=true;
                        if(test)return;
                        var n=e.Notification;
                        bool wa=origin=="web.whatsapp.com";
                        string message=Core.C.PrivateAlerts?"":(n.Title+"  ·  "+n.Body);
                        AlertHub.Add(wa?"whatsapp":"gmail",wa?"WhatsApp":"Gmail",message,true);
                        n.ReportShown();n.ReportClosed();
                        }catch(Exception failure){Core.Error(failure);}
                    };
                }catch(NotImplementedException){}catch(System.Runtime.InteropServices.COMException){}
            }
            web.PermissionRequested+=delegate(object sender,CoreWebView2PermissionRequestedEventArgs e){
                if(Vault||!CanNavigate(origin,e.Uri))e.State=CoreWebView2PermissionState.Deny;
            };
            web.DownloadStarting+=delegate(object sender,CoreWebView2DownloadStartingEventArgs e){
                if(Vault||test){e.Cancel=true;e.Handled=true;return;}
                var operation=e.DownloadOperation;
                Transfers.Track(operation);
                EventHandler<object> changed=null;
                changed=delegate{
                    if(operation.State==CoreWebView2DownloadState.InProgress)return;
                    operation.StateChanged-=changed;
                    if(operation.State==CoreWebView2DownloadState.Completed&&!Core.Quitting)AlertHub.Download(operation.ResultFilePath);
                };
                operation.StateChanged+=changed;
            };
            web.LaunchingExternalUriScheme+=delegate(object sender,CoreWebView2LaunchingExternalUriSchemeEventArgs e){
                e.Cancel=true;
            };
            web.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){
                if(reloadingVault)lockNavigation=e.NavigationId;
                if(test){e.Cancel=e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html",StringComparison.OrdinalIgnoreCase);return;}
                if(!CanNavigate(origin,e.Uri)){
                    e.Cancel=true;Uri external;
                    if(!Vault&&e.IsUserInitiated&&!e.IsRedirected&&SecureAddress(e.Uri,out external))Shell.Run(external.AbsoluteUri);
                }
            };
            web.SourceChanged+=delegate{Uri u;if(!closed&&!test&&controller==ctrl&&SecureAddress(web.Source,out u))domain.Text=u.IdnHost;};
            web.NewWindowRequested+=delegate(object sender,CoreWebView2NewWindowRequestedEventArgs e){
                e.Handled=true;Uri u;
                if(!Vault&&!test&&e.IsUserInitiated&&SecureAddress(e.Uri,out u))Shell.Run(u.AbsoluteUri);
            };
            web.NavigationCompleted+=delegate(object sender,CoreWebView2NavigationCompletedEventArgs e){
                if(closed||controller!=ctrl)return;
                if(reloadingVault){
                    if(lockNavigation==0||lockNavigation!=e.NavigationId)return;
                    if(!e.IsSuccess||!test&&!CanNavigate(origin,web.Source)){
                        Dispatcher.BeginInvoke(new Action(delegate{if(!closed)Close();}));return;
                    }
                    reloadingVault=false;
                }
                if(!e.IsSuccess&&e.WebErrorStatus==CoreWebView2WebErrorStatus.OperationCanceled&&Ready)return;
                Ready=e.IsSuccess;Failed=!Ready;Completed++;
                if(!Ready){controller.IsVisible=false;status.Text=L("Bağlantı kurulamadı. Yenile veya tarayıcıda aç.","Try reloading or opening in your browser.");}
                else{controller.IsVisible=!parked;status.Text="";if(parked)SleepLater();}
            };
            web.WindowCloseRequested+=delegate{if(!closed&&controller==ctrl)Close();};
            if(Vault)web.ProcessFailed+=delegate{
                Dispatcher.BeginInvoke(new Action(delegate{if(!closed&&controller==ctrl)Close();}));
            };
            if(test)web.NavigateToString("<html><body style='background:#152136;color:white;font-family:Segoe UI'>Veylisk • WebView2</body></html>");
            else web.Navigate(url);
        }catch(Exception ex){
            Failed=true;
            if(Vault)BrowserPool.vaultEnvironment=null;else BrowserPool.shared=null;
            if(!closed){
                ReleaseController();
                status.Text=L("Panel açılamadı. Yenile ile tekrar dene veya tarayıcıda aç.","Panel unavailable. Retry or open in your browser.");
                Core.Error(ex);
            }
        }finally{connecting=false;}
    }
}
}
