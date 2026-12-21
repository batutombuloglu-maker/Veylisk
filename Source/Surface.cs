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
    public static string[] Tints={"#142037","#432A65","#282838","#000000","#FFFFFF","#272B30","#692940","#4D4179","#742E58","#854432"};
    public static Color ColorOf(string s){return (Color)ColorConverter.ConvertFromString(s);}
    public static Brush B(string s){var b=new SolidColorBrush(ColorOf(s));b.Freeze();return b;}
    protected Brush InkForTile {get{return (Tint==4)?B("#101424"):ink;}}
    protected static Brush ink {get{return C.Theme==4?B("#101424"):B("#FAFCFF");}}
    protected static Brush mist {get{return C.Theme==4?B("#180A1237"):B("#18FFFFFF");}}
    protected static Brush accent {get{return C.Theme==4?B("#2152A5"):B("#81EBDE");}}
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
    public Surface(string title,bool noFocus=true,bool top=true){
        Title="Liquid Island · "+title;
        Closed+=delegate{CompositionTarget.Rendering-=MoveFrame;Handle=IntPtr.Zero;};
        Resources[typeof(ScrollViewer)]=ScrollStyle;
        Resources[typeof(Slider)]=SliderStyle;
        passive=noFocus;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=top;
        ShowActivated=!noFocus;FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI");
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        Width=200;Height=48;UseLayoutRounding=true;WindowStartupLocation=WindowStartupLocation.Manual;
        var frame=new Grid();
        frame.Children.Add(pane);frame.Children.Add(glint);frame.Children.Add(Body);
        Content=frame;
        SourceInitialized+=delegate{
            Handle=new WindowInteropHelper(this).Handle;
            Shell.Tool(Handle,passive); Paint();
        };
        SizeChanged+=delegate{ClipPane();};
        PreviewKeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape)Escape();};
    }
    protected virtual void Escape(){Close();}
    public void ClipPane(){
        if(Handle==IntPtr.Zero||ActualWidth<1)return;
        double r=Math.Min(Radius,Math.Min(ActualHeight,ActualWidth)/2);
        pane.CornerRadius=glint.CornerRadius=new CornerRadius(Edge==1||Edge==3?0:r,Edge==1||Edge==4?0:r,Edge==2||Edge==4?0:r,Edge==2||Edge==3?0:r);
        Shell.Clip(Handle,(int)Math.Round(ActualWidth*Scale),(int)Math.Round(ActualHeight*Scale),(int)Math.Round(r*Scale),Edge);
    }
    public void Paint(){
        int i=Tint<0?C.Theme:Tint;
        bool pure=i==3||i==4;
        int mode=pure||C.Blur==0||C.Quality==0?0:C.Blur==2||i==2?4:3;
        bool ok=Composed=Handle!=IntPtr.Zero&&Shell.Glass(Handle,mode);
        var c=ColorOf(i==10?C.Custom:Tints[i]);
        c.A=(byte)(pure?255:Math.Max(ok&&mode>0?0:205,Density>0?Density:C.Opacity));
        var bg=new LinearGradientBrush(c,c,90);
        var shine=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.18,1)};
        shine.GradientStops.Add(new GradientStop(ColorOf("#33FFFFFF"),0));
        shine.GradientStops.Add(new GradientStop(ColorOf("#0AFFFFFF"),.34));
        shine.GradientStops.Add(new GradientStop(ColorOf("#10000920"),.73));
        shine.GradientStops.Add(new GradientStop(ColorOf("#1AD6F5FF"),1));
        pane.Background=bg;glint.Background=pure?null:shine;
        var edge=new LinearGradientBrush{StartPoint=new Point(.08,0),EndPoint=new Point(.91,1)};
        string[] strokes={"#C8FFFFFF","#30DEFFFF","#6090C4FF","#18D0E7FF","#9DFBFAFF"};
        for(int j=0;j<5;j++)edge.GradientStops.Add(new GradientStop(ColorOf(strokes[j]),j*.25));
        glint.BorderBrush=edge;glint.BorderThickness=new Thickness(1);
        ClipPane();
    }
    public static void Animate(FrameworkElement el,DependencyProperty prop,double to,int ms,int delay=0){
        double old=(double)el.GetValue(prop);
        el.BeginAnimation(prop,null);el.SetValue(prop,to);
        if(C.Reduced||double.IsNaN(old)||Math.Abs(old-to)<.002)return;
        var a=new DoubleAnimation(old,to,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop,BeginTime=TimeSpan.FromMilliseconds(delay)};
        if(Core.Low)Timeline.SetDesiredFrameRate(a,30);
        el.BeginAnimation(prop,a);
    }
    Rect from,to;
    double duration;
    long start,last;
    // Commit bounds together. Separate WPF animation clocks on Width/Height
    // can overwrite each other's values when WM_SIZE is delivered.
    protected void Place(double x,double y,double w,double h,int ms=0){
        CompositionTarget.Rendering-=MoveFrame;
        to=new Rect(x,y,w,h);
        if(!IsLoaded||!IsVisible||ms==0||C.Reduced){Left=x;Top=y;Width=w;Height=h;return;}
        from=new Rect(Left,Top,ActualWidth,ActualHeight);
        if(from==to)return;
        duration=ms*.001;start=System.Diagnostics.Stopwatch.GetTimestamp();last=0;
        CompositionTarget.Rendering+=MoveFrame;
    }
    void MoveFrame(object sender,EventArgs args){
        long now=System.Diagnostics.Stopwatch.GetTimestamp();
        double hz=System.Diagnostics.Stopwatch.Frequency;
        double t=Math.Min(1,(now-start)/hz/duration);
        if(t<1&&Core.Low&&(now-last)/hz<.031)return;
        last=now;
        if(t>=1||!IsVisible){CompositionTarget.Rendering-=MoveFrame;t=1;}
        double k=1-Math.Pow(1-t,3);
        if(Handle==IntPtr.Zero||!IsLoaded)return;
        int x=(int)Math.Round(Scale*(from.X+(to.X-from.X)*k)),y=(int)Math.Round(Scale*(from.Y+(to.Y-from.Y)*k));
        int w=(int)Math.Round(Scale*(from.Width+(to.Width-from.Width)*k)),h=(int)Math.Round(Scale*(from.Height+(to.Height-from.Height)*k));
        Shell.SetWindowPos(Handle,IntPtr.Zero,x,y,w,h,0x14);
        if(t==1){Left=to.X;Top=to.Y;Width=to.Width;Height=to.Height;}
    }
    protected static DispatcherTimer Later(int ms,Action act){
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
        timer.Tick+=delegate{timer.Stop();act();};timer.Start();return timer;
    }
    protected static TextBlock T(string s,double size=14,double opacity=1,bool bold=false){
        return new TextBlock{Text=s,FontSize=size,Foreground=ink,Opacity=opacity,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    }
    protected static TextBlock G(string glyph,double size=17){
        var t=T(glyph,size);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");t.HorizontalAlignment=HorizontalAlignment.Center;return t;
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
    static Style ScrollStyle=(Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollViewer'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollViewer'>
      <Grid><ScrollContentPresenter x:Name='PART_ScrollContentPresenter' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Margin='0,0,9,0'/>
        <ScrollBar Name='PART_VerticalScrollBar' HorizontalAlignment='Right' Width='6' Maximum='{TemplateBinding ScrollableHeight}' ViewportSize='{TemplateBinding ViewportHeight}' Value='{TemplateBinding VerticalOffset}' Visibility='{TemplateBinding ComputedVerticalScrollBarVisibility}'>
        <ScrollBar.Template><ControlTemplate TargetType='ScrollBar'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
          <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#779DACC3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        </Track></ControlTemplate></ScrollBar.Template></ScrollBar>
      </Grid></ControlTemplate></Setter.Value></Setter></Style>");
    static Style SliderStyle=(Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Slider'>
        <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
        <Grid Height='22' Background='Transparent'>
        <Border Height='4' CornerRadius='2' Background='#477F95AF'/>
        <Track Name='PART_Track'>
        <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='#89DBD5' Height='4' CornerRadius='2'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
        <Track.Thumb><Thumb Width='13'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Height='13' Background='#FFF5FBFF' CornerRadius='7' BorderThickness='1' BorderBrush='#AF93ABBD'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Opacity='0'/></Track.IncreaseRepeatButton>
        </Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
    static ControlTemplate template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
    <Border Name='fill' Background='{TemplateBinding Background}' CornerRadius='11' Padding='{TemplateBinding Padding}'>
    <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
    <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='fill' Property='Background' Value='#337DBEDE'/></Trigger>
    <Trigger Property='IsPressed' Value='True'><Setter TargetName='fill' Property='Opacity' Value='0.58'/></Trigger>
    <Trigger Property='IsEnabled' Value='False'><Setter TargetName='fill' Property='Opacity' Value='0.38'/></Trigger>
    </ControlTemplate.Triggers></ControlTemplate>");
    protected static Button Btn(object content,string tip,Action click,double w=38,double h=36,bool fill=false){
        var b=new Button{Width=w,Height=h,Content=content,ToolTip=tip,Background=fill?mist:Brushes.Transparent,Cursor=Cursors.Hand,Template=template,Foreground=ink,FontSize=13};
        if(click!=null)b.Click+=delegate{click();};
        return b;
    }
    protected static Button Glyph(string glyph,string tip,Action click,double w=38,double h=36){
        return Btn(G(glyph),tip,click,w,h);
    }
    protected static MenuItem Item(string text,Action click){
        var i=new MenuItem{Header=text,Padding=new Thickness(9,5,9,5)};i.Click+=delegate{click();};return i;
    }
    protected static ContextMenu Menu(params MenuItem[] items){
        var m=new ContextMenu();foreach(var i in items)if(i!=null)m.Items.Add(i);return m;
    }
    protected static UIElement Art(ImageSource img,double side,double round=7){
        if(img==null)return TileIcon("\uE8D6",side,round);
        return new Border{Width=side,Height=side,CornerRadius=new CornerRadius(round),Background=new ImageBrush(img){Stretch=Stretch.UniformToFill}};
    }
    protected static Border TileIcon(string glyph,double side,double round){
        return new Border{Width=side,Height=side,CornerRadius=new CornerRadius(round),Background=mist,Child=G(glyph,Math.Max(12,side*.43))};
    }
    protected static ScrollViewer Scroll(UIElement el){
        return new ScrollViewer{Content=el,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    }
    protected static TextBox Field(string value,double w){
        return new TextBox{Width=w,Foreground=ink,CaretBrush=ink,Text=value,Padding=new Thickness(9,6,9,6),Background=mist,BorderThickness=new Thickness(0),FontSize=14,VerticalContentAlignment=VerticalAlignment.Center};
    }
}
}
