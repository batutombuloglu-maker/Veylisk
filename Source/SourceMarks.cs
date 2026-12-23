using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Shape=System.Windows.Shapes.Path;
namespace Liquid {
partial class Island {
    UIElement SourceMark(string name,int side){
        if(name=="YouTube")return VideoMark(side);
        if(name=="Spotify")return SpotifyMark(side);
        return ServiceSymbol(name,side);
    }
    static UIElement ServiceSymbol(string name,int side){
        var canvas=new Grid{Width=24,Height=24};
        if(name=="Spotify"){
            canvas.Children.Add(new Border{Background=B("#1ED760"),CornerRadius=new CornerRadius(12)});
            canvas.Children.Add(new Shape{Data=Geometry.Parse("M5 8 Q12 5 20 9 M6 12 Q12 10 18 13 M7 16 Q12 14 17 17"),Stroke=B("#10221F"),StrokeThickness=2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        }else if(name=="TikTok"){
            for(int i=-1;i<=1;i++)canvas.Children.Add(new Shape{Data=Geometry.Parse("M12 2H16Q16 7 21 7V11Q18 11 16 9V16A6.5 6.5 0 1 1 10 9.5V13.5A2.5 2.5 0 1 0 12 16Z"),Fill=B(i<0?"#25F4EE":i==0?"#FE2C55":"#FFFFFF"),RenderTransform=new TranslateTransform(i<0?-1:i==0?1:0,i<0?-1:i==0?1:0)});
        }else return G("\uE8D6",side*.8);
        return new Viewbox{Width=side,Height=side,Child=canvas};
    }
}
}