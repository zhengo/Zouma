using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

// Standalone asset builder for CATIA V5 toolbar resources, compiled with System.Drawing.
class CatiaIcons {
 static void Main(){
  foreach(int n in new[]{16,22,32}){
   string sub=n==16?"small":n==22?"normal":"large";
   string dir=Directory.CreateDirectory(Path.Combine("brand","icons",sub)).FullName;
   using(var b=new Bitmap(n,n,PixelFormat.Format24bppRgb)){
    using(var g=Graphics.FromImage(b)){
     g.Clear(Color.FromArgb(192,192,192));
     g.SmoothingMode=SmoothingMode.AntiAlias;
     g.ScaleTransform(n/64f,n/64f);
     using(var ink=new SolidBrush(Color.FromArgb(15,40,56)))
     using(var mint=new SolidBrush(Color.FromArgb(36,237,195)))
     using(var gold=new SolidBrush(Color.FromArgb(255,181,72))){
      g.FillPolygon(ink,new[]{new Point(9,1),new Point(55,1),new Point(63,9),new Point(63,55),new Point(55,63),new Point(9,63),new Point(1,55),new Point(1,9)});
      g.TranslateTransform(4,6);
      g.ScaleTransform(.9f,.96f);
      g.FillPolygon(mint,new[]{new Point(4,18),new Point(16,7),new Point(37,7),new Point(47,0),new Point(46,14),new Point(62,30),new Point(54,41),new Point(38,34),new Point(30,42),new Point(50,42),new Point(39,54),new Point(6,54),new Point(29,26),new Point(37,26),new Point(42,30),new Point(33,18)});
      g.FillPolygon(mint,new[]{new Point(1,33),new Point(9,22),new Point(26,22),new Point(18,33)});
      g.FillPolygon(gold,new[]{new Point(-1,46),new Point(6,37),new Point(15,37),new Point(8,46)});
      g.FillPolygon(ink,new[]{new Point(37,18),new Point(46,19),new Point(43,25)});
     }
    }
    b.Save(Path.Combine(dir,"I_Zouma.bmp"),ImageFormat.Bmp);
   }
  }
 }
}
