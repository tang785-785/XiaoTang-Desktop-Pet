using System;
using System.Collections.Generic;
using System.Drawing;

namespace JuanJuan
{
    // Shared affine projection for the desk edge, mat, keyboard, and mouse orientation.
    // u runs along the desk edge; v runs toward the viewer.
    internal static class DeskPlane
    {
        public const float EdgeX=16f, EdgeY=153f, EdgeEndX=432f;
        public const float Slope=65f/416f, Along=9.1f, DepthX=-6.6f, DepthY=7.6f;
        public static float EdgeAt(float x){return EdgeY+(x-EdgeX)*Slope;}
        public static PointF Point(float ox,float oy,float u,float v){
            return new PointF(ox+Along*u+DepthX*v,oy+Along*Slope*u+DepthY*v);
        }
        public static PointF Mat(float u,float v){return Point(63,170,u,v);}
        public static float MouseAngle {get{return (float)(Math.Atan2(DepthX,-DepthY)*180/Math.PI);}}
    }
    // Top of an ANSI keyboard in key units. Project once for both the drawing and paw tip.
    internal static class Board
    {
        public const int PadEnter=256;
        public const float Length=22.75f,Depth=6.35f;
        public struct Key
        {
            public readonly int Code;
            public readonly float X,Y,W,H;
            public readonly PointF Center;
            public Key(int vk,float x,float y,float w,float h) {
                Code=vk; X=x; Y=y; W=w; H=h;
                Center=Point(x+w*.5f,y+h*.5f);
            }
        }
        public static readonly List<Key> All=new List<Key>();
        static readonly Dictionary<int,Key> map=new Dictionary<int,Key>();
        public static PointF Point(float x,float y) {
            // Screen-left three-quarter view. The keys still read left to right from the dog's seat.
            // The dog is seated behind the desk: rotate the keyboard 180 degrees in its plane.
            float u=Length-x,v=Depth-y;
            return DeskPlane.Point(212,196,u,v);
        }
        static void Add(int code,float x,float y,float w=1,float h=1) {
            var key=new Key(code,x,y,w,h);All.Add(key);map.Add(code,key);
        }
        static void Row(float x,float y,params int[] codes){
            foreach(int k in codes){Add(k,x,y);x++;}
        }
        static Board() {
            Add(27,0,0);
            Row(2,0,112,113,114,115);Row(6.5f,0,116,117,118,119);
            Row(11,0,120,121,122,123);Row(15.4f,0,44,145,19);
            Row(0,1.35f,192,49,50,51,52,53,54,55,56,57,48,189,187);Add(8,13,1.35f,2);
            Add(9,0,2.35f,1.5f);Row(1.5f,2.35f,81,87,69,82,84,89,85,73,79,80,219,221);Add(220,13.5f,2.35f,1.5f);
            Add(20,0,3.35f,1.75f);Row(1.75f,3.35f,65,83,68,70,71,72,74,75,76,186,222);Add(13,12.75f,3.35f,2.25f);
            Add(160,0,4.35f,2.25f);Row(2.25f,4.35f,90,88,67,86,66,78,77,188,190,191);Add(161,12.25f,4.35f,2.75f);
            Add(162,0,5.35f,1.25f);Add(91,1.25f,5.35f,1.25f);Add(164,2.5f,5.35f,1.25f);
            Add(32,3.75f,5.35f,6.25f);Add(165,10,5.35f,1.25f);Add(92,11.25f,5.35f,1.25f);
            Add(93,12.5f,5.35f,1.25f);Add(163,13.75f,5.35f,1.25f);
            Row(15.4f,1.35f,45,36,33);Row(15.4f,2.35f,46,35,34);
            Add(38,16.4f,4.35f);Row(15.4f,5.35f,37,40,39);
            Row(18.75f,1.35f,144,111,106,109);Row(18.75f,2.35f,103,104,105);
            Row(18.75f,3.35f,100,101,102);Row(18.75f,4.35f,97,98,99);
            Add(107,21.75f,2.35f,1,2);Add(PadEnter,21.75f,4.35f,1,2);
            Add(96,18.75f,5.35f,2);Add(110,20.75f,5.35f);
        }
        public static bool Has(int k){return map.ContainsKey(k);}
        public static PointF Target(int k){
            Key s; return map.TryGetValue(k,out s)?s.Center:Rest;
        }
        public static PointF Rest {get{return new PointF(281,153);}}
        static readonly int[] physical={
            0,27,49,50,51,52,53,54,55,56,57,48,189,187,8,9,
            81,87,69,82,84,89,85,73,79,80,219,221,13,162,65,83,
            68,70,71,72,74,75,76,186,222,192,160,220,90,88,67,86,
            66,78,77,188,190,191,161,106,164,32,20,112,113,114,115,116,
            117,118,119,120,121,144,145,103,104,105,109,100,101,102,107,97,
            98,99,96,110,0,0,0,122,123
        };
        // Keep left/right, number pad and navigation physically distinct, including Num Lock off.
        public static int Physical(int vk,int scan,int flags) {
            if(scan==255 || vk==255 || vk==0)return 0;
            if(vk==19 || vk==44)return vk;
            if((flags&2)!=0) {
                if(scan==28 || vk==13)return PadEnter;
                if(vk==17)return 163;
                if(vk==18)return 165;
                return vk;
            }
            if(scan>0 && scan<physical.Length && physical[scan]!=0)return physical[scan];
            return vk==16?160:vk==17?162:vk==18?164:vk;
        }
    }

