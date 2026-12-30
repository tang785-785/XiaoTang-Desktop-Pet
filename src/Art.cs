using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

using System.Globalization;

namespace JuanJuan
{
    // The pet is drawn from curves. The same renderer supplies the window and preview.
    internal sealed class Art : IDisposable
    {
        public const int Width=448, Height=296;
        const int Ink=0x161616, White=0xffffff;
        public const int DefaultLeftColor=0xff584b, DefaultRightColor=0x2684ff, DefaultKeyColor=Ink;
        public int LeftClickColor=DefaultLeftColor, RightClickColor=DefaultRightColor, KeyColor=DefaultKeyColor;
        readonly Dictionary<string,GraphicsPath> curves=new Dictionary<string,GraphicsPath>();
        readonly Dictionary<int,SolidBrush> brushes=new Dictionary<int,SolidBrush>();
        Graphics g;
        Motion m;
        Bitmap board;
        public void Dispose()
        {
            foreach(GraphicsPath path in curves.Values) path.Dispose();
            foreach(SolidBrush b in brushes.Values) b.Dispose();
            if(board!=null)board.Dispose();
        }
        static Color C(int c) {return Color.FromArgb((c>>16)&255,(c>>8)&255,c&255);}
        SolidBrush B(int c) {
            SolidBrush b;
            if(!brushes.TryGetValue(c,out b)) {b=new SolidBrush(C(c));brushes[c]=b;}
            return b;
        }
        static Pen P(int c,float w)
        {
            Pen p=new Pen(C(c),w);p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;return p;
        }
        static float F(string[] a,ref int i) {return float.Parse(a[i++],CultureInfo.InvariantCulture);}
        GraphicsPath Curve(string d)
        {
            GraphicsPath p;
            if(curves.TryGetValue(d,out p))return p;
            p=new GraphicsPath();
            string[] a=d.Split(new char[]{' '},StringSplitOptions.RemoveEmptyEntries);
            int i=0;float x=0,y=0;
            while (i<a.Length) {
                string mode=a[i++];
                if(mode=="M"){p.StartFigure(); x=F(a,ref i);y=F(a,ref i);}
                else if(mode=="L"){float u=F(a,ref i),v=F(a,ref i);p.AddLine(x,y,u,v);x=u;y=v;}
                else if(mode=="C"){
                    float x1=F(a,ref i),y1=F(a,ref i),x2=F(a,ref i),y2=F(a,ref i),x3=F(a,ref i),y3=F(a,ref i);
                    p.AddBezier(x,y,x1,y1,x2,y2,x3,y3);x=x3;y=y3;
                } else if(mode=="Z")p.CloseFigure();
                else throw new ArgumentException("Unknown drawing command "+mode);
            }
            curves.Add(d,p);return p;
        }
        void Path(string d,int fill=-1,int stroke=-1,float w=4)
        {
            GraphicsPath p=Curve(d);
            if(fill>=0)g.FillPath(B(fill),p);
            if(stroke>=0)using(Pen pen=P(stroke,w))g.DrawPath(pen,p);
        }
        void Line(float a,float b,float x,float y,int c,float w)
        {using(Pen pen=P(c,w))g.DrawLine(pen,a,b,x,y);}
        void Oval(float x,float y,float rx,float ry,int c,int stroke=-1,float w=4)
        {
            if(c>=0)g.FillEllipse(B(c),x-rx,y-ry,2*rx,2*ry);
            if(stroke>=0)using(Pen p=P(stroke,w))g.DrawEllipse(p,x-rx,y-ry,2*rx,2*ry);
        }
        void Rect(float x,float y,float w,float h,float r,int fill,int stroke=-1,float sw=2)
        {
            using (GraphicsPath p=new GraphicsPath()){
                float q=Math.Min(r*2,Math.Min(w,h));
                p.AddArc(x,y,q,q,180,90);p.AddArc(x+w-q,y,q,q,270,90);
                p.AddArc(x+w-q,y+h-q,q,q,0,90);p.AddArc(x,y+h-q,q,q,90,90);p.CloseFigure();
                if(fill>=0)g.FillPath(B(fill),p);
                if(stroke>=0)using(Pen pen=P(stroke,sw))g.DrawPath(pen,p);
            }
        }
        GraphicsState At(float x,float y,float degrees=0,float scale=1)
        {
            GraphicsState s=g.Save();g.TranslateTransform(x,y);
            if(degrees!=0)g.RotateTransform(degrees);
            if(scale!=1)g.ScaleTransform(scale,scale);return s;
        }
        static float Sin(double n){return (float)Math.Sin(n);}

