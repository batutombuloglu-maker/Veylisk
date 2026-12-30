using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Markup;
namespace Liquid {
class Surface:Window {
    public static Config C {get{return Core.C;}}
    public static string L(string a,string b){return Core.L(a,b);}
    public static string[] Themes={"Liquid Glass","Candy Glass","Acrylic","Pure Black","Pure White","Graphite","Rosé","Lavender","Sakura","Peach","Custom"};
    public static string[] Tints={"#101A2D","#432A65","#282838","#000000","#FFFFFF","#272B30","#692940","#4D4179","#742E58","#854432"};
    public static Color ColorOf(string s){return (Color)ColorConverter.ConvertFromString(s);}
    static readonly System.Collections.Generic.Dictionary<string,Brush> palette=new System.Collections.Generic.Dictionary<string,Brush>();
    public static Brush B(string s){
        Brush old;if(palette.TryGetValue(s,out old))return old;
        var b=new SolidColorBrush(ColorOf(s));b.Freeze();
        if(palette.Count<160)palette[s]=b;
        return b;
    }
    protected Brush InkForTile {get{return (Tint==4)?B("#101424"):ink;}}
    protected static Brush ink {get{return Studio.Theme==4?B("#101424"):B("#FAFCFF");}}
    protected static Brush mist {get{return Studio.Theme==4?B("#180A1237"):B("#18FFFFFF");}}
    protected static Brush accent {get{return Studio.Theme==4?B("#2152A5"):B("#81EBDE");}}
    public static double Scale=1;
    public IntPtr Handle;
    public Grid Body=new Grid();
    Border pane=new Border(),glint=new Border();
    bool passive;
    public int Edge;
    public double Radius=26;
    public double Density=0;
    public int Tint=-1;
    public bool Composed;
    public readonly Grid Frame=new Grid();
    public Rect Box {get;private set;}
    bool Elastic {get{return ((this is Island||this is Dock)&&C.Blur==0)||(this is Dock&&C.AutoHide);}}
    public int SizeEvents;
    
