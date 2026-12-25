using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
static class Mark {
 public static Bitmap Render(int px){
  using(var stream=typeof(Mark).Assembly.GetManifestResourceStream("Mark.png"))
  using(var image=new Bitmap(stream)){
   var result=new Bitmap(px,px);
   using(var g=Graphics.FromImage(result)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode=PixelOffsetMode.HighQuality;
    g.DrawImage(image,new Rectangle(0,0,px,px),0,0,image.Width,image.Height,GraphicsUnit.Pixel);
   }
   return result;
  }
 }
}
