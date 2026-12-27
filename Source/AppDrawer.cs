using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation;

namespace Liquid {
partial class Island {
    Button drawerButton;
    StackPanel drawerStrip;
    // A fixed viewport keeps the chevron and tools under the pointer during a toggle.
    FrameworkElement AppDrawer(StackPanel services){
        drawerStrip=services;
        int count=services.Children.Count;
        double width=Math.Max(107,count*29);
        foreach(Button tab in services.Children)tab.Width=29;
        services.HorizontalAlignment=HorizontalAlignment.Right;
        var slide=new TranslateTransform();
        services.RenderTransform=slide;
        var label=T(L("Uygulamalar","Apps"),13,.92,true);
        var header=Btn(Row(G("\uECAA",15),Space(7),label),null,null,width,31);
        var arrow=G("",16);arrow.Foreground=accent;
        var toggle=drawerButton=Btn(arrow,null,null,27,31);
        var viewport=new Grid{Width=width,Height=32,ClipToBounds=true};
        viewport.Children.Add(header);viewport.Children.Add(services);
        var box=new Border{CornerRadius=new CornerRadius(11),Background=mist,
            Child=Row(viewport,toggle),Margin=new Thickness(3,0,5,0)};
        Action<bool> show=delegate(bool animate){
            bool open=C.AppsExpanded;
            var hint=open?L("Uygulamaları gizle","Hide apps"):L("Uygulamaları göster","Show apps");
            toggle.ToolTip=header.ToolTip=hint;
            AutomationProperties.SetName(toggle,hint);
            arrow.Text=open?"\uE76C":"\uE76B";
            double from=slide.X,to=open?0:width;
            slide.BeginAnimation(TranslateTransform.XProperty,null);slide.X=to;
            services.IsEnabled=services.IsHitTestVisible=open;
            header.IsEnabled=header.IsHitTestVisible=!open;
            services.Visibility=open||animate?Visibility.Visible:Visibility.Hidden;
            header.Visibility=!open?Visibility.Visible:Visibility.Hidden;
            header.BeginAnimation(OpacityProperty,null);header.Opacity=1;
            if(!animate)return;
            var move=new DoubleAnimation(from,to,Studio.Duration(140)){
                EasingFunction=Studio.Ease(new CubicEase{EasingMode=EasingMode.EaseOut}),FillBehavior=FillBehavior.Stop};
            Timeline.SetDesiredFrameRate(move,Displays.MotionRate);
            move.Completed+=delegate{if(!C.AppsExpanded)services.Visibility=Visibility.Hidden;};
            slide.BeginAnimation(TranslateTransform.XProperty,move);
            if(!open){header.Opacity=0;Animate(header,OpacityProperty,1,90,50);}
        };
        RoutedEventHandler click=delegate{
            C.AppsExpanded=!C.AppsExpanded;
            if(C.AppsExpanded)RefreshAppIcons();
            show(!C.Reduced);Core.Save();
        };
        header.Click+=click;toggle.Click+=click;
        if(C.AppsExpanded)RefreshAppIcons();
        show(false);
        return box;
    }
}
}
