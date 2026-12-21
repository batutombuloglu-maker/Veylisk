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
    static readonly string[] ChatNames={"WhatsApp","ChatGPT","Gemini"};
    static readonly string[] ChatUrls={"https://web.whatsapp.com/","https://chatgpt.com/","https://gemini.google.com/app"};
    static CatalogItem Client(int index){
        return AppCatalog.Items.FirstOrDefault(i=>i.Name.Equals(ChatNames[index],StringComparison.OrdinalIgnoreCase));
    }
    static UIElement ChatIcon(int i,int side){
        var app=Client(i);
        var img=app==null?null:ShellImages.Load(app.Key);
        if(img!=null)return new Image{Source=img,Width=side,Height=side};
        var icon=G(i==0?"\uE8F2":i==1?"\uE8BD":"\uE735",side*.85);
        icon.Foreground=B(i==0?"#43DD93":i==1?"#80DFD8":"#91ACFF");return icon;
    }
    ChatWindow chat;
    int chatIndex=-1;
    void CloseChat(){if(chat!=null){chat.Close();chat=null;}}
    internal ChatWindow TestPanel(int i){
        if(!Core.Testing)throw new InvalidOperationException();
        Open(i+8,true);ChatWeb(i);
        return chat;
    }
    void ChatWeb(int i){
        if(chat!=null){chat.Activate();return;}
        chatIndex=Page;pinned=true;Rebuild(false);
        var pane=new ChatWindow(ChatNames[i],Core.Testing?"https://example.invalid/":ChatUrls[i],this,Core.Testing);chat=pane;
        pane.Closed+=delegate{if(chat==pane)chat=null;};
        pane.Show();pane.Activate();
    }
    UIElement ChatPage(int i){
        var app=Client(i);
        var title=T(ChatNames[i],21,1,true);
        var status=T(app==null?L("Web erişimi","Web access"):L("Bu bilgisayarda yüklü","Installed on this PC"),13,.8);
        var tag=Row(ChatIcon(i,42),Space(13),Col(title,status));tag.HorizontalAlignment=HorizontalAlignment.Center;
        string info=i==0?L("Son sohbetlerini oku ve yanıtla. İlk kullanımda telefonundan cihaz bağlaman gerekebilir.","Read and reply to chats. Your phone may need to link this device."):
            L("Paneldeki web oturumu ayrıdır. Mevcut uygulama oturumun için masaüstünü seç.","The panel has a separate web session. Choose desktop to use an existing app session.");
        var note=T(info,13,.84);note.Width=396;note.TextAlignment=TextAlignment.Center;note.TextWrapping=TextWrapping.Wrap;
        var open=Btn(Row(G("\uE8A7",15),Space(9),T(L("Panelde aç","Open in panel"),14,1,true)),ChatNames[i],delegate{ChatWeb(i);},185,42,true);
        open.Background=B("#5843B5A3");
        var device=Btn(app!=null?L("Masaüstü","Desktop app"):L("Tarayıcı","Browser"),ChatNames[i],delegate{
            Collapse();if(Core.Testing)return;
            if(app!=null)AppCatalog.Open(app.Key);else Shell.Run(ChatUrls[i]);
        },177,42,true);
        var choices=Row(open,Space(10),device);choices.HorizontalAlignment=HorizontalAlignment.Center;
        var bottom=Row();
        if(i==0)bottom.Children.Add(Btn(L("Bildirim merkezi","Notifications"),"Win + N",delegate{ShowQuick(6);},156,29));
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
    bool closed;
    public bool Ready,Failed;
    public ChatWindow(string title,string home,Island owner,bool local):base("Chat",false){
        test=local;url=home;anchor=owner;Owner=owner;
        AllowsTransparency=false;Background=B("#141F33");Radius=20;
        var body=new DockPanel();
        domain=T(new Uri(url).Host,12,.79);domain.Width=207;
        var titleBlock=T(title,15,1,true);titleBlock.Width=99;
        var bar=Row(Island.Space(12),titleBlock,domain,
            Glyph("\uE72C",L("Yenile","Reload"),Retry,33),
            Glyph("\uE8A7",L("Tarayıcıda aç","Open in browser"),delegate{if(!test)Shell.Run(url);},33),
            Glyph("\uE711",L("Kapat","Close"),Close,33));
        bar.Height=44;bar.HorizontalAlignment=HorizontalAlignment.Center;
        DockPanel.SetDock(bar,System.Windows.Controls.Dock.Top);body.Children.Add(bar);
        status=T(L("Bağlanıyor…","Connecting…"),14,.9);status.HorizontalAlignment=HorizontalAlignment.Center;
        body.Children.Add(status);Body.Children.Add(body);
        Locate();
        Loaded+=delegate{Connect();};SizeChanged+=delegate{Fit();};LocationChanged+=delegate{if(controller!=null&&!closed)controller.NotifyParentWindowPositionChanged();};
        Closed+=delegate{closed=true;ReleaseController();};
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
    static Task<CoreWebView2Environment> Init(){
        if(!loaderConfigured){
            CoreWebView2Environment.SetLoaderDllFolderPath(ChatRuntime.Extract());
            loaderConfigured=true;
        }
        return CoreWebView2Environment.CreateAsync(null,Path.Combine(Core.Dir,"ChatBrowser"),null);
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
            var ctrl=await env.CreateCoreWebView2ControllerAsync(Handle);
            if(closed){ctrl.Close();return;}
            controller=ctrl;Fit();
            var web=controller.CoreWebView2;
            web.Settings.AreHostObjectsAllowed=false;web.Settings.IsWebMessageEnabled=false;
            web.Settings.IsPasswordAutosaveEnabled=false;web.Settings.IsGeneralAutofillEnabled=false;
            web.Settings.AreDevToolsEnabled=false;web.Settings.IsStatusBarEnabled=true;
            web.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){
                Uri u;
                if(!test&&(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!="https"))e.Cancel=true;
            };
            web.SourceChanged+=delegate{Uri u;if(!closed&&Uri.TryCreate(web.Source,UriKind.Absolute,out u))domain.Text=u.Host;};
            web.NewWindowRequested+=delegate(object sender,CoreWebView2NewWindowRequestedEventArgs e){
                e.Handled=true;Uri u;
                if(!test&&e.IsUserInitiated&&Uri.TryCreate(e.Uri,UriKind.Absolute,out u)&&u.Scheme=="https")Shell.Run(u.AbsoluteUri);
            };
            web.NavigationCompleted+=delegate(object sender,CoreWebView2NavigationCompletedEventArgs e){
                if(closed||controller!=ctrl)return;
                Ready=e.IsSuccess;
                if(!Ready){controller.IsVisible=false;status.Text=L("Bağlantı kurulamadı. Yenile veya tarayıcıda aç.","Try reloading or opening in your browser.");}
                else{controller.IsVisible=true;status.Text="";}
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
