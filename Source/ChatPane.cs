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
    static readonly string[] ChatNames={"WhatsApp","ChatGPT","Gemini","Bitwarden"};
    static readonly string[] ChatUrls={"https://web.whatsapp.com/","https://chatgpt.com/","https://gemini.google.com/app","https://vault.bitwarden.com/"};
    static CatalogItem Client(int index){
        return AppCatalog.Items.FirstOrDefault(i=>i.Name.Equals(ChatNames[index],StringComparison.OrdinalIgnoreCase));
    }
    static UIElement ChatIcon(int i,int side){
        var app=Client(i);
        var img=app==null?null:ShellImages.Load(app.Key);
        if(img!=null)return new Image{Source=img,Width=side,Height=side};
        if(i==3){
            var shield=new System.Windows.Shapes.Path{Data=Geometry.Parse("F0 M12 1 L22 5 V12 Q22 19 12 24 Q2 19 2 12 V5 Z M12 4 V20 Q19 16 19 12 V7 Z"),Stretch=Stretch.Uniform,Fill=Brushes.White,Width=side*.62,Height=side*.72};
            return new Border{Child=shield,Background=B("#1965DC"),Width=side,Height=side,CornerRadius=new CornerRadius(side*.25)};
        }
        var icon=G(i==0?"\uE8F2":i==1?"\uE8BD":"\uE735",side*.85);
        icon.Foreground=B(i==0?"#43DD93":i==1?"#80DFD8":"#91ACFF");return icon;
    }
    const int Vault=3;
    const string Europe="https://vault.bitwarden.eu/";
    readonly ChatWindow[] panels=new ChatWindow[3];
    ChatWindow chat;
    int chatIndex=-1;
    bool europe;
    UIElement ChatTab(int i){
        var tile=new Grid{Width=23,Height=24};
        tile.Children.Add(ChatIcon(i,18));
        if(i<Vault&&panels[i]!=null&&panels[i]!=chat)
            tile.Children.Add(new Border{Height=3,Width=11,Background=accent,CornerRadius=new CornerRadius(2),VerticalAlignment=VerticalAlignment.Bottom});
        return tile;
    }
    ContextMenu WhatsAppOptions(){
        var app=Client(0);
        return Menu(
            Item(L("Panelde aç","Open in panel"),delegate{if(chatIndex==8&&chat!=null)chat.Activate();else SelectTab(8);}),
            app==null?null:Item(L("Masaüstü uygulaması","Desktop app"),delegate{Collapse();if(!Core.Testing)AppCatalog.Open(app.Key);}),
            Item(L("Tarayıcıda aç","Open in browser"),delegate{Collapse();if(!Core.Testing)Shell.Run(ChatUrls[0]);}),
            Item(L("Bildirim merkezi","Notification center"),delegate{ShowQuick(6);}),
            panels[0]==null?null:Item(L("Sohbet panelini kapat","Close chat panel"),delegate{var window=panels[0];if(window!=null)window.Close();if(Expanded)Rebuild(false);}));
    }
    void ParkChat(){
        var old=chat;chat=null;chatIndex=-1;
        if(old==null)return;
        if(old.Vault)old.Close();else old.Park();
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
    internal void SelectTab(int page){
        if(page>=8&&page==chatIndex&&chat!=null){Collapse();return;}
        Open(page,page>=8||pinned);
        if(page==8||page>8&&page<8+Vault&&panels[page-8]!=null)ChatWeb(page-8);
    }
    internal ChatWindow TestPanel(int i){
        if(!Core.Testing)throw new InvalidOperationException();
        SelectTab(i+8);
        if(i==0&&chat==null)throw new InvalidOperationException("WhatsApp direct open");
        if(chat==null)ChatWeb(i);
        return chat;
    }
    internal ChatWindow ActivePanel {get{return chat;}}
    void ChatWeb(int i){
        if(!Expanded||Page!=8+i)return;
        if(chat!=null){chat.Activate();return;}
        bool vault=i==Vault;
        var pane=vault?null:panels[i];
        if(pane==null){
            var home=vault&&europe?Europe:ChatUrls[i];
            pane=new ChatWindow(ChatNames[i],home,this,Core.Testing,vault);
            if(!vault)panels[i]=pane;
            pane.Closed+=delegate{
                if(!vault&&panels[i]==pane)panels[i]=null;
                if(chat==pane){
                    chat=null;chatIndex=-1;
                    if(!Core.Quitting&&IsLoaded&&Expanded){if(i==0)Collapse();else Rebuild(false);}
                }
            };
        }
        chat=pane;chatIndex=Page;pinned=true;Rebuild(false);
        pane.Present();
    }
    UIElement VaultPage(){
        var app=Client(Vault);
        var title=Row(ChatIcon(Vault,39),Space(12),Col(T("Bitwarden",21,1,true),T(L("Özel oturum","Private session"),12,.82)));
        title.HorizontalAlignment=HorizontalAlignment.Center;
        var hint=T(L("Hesabının sunucusunu seç. Panelden ayrıldığında kasa kapanır.","Select your account region. Leaving this panel closes the vault."),13,.9);
        hint.HorizontalAlignment=HorizontalAlignment.Center;
        var regions=Row();
        for(int j=0;j<2;j++){
            bool eu=j==1;
            var host=eu?"vault.bitwarden.eu":"vault.bitwarden.com";
            var b=Btn(Row(G(europe==eu?"\uE73E":"\uEA3A",13),Space(7),T(host,13,1,true)),host,delegate{europe=eu;Rebuild(false);},201,35,true);
            if(europe==eu)b.Background=B("#6044AAAD");
            regions.Children.Add(b);if(!eu)regions.Children.Add(Space(8));
        }
        regions.HorizontalAlignment=HorizontalAlignment.Center;
        var open=Btn(Row(G("\uE72E",15),Space(7),T(L("Kasayı aç","Open vault"),14,1,true)),"Bitwarden",delegate{ChatWeb(Vault);},201,40,true);
        open.Background=B("#802966DD");
        var link=europe?Europe:ChatUrls[Vault];
        var browser=Btn(L("Tarayıcıda aç","Open in browser"),link,delegate{Collapse();if(!Core.Testing)Shell.Run(link);},201,40,true);
        var buttons=Row(open,Space(8),browser);buttons.HorizontalAlignment=HorizontalAlignment.Center;
        var result=Col(Space(1,6),title,Space(1,12),hint,Space(1,13),regions,Space(1,9),buttons);
        if(app!=null){var native=Btn(L("Bitwarden masaüstü","Bitwarden desktop"),"Bitwarden",delegate{Collapse();if(!Core.Testing)AppCatalog.Open(app.Key);},202,30);native.HorizontalAlignment=HorizontalAlignment.Center;result.Children.Add(native);}
        return result;
    }
    UIElement ChatPage(int i){
        if(i==Vault)return VaultPage();
        if(i==0){
            // Direct launch never presents an extra confirmation screen.
            var label=Row(ChatIcon(0,30),Space(10),T("WhatsApp",19,1,true));
            label.HorizontalAlignment=HorizontalAlignment.Center;
            return Col(Space(1,58),label);
        }
        var app=Client(i);
        var title=T(ChatNames[i],21,1,true);
        var status=T(app==null?L("Web erişimi","Web access"):L("Bu bilgisayarda yüklü","Installed on this PC"),13,.8);
        var tag=Row(ChatIcon(i,42),Space(13),Col(title,status));tag.HorizontalAlignment=HorizontalAlignment.Center;
        string info=L("Paneldeki web oturumu ayrıdır. Mevcut uygulama oturumun için masaüstünü seç.","The panel has a separate web session. Choose desktop to use an existing app session.");
        var note=T(info,13,.84);note.Width=396;note.TextAlignment=TextAlignment.Center;note.TextWrapping=TextWrapping.Wrap;
        var open=Btn(Row(G("\uE8A7",15),Space(9),T(L("Panelde aç","Open in panel"),14,1,true)),ChatNames[i],delegate{ChatWeb(i);},185,42,true);
        open.Background=B("#5843B5A3");
        var device=Btn(app!=null?L("Masaüstü","Desktop app"):L("Tarayıcı","Browser"),ChatNames[i],delegate{
            Collapse();if(Core.Testing)return;
            if(app!=null)AppCatalog.Open(app.Key);else Shell.Run(ChatUrls[i]);
        },177,42,true);
        var choices=Row(open,Space(10),device);choices.HorizontalAlignment=HorizontalAlignment.Center;
        var bottom=Row();
        if(app!=null)bottom.Children.Add(Btn(L("Tarayıcıda aç","Open in browser"),ChatUrls[i],delegate{Collapse();if(!Core.Testing)Shell.Run(ChatUrls[i]);},145,29));
        bottom.HorizontalAlignment=HorizontalAlignment.Center;
        return Col(Space(1,6),tag,Space(1,12),note,Space(1,16),choices,Space(1,7),bottom);
    }
}
sealed class ChatWindow:Surface {
    CoreWebView2Controller controller;
    // Only the UI dispatcher enters Init. The loaded DLL outlives every
    // environment and controller, including those closed during navigation.
    static bool loaderConfigured;
    bool connecting;
    readonly Island anchor;
    readonly string url;
    readonly TextBlock status,domain;
    readonly bool test;
    public readonly bool Vault;
    bool parked;
    public bool Released {get{return closed&&controller==null;}}
    public bool IsPrivate {get{return controller!=null&&controller.CoreWebView2.Profile.IsInPrivateModeEnabled;}}
    public int Completed {get;private set;}
    bool closed;
    public bool Ready,Failed;
    public ChatWindow(string title,string home,Island owner,bool local,bool vault):base("Chat",false){
        test=local;Vault=vault;url=home;anchor=owner;Owner=owner;
        AllowsTransparency=false;Background=B("#141F33");Radius=20;
        var body=new DockPanel();
        domain=T(new Uri(url).Host,12,.79);domain.Width=207;
        var titleBlock=T(title,15,1,true);titleBlock.Width=99;
        var bar=Row(Island.Space(12),titleBlock,domain,
            Glyph("\uE72C",L("Yenile","Reload"),Retry,33),
            Glyph("\uE8A7",L("Tarayıcıda aç","Open in browser"),delegate{if(!test)Shell.Run(url);},33),
            Glyph("\uE711",L("Kapat","Close"),Close,33));
        if(!Vault)bar.Children.Insert(bar.Children.Count-1,Glyph("\uE921",L("Küçült • Sohbeti koru","Minimize • Keep conversation"),MinimizePanel,33));
        bar.Height=44;bar.HorizontalAlignment=HorizontalAlignment.Center;
        DockPanel.SetDock(bar,System.Windows.Controls.Dock.Top);body.Children.Add(bar);
        status=T(L("Bağlanıyor…","Connecting…"),14,.9);status.HorizontalAlignment=HorizontalAlignment.Center;
        body.Children.Add(status);Body.Children.Add(body);
        Locate();
        Deactivated+=delegate{anchor.CheckPanelFocus();};
        Loaded+=delegate{Connect();};SizeChanged+=delegate{Fit();};LocationChanged+=delegate{if(controller!=null&&!closed)controller.NotifyParentWindowPositionChanged();};
        Closed+=delegate{closed=true;ReleaseController();};
    }
    public void MinimizePanel(){if(anchor.ActivePanel==this)anchor.Collapse();}
    protected override void Escape(){MinimizePanel();}
    internal void Present(){
        parked=false;Locate();
        if(!IsVisible)Show();
        ApplyVisibility();Activate();
    }
    internal void Park(){
        parked=true;ApplyVisibility();Hide();
    }
    void ApplyVisibility(){
        if(controller==null||closed)return;
        try{
            controller.IsVisible=!parked&&!Failed;
            controller.CoreWebView2.MemoryUsageTargetLevel=parked?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;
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
        controller.Bounds=new System.Drawing.Rectangle((int)(s.M11*5),(int)(s.M22*44),Math.Max(1,(int)((ActualWidth-10)*s.M11)),Math.Max(1,(int)((ActualHeight-51)*s.M22)));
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
            case "web.whatsapp.com":return name==host;
            case "chatgpt.com":return name==host||name=="auth.openai.com"||name=="auth0.openai.com"||name=="accounts.google.com"||name=="login.live.com"||name=="login.microsoftonline.com"||name=="appleid.apple.com";
            case "gemini.google.com":return name==host||name=="accounts.google.com"||name=="consent.google.com";
            default:return false;
        }
    }
    Task<CoreWebView2Environment> Init(){
        if(!loaderConfigured){
            CoreWebView2Environment.SetLoaderDllFolderPath(ChatRuntime.Extract());
            loaderConfigured=true;
        }
        return CoreWebView2Environment.CreateAsync(null,Path.Combine(Core.Dir,Vault?"VaultBrowser":"ChatBrowser"),null);
    }
    void ReleaseController(){
        var old=controller;
        controller=null;
        if(old!=null)try{old.Close();}catch(Exception ex){Core.Error(ex);}
    }
    internal void Retry(){
        if(closed||connecting)return;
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
            var env=await Init();
            if(closed)return;
            CoreWebView2Controller ctrl;
            if(Vault){
                var options=env.CreateCoreWebView2ControllerOptions();
                options.ProfileName="PrivateVault";options.IsInPrivateModeEnabled=true;
                ctrl=await env.CreateCoreWebView2ControllerAsync(Handle,options);
            }else ctrl=await env.CreateCoreWebView2ControllerAsync(Handle);
            if(closed){ctrl.Close();return;}
            controller=ctrl;Fit();ApplyVisibility();
            var web=controller.CoreWebView2;
            web.Settings.AreHostObjectsAllowed=false;web.Settings.IsWebMessageEnabled=false;
            web.Settings.IsPasswordAutosaveEnabled=false;web.Settings.IsGeneralAutofillEnabled=false;
            web.Settings.AreDevToolsEnabled=false;web.Settings.IsStatusBarEnabled=true;
            web.Settings.AreBrowserAcceleratorKeysEnabled=false;
            ctrl.AllowExternalDrop=false;
            string origin=new Uri(url).IdnHost;
            if(Vault){
                if(!IsPrivate)throw new InvalidOperationException("Private profile required");
                web.Settings.AreDefaultContextMenusEnabled=false;
                web.Settings.IsBuiltInErrorPageEnabled=false;
            }
            web.PermissionRequested+=delegate(object sender,CoreWebView2PermissionRequestedEventArgs e){
                if(Vault||!CanNavigate(origin,e.Uri))e.State=CoreWebView2PermissionState.Deny;
            };
            web.DownloadStarting+=delegate(object sender,CoreWebView2DownloadStartingEventArgs e){
                if(Vault||test){e.Cancel=true;e.Handled=true;}
            };
            web.LaunchingExternalUriScheme+=delegate(object sender,CoreWebView2LaunchingExternalUriSchemeEventArgs e){
                e.Cancel=true;
            };
            web.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){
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
                if(!e.IsSuccess&&e.WebErrorStatus==CoreWebView2WebErrorStatus.OperationCanceled&&Ready)return;
                Ready=e.IsSuccess;Failed=!Ready;Completed++;
                if(!Ready){controller.IsVisible=false;status.Text=L("Bağlantı kurulamadı. Yenile veya tarayıcıda aç.","Try reloading or opening in your browser.");}
                else{controller.IsVisible=!parked;status.Text="";}
            };
            web.WindowCloseRequested+=delegate{if(!closed&&controller==ctrl)Close();};
            if(test)web.NavigateToString("<html><body style='background:#152136;color:white;font-family:Segoe UI'>Liquid Island • WebView2</body></html>");
            else web.Navigate(url);
        }catch(Exception ex){
            Failed=true;
            if(!closed){
                ReleaseController();
                status.Text=L("Panel açılamadı. Yenile ile tekrar dene veya tarayıcıda aç.","Panel unavailable. Retry or open in your browser.");
                Core.Error(ex);
            }
        }finally{connecting=false;}
    }
}
}
