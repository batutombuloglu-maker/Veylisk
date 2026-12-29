using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Liquid {
static class Spotify {
    public static CatalogItem Installed {get{return AppCatalog.Items.FirstOrDefault(a=>a.Name.Equals("Spotify",StringComparison.OrdinalIgnoreCase)||a.Key.StartsWith(AppCatalog.Prefix+"SpotifyAB.SpotifyMusic_",StringComparison.OrdinalIgnoreCase));}}
    public static bool Visible {get{return Core.C.SpotifyQuick;}}
    public static bool Source(string id){
        return !string.IsNullOrEmpty(id)&&(id.StartsWith("SpotifyAB.SpotifyMusic_",StringComparison.OrdinalIgnoreCase)||
            id.Equals("Spotify.exe",StringComparison.OrdinalIgnoreCase)||id.Equals("Spotify",StringComparison.OrdinalIgnoreCase)||
            id.EndsWith(@"\Spotify.exe",StringComparison.OrdinalIgnoreCase));
    }
    public static string Destination(string input){
        var q=(input??"").Trim();
        if(q.Length==0||q.Length>420||q.Any(char.IsControl))return null;
        var m=Regex.Match(q,@"^https://open\.spotify\.com/(?:intl-[a-z]{2}/)?(track|artist|playlist|album|episode|show)/([a-zA-Z0-9]{22})/?(?:[?#].*)?$");
        if(m.Success)return "spotify:"+m.Groups[1].Value+":"+m.Groups[2].Value;
        if(Regex.IsMatch(q,@"^spotify:(track|artist|playlist|album|episode|show):[A-Za-z0-9]{22}$"))return q;
        if(q.IndexOf("://",StringComparison.Ordinal)>=0||q.StartsWith("spotify:",StringComparison.OrdinalIgnoreCase))return null;
        try{return "spotify:search:"+Uri.EscapeDataString(q);}catch(UriFormatException){return null;}
    }
    public static void Launch(string uri=null){
        if(Core.Testing)return;
        Music.PreferSpotify();
        if(Core.Top.Expanded)Core.Top.Collapse();
        if(uri==null&&Installed!=null)AppCatalog.Open(Installed.Key);
        else Shell.Run(uri??"spotify:");
    }
}
partial class Island {
    Button quick;
    TextBox spotifyField;
    string query="";
    internal UIElement SpotifyMark(int side){
        var app=Spotify.Installed;
        var image=app==null?null:ShellImages.Cached(app.Key);
        if(image!=null)return new Image{Source=image,Height=side,Width=side,Stretch=Stretch.Uniform};
        return ServiceSymbol("Spotify",side);
    }
    void SubmitSpotify(){
        var uri=Spotify.Destination(query);
        if(uri==null){
            spotifyField.Focus();
            spotifyField.SelectAll();
            if(query.Trim().Length>0)spotifyField.Foreground=B(Studio.Theme==4?"#A81827":"#FFA9A9");
            return;
        }
        spotifyField.Clear();Spotify.Launch(uri);
    }
    internal void DropSpotifyField(){spotifyField=null;}
    internal UIElement SpotifyTools(){
        var host=new Border();
        Action rebuild=null;rebuild=delegate{host.Child=SpotifyRow(rebuild);};rebuild();return host;
    }
    UIElement SpotifyRow(Action rebuild){
        var open=Btn(Row(SpotifyMark(21),Space(6),T("Spotify",13,1,true)),L("Spotify’ı aç","Open Spotify"),delegate{Spotify.Launch();},98,36,true);
        open.Background=B("#3521C667");
        var field=spotifyField=Field(query,208);
        field.MaxLength=420;field.Padding=new Thickness(0);field.Background=Brushes.Transparent;field.Height=31;
        var hint=T(L("Şarkı, sanatçı veya bağlantı","Song, artist or link"),13,.66);
        hint.IsHitTestVisible=false;hint.FontSize=field.FontSize;hint.Margin=new Thickness(2,0,0,0);
        hint.Visibility=query.Length==0?Visibility.Visible:Visibility.Hidden;
        var input=new Grid();input.Children.Add(hint);input.Children.Add(field);
        var search=Glyph("\uE721",L("Spotify’da ara veya bağlantıyı aç","Search Spotify or open link"),SubmitSpotify,32,31);
        var border=new Border{Width=256,Height=36,CornerRadius=new CornerRadius(12),Background=mist,Child=Row(Space(11),input,search)};
        border.MouseLeftButtonDown+=delegate{field.Focus();};
        field.TextChanged+=delegate{query=field.Text;hint.Visibility=query.Length==0?Visibility.Visible:Visibility.Hidden;field.Foreground=ink;};
        field.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Key==Key.Enter){e.Handled=true;SubmitSpotify();}
        };
        var liked=Glyph("\uEB51",L("Beğenilen Şarkılar","Liked Songs"),delegate{Spotify.Launch("spotify:collection:tracks");},36,36);
        liked.Background=mist;
        bool savedLink=!string.IsNullOrEmpty(C.SpotifyFavorite);
        var favorite=Glyph(savedLink?"\uE735":"\uE734",savedLink?L("Kısayolu aç · Sağ tıkla düzenle","Open shortcut · Right-click to edit"):L("Arama veya bağlantıyı kaydet","Save search or link"),null,36,36);
        favorite.Background=mist;
        Action save=delegate{
            string uri=Spotify.Destination(query);
            if(uri==null){field.Focus();field.SelectAll();return;}
            C.SpotifyFavorite=uri.StartsWith("spotify:search:",StringComparison.Ordinal)?query.Trim():uri;
            Core.Save();query="";rebuild();
        };
        favorite.Click+=delegate{
            if(savedLink)Spotify.Launch(Spotify.Destination(C.SpotifyFavorite));
            else save();
        };
        favorite.ContextMenu=Menu(Item(L("Kutudakini kaydet","Save input"),save),
            savedLink?Item(L("Kısayolu kaldır","Remove shortcut"),delegate{C.SpotifyFavorite="";Core.Save();rebuild();}):null);
        favorite.ContextMenu.Opened+=delegate{dialog=true;};
        favorite.ContextMenu.Closed+=delegate{dialog=false;Schedule();};
        var tools=Row(open,Space(8),border,Space(8),liked,Space(6),favorite);
        tools.HorizontalAlignment=HorizontalAlignment.Center;
        return tools;
    }
    internal bool SpotifyFieldTest(){
        if(!Core.Testing)return false;
        SpotifyTools();
        spotifyField.Text="Işık & şarkı";SpotifyTools();
        bool ok=spotifyField!=null&&spotifyField.Text=="Işık & şarkı";
        if(spotifyField!=null)spotifyField.Clear();
        return ok;
    }
}
}
