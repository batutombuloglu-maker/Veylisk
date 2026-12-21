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
            using(var b=new LinearGradientBrush(new Point(45,70),new Point(180,181),Color.FromArgb(103,255,218),Color.FromArgb(111,138,255))){
                g.FillPolygon(b,new[]{new Point(39,83),new Point(84,83),new Point(123,149),new Point(170,61),new Point(213,61),new Point(135,201),new Point(109,201)});
            }
            g.FillPolygon(Brushes.White,new[]{new Point(93,57),new Point(146,57),new Point(120,105)});
            img.Save(png,ImageFormat.Png);
            using(var writer=new BinaryWriter(File.Create("Liquid.ico"))){
                writer.Write((short)0);writer.Write((short)1);writer.Write((short)1);writer.Write(0);writer.Write((short)1);writer.Write((short)32);
                writer.Write((int)png.Length);writer.Write(22);writer.Write(png.ToArray());
            }
        }
    }
}
