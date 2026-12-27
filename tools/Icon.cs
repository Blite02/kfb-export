using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Multi-resolution Windows icon matching the slide stack in Main.xaml.
internal static class IconBuilder {
    static void Main() {
        int[] sizes={16,24,32,48,64,128,256};
        using(var file=new BinaryWriter(File.Create("bin/KFBExport.ico"))) {
            file.Write((short)0);file.Write((short)1);file.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            var images=new MemoryStream();
            foreach(int size in sizes) {
                using(var bitmap=new Bitmap(size,size))
                using(var g=Graphics.FromImage(bitmap))
                using(var box=new GraphicsPath())
                using(var teal=new SolidBrush(Color.FromArgb(0,108,105)))
                using(var pen=new Pen(Color.FromArgb(173,237,228),2.1f)) {
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    g.ScaleTransform(size/46f,size/46f);
                    box.AddArc(0,0,21,21,180,90);box.AddArc(25,0,21,21,270,90);
                    box.AddArc(25,25,21,21,0,90);box.AddArc(0,25,21,21,90,90);
                    box.CloseFigure();g.FillPath(teal,box);
                    pen.LineJoin=LineJoin.Round;
                    foreach(int y in new[]{23,29})
                        g.DrawLines(pen,new[]{new Point(8,y),new Point(23,y+7),new Point(38,y)});
                    g.FillPolygon(Brushes.White,new[]{new Point(7,17),new Point(23,8),new Point(39,17),new Point(23,25)});
                    g.FillEllipse(teal,19,14,8,6);
                    using(var png=new MemoryStream()) {
                        bitmap.Save(png,ImageFormat.Png);
                        file.Write((byte)size);file.Write((byte)size);file.Write((short)0);
                        file.Write((short)1);file.Write((short)32);
                        file.Write((int)png.Length);file.Write(offset);
                        offset+=(int)png.Length;
                        png.WriteTo(images);
                    }
                }
            }
            file.Write(images.ToArray());
        }
    }
}