    internal sealed class Motion
    {
        public readonly List<int> Held=new List<int>();
        public readonly int[] Logical=new int[257];
        public int Focus;
        public bool Private, Paused, Dozing=true;
        public double LastTap=-20, LastAction, LastMove=-20, Release=-20;
        public double LeftAt=-20, RightAt=-20, MidAt=-20, WheelAt=-20;
        public bool Left,Right,Mid;
        public int Wheel;
        public float MouseX,MouseY,LookX,LookY,Speed,Tap,Blink,Sleep,Joy,Lean;
        public double T;
        public PointF Tip=Board.Rest;
        public float Lift=0, Wrist, Flap, Tuck;
        public float HeadX,HeadY,HeadTilt;
        double stepAt=-1,nextBlink=2.6;
        float dx,dy, aimX,aimY;
        PointF from=Board.Rest,to=Board.Rest;
        double began=-5, travel=.08;
        float oldLift;
        bool home=true;
        public void Clear(double t){
            Held.Clear(); Array.Clear(Logical,0,Logical.Length);
            Left=Right=Mid=false;Focus=Wheel=0;
            LastTap=LeftAt=RightAt=MidAt=WheelAt=LastMove=Release=-20;
            dx=dy=MouseX=MouseY=aimX=aimY=Speed=Tap=Lean=Lift=oldLift=Wrist=Tuck=0;
            LookX=LookY=HeadX=HeadY=HeadTilt=0;
            from=to=Tip=Board.Rest;home=true;began=-5; LastAction=t;
        }
        public void Privacy(bool on,double t){Private=on;Clear(t);}
        static float Distance(PointF a,PointF b){
            float x=a.X-b.X,y=a.Y-b.Y;return (float)Math.Sqrt(x*x+y*y);
        }
        void Reach(int code,double t, bool returning) {
            Focus=returning||Private?0:code;
            from=Tip;oldLift=Lift;
            to=Focus!=0?Board.Target(Focus):Board.Rest;
            float dist=Distance(from,to);
            travel=returning?.19:(.026+Math.Min(.027,dist*.00016));
            began=t;home=returning;
        }
        public void Key(int code,bool down,double t,int logical=0) {
            if(Paused || code<8 || code>256 || code==255)return;
            if(!down) {
                if(Held.Remove(code)) {
                    Logical[code]=0;
                    if(Held.Count==0)Release=t;
                    else if(code==Focus && t-began>travel+.065)Reach(Held[Held.Count-1],t,false);
                }
                return;
            }
            if(Held.Contains(code))return;
            Logical[code]=logical==0?(code==Board.PadEnter?13:code):logical;
            Held.Add(code);
            LastAction=LastTap=t;
            Reach(code,t,false);
        }
        public bool Lit(int code) {
            return !Private && !Paused && (Held.Contains(code) || (code==Focus && T-began<travel+.11));
        }
        public void Move(float x,float y,double t) {
            if(Paused || (x==0 && y==0))return;
            dx+=x;dy+=y;LastMove=LastAction=t;
        }
        public void Buttons(int flags,int delta,double t){
            if(Paused || flags==0)return;
            LastAction=t;
            if((flags&1)!=0){Left=true;LeftAt=t;}
            if((flags&2)!=0)Left=false;
            if((flags&4)!=0){Right=true;RightAt=t;}
            if((flags&8)!=0)Right=false;
            if((flags&16)!=0){Mid=true;MidAt=t;}
            if((flags&32)!=0)Mid=false;
            if((flags&0xc00)!=0){Wheel=Math.Sign(delta)*((flags&0x800)!=0?2:1);WheelAt=t;}
        }
        public static float Clip(double n,double a,double b){return (float)Math.Max(a,Math.Min(b,n));}
        static float Blend(float v,float dest,double dt,double rate){return v+(dest-v)*(float)(1-Math.Exp(-rate*dt));}
        static float Ease(float k){return k*k*(3-2*k);}
        void Keyboard(double t,double dt){
            if(!home && Held.Count==0 && t-Release>.175 && t-began>travel+.085)Reach(0,t,true);
            else if(!Private && Held.Count>0 && Focus!=Held[Held.Count-1] && t-began>travel+.085)Reach(Held[Held.Count-1],t,false);
            float progress=Clip((t-began)/travel,0,1);
            float ease=Ease(progress);
            float arc=4*progress*(1-progress);
            double age=t-began-travel;
            float dist=Distance(from,to);
            float impact=home?0:Clip(1-Math.Max(0,age)/.12,0,1)*Ease(Clip((progress-.7)/.3,0,1));
            float after=home?0:Ease(Clip((age-.045)/.10,0,1));
            float hover=Held.Count==0?after*9:0;
            Tip=new PointF(from.X+(to.X-from.X)*ease,from.Y+(to.Y-from.Y)*ease);
            Lift=oldLift*(1-ease)+arc*(home?4:Math.Min(17,8+dist*.075f))+hover;
            Tap=impact;
            Wrist=Blend(Wrist,Clip((Tip.Y-162)*.25,-17,19),dt,30);
            Lean=Blend(Lean,Clip((Tip.X-280)*.06,-5,5),dt,17);
            Tuck=Blend(Tuck,Clip((Tip.X-215)/31,0,1)*Clip((Tip.Y-174)/32,0,1),dt,30);
        }
        public void Tick(double t,float lookX,float lookY){
            double dt=stepAt<0?.017:Math.Max(.001, Math.Min(.11,t-stepAt));
            T=t;stepAt=t;
            if(t>nextBlink+.23)nextBlink=t+3.4+Math.Sin(t*13);
            Blink=Clip(1-Math.Abs(t-nextBlink-.095)/.095,0,1);
            Sleep=Blend(Sleep,(Paused || (Dozing && t-LastAction>35 && Held.Count==0&&!Left&&!Right&&!Mid))?1:0,dt,t-LastAction<.25&&!Paused?30:5);
            float d=(float)Math.Sqrt(dx*dx+dy*dy);
            if(d>0){
                float f=Clip(1-Math.Exp(-d/19),.04,1);
                aimX=Clip(aimX*.72+dx/d*(2.5+16*f),-29,29);
                aimY=Clip(aimY*.72+dy/d*(2+12*f),-17,17);
                Speed=Math.Max(Speed*.79f,f);
            }else if(t-LastMove>.065){
                aimX=Blend(aimX,0,dt,Left||Right?1:8);
                aimY=Blend(aimY,0,dt,Left||Right?1:8);
                Speed=Blend(Speed,0,dt,12);
            }
            dx=dy=0;
            MouseX=Blend(MouseX,aimX,dt,31);MouseY=Blend(MouseY,aimY,dt,31);
            Keyboard(t,dt);
            // Recent input is a bounded gaze target, not a cursor-sized body movement.
            // Keyboard focus temporarily takes precedence, then gently hands back to the mouse.
            float pointerX=Clip(lookX*.72+MouseX/40.0,-1,1);
            float pointerY=Clip(lookY*.72+MouseY/28.0,-1,1);
            float keyWeight=Private?0:Clip(1-(t-LastTap)/.42,0,1);
            PointF key=Focus!=0?Board.Target(Focus):Tip;
            float keyX=Clip((key.X-218)/130.0,-1,1),keyY=Clip((key.Y-125)/125.0,-1,1);
            float targetX=Paused?0:pointerX*(1-keyWeight)+keyX*keyWeight;
            float targetY=Paused?0:pointerY*(1-keyWeight)+keyY*keyWeight;
            LookX=Blend(LookX,targetX,dt,19);LookY=Blend(LookY,targetY,dt,19);
            HeadX=Blend(HeadX,targetX,dt,10);HeadY=Blend(HeadY,targetY,dt,10);
            HeadTilt=Blend(HeadTilt,Paused?0:Clip(HeadX*3.0+HeadY*.8+Tap*.7,-4,4),dt,11);
            Joy=Clip(1-(t-Math.Max(LastTap,Math.Max(LeftAt,RightAt)))/.34,0,1);
            Flap+=(float)dt*(2.1f+1.75f*Joy+1.5f*Speed)*(1-Sleep*.78f);
        }
    }
}