        static void Quality(Graphics g) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
        }

        const float Stroke=4.05f;
        void Outline(GraphicsPath p, float weight=Stroke, float rim=4.4f) {
            if(rim>0)using(Pen pen=P(White,weight+rim))g.DrawPath(pen,p);
            g.FillPath(B(White),p);
            using(Pen pen=P(Ink,weight))g.DrawPath(pen,p);
        }
        // Reference composition: the dog peeks over a diagonal desk edge.
        // Its round head and floppy ears are deliberately simple, without a separate body.
        void Eye(float x,float y,float w,bool icon) {
            float blink=icon?0:Math.Max(m.Blink,m.Sleep);
            float dx=icon?0:m.LookX*2.65f, dy=icon?0:m.LookY*2.25f;
            if(blink>.74f){
                using(Pen p=P(Ink,3.2f))g.DrawBezier(p,x-4,y,x-2,y+2,x+2,y+2,x+4,y);
                return;
            }
            Oval(x+dx,y+dy,w,(1-blink)*5.2f,Ink);
        }
        void Face(bool icon) {
            // Broad rounded head, two subtle floppy ears and a tiny muzzle.
            Outline(Curve("M 106 170 C 111 125 140 82 182 65 C 206 56 232 58 257 67 C 297 82 325 119 329 169 L 345 225 L 100 225 Z"),3.8f,2.6f);
            Path("M 160 77 C 151 58 138 58 132 75 C 123 93 128 111 138 116 C 146 115 153 103 158 95",White,Ink,3.6f);
            Path("M 277 75 C 296 69 322 87 326 111 C 328 126 320 138 309 132 C 296 126 286 103 285 94",White,Ink,3.6f);
            Eye(166,113,4.0f,icon);Eye(230,126,4.8f,icon);
            // The muzzle points subtly left; two dots and a single soft W smile.
            Path("M 189 125 C 190 123 197 124 198 127 C 198 129 194 131 192 132 C 190 132 187 128 189 125 Z",Ink);
            Path("M 185 133 C 187 143 193 140 194 135 C 196 141 204 143 208 136",-1,Ink,3.0f);
        }
        void Head() {
            GraphicsState clip=g.Save();
            using(GraphicsPath above=new GraphicsPath()) {
                above.AddPolygon(new PointF[]{new PointF(0,0),new PointF(448,0),new PointF(448,DeskPlane.EdgeAt(448)),new PointF(0,DeskPlane.EdgeAt(0))});
                g.SetClip(above,CombineMode.Intersect);
            }
            float bob=.7f*Sin(m.T*2.0)+4.2f*m.Sleep+1.3f*m.Tap;
            GraphicsState s=At(219+m.HeadX*4.2f,111+m.HeadY*3.2f+bob,m.HeadTilt);
            g.TranslateTransform(-219,-111);
            Face(false);g.Restore(s);g.Restore(clip);
        }
        void Desk() {
            Line(DeskPlane.EdgeX,DeskPlane.EdgeY,DeskPlane.EdgeEndX,DeskPlane.EdgeAt(DeskPlane.EdgeEndX),White,5.2f);
            Line(DeskPlane.EdgeX,DeskPlane.EdgeY,DeskPlane.EdgeEndX,DeskPlane.EdgeAt(DeskPlane.EdgeEndX),Ink,3.2f);
            // Both the mat and keyboard use the same projected u and v basis.
            const float r=12.5f,b=7.7f,k=.67f;
            using(GraphicsPath mat=new GraphicsPath()) {
                mat.AddLine(DeskPlane.Mat(k,0),DeskPlane.Mat(r-k,0));
                mat.AddBezier(DeskPlane.Mat(r-k,0),DeskPlane.Mat(r,0),DeskPlane.Mat(r,0),DeskPlane.Mat(r,k));
                mat.AddLine(DeskPlane.Mat(r,k),DeskPlane.Mat(r,b-k));
                mat.AddBezier(DeskPlane.Mat(r,b-k),DeskPlane.Mat(r,b),DeskPlane.Mat(r,b),DeskPlane.Mat(r-k,b));
                mat.AddLine(DeskPlane.Mat(r-k,b),DeskPlane.Mat(k,b));
                mat.AddBezier(DeskPlane.Mat(k,b),DeskPlane.Mat(0,b),DeskPlane.Mat(0,b),DeskPlane.Mat(0,b-k));
                mat.AddLine(DeskPlane.Mat(0,b-k),DeskPlane.Mat(0,k));
                mat.AddBezier(DeskPlane.Mat(0,k),DeskPlane.Mat(0,0),DeskPlane.Mat(0,0),DeskPlane.Mat(k,0));
                mat.CloseFigure();
                g.FillPath(B(0xd9d9d9),mat);
                using(Pen edge=P(0x969696,2.0f))g.DrawPath(edge,mat);
            }
        }
        // A shallow, round-cornered plane. The small keyboard uses one short mark per key.
        static PointF Plane(float u,float v,float z=0){
            PointF p=Board.Point(u,v);p.Y+=z;return p;
        }
        static GraphicsPath Deck(float z) {
            float x=-.55f,y=-.5f,b=Board.Depth+.5f,r=Board.Length+.55f,k=.7f;
            GraphicsPath p=new GraphicsPath();
            p.AddLine(Plane(x+k,y,z),Plane(r-k,y,z));
            p.AddBezier(Plane(r-k,y,z),Plane(r,y,z),Plane(r,y,z),Plane(r,y+k,z));
            p.AddLine(Plane(r,y+k,z),Plane(r,b-k,z));
            p.AddBezier(Plane(r,b-k,z),Plane(r,b,z),Plane(r,b,z),Plane(r-k,b,z));
            p.AddLine(Plane(r-k,b,z),Plane(x+k,b,z));
            p.AddBezier(Plane(x+k,b,z),Plane(x,b,z),Plane(x,b,z),Plane(x,b-k,z));
            p.AddLine(Plane(x,b-k,z),Plane(x,y+k,z));
            p.AddBezier(Plane(x,y+k,z),Plane(x,y,z),Plane(x,y,z),Plane(x+k,y,z));
            p.CloseFigure();return p;
        }
        void Keymark(Board.Key k,bool pressed) {
            float x=k.X,y=k.Y;
            if(pressed) {
                PointF[] poly={Plane(x,y),Plane(x+k.W,y),Plane(x+k.W,y+k.H),Plane(x,y+k.H)};
                using(SolidBrush keyFill=new SolidBrush(C(KeyColor)))g.FillPolygon(keyFill,poly);
                using(Pen edge=P(KeyColor,1.85f))g.DrawPolygon(edge,poly);
            } else if(k.Code==32) {
                PointF[] block={Plane(x+.14f,y+.14f),Plane(x+k.W-.14f,y+.14f),
                    Plane(x+k.W-.14f,y+k.H-.14f),Plane(x+.14f,y+k.H-.14f)};
                using(Pen edge=P(Ink,1.4f))g.DrawPolygon(edge,block);
            } else {
                PointF a=Plane(x+.26f,y+.5f),b=Plane(x+k.W-.26f,y+k.H-.5f);
                PointF[] key={Plane(x+.15f,y+.16f),Plane(x+k.W-.15f,y+.16f),Plane(x+k.W-.15f,y+k.H-.16f),Plane(x+.15f,y+k.H-.16f)};
                using(Pen edge=P(0x888888,.85f))g.DrawPolygon(edge,key);
                Line(a.X,a.Y,b.X,b.Y,0x666666,1.05f);
            }
        }
        void Keyboard(float scale) {
            int w=(int)Math.Round(Width*scale);
            if(board==null || board.Width!=w) {
                if(board!=null)board.Dispose();
                board=new Bitmap(w,(int)Math.Ceiling(Height*scale),PixelFormat.Format32bppPArgb);
                Graphics old=g;
                using(Graphics cached=Graphics.FromImage(board)) {
                    g=cached;Quality(g);g.ScaleTransform(scale,scale);
                    using(GraphicsPath low=Deck(6.3f))Outline(low,3.7f);
                    using(GraphicsPath top=Deck(0))Outline(top,3.45f,0);
                    foreach(Board.Key key in Board.All)Keymark(key,false);
                    g=old;
                }
            }
            GraphicsState saved=g.Save();g.ResetTransform();g.DrawImageUnscaled(board,0,0);g.Restore(saved);
            if(!m.Private)foreach(Board.Key key in Board.All)if(m.Lit(key.Code))Keymark(key,true);
        }
        // Filled, open-shoulder silhouette. The broad root blends into the dog,
        // the middle bends like a foreleg, and the contact end stays small and rounded.
        void LittlePaw(PointF shoulder, PointF tip, float width, bool pads, float bend) {
            float dx=tip.X-shoulder.X,dy=tip.Y-shoulder.Y;
            float length=(float)Math.Sqrt(dx*dx+dy*dy);
            if(length<1)length=1;
            float ux=dx/length,uy=dy/length,nx=-uy,ny=ux;
            Func<float,float,PointF> Pt=delegate(float along,float cross){
                return new PointF(shoulder.X+ux*along+nx*cross,shoulder.Y+uy*along+ny*cross);
            };
            float cap=Math.Min(width*.98f,length*.37f);
            float root=width*1.65f,mid=width*1.17f,curve=bend*Math.Min(1,length/50);
            using(GraphicsPath p=new GraphicsPath()){
                p.AddBezier(Pt(0,-root),Pt(length*.23f,-mid+curve),Pt(length*.58f,-width*.78f+curve*.80f),Pt(length-cap,-width));
                p.AddBezier(Pt(length-cap,-width),Pt(length,-width),Pt(length+cap*.07f,width*.86f),Pt(length-cap,width));
                p.AddBezier(Pt(length-cap,width),Pt(length*.65f,width*.78f+curve*.65f),Pt(length*.22f,mid+curve*.80f),Pt(0,root*.83f));
                // FillPath closes implicitly; the outline deliberately has no hard seam at the shoulder.
                g.FillPath(B(White),p);
                using(Pen rim=P(White,5.0f))g.DrawPath(rim,p);
                using(Pen ink=P(Ink,3.0f))g.DrawPath(ink,p);
            }
            if(pads) {
                PointF center=Pt(length-14,0);
                Oval(center.X,center.Y,4.2f,4.6f,0xb2b2b2);
                PointF a=Pt(length-6,-4.5f),b=Pt(length-4,0),c=Pt(length-6,4.5f);
                Oval(a.X,a.Y,1.8f,1.8f,0xb2b2b2);Oval(b.X,b.Y,1.8f,1.8f,0xb2b2b2);Oval(c.X,c.Y,1.8f,1.8f,0xb2b2b2);
            }
        }
        bool Raised {get{return Math.Abs(m.Tip.X-Board.Rest.X)<9 && Math.Abs(m.Tip.Y-Board.Rest.Y)<10 && m.Lift<3;}}
        void TypePaw(bool raised) {
            float x=m.Tip.X, y=m.Tip.Y-m.Lift-1.1f+1.1f*m.Tap;
            if(raised) {
                GraphicsState clip=g.Save();
                using(GraphicsPath above=new GraphicsPath()){
                    above.AddPolygon(new PointF[]{new PointF(0,0),new PointF(448,0),new PointF(448,DeskPlane.EdgeAt(448)),new PointF(0,DeskPlane.EdgeAt(0))});
                    g.SetClip(above,CombineMode.Intersect);
                }
                LittlePaw(new PointF(297,207),new PointF(x,y),12.8f,true,12.0f);
                g.Restore(clip);
            }else{
                float bend=-12.0f+Motion.Clip((277-x)*.095,-9,7);
                LittlePaw(new PointF(284+m.HeadX*.7f,166),new PointF(x,y),8.6f,false,bend);
            }
        }
        const string MouseShell="M -18 -6 C -18 -21 -9 -28 1 -28 C 12 -28 19 -19 19 -6 C 20 10 13 25 1 28 C -11 30 -20 16 -19 3 C -19 0 -19 -3 -18 -6 Z";
        static Color ClickShade(int value,float intensity) {
            float a=Motion.Clip(.62f+.38f*intensity,0,1);
            return Color.FromArgb((int)(255+(C(value).R-255)*a),(int)(255+(C(value).G-255)*a),(int)(255+(C(value).B-255)*a));
        }
        void Mouse(float left,float right,bool scroll) {
            // Single white rounded shell. Each click fills the entire visible button half.
            GraphicsPath shell=Curve(MouseShell);
            g.FillPath(B(White),shell);
            GraphicsState clip=g.Save();
            g.SetClip(shell,CombineMode.Intersect);
            if(left>.05f)using(SolidBrush fill=new SolidBrush(ClickShade(LeftClickColor,left)))
                g.FillPolygon(fill,new[]{new PointF(-24,-33),new PointF(1,-33),new PointF(-.8f,-15),new PointF(1,8),new PointF(-24,8)});
            if(right>.05f)using(SolidBrush fill=new SolidBrush(ClickShade(RightClickColor,right)))
                g.FillPolygon(fill,new[]{new PointF(1,-33),new PointF(24,-33),new PointF(24,8),new PointF(1,8),new PointF(-.8f,-15)});
            g.Restore(clip);
            using(Pen border=P(Ink,2.7f))g.DrawPath(border,shell);
            Path("M 1 -27 C -1 -20 -1 -12 1 8",-1,scroll?0x888888:Ink,scroll?2.6f:1.85f);
        }
        void Grip() {
            float x=91+m.MouseX*.58f, y=210+m.MouseY*.52f;
            float left=m.Left?1:Motion.Clip(1-(m.T-m.LeftAt)/.24,0,1);
            float right=m.Right?1:Motion.Clip(1-(m.T-m.RightAt)/.24,0,1);
            bool scroll=m.T-m.WheelAt<.23 || m.Mid || m.T-m.MidAt<.13;
            float angle=DeskPlane.MouseAngle+m.MouseX*.12f;
            // Place the lower casing down in screen space (height), not along the desk plane.
            GraphicsState shadow=At(x+.8f,y+2.1f,angle,.79f);
            using(SolidBrush shade=new SolidBrush(Color.FromArgb(37,52,52,52)))g.FillPath(shade,Curve(MouseShell));
            g.Restore(shadow);
            GraphicsState mouse=At(x,y,angle,.79f);
            Mouse(left,right,scroll);g.Restore(mouse);
            // A single slender paw rests on the mouse instead of floating beside it.
            float press=(left+right)*1.6f;
            LittlePaw(new PointF(145+m.HeadX,138),new PointF(x+3,y-4+press),11.8f,false,17.0f);
        }
        public void Draw(Graphics surface,Motion state,float scale) {
            m=state;g=surface;
            GraphicsState save=g.Save();
            Quality(g);g.ScaleTransform(scale,scale);
            Head(); if(Raised)TypePaw(true); Desk(); Keyboard(scale); Grip(); if(!Raised)TypePaw(false);
            if(m.Private || m.Paused) {
                Oval(427,237,11,11,Ink,White,2.5f);
                if(m.Paused) {
                    Line(424,233,424,241,White,2);
                    Line(430,233,430,241,White,2);
                } else {
                    Rect(424,231,6,8,3,-1,White,1.8f);
                    Rect(422,236,10,6,2,White);
                }
            }
            g.Restore(save);
        }
        public void DrawIcon(Graphics surface,int size) {
            g=surface;Quality(g);
            g.ScaleTransform(size/250f,size/250f);g.TranslateTransform(-96,-27);
            Face(true);
        }
    }
}
