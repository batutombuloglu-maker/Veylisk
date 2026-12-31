using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Liquid {
partial class Island {
    internal bool StudyPage {get{return StudyLink.Available&&C.StudyLinkEnabled&&C.StudyPage;}}
    TextBlock studyTimer,studyWatch,studyFeedback;
    TextBox studyMinutes,studyQuestions;
    StudyState studyView;
    string studyNote;
    DateTime noteUntil;
    bool StudyEditing {get{return studyMinutes!=null&&(studyMinutes.IsKeyboardFocused||studyQuestions.IsKeyboardFocused);}}
    internal void RefreshStudy(){
        if(Expanded&&Page==6){
            var a=studyView;var b=StudyLink.State;
            // A timer update must not erase a task edit. Discard it on a changed
            // plan, saved totals, account/session, disconnect or date rollover.
            bool keep=StudyPage&&studyMinutes!=null&&a!=null&&b!=null&&b.position>0&&
                a.rev.Split('-')[0]==b.rev.Split('-')[0]&&a.date==b.date&&a.title==b.title&&
                a.done==b.done&&a.missed==b.missed&&a.total==b.total&&a.position==b.position&&
                a.minutes==b.minutes&&a.questions==b.questions&&!b.blocked;
            string min=keep?studyMinutes.Text:null,qs=keep?studyQuestions.Text:null;
            int focus=keep?(studyMinutes.IsKeyboardFocused?1:studyQuestions.IsKeyboardFocused?2:0):0;
            Rebuild(false);
            if(keep&&studyMinutes!=null){
                studyMinutes.Text=min;studyQuestions.Text=qs;
                if(focus!=0){
                    var box=focus==1?studyMinutes:studyQuestions;
                    box.Focus();box.CaretIndex=box.Text.Length;
                }
            }
        }else if(!Expanded)UpdateCompact();
    }
    internal void SelectStudy(bool second){
        if(second)C.StudyLinkEnabled=true;
        C.StudyPage=second;
        if(!Core.Testing)Core.Save();
        StudyLink.Check();
        Open(6,true);
    }
    void ClearStudyUI(){
        studyTimer=studyWatch=studyFeedback=null;
        studyView=null;studyMinutes=studyQuestions=null;
    }
    internal void StudyResult(string result){
        studyNote=result=="ok"?L("Kaydedildi","Saved"):result=="busy"?L("Gönderiliyor…","Sending…"):
            result=="changed"?L("Görev veya sayaç değişti. Tekrar kontrol et.","Study data changed. Check again."):
            result=="input"?L("0–1440 dk ve 0–100000 soru gir.","Use 0–1440 min and 0–100000 questions."):
            result=="open"?L("Procats açılamadı.","Could not open Procats."):L("Procats’ta kaydı kontrol et.","Check the record in Procats.");
        noteUntil=DateTime.UtcNow.AddSeconds(result=="ok"?2:5);
        StudyTick();
    }
    internal static string StudyClock(double seconds){
        var t=TimeSpan.FromSeconds(Math.Max(0,Math.Min(seconds,315360000)));
        return (t.TotalHours>=1?((int)t.TotalHours).ToString("00")+":":"")+t.Minutes.ToString("00")+":"+t.Seconds.ToString("00");
    }
    static string StudyTitle(StudyState s){
        return s.phase=="rest"?L("Mola","Break"):s.phase=="wait"?L("Başlamasına","Starts in"):
            string.IsNullOrWhiteSpace(s.subject)?L("Odak","Focus"):s.subject;
    }
    void StudyTick(){
        var s=StudyLink.State;
        if(studyTimer!=null&&s!=null){
            studyTimer.Text=StudyClock(s.Left);
            studyWatch.Text=StudyClock(s.Elapsed);
        }
        if(studyFeedback!=null)studyFeedback.Text=DateTime.UtcNow<noteUntil?studyNote:
            s!=null&&s.blocked?L("Procats’ta eşitlemeyi kontrol et.","Check sync in Procats."):
            s!=null&&s.position>0?L("Görev toplamları  ·  Sayaç ayrı kaydedilir","Task totals  ·  Timer logged separately"):"";
    }
    UIElement FocusPages(){
        if(!StudyLink.Available)return FocusPanel();
        bool second=StudyPage;
        var title=T(second?"Procats":"Veylisk",16,1,true);title.Width=295;
        var number=T(second?"2 / 2":"1 / 2",13,1,true);number.Foreground=accent;
        var nav=Btn(Row(G("\uE76B",11),Space(12),number,Space(12),G("\uE76C",11)),
            second?"Veylisk":"Procats",delegate{SelectStudy(!second);},106,31,true);
        var mark=G(second?"\uE82D":"\uE916",18);mark.Foreground=accent;
        var head=Row(Space(6),mark,Space(10),title,nav);
        FrameworkElement body=(FrameworkElement)(second?StudyContent():FocusPanel());
        body.HorizontalAlignment=HorizontalAlignment.Center;
        return Col(head,Space(1,10),body);
    }
    TextBox StudyNumber(int value,string label){
        var field=Field(value.ToString(CultureInfo.InvariantCulture),64);
        field.Height=32;field.MaxLength=6;field.ToolTip=label;field.TextAlignment=TextAlignment.Center;
        System.Windows.Automation.AutomationProperties.SetName(field,label);
        field.Background=Brushes.Transparent;
        field.GotKeyboardFocus+=delegate{field.SelectAll();};
        field.KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Key==Key.Enter){e.Handled=true;SaveStudy(studyView,"save");}
        };
        return field;
    }
    void SaveStudy(StudyState state,string op){
        int m,q;
        if(studyMinutes==null||!int.TryParse(studyMinutes.Text,NumberStyles.None,CultureInfo.InvariantCulture,out m)
            ||!int.TryParse(studyQuestions.Text,NumberStyles.None,CultureInfo.InvariantCulture,out q)
            ||m>1440||q>100000){StudyResult("input");return;}
        StudyLink.Send(state,op,m,q);
    }
    UIElement StudyContent(){
        var s=StudyLink.State;
        studyView=s;
        studyFeedback=T("",11,.8);studyFeedback.HorizontalAlignment=HorizontalAlignment.Center;
        if(s==null){
            var label=T(L("Procats bağlantısı bekleniyor","Waiting for Procats"),17,1,true);
            var hint=T(L("Bilgisayarında Procats’ı açıp planına geç.","Open your study plan in Procats for Windows."),13,.74);
            var open=Btn(L("Procats’ı aç","Open Procats"),"Procats",StudyLink.OpenApp,150,36,true);
            label.HorizontalAlignment=hint.HorizontalAlignment=HorizontalAlignment.Center;
            return Col(Space(1,20),label,Space(1,7),hint,Space(1,16),open,Space(1,12),studyFeedback);
        }
        string round=s.round>0?"  ·  "+s.round+" / "+(s.rounds==0?"∞":s.rounds.ToString()):"";
        var subject=T(StudyTitle(s)+round,13,1,true);subject.Foreground=accent;subject.Width=200;
        studyTimer=T("",26,1,true);studyTimer.Width=117;
        var clock=Row(studyTimer);
        if(s.running||s.seconds>0){
            clock.Children.Add(Glyph(s.running?"\uE769":"\uE768",s.running?L("Duraklat","Pause"):L("Başlat","Start"),
                delegate{StudyLink.Send(s,s.running?"pause":"start");},38,34));
            clock.Children.Add(Glyph("\uE71A",L("Bitir ve sıfırla","End and reset"),delegate{StudyLink.Send(s,"reset");},38,34));
        }else{
            clock.Children.Add(Btn("5′","5 min",delegate{StudyLink.Send(s,"five");},36,30,true));
            clock.Children.Add(Space(4));clock.Children.Add(Btn("25′","25 min",delegate{StudyLink.Send(s,"twentyFive");},40,30,true));
        }
        var focus=Tile(Col(subject,Space(1,4),clock),226,77);
        studyWatch=T("",20,1,true);studyWatch.Width=108;
        var control=Glyph(s.watch?"\uE769":"\uE768",s.watch?L("Duraklat","Pause"):L("Başlat","Start"),
             delegate{StudyLink.Send(s,s.watch?"watchPause":"watchStart");},33,34);
        var reset=Glyph("\uE72C",L("Sıfırla","Reset"),delegate{StudyLink.Send(s,"watchReset");},33,34);
        reset.IsEnabled=!s.watch&&s.saved>0;reset.Opacity=reset.IsEnabled?1:.35;
        var sw=Tile(Col(T(L("Kronometre","Stopwatch"),13,.8,true),Space(1,4),Row(studyWatch,control,reset)),202,77);
        var progress=T(L("Bugün","Today")+"   "+s.done+" / "+s.total+L(" tamamlandı"," done")+
            (s.missed>0?"  ·  "+s.missed+L(" yapılmadı"," missed"):""),12,.85,true);
        progress.Width=293;
        var index=T(s.position==0?"":L("Görev ","Task ")+s.position+" / "+s.total,12,1,true);
        index.Width=103;index.TextAlignment=TextAlignment.Right;index.Foreground=accent;
        var heading=Row(progress,index);
        var line=T(s.total==0?L("Bugün için görev yok.","No tasks for today."):s.position==0?
            L("İşaretlenmemiş görev kalmadı.","All tasks have been marked."):s.title,17,1,true);
        line.Width=396;line.ToolTip=line.Text;
        var card=Col(heading,Space(1,5),line);
        if(s.position>0){
            studyMinutes=StudyNumber(s.minutes,L("Dakika","Minutes"));
            studyQuestions=StudyNumber(s.questions,L("Soru","Questions"));
            var save=Btn(L("Kaydet","Save"),null,delegate{SaveStudy(s,"save");},92,32,true);
            var done=Btn(Row(G("\uE73E",14),Space(8),T(L("Yapıldı","Done"),13,1,true)),null,delegate{SaveStudy(s,"done");},193,34,true);
            done.Background=B(Studio.Theme==4?"#33147764":"#423ADBC6");
            var miss=Btn(Row(G("\uE711",13),Space(8),T(L("Yapılmadı","Missed"),13,1,true)),null,delegate{SaveStudy(s,"miss");},193,34,true);
            Func<TextBox,Border> input=box=>new Border{Child=box,CornerRadius=new CornerRadius(8),Background=mist};
            var fields=Row(input(studyMinutes),Space(7),T(L("dk","min"),13,.86),Space(22),input(studyQuestions),Space(7),T(L("soru","questions"),13,.86));
            fields.Width=304;
            card.Children.Add(Space(1,12));card.Children.Add(Row(fields,save));
            card.Children.Add(Space(1,10));card.Children.Add(Row(done,Space(10),miss));
        }
        var task=Tile(card,436,double.NaN);task.Padding=new Thickness(20,12,20,13);
        var content=Col(Row(focus,sw),task);
        content.IsEnabled=!s.blocked;
        return Col(content,Space(1,5),studyFeedback);
    }
}
}
