using System;
using System.Drawing;
using System.Drawing.Imaging;
using JuanJuan;
static class Preview {
  public static int Main(string[] args){
    using(Art a=new Art()){
      var m=new Motion();
      m.Tick(0,0,0);
      using(var baseImg=new Bitmap(Art.Width,Art.Height,PixelFormat.Format32bppPArgb)){
        using(var g=Graphics.FromImage(baseImg)){g.Clear(Color.Transparent);a.Draw(g,m,1f);}
        baseImg.Save("neutral/idle.png",ImageFormat.Png);
      }
      int old=0;
      int[] keys={65,70,80,32,76,39,13,90,97,102};
      for(int i=0;i<144;i++){
        double t=(i+1)/24.0;float gx=0,gy=0;
        if(i<46){gx=(float)Math.Sin(i*.13);gy=(float)(Math.Cos(i*.15)*.55);m.Move((float)Math.Cos(i*.13)*9,(float)Math.Sin(i*.15)*4,t);}
        else if(i<124){
          gx=-.3f;gy=-.35f; int k=keys[((i-46)/7)%keys.Length];
          if((i-46)%7==0){if(old!=0)m.Key(old,false,t);m.Key(k,true,t);old=k;}
          if((i-46)%7==5 && old!=0){m.Key(old,false,t);old=0;}
        }else{if(old!=0){m.Key(old,false,t);old=0;} gx=.75f;gy=-.2f; m.Move(3,-2,t);}
        if(i==25)m.Buttons(1,0,t);if(i==32)m.Buttons(2,0,t);if(i==34)m.Buttons(4,0,t);if(i==41)m.Buttons(8,0,t);
        m.Tick(t,gx,gy);
        using(var img=new Bitmap(Art.Width,Art.Height,PixelFormat.Format32bppPArgb)){
          using(var g=Graphics.FromImage(img)){g.Clear(Color.Transparent);a.Draw(g,m,1f);}
          img.Save("preview/"+i.ToString("D3")+".png",ImageFormat.Png);
        }
      }
    }
    return 0;
  }
}
