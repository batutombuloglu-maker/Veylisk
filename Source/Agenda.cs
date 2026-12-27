using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace Liquid {
public class Reminder {
    public string Text;
    public long Due;
    public bool Done;
    public long CalendarUtc;
    internal DateTime LocalTime {get{return new DateTime(Due>0?Due:CalendarUtc,DateTimeKind.Utc).ToLocalTime();}}
}
partial class Island {
    TextBox draft;
    int minutes;
    string saved="";
    UIElement Agenda(){
        draft=Field(saved,242);draft.MaxLength=160;
        draft.TextChanged+=delegate{saved=draft.Text;};
        draft.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;CreateTask();}};
        var when=Btn(minutes==0?L("Anımsat","Remind"):minutes+" min",L("Gecikme seç","Choose delay"),null,94,34,true);
        when.ContextMenu=Menu(new[]{0,5,15,30,60,120}.Select(m=>Item(m==0?L("Zamansız","No timer"):m+" min",delegate{minutes=m;when.Content=m==0?L("Anımsat","Remind"):m+" min";})).ToArray());
        when.Click+=delegate{when.ContextMenu.IsOpen=true;};
        var header=Row(draft,Space(8),when,Space(6),Glyph("\uE710",L("Görev ekle","Add task"),CreateTask));
        var rows=Col();rows.VerticalAlignment=VerticalAlignment.Top;
        foreach(var task in C.Tasks.OrderBy(t=>t.Done).ThenBy(t=>t.Due==0?long.MaxValue:t.Due)){
            var item=task;
            var check=Glyph(item.Done?"\uE73E":"\uE739",L("Tamamla / Geri al","Toggle done"),delegate{item.Done=!item.Done;item.Due=0;Core.Save();Rebuild();});
            var desc=T(item.Text,14,item.Done?.52:1,true);desc.ToolTip=item.Text;desc.Width=176;
            var delay=T(item.Due==0?"":item.LocalTime.ToString("d MMM  HH:mm",Core.Culture),12,.8);
            delay.Width=101;
            var row=Row(check,desc,delay,Glyph("\uE916",L("5 dk sonra anımsat","Remind in 5 min"),delegate{item.Done=false;item.Due=DateTime.UtcNow.AddMinutes(5).Ticks;if(item.CalendarUtc!=0)item.CalendarUtc=item.Due;Core.Save();Rebuild();},30),
                Glyph("\uE711",L("Sil","Delete"),delegate{C.Tasks.Remove(item);Core.Save();Rebuild();},30));
            rows.Children.Add(Tile(row,404,46,14));
        }
        if(C.Tasks.Count==0){
            var help=T(L("Görevi yazıp Enter’a bas. Bildirimler uygulama açıkken çalışır.","Enter a task and press Enter. Reminders require the app to be running."),14,.72);
            help.Width=368;help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(12,27,10,12);rows.Children.Add(help);
        }
        return Col(header,Space(1,9),ScrollHeight(rows,186));
    }
    void CreateTask(){
        if(string.IsNullOrWhiteSpace(draft.Text))return;
        if(C.Tasks.Count>=100){System.Media.SystemSounds.Beep.Play();return;}
        C.Tasks.Add(new Reminder{Text=draft.Text.Trim(),Due=minutes==0?0:DateTime.UtcNow.AddMinutes(minutes).Ticks});saved="";Core.Save();Rebuild();
    }
    void Alerts(){
        if(Core.Game||!IsVisible||AlertHub.Locked)return;
        var next=C.Tasks.Where(t=>!t.Done&&t.Due!=0&&t.Due<=DateTime.UtcNow.Ticks).OrderBy(t=>t.Due).FirstOrDefault();
        if(next==null)return;
        var time=next.LocalTime.ToString("HH:mm",Core.Culture);
        next.Due=0;Core.Save();
        AlertHub.Add("reminder",L("Hatırlatma","Reminder")+"  ·  "+time,next.Text,true);
        if(!Core.Testing&&!AlertHub.Quiet&&!Sessions.Quiet)System.Media.SystemSounds.Asterisk.Play();
        if(Expanded&&!AlertHub.Quiet&&!Sessions.Quiet&&Page!=4&&reminderEditor==null){
            double w=Math.Min(375,Width-34);
            var label=T(C.PrivateAlerts?L("Hatırlatma","Reminder")+"  ·  "+time:next.Text,14,1,true);label.MaxWidth=w-30;
            var toast=Tile(label,w,43,18);
            toast.VerticalAlignment=VerticalAlignment.Bottom;
            toast.Background=B(Studio.Theme==4?"#FFFDFDFD":"#FF173551");
            Body.Children.Add(toast);Later(3200,delegate{Body.Children.Remove(toast);});
        }
        if(Expanded&&(Page==7||Page==2))Later(3250,delegate{if((Page==7||Page==2)&&Expanded&&reminderEditor==null)Rebuild(false);});
    }
}
}
