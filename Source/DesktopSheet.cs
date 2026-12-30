using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Liquid {
partial class Dock {
    internal ImageSource PanelIcon(string key){
        IconSlot slot;
        return slots.TryGetValue(key,out slot)&&slot.Image!=null?slot.Image:ShellImages.Cached(key);
    }
}
sealed class DesktopSheet:Surface {
    internal readonly PanelKind Kind;
    readonly List<IntPtr> thumbs=new List<IntPtr>();
    readonly List<Button> cards=new List<Button>();
    List<TaskItem> tasks;
    bool closed;
    int page,revision;
    DateTime month=DateTime.Today;
    ScrollViewer notices;
    TextBlock countText;
    Border tools,calendar;
    DateTime shownDate;
    readonly Dictionary<AlertRecord,Border> rows=new Dictionary<AlertRecord,Border>();
    AlertRecord newest;
    bool muted,privacy,canClear;
    internal int MonthBuilds {get;private set;}
    internal int NoticeBuilds {get;private set;}
    internal int NoticeCount {get{return rows.Count;}}
    internal int ThumbCount {get{return thumbs.Count;}}
    internal int CardCount {get{return cards.Count;}}
    internal DesktopSheet(PanelKind kind):base(kind==PanelKind.Windows?"Task view":"Notifications",false){
        Kind=kind;Radius=24;Density=252;
        var a=Core.Area;
        if(kind==PanelKind.Windows){
            AllowsTransparency=false;Background=PopupBrush;
            double width=Math.Min(960,a.Width-32),height=Math.Min(584,a.Height-32);
            Place(a.Left+(a.Width-width)/2,a.Top+(a.Height-height)/2,width,height);
            Body.Children.Add(T(L("Pencereler yükleniyor…","Loading windows…"),16));
            PreviewKeyDown+=Navigate;
        }else{
            double width=Math.Min(392,a.Width-32),height=Math.Min(686,a.Height-32);
            Place(a.Right-width-16,a.Top+(a.Height-height)/2,width,height);
            countText=T("0",14,.8);countText.Width=24;
            var header=Row(Heading(L("Bildirimler","Notifications"),280),countText,Island.Space(12),ExitButton());
            notices=Scroll(Col());notices.Width=350;notices.Height=Math.Max(185,height-412);
            tools=new Border();calendar=new Border();
            ContentBox(Col(header,Island.Space(1,10),tools,Island.Space(1,10),notices,
                new Border{Height=1,Background=mist,Margin=new Thickness(0,10,0,9)},calendar));
            RefreshAlerts();
        }
        Loaded+=delegate{
            if(!C.Reduced){Body.Opacity=.72;Animate(Body,OpacityProperty,1,105);}
            if(kind==PanelKind.Windows)LoadTasks();
        };
        Deactivated+=delegate{Dispatcher.BeginInvoke(new Action(delegate{if(!closed&&!IsActive)Close();}));};
        Closed+=delegate{closed=true;Release();tasks=null;Body.Children.Clear();notices=null;rows.Clear();newest=null;calendar=tools=null;countText=null;};
    }
    Button ExitButton(){return Glyph("\uE711",L("Kapat","Close"),Close,34,34);}
    void ContentBox(FrameworkElement child){
        Body.Children.Clear();
        Body.Children.Add(new Viewbox{Child=child,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(14)});
    }
    static TextBlock Heading(string title,double width){
        var t=T(title,18,1,true);t.Width=width;return t;
    }
    internal static DateTime FirstCell(DateTime value){
        var start=new DateTime(value.Year,value.Month,1);
        return start.AddDays(-((int)start.DayOfWeek+6)%7);
    }
    internal void MoveMonth(int delta){
        if(delta==0)month=DateTime.Today;
        else if(delta<0?month.Year>2:month.Year<9998)month=month.AddMonths(delta);
        BuildMonth();
    }
    internal void CheckDate(){
        if(!closed&&Kind==PanelKind.Alerts&&DateTime.Today!=shownDate)RefreshAlerts();
    }
    internal void RefreshAlerts(){
        if(closed||Kind!=PanelKind.Alerts)return;
        var history=AlertHub.History;
        int count=history.Count;
        bool rollover=shownDate!=DateTime.Today;
        if(rollover){
            if(month.Date==shownDate)month=DateTime.Today;
            shownDate=DateTime.Today;
            BuildMonth();
        }
        if(tools.Child==null||muted!=AlertHub.Quiet||privacy!=C.PrivateAlerts||canClear!=(count>0)){
            muted=AlertHub.Quiet;privacy=C.PrivateAlerts;canClear=count>0;
            tools.Child=NoticeList.Toolbar(350);
        }
        // Alerts are inserted at the front and removed individually or as a batch.
        // A full list can rotate without changing its count.
        var first=count==0?null:history[0];
        if(!rollover&&newest==first&&rows.Count==count)return;
        newest=first;NoticeBuilds++;
        AlertHub.MarkRead();Core.Bar.RefreshBell();
        countText.Text=count.ToString();
        double offset=notices.VerticalOffset;
        ((StackPanel)notices.Content).Children.Clear();
        foreach(var old in new List<AlertRecord>(rows.Keys))if(!history.Contains(old))rows.Remove(old);
        notices.Content=NoticeList.Cards(336,Close,rows);
        if(offset>0)notices.ScrollToVerticalOffset(offset);
    }
    void BuildMonth(){
        MonthBuilds++;
        var title=Core.Culture.TextInfo.ToTitleCase(month.ToString("MMMM yyyy",Core.Culture));
        var nav=Row(Heading(title,196),Btn(L("Bugün","Today"),null,delegate{MoveMonth(0);},76,30,true),
            Glyph("\uE76B",L("Önceki ay","Previous month"),delegate{MoveMonth(-1);}),
            Glyph("\uE76C",L("Sonraki ay","Next month"),delegate{MoveMonth(1);}));
        var grid=new UniformGrid{Columns=7,Width=350};
        var first=FirstCell(month);
        for(int i=0;i<7;i++){
            var label=T(first.AddDays(i).ToString("ddd",Core.Culture),12,.74,true);
            label.TextAlignment=TextAlignment.Center;label.Height=30;grid.Children.Add(label);
        }
        for(int i=0;i<42;i++){
            var day=first.AddDays(i);
            bool today=day==DateTime.Today;
            var text=T(day.Day.ToString(),13,day.Month==month.Month?1:.42,today);
            if(today)text.Foreground=B("#102134");
            else if(i%7>=5)text.Foreground=Studio.Theme==4?B("#984419"):B("#FFC99C");
            var b=Btn(text,day.ToString("D",Core.Culture),delegate{Close();Core.Top.ShowDay(day);},44,29);
            if(today)b.Background=B("#84EBDC");
            grid.Children.Add(b);
        }
        calendar.Child=Col(nav,grid);
    }
    async void LoadTasks(){
        var list=await Task.Run(()=>Shell.Windows(null,false));
        Present(list);
    }
    internal void Present(List<TaskItem> list){
        if(closed)return;
        tasks=list;
        ShowPage(0);
    }
    void Release(){
        revision++;
        foreach(var token in thumbs)Shell.DwmUnregisterThumbnail(token);
        thumbs.Clear();cards.Clear();
    }
    void Attach(Border box,TaskItem task,int version){
        if(closed||revision!=version||!IsVisible||!box.IsLoaded||C.NoPreview||!Shell.SameWindow(task)||Shell.IsIconic(task.H))return;
        var origin=box.PointToScreen(new Point())-Body.PointToScreen(new Point());
        var size=box.PointToScreen(new Point(box.ActualWidth,box.ActualHeight))-box.PointToScreen(new Point());
        var token=Shell.Thumb(Handle,task.H,(int)origin.X,(int)origin.Y,(int)size.X,(int)size.Y);
        if(token!=IntPtr.Zero){thumbs.Add(token);box.Child=null;}
    }
    void SelectTask(TaskItem task){
        if(!Shell.SameWindow(task)){LoadTasks();return;}
        Close();if(!Core.Testing)Shell.Switch(task.H,false);
    }
    void AddCard(TaskItem task,UniformGrid grid,double width,double height){
        var key=AppCatalog.WindowKey(task.Path,task.AppId);
        var source=Core.Bar.PanelIcon(string.IsNullOrEmpty(key)?task.Key:key.ToLowerInvariant());
        UIElement icon=source==null?(UIElement)G("\uE737",16):new Image{Source=source,Width=18,Height=18};
        var title=T(task.Title,13,1,true);title.Width=width-62;
        var box=new Border{Width=width-30,Height=height-59,Background=mist,CornerRadius=new CornerRadius(8)};
        box.Child=source==null?(UIElement)G("\uE737",32):new Image{Source=source,Width=42,Height=42};
        var button=Btn(Col(Row(icon,Island.Space(9),title),Island.Space(1,9),box),task.Title,delegate{SelectTask(task);},width-10,height-10,true);
        button.GotKeyboardFocus+=delegate{button.Background=B(Studio.Theme==4?"#382152A5":"#4381EBDE");};
        button.LostKeyboardFocus+=delegate{button.Background=mist;};
        cards.Add(button);grid.Children.Add(button);
        var version=revision;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(delegate{Attach(box,task,version);}));
    }
    static Button DesktopButton(string label,byte key,double w){
        return Btn(label,null,delegate{DesktopPanels.Close();if(!Core.Testing)Shell.Keys(91,17,key);},w,36,true);
    }
    internal void ShowPage(int index){
        if(tasks==null||closed)return;
        Release();
        int pages=Math.Max(1,(tasks.Count+5)/6);
        page=Math.Max(0,Math.Min(index,pages-1));
        int count=Math.Min(6,tasks.Count-page*6);
        int cols=count<3?Math.Max(1,count):3;
        var grid=new UniformGrid{Columns=cols,Rows=count>3?2:1,Width=910,Height=408};
        for(int i=0;i<count;i++)AddCard(tasks[page*6+i],grid,910.0/cols,408.0/grid.Rows);
        if(count==0){var hint=T(L("Açık pencere yok","No open windows"),17,.8);hint.TextAlignment=TextAlignment.Center;grid.Children.Add(hint);}
        var prev=Glyph("\uE76B",L("Önceki sayfa","Previous page"),delegate{ShowPage(page-1);});
        var next=Glyph("\uE76C",L("Sonraki sayfa","Next page"),delegate{ShowPage(page+1);});
        prev.IsEnabled=page>0;next.IsEnabled=page+1<pages;
        var label=T((page+1)+" / "+pages,14,.9);label.Width=70;label.TextAlignment=TextAlignment.Center;
        var head=Row(Island.Space(7),Heading(L("Pencereler","Windows")+"  ·  "+tasks.Count,703),prev,label,next,Island.Space(12),ExitButton());
        var foot=Row(Island.Space(6),Heading(L("Sanal masaüstleri","Virtual desktops"),388),
            DesktopButton(L("←  Önceki","←  Previous"),37,145),Island.Space(8),DesktopButton(L("Sonraki  →","Next  →"),39,145),
            Island.Space(8),DesktopButton(L("＋  Yeni masaüstü","＋  New desktop"),68,204));
        ContentBox(Col(head,Island.Space(1,11),grid,Island.Space(1,14),foot));
        if(count>0)cards[0].Focus();
    }
    void Navigate(object sender,KeyEventArgs e){
        if(tasks==null||closed)return;
        if(e.Key==Key.PageDown||e.Key==Key.PageUp){
            ShowPage(page+(e.Key==Key.PageDown?1:-1));e.Handled=true;return;
        }
        int at=cards.IndexOf(Keyboard.FocusedElement as Button);
        if(at<0)return;
        int delta=e.Key==Key.Left?-1:e.Key==Key.Right?1:e.Key==Key.Up?-3:e.Key==Key.Down?3:0;
        if(delta!=0){cards[Math.Max(0,Math.Min(cards.Count-1,at+delta))].Focus();e.Handled=true;}
    }
}
}
