using System;
using System.Windows;
using System.Windows.Controls;
namespace Liquid {
sealed class EndPrompt:Surface {
    internal EndPrompt(string message):base("End task",false){
        Density=254;Radius=22;
        var title=T(L("Görevi sonlandır","End task"),17,1,true);
        var text=T(message,13,.9);text.Width=316;text.TextWrapping=TextWrapping.Wrap;
        var cancel=Btn(L("Vazgeç","Cancel"),null,delegate{DialogResult=false;},136,36,true);
        var end=Btn(L("Sonlandır","End task"),null,delegate{DialogResult=true;},153,36,true);
        end.Background=B(Studio.Theme==4?"#FFE0DE":"#5C292E");
        var group=Col(Row(G("\uE7BA"),Island.Space(10),title),Island.Space(1,12),text,
            Island.Space(1,20),Row(cancel,Island.Space(12),end));
        group.Measure(new Size(316,double.PositiveInfinity));
        var area=Core.Area;
        double w=Math.Min(364,area.Width-12),h=Math.Min(group.DesiredSize.Height+45,area.Height-12);
        Place(area.Left+(area.Width-w)/2,area.Top+(area.Height-h)/2,w,h);
        Body.Children.Add(new Viewbox{Child=group,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(18)});
        Loaded+=delegate{cancel.Focus();};
    }
}
}
