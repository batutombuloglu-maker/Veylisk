using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
class IconBuilder {
    static void Main(){
        using(var img=new Bitmap(256,256))
        using(var g=Graphics.FromImage(img))
        using(var png=new MemoryStream()){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var bg=new LinearGradientBrush(new Point(40,20),new Point(190,224),Color.FromArgb(54,82,116),Color.FromArgb(11,19,40))){
                g.FillEllipse(bg,6,6,244,244);
            }
            g.DrawEllipse(new Pen(Color.FromArgb(150,208,244),5),8,8,240,240);
            var p=new GraphicsPath();p.AddArc(33,81,94,94,90,180);p.AddArc(129,81,94,94,-90,180);p.CloseFigure();
            using(var b=new LinearGradientBrush(new Point(50,76),new Point(200,178),Color.FromArgb(128,253,223),Color.FromArgb(109,135,246))){
                g.FillPath(b,p);
            }
            g.DrawPath(new Pen(Color.FromArgb(200,239,255),4),p);
            g.FillEllipse(Brushes.White,53,101,55,55);
            g.DrawLine(new Pen(Color.FromArgb(220,245,255),7),133,127,197,127);
            img.Save(png,ImageFormat.Png);
            using(var writer=new BinaryWriter(File.Create("Liquid.ico"))){
                writer.Write((short)0);writer.Write((short)1);writer.Write((short)1);writer.Write(0);writer.Write((short)1);writer.Write((short)32);
                writer.Write((int)png.Length);writer.Write(22);writer.Write(png.ToArray());
            }
        }
    }
}
