using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
namespace Liquid {
partial class Dock:Surface {
    List<TaskItem> tasks=new List<TaskItem>();
    List<Action> indicators=new List<Action>();
    List<Button> buttons=new List<Button>();
    List<string> order=new List<string>();
    readonly Dictionary<IntPtr,TaskItem> taskIndex=new Dictionary<IntPtr,TaskItem>();
    TextBlock hour,date,power,media;
    Button network;
    StackPanel track;
    Preview preview;
    DispatcherTimer hover,exit;
    double length=340;
    IntPtr front;
    bool vertical {get{return C.Side!=0;}}
    public Dock():base("Dock"){
        InitReveal();InitStatus();
        ToolTipService.SetInitialShowDelay(this,440);
        RefreshTips();
        MouseLeave+=delegate{Grow(-1);Dismiss();};
        AllowDrop=true;
        DragOver+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effects=DragDropEffects.Copy;};
        Drop+=delegate(object o,DragEventArgs e){
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null)foreach(string f in files)if(Shell.Local(f)&&(f.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))&&!C.Pins.Contains(f,StringComparer.OrdinalIgnoreCase))Pin(f);
        };
        if(Core.Testing)Scan();else if(!C.AutoHide&&!C.NoDock)Build();
    }
    string tipKey;
    void RefreshTips(){
        string key=Studio.Theme+"|"+Studio.Color;
        if(key==tipKey)return;
        tipKey=key;
        Resources[typeof(ToolTip)]=TipStyle();
    }
    internal static Style TipStyle(){
        var style=new Style(typeof(ToolTip));
        style.Setters.Add(new Setter(ForegroundProperty,ink));
        style.Setters.Add(new Setter(BackgroundProperty,PopupBrush));
        style.Setters.Add(new Setter(BorderBrushProperty,B("#6293AFC9")));
        style.Setters.Add(new Setter(FontSizeProperty,12d));
        style.Setters.Add(new Setter(Control.TemplateProperty,(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ToolTip'>
            <Border Padding='11,7' BorderThickness='1' CornerRadius='10' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}'>
            <TextBlock Text='{Binding Content, RelativeSource={RelativeSource TemplatedParent}}' MaxWidth='295' TextWrapping='Wrap' MaxHeight='100' TextTrimming='CharacterEllipsis'/>
            </Border></ControlTemplate>")));
        return style;
    }
    Button mediaArtwork;
    ImageSource dockCover;
    bool hasToggle,mediaDirty;
    public void MediaUpdated(){
        if(!IsVisible){mediaDirty=true;return;}
        SyncMedia();
    }
    // Consume changes before the first frame, including a stopped session.
    void SyncMedia(){
        mediaDirty=false;
        bool active=C.Media&&Music.Source!="";
        if(active!=(mediaArtwork!=null)||active&&hasToggle!=Music.Toggle){Build();return;}
        if(!active)return;
        if(dockCover!=Music.Cover){
            dockCover=Music.Cover;
            mediaArtwork.Content=Art(dockCover,30);
        }
        mediaArtwork.ToolTip=Music.Title;
        Tick();
    }
    bool scanning,pendingPackages;
    int scanVersion;
    internal void RefreshPackages(){
        foreach(var slot in slots.Values)
            if(slot.Image==null||AppCatalog.IsApp(slot.Key))slot.Next=DateTime.MinValue;
        if(Core.Testing){Scan(true);return;}
        RefreshTasks(true);
    }
    public void PollTasks(){RefreshTasks(false);}
    async void RefreshTasks(bool force){
        if(Core.Quitting||(!IsVisible&&!force))return;
        if(scanning){pendingPackages|=force;return;}
        scanning=true;
        int snapshot=scanVersion;
        try{
            var items=await System.Threading.Tasks.Task.Run(()=>Shell.Windows(null,false));
            if(snapshot!=scanVersion||Core.Quitting||(!IsVisible&&!force))return;
            foreach(var item in items){
                var key=AppCatalog.WindowKey(item.Path,item.AppId);
                item.Key=string.IsNullOrEmpty(key)?"#"+item.H:key.ToLowerInvariant();
            }
            ApplyTasks(items,force);
        }catch(Exception ex){Core.Error(ex);}finally{
            scanning=false;
            if(pendingPackages){pendingPackages=false;RefreshTasks(true);}
        }
    }
    internal bool NeedsPackageRefresh {get{return track!=null&&!C.NoDock&&(C.Pins.Any(AppCatalog.IsApp)||slots.Values.Any(slot=>slot.Image==null));}}
    public void Scan(){Scan(false);}
    public void Scan(bool force){
        scanVersion++;ApplyTasks(Shell.Windows(),force);
    }
    internal static bool SameTask(TaskItem a,TaskItem b){
        return a.H==b.H&&a.Pid==b.Pid&&a.AppId==b.AppId&&a.Path==b.Path&&a.Key==b.Key;
    }
    void ApplyTasks(List<TaskItem> next,bool force){
        var fg=Shell.GetForegroundWindow();
        bool rebuild=force||track==null||next.Count!=taskIndex.Count;
        if(!rebuild){
            foreach(var item in next){
                TaskItem previous;
                if(!taskIndex.TryGetValue(item.H,out previous)||!SameTask(item,previous)){rebuild=true;break;}
                previous.Title=item.Title;
            }
        }
        if(rebuild){
            taskIndex.Clear();
            foreach(var item in next)taskIndex[item.H]=item;
            tasks=next;front=fg;Build();
        }
        else{
            RetryIcons();
            if(fg!=front){front=fg;foreach(var update in indicators)update();}
            if(mediaDirty&&IsVisible)SyncMedia();
        }
    }
    public void Pin(string path){
        if(!AppCatalog.CanPin(path))return;
        var existing=AppCatalog.Existing(path);
        if(existing!=null)C.Pins.Remove(existing);
        else if(C.Pins.Count<50)C.Pins.Add(path);
        else{Core.Toast(L("En fazla 50 uygulama sabitlenebilir","Pin up to 50 apps"));return;}
        Core.Save();Build();
    }
    public void Position(bool motion){
        var a=WorkArea.DockBounds;double gap=C.Edge?0:C.BarGap,thick=56;
        Edge=C.Edge?(vertical?C.Side+2:2):0;Radius=C.Edge?19:32;
        var n=Math.Min(length,Math.Max(120,(vertical?a.Height:a.Width)-12));
        double x=vertical?(C.Side==1?a.Left+gap:a.Right-gap-thick):a.Left+(a.Width-n)*.5+Core.Shift;
        double y=vertical?a.Top+(a.Height-n)*.5+Core.Shift:a.Bottom-gap-thick;
        Place(x,y,vertical?thick:n,vertical?n:thick,motion?170:0);ClipPane();
    }
    ScaleTransform IconScale(int index){
        return (ScaleTransform)((Grid)buttons[index].Content).Children[0].RenderTransform;
    }
    // Hover only affects icon pixels. Keep the frame, hit areas and markers stationary.
    int lastZoom=-1;
    void Grow(int index){
        if(C.Reduced||C.Zoom==0||index==lastZoom)return;
        int previous=lastZoom;lastZoom=index;
        double zoom=C.Zoom/100d;
        for(int j=0;j<buttons.Count;j++){
            int distance=Math.Abs(index-j);
            if((index<0||distance>2)&&(previous<0||Math.Abs(previous-j)>2))continue;
            double factor=1+(index<0||distance>2?0:zoom*(distance==0?1:distance==1?.45:.13));
            var s=IconScale(j);
            foreach(var p in new[]{ScaleTransform.ScaleXProperty,ScaleTransform.ScaleYProperty}){
                double from=(double)s.GetValue(p);
                s.BeginAnimation(p,null);s.SetValue(p,factor);
                if(Math.Abs(from-factor)<.001)continue;
                var tween=new DoubleAnimation(from,factor,Studio.Duration(115)){FillBehavior=FillBehavior.Stop,EasingFunction=Studio.Ease(new QuadraticEase{EasingMode=EasingMode.EaseOut})};
                Timeline.SetDesiredFrameRate(tween,Displays.MotionRate);s.BeginAnimation(p,tween);
            }
            Panel.SetZIndex(buttons[j],index==j?3:1);
        }
    }
    internal async System.Threading.Tasks.Task<string> CheckHover(int zoom){
        if(!Core.Testing||buttons.Count==0)return "unavailable";
        int saved=C.Zoom,frames=0,changes=0;
        var box=Box;
        var origin=Frame.PointToScreen(new Point());
        var size=Frame.RenderSize;
        var button=buttons[0];
        var pos=button.PointToScreen(new Point());
        double peak=1;
        EventHandler sample=delegate{
            frames++;
            if(Box!=box||Frame.RenderSize!=size||Frame.PointToScreen(new Point())!=origin||
                buttons.Count==0||buttons[0]!=button||button.PointToScreen(new Point())!=pos)changes++;
            else peak=Math.Max(peak,IconScale(0).ScaleX);
        };
        C.Zoom=zoom;CompositionTarget.Rendering+=sample;
        try{
            foreach(int i in new[]{0,Math.Min(1,buttons.Count-1),-1}){
                Grow(i);await System.Threading.Tasks.Task.Delay(240);
            }
            bool ok=frames>0&&changes==0&&Math.Abs(peak-(1+zoom/100d))<.001&&Math.Abs(IconScale(0).ScaleX-1)<.001;
            return "zoom="+zoom+" frames="+frames+" layoutChanges="+changes+" peak="+peak+" passed="+ok;
        }finally{CompositionTarget.Rendering-=sample;C.Zoom=saved;}
    }
    int section;
    void Push(FrameworkElement e,double size){
        if(C.HiddenSections.Contains(section))return;
        e.Tag=section;
        if(vertical){e.Height=size;e.Width=46;}else e.Width=size;
        length+=size;track.Children.Add(e);
    }
    void Divide(){Push(new Border{Background=B("#4F9CAEC6"),Margin=vertical?new Thickness(10,5,10,5):new Thickness(5,10,5,10),Height=vertical?1:24,MaxHeight=vertical?1:24,MaxWidth=vertical?24:1},11);}
    public void Build(){
        RefreshTips();lastZoom=-1;BeginIcons();HidePreview();media=null;mediaArtwork=null;dockCover=null;mediaDirty=false;
        Body.Children.Clear();badges.Clear();indicators.Clear();buttons.Clear();length=23;
        track=new StackPanel{Orientation=vertical?Orientation.Vertical:Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        var logo=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,0H10V10H0Z M12,0H22V10H12Z M0,12H10V22H0Z M12,12H22V22H12Z"),Fill=ink};
        var start=Btn(logo,L("Başlat","Start"),Core.Launch,43,42);
        start.ContextMenu=new ContextMenu();
        start.ContextMenuOpening+=delegate{
            start.ContextMenu=Menu(Item(L("Pencereleri göster","Show windows"),delegate{DesktopPanels.Show(PanelKind.Windows,false);}),Item(L("Ayarlar","Settings"),Core.OpenSettings),Item(L("Masaüstünü göster","Show desktop"),delegate{Shell.Keys(91,68);}),Item(L("Çıkış","Exit"),Core.Quit));
        };
        section=0;Push(start,43);
        var keys=tasks.Select(x=>x.Key).Distinct().ToList();
        order.RemoveAll(k=>!keys.Contains(k));foreach(var k in keys)if(!order.Contains(k))order.Add(k);
        var all=C.Pins.Select(x=>x.ToLowerInvariant()).Concat(order).Distinct()
            .Where(k=>!C.HiddenSections.Contains(C.Pins.Contains(k,StringComparer.OrdinalIgnoreCase)?1:2)).ToArray();
        var available=(vertical?Core.Area.Height:Core.Area.Width)-480;
        int limit=Math.Max(2,(int)(available/47));
        foreach(var key in all.Take(limit)){section=C.Pins.Contains(key,StringComparer.OrdinalIgnoreCase)?1:2;AppButton(key);}
        section=C.HiddenSections.Contains(2)?1:2;
        if(all.Length>limit){
            var b=Glyph("\uE712",L("Diğer","More"),null);
            b.ContextMenu=new ContextMenu();
            b.ContextMenuOpening+=delegate{b.ContextMenu=MoreMenu(all.Skip(limit));};
            b.Click+=delegate{b.ContextMenu=MoreMenu(all.Skip(limit));b.ContextMenu.PlacementTarget=b;b.ContextMenu.Placement=System.Windows.Controls.Primitives.PlacementMode.Top;b.ContextMenu.IsOpen=true;};Push(b,38);
        }
        section=3;
        if(C.Media&&Music.Source!=""){
            Divide();
            hasToggle=Music.Toggle;dockCover=Music.Cover;mediaArtwork=Btn(Art(dockCover,30),Music.Title,delegate{Core.Top.Open(0,true);});Push(mediaArtwork,37);
            media=G(Music.Playing?"\uE769":"\uE768",13);
            if(Music.Toggle)Push(Btn(media,L("Oynat / Duraklat","Play / Pause"),delegate{Music.Control(0);}),25);
            Divide();
        }
        section=4;
        overflow=Glyph("\uE70E",L("Gizli simgeleri göster","Show hidden icons"),TrayClick);Push(overflow,27);
        section=5;network=Glyph("\uE774",L("Ağ","Network"),delegate{Pulse((TextBlock)network.Content);Core.Top.OpenQuick(0);});
        lastLink=-1;Push(network,31);
        section=6;Push(SpeakerButton(),34);
        section=7;
        var batteryButton=BatteryButton();
        if(Stats.Power!="")Push(batteryButton,vertical?49:71);
        section=8;hour=T(Core.Clock,vertical?10:13,1,true);date=T(Core.Date,11,.8);
        hour.TextAlignment=date.TextAlignment=TextAlignment.Center;
        Push(Btn(Col(hour,date),L("Takvim","Calendar"),delegate{Core.Top.Open(2,true);}),vertical?45:74);
        section=9;TransferChip();Push(BellButton(),33);
        section=10;Push(Btn(new Border{Width=3,Height=18,CornerRadius=new CornerRadius(2),Background=mist},L("Masaüstünü göster","Show desktop"),delegate{Shell.Keys(91,68);}),14);
        var sorted=track.Children.Cast<FrameworkElement>().OrderBy(e=>C.Sections.IndexOf((int)e.Tag)).ToArray();
        track.Children.Clear();foreach(var e in sorted)track.Children.Add(e);
        if(sorted.Length==0){section=0;track.Children.Add(Glyph("\uE713",L("Ayarlar","Settings"),Core.OpenSettings));length=65;}
        Body.Children.Add(new Viewbox{Child=track,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(6,3,6,3)});
        // Commit side changes before the first click. A later idle tick must
        // not treat a newly opened panel as belonging to the previous edge.
        if(this.available&&side!=C.Side)SetAvailable(true);
        FinishIcons();Position(IsLoaded);Tick();
        if(HasFlyout)Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(AlignControl));
    }
    string NameFor(string k){
        var t=tasks.FirstOrDefault(a=>a.Key==k);return t==null?AppCatalog.Title(k):t.Title;
    }
    void Select(string key){
        var list=tasks.Where(t=>t.Key==key).ToList();
        if(list.Count==0){AppCatalog.Open(key);return;}
        int focused=list.FindIndex(t=>t.H==Shell.GetForegroundWindow());
        var target=list[(focused+1)%list.Count];
        Shell.Switch(target.H,list.Count==1);
    }
    MenuItem TaskAction(string key,TaskItem[] items,bool force){
        var label=force?L("Görevi sonlandır","End task"):L("Pencereyi kapat","Close window");
        Action<TaskItem> execute=delegate(TaskItem item){
            HidePreview();
            if(!Shell.Windows().Any(t=>t.H==item.H&&t.Pid==item.Pid&&t.Key==key)){Scan();return;}
            if(force)Shell.ConfirmEnd(item);else Shell.RequestClose(item);
            Later(360,Scan);
        };
        var group=Item(label,delegate{if(items.Length==1)execute(items[0]);});
        var mark=G(force?"\uE7E8":"\uE711",14);
        mark.Foreground=force?B(Studio.Theme==4?"#B42742":"#FFADAB"):ink;
        group.Icon=mark;
        if(items.Length==1)return group;
        foreach(var t in items){
            string caption=t.Title.Length>52?t.Title.Substring(0,51)+"…":t.Title;
            group.Items.Add(Item(caption,delegate{execute(t);}));
        }
        return group;
    }
    internal UIElement PreviewIcon(TaskItem item){
        IconSlot slot;
        return slots.TryGetValue(item.Key,out slot)&&slot.Image!=null?
            (UIElement)new Image{Source=slot.Image,Width=36,Height=36}:G("\uE737");
    }
    void AppButton(string k){
        var list=tasks.Where(t=>t.Key==k).ToArray();
        var active=list.Any(t=>t.H==front);
        var content=new Grid{IsHitTestVisible=false};
        content.Children.Add(IconTile(k,list,30));
        content.Height=41;content.Width=40;
        if(list.Length>0)content.Children.Add(new Border{Height=3,Width=active?17:5,Background=active?accent:ink,CornerRadius=new CornerRadius(3),VerticalAlignment=VerticalAlignment.Bottom});
        if(C.Extras.Badges)Badge(content,k);
        int index=buttons.Count;
        var b=Btn(content,NameFor(k),delegate{HidePreview();Select(k);},46,44,active);
        if(!C.NoPreview&&list.Length>0)b.ToolTip=null;
        else b.ToolTipOpening+=delegate{b.ToolTip=NameFor(k);};
        var icon=content.Children[0];
        icon.RenderTransformOrigin=new Point(.5,.5);icon.RenderTransform=new ScaleTransform();

        if(list.Length>0)indicators.Add(delegate{
            bool selected=list.Any(t=>t.H==front);
            b.Background=selected?mist:Brushes.Transparent;
            var marker=(Border)content.Children[1];marker.Width=selected?17:5;marker.Background=selected?accent:ink;
        });
        bool pinned=C.Pins.Contains(k,StringComparer.OrdinalIgnoreCase);
        b.ContextMenu=new ContextMenu();
        b.ContextMenuOpening+=delegate{
            bool canPin=AppCatalog.CanPin(k);
            b.ContextMenu=Menu(!canPin?null:Item(pinned?L("Sabitlemeyi kaldır","Unpin"):L("Sabitle","Pin"),delegate{Pin(k);}),
                !canPin?null:Item(L("Yeni pencere","New window"),delegate{AppCatalog.Open(k);}),
                list.Length==0?null:TaskAction(k,list,false),
                list.Length==0?null:TaskAction(k,list,true));
        };
        b.MouseEnter+=delegate{
            Grow(index);if(hover!=null)hover.Stop();
            if(!C.NoPreview&&list.Length>0)hover=Later(420,delegate{if(b.IsMouseOver&&!b.ContextMenu.IsOpen){HidePreview();preview=new Preview(this,list,b);preview.Show();}});
        };
        b.MouseLeave+=delegate{Dismiss();if(C.Zoom>0&&!C.Reduced)Later(65,delegate{if(!buttons.Any(btn=>btn.IsMouseOver))Grow(-1);});};
        b.DragEnter+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop)&&list.Length>0)Shell.Switch(list[0].H,false);};
        if(pinned){
            Point down=new Point();
            b.PreviewMouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){down=e.GetPosition(this);};
            b.PreviewMouseMove+=delegate(object o,MouseEventArgs e){if(b.IsPressed&&(e.GetPosition(this)-down).Length>8){b.ReleaseMouseCapture();DragDrop.DoDragDrop(b,new DataObject("Liquid.Pin",k),DragDropEffects.Move);}};
            b.AllowDrop=true;
            b.Drop+=delegate(object o,DragEventArgs e){
                var from=e.Data.GetData("Liquid.Pin") as string;
                int i=C.Pins.FindIndex(x=>string.Equals(x,from,StringComparison.OrdinalIgnoreCase));
                if(i<0)return;int j=C.Pins.FindIndex(x=>string.Equals(x,k,StringComparison.OrdinalIgnoreCase));
                if(j<0||j==i)return;
                var p=C.Pins[i];C.Pins.RemoveAt(i);C.Pins.Insert(j,p);Core.Save();Build();e.Handled=true;
            };
        }
        buttons.Add(b);Push(b,47);
    }
    public void Tick(){
        if(hour==null)return;
        UpdateExtras();hour.Text=Core.Clock;date.Text=Core.Date;
        if((power.Text=="")!=(Stats.Power=="")){Build();return;}
        UpdateBattery();
        UpdateConnection();
        if(media!=null){string glyph=Music.Playing?"\uE769":"\uE768";if(media.Text!=glyph){media.Text=glyph;Pulse(media);}}
        if(preview!=null&&!preview.IsMouseOver&&!IsMouseOver)Dismiss();
    }
    public void Dismiss(){if(exit!=null)exit.Stop();exit=Later(300,delegate{if(preview!=null&&!preview.IsMouseOver)HidePreview();});}
    public void HidePreview(){if(hover!=null)hover.Stop();if(preview!=null){preview.Close();preview=null;}}
}
class Preview:Surface {
    List<IntPtr> tokens=new List<IntPtr>();
    public Preview(Dock dock,TaskItem[] tasks,Button owner):base("Preview"){
        AllowsTransparency=false;Background=PopupBrush;Density=255;Radius=19;
        int cols=Math.Min(tasks.Length,Math.Max(1,(int)((Core.Area.Width-36)/214)));
        int rows=Math.Min((tasks.Length+cols-1)/cols,Math.Max(1,(int)((Core.Area.Height-110)/158)));
        double w=214*cols+16,h=158*rows+16;
        Point p=owner.PointToScreen(new Point(0,0));
        double x=C.Side==0?p.X/Scale-w*.5+23:C.Side==1?dock.Box.Right+8:dock.Box.Left-w-8;
        double y=C.Side==0?dock.Box.Top-h-10:p.Y/Scale-h*.5;
        Place(Math.Max(Core.Area.Left,Math.Min(x,Core.Area.Right-w)),Math.Max(Core.Area.Top,Math.Min(y,Core.Area.Bottom-h)),w,h);
        var canvas=new Canvas();Body.Children.Add(canvas);
        int i=0;
        foreach(var task in tasks.Take(cols*rows)){
            var t=task;int a=12+i%cols*214,b=10+i/cols*158;
            var label=T(t.Title,12,1,true);label.Width=160;
            var close=Glyph("\uE711",L("Kapat","Close"),delegate{dock.HidePreview();Shell.RequestClose(t);},34,30);
            var head=Row(label,close);Canvas.SetLeft(head,a+6);Canvas.SetTop(head,b);canvas.Children.Add(head);
            var view=Btn(dock.PreviewIcon(t),t.Title,delegate{Shell.Switch(t.H,false);dock.HidePreview();},206,117,true);
            Canvas.SetLeft(view,a);Canvas.SetTop(view,b+32);canvas.Children.Add(view);
            Loaded+=delegate{var token=Shell.Thumb(Handle,t.H,(int)((a+4)*Scale),(int)((b+36)*Scale),(int)(198*Scale),(int)(109*Scale));if(token!=IntPtr.Zero)tokens.Add(token);};i++;
        }
        MouseLeave+=delegate{dock.Dismiss();};
        Closed+=delegate{foreach(var id in tokens)Shell.DwmUnregisterThumbnail(id);};
    }
}
}