    public Surface(string title,bool noFocus=true,bool top=true){
        Title="Veylisk · "+title;
        Closed+=delegate{Handle=IntPtr.Zero;};
        passive=noFocus;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=top;
        ShowActivated=!noFocus;FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI");
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        Width=200;Height=48;UseLayoutRounding=true;WindowStartupLocation=WindowStartupLocation.Manual;
        var frame=Frame;
        frame.Children.Add(pane);frame.Children.Add(glint);frame.Children.Add(Body);
        var host=new Grid();
        host.Children.Add(frame);Content=host;
        Frame.SizeChanged+=delegate{ClipPane();};
        SourceInitialized+=delegate{
            Handle=new WindowInteropHelper(this).Handle;
            Shell.Tool(Handle,passive); Paint();
        };
        SizeChanged+=delegate{SizeEvents++;};
        PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape)Escape();};
    }
    protected virtual void Escape(){Close();}
    public void ClipPane(){
        double w=Frame.ActualWidth,h=Frame.ActualHeight;
        if(Handle==IntPtr.Zero||w<1||h<1)return;
        double r=Math.Min(Radius,Math.Min(w,h)/2);
        var cr=new CornerRadius(Edge==1||Edge==3?0:r,Edge==1||Edge==4?0:r,Edge==2||Edge==4?0:r,Edge==2||Edge==3?0:r);
        if(pane.CornerRadius!=cr)pane.CornerRadius=glint.CornerRadius=cr;
        if(!AllowsTransparency||Composed)Shell.Clip(Handle,(int)Math.Round(w*Scale),(int)Math.Round(h*Scale),(int)Math.Round(r*Scale),Edge);
    }
    int lastTint=-1,lastAlpha=-1;
    string lastCustom;
    public void Paint(){
        int i=Tint<0?Studio.Theme:Tint;
        bool pure=i==3||i==4;
        int mode=pure||C.Blur==0||C.Quality==0?0:C.Blur==2||i==2?4:3;
        bool was=Composed;
        if(!AllowsTransparency||this is Dock&&C.AutoHide)mode=0;
        Composed=Handle!=IntPtr.Zero&&mode!=0&&Shell.Glass(Handle,mode);
        if(was&&!Composed){Shell.Glass(Handle,0);Shell.Unclip(Handle);}
        bool ok=Composed||C.Blur==0||this is Dock&&C.AutoHide;
        var c=ColorOf(i==10?Studio.Color:Tints[i]);
        c.A=(byte)(pure?255:Math.Max(ok&&mode>0?0:205,Density>0?Density:C.Opacity));
        if(this is Island&&((Island)this).Expanded&&c.A<248)c.A=248;
        if(lastTint==i&&lastAlpha==c.A&&lastCustom==Studio.Color){ClipPane();return;}
        lastTint=i;lastAlpha=c.A;lastCustom=Studio.Color;
        var bg=new LinearGradientBrush(c,c,90);
        var shine=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.18,1)};
        shine.GradientStops.Add(new GradientStop(ColorOf("#38FFFFFF"),0));
        shine.GradientStops.Add(new GradientStop(ColorOf("#0AFFFFFF"),.34));
        shine.GradientStops.Add(new GradientStop(ColorOf("#10000920"),.73));
        shine.GradientStops.Add(new GradientStop(ColorOf("#16D6F5FF"),1));
        bg.Freeze();shine.Freeze();
        pane.Background=bg;glint.Background=pure?null:shine;
        var edge=new LinearGradientBrush{StartPoint=new Point(.08,0),EndPoint=new Point(.91,1)};
        string[] strokes={"#C8FFFFFF","#30DEFFFF","#6090C4FF","#18D0E7FF","#9DFBFAFF"};
        for(int j=0;j<5;j++)edge.GradientStops.Add(new GradientStop(ColorOf(strokes[j]),j*.25));
        edge.Freeze();glint.BorderBrush=edge;glint.BorderThickness=new Thickness(1);
        ClipPane();
    }
    public static void Animate(FrameworkElement el,DependencyProperty prop,double to,int ms,int delay=0){
        double old=(double)el.GetValue(prop);
        if(C.Reduced||double.IsNaN(old)||Math.Abs(old-to)<.002){
            el.BeginAnimation(prop,null);el.SetValue(prop,to);return;
        }
        var a=new DoubleAnimation(old,to,Studio.Duration(ms)){EasingFunction=Studio.Ease(new QuarticEase{EasingMode=EasingMode.EaseOut}),FillBehavior=FillBehavior.HoldEnd,BeginTime=TimeSpan.FromMilliseconds(delay)};
        Timeline.SetDesiredFrameRate(a,Displays.MotionRate);
        el.BeginAnimation(prop,a);
    }
    // Animate a retained rounded rectangle. Text, icons and sliders stay at their
    // final size, rather than invalidating measure/arrange on every frame.
    sealed class Transition:FrameworkElement {
        internal RectangleGeometry Path;
        internal Brush Fill,Shine;
        internal Pen Stroke;
        protected override void OnRender(DrawingContext dc){
            dc.DrawGeometry(Fill,null,Path);dc.DrawGeometry(Shine,Stroke,Path);
        }
    }
    Transition changing;
    internal double RenderWidth {get{return changing==null?Frame.ActualWidth:changing.Path.Rect.Width;}}
    void EndTransition(){
        if(changing==null)return;
        Frame.Children.Remove(changing);
        changing=null;Body.Clip=null;
        pane.Visibility=glint.Visibility=Visibility.Visible;
    }
    void MoveShape(double fromW,double fromH,double w,double h,int anchor,int ms){
        var from=new Rect(anchor==1?0:anchor==2?w-fromW:(w-fromW)/2,anchor==0?0:(h-fromH)/2,fromW,fromH);
        var to=new Rect(0,0,w,h);
        var outline=new RectangleGeometry(to,Radius,Radius);
        var view=changing=new Transition{Path=outline,Fill=pane.Background,Shine=glint.Background,
            Stroke=new Pen(glint.BorderBrush,1),IsHitTestVisible=false};
        Frame.Children.Insert(0,view);
        pane.Visibility=glint.Visibility=Visibility.Hidden;
        // When collapsing, the new content already fits the final bounds.
        if(fromW<w||fromH<h)Body.Clip=outline;
        var motion=new RectAnimation(from,to,Studio.Duration(ms)){
            EasingFunction=Studio.Ease(new QuarticEase{EasingMode=EasingMode.EaseOut}),FillBehavior=FillBehavior.Stop};
        Timeline.SetDesiredFrameRate(motion,Displays.MotionRate);
        motion.Completed+=delegate{if(changing==view)EndTransition();};
        outline.BeginAnimation(RectangleGeometry.RectProperty,motion);
    }
    // Alpha-zero pixels of a layered HWND pass through to windows below.
    // Only the material changes size. The host stays anchored for the entire gesture.
    protected void Place(double x,double y,double w,double h,int ms=0){
        var target=new Rect(x,y,w,h);
        bool animated=Elastic&&IsLoaded&&IsVisible&&ms>0&&!C.Reduced;
        bool island=this is Island;
        int anchor=island?(Core.Game?0:C.Anchor):C.Side;
        double hw=w,hh=h;
        if(Elastic){
            if(island){
                // Keep the padded animation host while interactive. At rest allocate
                // only the visible capsule, including any current notification.
                if(!Launcher.Standby||((Island)this).Expanded){hw=Math.Max(578,w);hh=Math.Max(496,h);}
            }
            else if(anchor==0){hw=Math.Max(w,Math.Min(Core.Bounds.Width,Math.Max(920,w+80)));hh=86;}
            else{hw=86;hh=Math.Max(h,Math.Min(Core.Bounds.Height,Math.Max(790,h+80)));}
            x-=anchor==1?0:anchor==2?hw-w:(hw-w)/2;
            y-=anchor!=0?(hh-h)/2:island?0:hh-h;
        }
        bool unchanged=Box==target&&Width==hw&&Height==hh&&Left==x&&Top==y;
        Box=target;
        if(unchanged&&(!Elastic||ms>0))return;
        double oldWidth=RenderWidth,oldHeight=changing==null?Frame.ActualHeight:changing.Path.Rect.Height;
        EndTransition();
        Frame.HorizontalAlignment=!Elastic?HorizontalAlignment.Stretch:anchor==0?HorizontalAlignment.Center:anchor==1?HorizontalAlignment.Left:HorizontalAlignment.Right;
        Frame.VerticalAlignment=!Elastic?VerticalAlignment.Stretch:anchor!=0?VerticalAlignment.Center:island?VerticalAlignment.Top:VerticalAlignment.Bottom;
        if(Width!=hw)Width=hw;if(Height!=hh)Height=hh;
        if(Left!=x)Left=x;if(Top!=y)Top=y;
        if(!Elastic){
            Frame.BeginAnimation(WidthProperty,null);Frame.BeginAnimation(HeightProperty,null);
            Frame.Width=Frame.Height=double.NaN;return;
        }
        if(animated&&Edge==0&&oldWidth>1&&oldHeight>1&&(island||anchor==0&&Math.Abs(oldHeight-h)<1)){
            Frame.BeginAnimation(WidthProperty,null);Frame.BeginAnimation(HeightProperty,null);
            Frame.Width=w;Frame.Height=h;
            if(Math.Abs(w-oldWidth)>1||Math.Abs(h-oldHeight)>1)MoveShape(oldWidth,oldHeight,w,h,anchor,ms);
        }else if(!animated){
            Frame.BeginAnimation(WidthProperty,null);Frame.BeginAnimation(HeightProperty,null);
            Frame.Width=w;Frame.Height=h;
        }else{
            Animate(Frame,WidthProperty,w,ms);Animate(Frame,HeightProperty,h,ms);
        }
    }
    protected static DispatcherTimer Later(int ms,Action act){
        var timer=new DispatcherTimer{Interval=Displays.Duration(ms)};
        timer.Tick+=delegate{timer.Stop();act();};timer.Start();return timer;
    }
    static readonly FontFamily Symbols=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    protected static TextBlock T(string s,double size=14,double opacity=1,bool bold=false){
        return new TextBlock{Text=s,FontSize=size,Foreground=ink,Opacity=opacity,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    }
    protected static TextBlock G(string glyph,double size=17){
        var t=T(glyph,size);t.FontFamily=Symbols;t.HorizontalAlignment=HorizontalAlignment.Center;return t;
    }
    protected static StackPanel Row(params UIElement[] children){
        var s=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(var child in children)s.Children.Add(child);return s;
    }
    protected static StackPanel Col(params UIElement[] children){
        var s=new StackPanel{VerticalAlignment=VerticalAlignment.Center};foreach(var child in children)s.Children.Add(child);return s;
    }
    protected static Border Tile(UIElement child,double w=double.NaN,double h=double.NaN,double r=16){
        return new Border{Background=mist,Child=child,Width=w,Height=h,CornerRadius=new CornerRadius(r),Padding=new Thickness(12,6,12,6),Margin=new Thickness(4)};
    }
    private static readonly Lazy<Style> ScrollStyle=new Lazy<Style>(()=>(Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollViewer'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollViewer'>
      <Grid><ScrollContentPresenter x:Name='PART_ScrollContentPresenter' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Margin='0,0,9,0'/>
        <ScrollBar Name='PART_VerticalScrollBar' HorizontalAlignment='Right' Width='6' Maximum='{TemplateBinding ScrollableHeight}' ViewportSize='{TemplateBinding ViewportHeight}' Value='{TemplateBinding VerticalOffset}' Visibility='{TemplateBinding ComputedVerticalScrollBarVisibility}'>
        <ScrollBar.Template><ControlTemplate TargetType='ScrollBar'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
          <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#779DACC3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        </Track></ControlTemplate></ScrollBar.Template></ScrollBar>
      </Grid></ControlTemplate></Setter.Value></Setter></Style>"));
    protected static readonly Lazy<Style> SliderStyle=new Lazy<Style>(()=>(Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'>
        <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
        <Grid Height='22' Background='Transparent'>
        <Border Height='4' CornerRadius='2' Background='#477F95AF'/>
        <Track Name='PART_Track'>
        <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='#89DBD5' Height='4' CornerRadius='2'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
        <Track.Thumb><Thumb Width='13'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Height='13' Background='#FFF5FBFF' CornerRadius='7' BorderThickness='1' BorderBrush='#AF93ABBD'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Opacity='0'/></Track.IncreaseRepeatButton>
        </Track></Grid></ControlTemplate></Setter.Value></Setter></Style>"));
    private static readonly Lazy<ControlTemplate> template=new Lazy<ControlTemplate>(()=>(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
    <Border Name='fill' Background='{TemplateBinding Background}' CornerRadius='11' Padding='{TemplateBinding Padding}'>
    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
    <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='fill' Property='Background' Value='#337DBEDE'/></Trigger>
    <Trigger Property='IsPressed' Value='True'><Setter TargetName='fill' Property='Opacity' Value='0.58'/></Trigger>
    <Trigger Property='IsEnabled' Value='False'><Setter TargetName='fill' Property='Opacity' Value='0.38'/></Trigger>
    </ControlTemplate.Triggers></ControlTemplate>"));
    protected static Button Btn(object content,string tip,Action click,double w=38,double h=36,bool fill=false){
        var b=new Button{Width=w,Height=h,Content=content,ToolTip=tip,Background=fill?mist:Brushes.Transparent,Cursor=Cursors.Hand,Template=template.Value,Foreground=ink,FontSize=13};
        if(click!=null)b.Click+=delegate{click();};
        return b;
    }
    protected static Button Glyph(string glyph,string tip,Action click,double w=38,double h=36){
        return Btn(G(glyph),tip,click,w,h);
    }
    protected static MenuItem Item(string text,Action click){
        var i=new MenuItem{Header=text,Padding=new Thickness(9,5,9,5)};i.Click+=delegate{click();};return i;
    }
    static readonly Lazy<ControlTemplate> popupMenu=new Lazy<ControlTemplate>(()=>(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'>
      <Border CornerRadius='15' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='6'>
        <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'><ItemsPresenter/></ScrollViewer>
      </Border></ControlTemplate>"));
    static readonly Lazy<ControlTemplate> popupItem=new Lazy<ControlTemplate>(()=>(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='MenuItem'>
      <Grid>
        <Border Name='t' CornerRadius='9' Background='Transparent' Padding='11,7' MinHeight='34'>
          <DockPanel>
            <TextBlock Name='more' Text='›' FontSize='18' DockPanel.Dock='Right' Margin='14,0,0,0' Visibility='Collapsed'/>
            <ContentPresenter Name='icon' ContentSource='Icon' Margin='0,0,10,0' VerticalAlignment='Center'/>
            <TextBlock Text='{Binding Header, RelativeSource={RelativeSource TemplatedParent}}' VerticalAlignment='Center' TextTrimming='CharacterEllipsis' MaxWidth='274'/>
          </DockPanel>
        </Border>
        <Popup Name='PART_Popup' Placement='Right' AllowsTransparency='True' Focusable='False' IsOpen='{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}'>
          <Border Background='{Binding Background, RelativeSource={RelativeSource TemplatedParent}}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='6' CornerRadius='14' MaxHeight='340'>
            <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'><ItemsPresenter/></ScrollViewer>
          </Border>
        </Popup>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='Icon' Value='{x:Null}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><Setter TargetName='icon' Property='Visibility' Value='Collapsed'/></Trigger>
        <Trigger Property='HasItems' Value='True'><Setter TargetName='more' Property='Visibility' Value='Visible'/></Trigger>
        <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='t' Property='Background' Value='#427CB3D6'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate>"));
    internal static Brush PopupBrush {get{return B(Studio.Theme==4?"#FDF5F8FF":Studio.Theme==3?"#FF000000":"#FD"+(Studio.Theme==10?Studio.Color:Tints[Studio.Theme]).Substring(1));}}
    static void StyleItem(MenuItem i,ContextMenu menu){
        i.Foreground=ink;i.Background=menu.Background;i.BorderBrush=menu.BorderBrush;i.Template=popupItem.Value;
        foreach(var sub in i.Items)if(sub is MenuItem)StyleItem((MenuItem)sub,menu);
    }
    protected static ContextMenu Menu(params MenuItem[] items){
        var m=new ContextMenu{Foreground=ink,FontSize=13,Background=PopupBrush,BorderBrush=B("#5A90A8C7"),
            MaxHeight=Math.Max(100,Core.Area.Height-92),Padding=new Thickness(5)};
        m.Template=popupMenu.Value;
        foreach(var i in items)if(i!=null){StyleItem(i,m);m.Items.Add(i);}
        return m;
    }
    protected static UIElement Art(ImageSource img,double side,double round=7){
        if(img==null)return TileIcon("\uE8D6",side,round);
        return new Border{Width=side,Height=side,CornerRadius=new CornerRadius(round),Background=new ImageBrush(img){Stretch=Stretch.UniformToFill}};
    }
    protected static Border TileIcon(string glyph,double side,double round){
        return new Border{Width=side,Height=side,CornerRadius=new CornerRadius(round),Background=mist,Child=G(glyph,Math.Max(12,side*.43))};
    }
    // Parse once after first paint, never on a pointer's critical path when idle time is available.
    internal static void PrepareScroll(){
        if(Core.Quitting||Core.Game||Core.Low||ScrollStyle.IsValueCreated)return;
        var style=ScrollStyle.Value;
        if(!style.IsSealed)style.Seal();
    }
    protected static ScrollViewer Scroll(UIElement el){
        var view=new ScrollViewer{Style=ScrollStyle.Value,Content=el,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        new PrecisionScroll(view);
        return view;
    }
    protected static TextBox Field(string value,double w){
        return new TextBox{Width=w,Foreground=ink,CaretBrush=ink,Text=value,Padding=new Thickness(9,6,9,6),Background=mist,BorderThickness=new Thickness(0),FontSize=14,VerticalContentAlignment=VerticalAlignment.Center};
    }
}
}
