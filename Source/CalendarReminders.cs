using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Liquid {
partial class Island {
    Grid reminderEditor;
    TextBox reminderText,reminderTime;
    TextBlock reminderError;
    Reminder editing;
    DateTime reminderDate;
    bool wasPinned;
    internal static bool ReminderTime(DateTime day,string input,DateTime now,out long due){
        due=0;
        DateTime time;
        if(!DateTime.TryParseExact(input.Trim(),new[]{"H:mm","HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.NoCurrentDateDefault,out time))return false;
        var local=DateTime.SpecifyKind(day.Date+time.TimeOfDay,DateTimeKind.Unspecified);
        if(TimeZoneInfo.Local.IsInvalidTime(local))return false;
        var utc=local.ToUniversalTime();
        if(utc<=now||utc.Ticks>=DateTime.MaxValue.Ticks)return false;
        due=utc.Ticks;return true;
    }
    void EndReminder(){
        if(reminderEditor==null)return;
        Body.Children.Remove(reminderEditor);
        if(Body.Children.Count!=0)Body.Children[0].IsEnabled=true;
        reminderEditor=null;editing=null;reminderText=reminderTime=null;reminderError=null;
        pinned=wasPinned;
    }
    void DeleteReminder(){
        if(editing==null)return;
        C.Tasks.Remove(editing);Core.Save();EndReminder();Pick(reminderDate);
    }
    void SaveReminder(){
        if(reminderEditor==null)return;
        long due;
        string text=reminderText.Text.Trim();
        if(text.Length==0){reminderError.Text=L("Hatırlatma metnini yaz.","Enter a reminder.");reminderText.Focus();return;}
        if(!ReminderTime(reminderDate,reminderTime.Text,DateTime.UtcNow,out due)){
            reminderError.Text=L("Gelecekte bir saat seç. Örnek 14:30","Choose a future time, such as 14:30.");reminderTime.Focus();return;
        }
        if(editing==null&&C.Tasks.Count>=100){reminderError.Text=L("Görev listesi dolu.","Task list is full.");return;}
        var task=editing??new Reminder();
        task.Text=text;task.Done=false;task.Due=task.CalendarUtc=due;
        if(editing==null)C.Tasks.Add(task);
        Core.Save();EndReminder();Pick(reminderDate);
    }
    void EditReminder(DateTime day,Reminder existing=null){
        if(reminderEditor!=null||AlertHub.Locked)return;
        editing=existing;reminderDate=day.Date;wasPinned=pinned;pinned=true;
        if(leave!=null)leave.Stop();
        var now=DateTime.Now;
        var initial=existing!=null?existing.LocalTime:day.Date==now.Date?now.AddMinutes(15):day.Date.AddHours(9);
        if(initial.Date!=day.Date)initial=day.Date.AddHours(23).AddMinutes(59);
        var overlay=reminderEditor=new Grid();
        var dim=new Border{Background=B("#B0050C19"),CornerRadius=new CornerRadius(Radius)};
        dim.MouseLeftButtonDown+=delegate{EndReminder();};overlay.Children.Add(dim);
        string title=existing==null?L("Hatırlatma ekle","Add reminder"):L("Hatırlatmayı düzenle","Edit reminder");
        var name=T(title,19,1,true);name.Width=319;
        var header=Row(name,Glyph("\uE711",L("Kapat","Close"),EndReminder,32,32));
        var date=T(day.ToString("dddd, d MMMM yyyy",Core.Culture),14,1,true);date.Foreground=accent;
        reminderText=Field(existing==null?"":existing.Text,352);reminderText.MaxLength=160;
        reminderTime=Field(initial.ToString("HH:mm",CultureInfo.InvariantCulture),81);reminderTime.MaxLength=5;
        string label=L("Hatırlatma","Reminder"),clock=L("Saat (24 sa.)","Time (24h)");
        System.Windows.Automation.AutomationProperties.SetName(reminderText,label);
        System.Windows.Automation.AutomationProperties.SetName(reminderTime,clock);
        var timeLabel=T(clock,13,.85);timeLabel.Width=96;
        var save=Btn(L("Kaydet","Save"),L("Kaydet","Save"),SaveReminder,95,35,true);save.Background=B("#6643B9AC");
        var cancel=Btn(L("Vazgeç","Cancel"),L("Vazgeç","Cancel"),EndReminder,95,35,true);
        var buttons=Row();
        if(existing!=null){
            buttons.Children.Add(Btn(L("Sil","Delete"),L("Hatırlatmayı sil","Delete reminder"),DeleteReminder,84,35,true));
            buttons.Children.Add(Space(70));
        }else buttons.Children.Add(Space(154));
        buttons.Children.Add(cancel);buttons.Children.Add(Space(8));buttons.Children.Add(save);
        reminderError=T("",12,1,true);reminderError.Width=352;reminderError.Height=24;
        reminderError.Foreground=B(Studio.Theme==4?"#A41526":"#FFB4B4");
        var form=Col(header,date,Space(1,19),T(label,12,.78,true),Space(1,6),reminderText,Space(1,12),
            Row(timeLabel,reminderTime),reminderError,buttons);
        form.PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter&&e.OriginalSource is TextBox){e.Handled=true;SaveReminder();}};
        KeyboardNavigation.SetTabNavigation(form,KeyboardNavigationMode.Cycle);
        var card=Tile(form,398,double.NaN,21);card.Padding=new Thickness(22,18,22,20);
        card.Background=B(Studio.Theme==10?C.Custom:Tints[Studio.Theme]);card.BorderBrush=B("#6D87ACC2");card.BorderThickness=new Thickness(1);
        overlay.Children.Add(new Viewbox{Child=card,StretchDirection=StretchDirection.DownOnly});
        Body.Children[0].IsEnabled=false;Body.Children.Add(overlay);
        Activate();reminderText.Focus();reminderText.SelectAll();
        if(!C.Reduced){card.Opacity=.6;Animate(card,OpacityProperty,1,110);}
    }
    Button testDay;
    internal bool TestReminder(DateTime day,Action<string> capture){
        if(!Core.Testing||Page!=2)return false;
        var count=C.Tasks.Count;
        if(testDay==null)return false;
        testDay.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Right){
            RoutedEvent=UIElement.MouseRightButtonUpEvent
        });
        if(reminderEditor==null||reminderDate!=day.Date)return false;
        reminderText.Text="Review project notes";reminderTime.Text="25:61";SaveReminder();
        if(reminderEditor==null||C.Tasks.Count!=count||reminderError.Text=="")return false;
        reminderTime.Text="14:30";reminderError.Text="";capture("reminder-editor");
        SaveReminder();
        var saved=Core.Read(Core.Settings).Tasks.Last();
        if(C.Tasks.Count!=count+1||saved.LocalTime!=day.Date.AddHours(14).AddMinutes(30)||saved.CalendarUtc!=saved.Due)return false;
        capture("reminder-saved");
        EditReminder(day,C.Tasks.Last());reminderTime.Text="15:45";SaveReminder();
        var result=C.Tasks.Count==count+1&&Core.Read(Core.Settings).Tasks.Last().LocalTime==day.Date.AddHours(15).AddMinutes(45);
        EditReminder(day,C.Tasks.Last());DeleteReminder();
        result=result&&Core.Read(Core.Settings).Tasks.Count==count;
        return result;
    }
}
}
