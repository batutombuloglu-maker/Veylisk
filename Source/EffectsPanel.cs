using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Liquid {
partial class Island {
    bool applyingEffect;
    internal bool HasProfiles {get{return details!=null&&details.Children.OfType<StackPanel>().Any(row=>row.Children.OfType<Button>().Count()==6);}}
    static Button Choice(string name,bool selected,bool enabled,double width,Action click){
        var text=T(name,12,1,selected);
        var chip=Btn(text,name,click,width,32,true);
        chip.IsEnabled=enabled;
        if(selected){
            chip.Background=B(Studio.Theme==4?"#4634AD9D":"#544BC3AF");text.Foreground=accent;
        }
        System.Windows.Automation.AutomationProperties.SetName(chip,name+(selected?L(" seçili"," selected"):""));
        return chip;
    }
    static CatalogItem DolbyApp {get{return AppCatalog.Find(AppCatalog.Prefix+Spatial.DolbyId);}}
    async Task EffectRows(int v,string output){
        if(!Core.Testing&&string.IsNullOrEmpty(output))return;
        var state=Core.Testing?new Spatial.State{active="atmos",sonic=true,dolby="atmos",profile="dynamic"}:
            await Task.Run(()=>Spatial.Read(output));
        if(!Current(v))return;
        if(!Core.Testing&&state.active=="atmos"&&!AppCatalog.Ready)await AppCatalog.Refresh();
        if(!Current(v))return;
        bool presets=Core.Testing||DolbyApp!=null;
        var title=T(L("Uzamsal ses","Spatial sound"),13,.95,true);
        title.Width=271;
        var open=Btn(Row(T("Windows",11,.78),Space(6),G("\uE8A7",11)),L("Windows ses menüsü","Windows sound menu"),delegate{
            if(!Core.Testing){Collapse();Shell.Keys(91,17,86);}
        },96,26);
        details.Children.Add(Row(Space(4),G("\uE7F6",15),Space(9),title,Space(22),open));
        if(state.active!=null){
            var options=Row(
                Choice(L("Kapalı","Off"),state.active=="off",true,85,delegate{ApplyEffect(v,output,"off",false);}),Space(6),
                Choice("Windows Sonic",state.active=="sonic",state.sonic,160,delegate{ApplyEffect(v,output,"sonic",false);}),Space(6),
                Choice("Dolby Atmos",state.active=="atmos",state.dolby!=null,171,delegate{ApplyEffect(v,output,"atmos",false);}));
            options.HorizontalAlignment=HorizontalAlignment.Center;
            details.Children.Add(options);
        }else Note(L("Bu çıkışta uzamsal ses bilgisi yok.","Spatial sound is unavailable for this output."));
        if(!presets||state.active!="atmos")return;
        if(!Core.Testing)state.profile=await Task.Run(()=>Spatial.Profile());
        if(!Current(v))return;
        var header=T(L("Dolby profili","Dolby profile"),13,.95,true);header.Width=309;
        var launch=Btn(Row(T("Dolby Access",11,.78),Space(5),G("\uE8A7",11)),"Dolby Access",delegate{
            if(!Core.Testing){Collapse();AppCatalog.Open(AppCatalog.Prefix+Spatial.DolbyId);}
        },115,27);
        details.Children.Add(Space(1,5));
        details.Children.Add(Row(Space(4),header,launch));
        var names=new[]{L("Dinamik","Dynamic"),L("Oyun","Game"),L("Film","Movie"),L("Müzik","Music"),L("Konuşma","Voice"),L("Özel 1","Custom 1"),L("Özel 2","Custom 2"),L("Özel 3","Custom 3")};
        var row=Row();row.HorizontalAlignment=HorizontalAlignment.Center;
        for(int i=0;i<5;i++){
            string key=Spatial.Profiles[i];
            row.Children.Add(Choice(names[i],state.profile==key,true,i==0?78:i==4?76:54,delegate{ApplyEffect(v,output,key,true);}));
            row.Children.Add(Space(5));
        }
        int selected=Array.IndexOf(Spatial.Profiles,state.profile);
        var custom=Choice((selected>=5?names[selected]:L("Özel","Custom"))+"  ▾",selected>=5,true,87,null);
        custom.ContextMenu=Menu(Enumerable.Range(5,3).Select(i=>Item(names[i],delegate{ApplyEffect(v,output,Spatial.Profiles[i],true);})).ToArray());
        custom.Click+=delegate{custom.ContextMenu.PlacementTarget=custom;custom.ContextMenu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;custom.ContextMenu.IsOpen=true;};
        row.Children.Add(custom);details.Children.Add(row);
    }
    async void ApplyEffect(int v,string output,string key,bool profile){
        if(Core.Testing||!Current(v)||applyingEffect||!details.IsEnabled)return;
        var panel=details;
        applyingEffect=true;panel.IsEnabled=false;
        Notice(L("Uygulanıyor…","Applying…"));
        bool ok=false;
        try{
            if(output==DeviceControls.DefaultOutput()){
                if(profile){
                    if(Spatial.DolbyWindow()==IntPtr.Zero&&DolbyApp!=null)AppCatalog.Open(DolbyApp.Key);
                    ok=await Task.Run(()=>Spatial.Profile(key,output)==key);
                }else ok=await Task.Run(()=>Spatial.Switch(key,output));
            }
        }catch{}finally{applyingEffect=false;panel.IsEnabled=true;}
        if(!Current(v))return;
        if(ok)Fetch(false);
        else{
            if(output!=DeviceControls.DefaultOutput()){Fetch(false);return;}
            Notice(profile?L("Dolby Access’i aç","Open Dolby Access"):L("Windows’ta kontrol et","Check in Windows"));
        }
    }
}
}
