using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JuanJuan
{
    internal static class Palette
    {
        internal static readonly Color Paper=RGB(0xfff1d9), Ink=RGB(0x233430), Muted=RGB(0x63726e);
        internal static readonly Color Pine=RGB(0x166654), Hover=RGB(0xe8f3ed), Line=RGB(0xdde5df);
        internal static Color RGB(int number){return Color.FromArgb(255,number>>16,(number>>8)&255,number&255);}
        internal static void Box(Graphics g,RectangleF bounds,float radius,Color fill,Color line)
        {
            using(GraphicsPath shape=new GraphicsPath()){
                float d=Math.Min(radius*2,Math.Min(bounds.Height,bounds.Width));
                shape.AddArc(bounds.Left,bounds.Top,d,d,180,90);
                shape.AddArc(bounds.Right-d,bounds.Top,d,d,270,90);
                shape.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90);
                shape.AddArc(bounds.Left,bounds.Bottom-d,d,d,90,90);
                shape.CloseFigure();
                using(var b=new SolidBrush(fill))g.FillPath(b,shape);
                if(line.A!=0)using(var p=new Pen(line,1))g.DrawPath(p,shape);
            }
        }
        internal static void LabelText(Graphics g,Font font,Color color,Rectangle bounds,string text,bool center)
        {
            TextRenderer.DrawText(g,text,font,bounds,color,TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                (center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
        }
    }

    // Keep native keyboard navigation and button accessibility with a small drawn face.
    internal class SoftButton : Button
    {
        internal bool Picked;
        internal bool Plain;
        internal int Swatch=-1;
        bool hot;
        internal SoftButton()
        {
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            UseVisualStyleBackColor=false;Cursor=Cursors.Hand;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            float s=Height/34f;
            Color bg=Picked?(hot?Palette.RGB(0x115342):Palette.Pine):hot?Palette.Hover:Plain?BackColor:Color.White;
            Color line=Picked||Plain?Color.Transparent:Palette.Line;
            if(Focused && ShowFocusCues)line=Palette.RGB(0xc48121);
            Palette.Box(g,new RectangleF(1,1,Width-2,Height-2),8*s,bg,line);
            Rectangle content=ClientRectangle;
            if(Swatch>=0) {
                float d=18*s;
                using(var b=new SolidBrush(Palette.RGB(Swatch)))g.FillEllipse(b,11*s,(Height-d)/2,d,d);
                using(var p=new Pen(Color.FromArgb(42,0,0,0)))g.DrawEllipse(p,11*s,(Height-d)/2,d,d);
                using(var p=new Pen(Palette.Muted,1.4f*s)){
                    float x=Width-15*s,y=Height*.5f;
                    g.DrawLines(p,new[]{new PointF(x-4*s,y-2*s),new PointF(x,y+2*s),new PointF(x+4*s,y-2*s)});
                }
                content.X+=(int)(38*s);content.Width-=(int)(56*s);
            }
            Palette.LabelText(g,Font,Picked?Color.White:Plain?Palette.Pine:Palette.Ink,content,Text,Swatch<0);
        }
    }

    internal sealed class ToggleRow : CheckBox
    {
        internal ToggleRow()
        {
            AutoSize=false;Cursor=Cursors.Hand;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
            float s=Height/36f, h=22*s, w=40*s, x=Width-w-2*s, y=(Height-h)/2, inset=3*s;
            Palette.LabelText(g,Font,Enabled?Palette.Ink:Palette.Muted,ClientRectangle,Text,false);
            Color bg=!Enabled?Palette.Line:Checked?Palette.Pine:Palette.RGB(0xbdc8c3);
            Palette.Box(g,new RectangleF(x,y,w,h),h/2,bg,Color.Transparent);
            g.FillEllipse(Brushes.White,x+inset+(Checked?w-h:0),y+inset,h-2*inset,h-2*inset);
            if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
        }
    }

    // This preview uses its own motion state. The demo buttons never synthesize system input.
    internal sealed class PetPreview : Control
    {
        readonly Art art=new Art();
        readonly Motion motion=new Motion();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Timer animation=new Timer();
        double releaseAt;
        bool released=true;
        internal PetPreview()
        {
            DoubleBuffered=true;BackColor=Palette.Paper;TabStop=false;
            AccessibleName="小唐按键效果预览";
            motion.Dozing=false;
            animation.Interval=25;
            animation.Tick+=delegate{
                double t=clock.Elapsed.TotalSeconds;
                if(!released && t>=releaseAt) {
                    released=true;
                    motion.Buttons(2|8,0,t);
                    motion.Key(32,false,t);motion.Key(65,false,t);motion.Key(76,false,t);
                }
                motion.Tick(t,0,0);
                if(t>=releaseAt+.55){animation.Stop();motion.Clear(t);motion.Tick(t,0,0);motion.Blink=0;}
                Invalidate();
            };
        }
        internal void SetColors(int left,int right,int key)
        {
            art.LeftClickColor=left;art.RightClickColor=right;art.KeyColor=key;
            Invalidate();
        }
        internal void Demo(int which)
        {
            double now=clock.Elapsed.TotalSeconds;
            motion.Clear(now);
            if(which==2 || which==3){
                motion.Key(32,true,now);motion.Key(65,true,now);motion.Key(76,true,now);
            }
            if(which!=2)motion.Buttons(which==0?1:which==1?4:5,0,now);
            releaseAt=now+.85;released=false;
            motion.Tick(now,0,0);animation.Start();Invalidate();
        }
        static void Star(Graphics g,float x,float y,float size)
        {
            PointF[] points=new PointF[8];
            for(int i=0;i<8;i++){
                double a=i*Math.PI/4;
                float r=i%2==0?size:size*.31f;
                points[i]=new PointF(x+(float)Math.Cos(a)*r,y+(float)Math.Sin(a)*r*1.17f);
            }
            using(var b=new SolidBrush(Palette.RGB(0xe9a241)))g.FillPolygon(b,points);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            float scale=Width/(float)Art.Width;
            Star(g,64*scale,89*scale,15*scale);Star(g,362*scale,44*scale,10*scale);
            Star(g,390*scale,78*scale,17*scale);
            art.Draw(g,motion,scale);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){animation.Dispose();art.Dispose();}
            base.Dispose(disposing);
        }
    }

    internal sealed class SettingsWindow : Form
    {
        readonly Pet pet;
        readonly Startup startup;
        readonly float factor;
        readonly Panel side=new Panel();
        readonly PetPreview preview=new PetPreview();
        readonly SoftButton[] sizes=new SoftButton[4], colors=new SoftButton[3];
        readonly string[] colorNames={"鼠标左键","鼠标右键","键盘高亮"};
        readonly ToggleRow launch,dim,doze;
        readonly Label status;
        readonly ToolTip tips=new ToolTip();
        readonly Font regular,small,heading,brand,hex;
        bool filling,otherStartup;
        int chosenSize;
        string startupWarning;

        internal SettingsWindow(Pet owner,Icon icon,bool testing)
        {
            pet=owner;startup=new Startup(testing);
            Text="小唐桌宠  ·  设置"; Icon=icon;
            BackColor=Color.White;ForeColor=Palette.Ink;
            StartPosition=FormStartPosition.Manual; AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            Rectangle area=Screen.FromPoint(Cursor.Position).WorkingArea;
            Location=new Point(area.Left+12,area.Top+12);
            float dpi;
            using(Graphics g=CreateGraphics())dpi=g.DpiX;
            try{uint d=Desktop.GetDpiForWindow(Handle);if(d>0)dpi=d;}catch(EntryPointNotFoundException){}
            factor=Math.Max(.85f,Math.Min(dpi/96f,Math.Min((area.Width-32)/664f,(area.Height-86)/480f)));
            AutoScroll=true;
            ClientSize=new Size(Math.Min(Px(664),area.Width-20),Math.Min(Px(480),area.Height-70));
            Location=new Point(area.Left+(area.Width-Width)/2,area.Top+(area.Height-Height)/2);
            regular=MakeFont(14,false);small=MakeFont(13,false);
            brand=MakeFont(25,true);heading=MakeFont(18,true);
            hex=new Font("Consolas",14*factor,FontStyle.Regular,GraphicsUnit.Pixel);
            Font=regular;
            SuspendLayout();
            side.BackColor=Palette.Paper; Place(this,side,0,0,248,480);
            LabelAt(side,"小唐桌宠",24,24,198,38,brand,Palette.Ink);
            LabelAt(side,"v1.3.0",25,62,185,22,small,Palette.Muted);
            Place(side,preview,8,84,232,155);
            LabelAt(side,"试试按键效果",0,257,248,24,small,Palette.Muted).TextAlign=ContentAlignment.MiddleCenter;
            string[] sample={"左键","右键","键盘"};
            for(int i=0;i<3;i++) {
                int n=i;
                SoftButton b=ButtonAt(side,sample[i],23+i*69,290,64,34,delegate{preview.Demo(n);});
                b.AccessibleName="预览"+colorNames[n];
            }
            ButtonAt(side,"回到屏幕右下角",31,379,186,32,delegate{pet.Home();}).Plain=true;
            SoftButton folder=ButtonAt(side,"打开程序文件夹",31,421,186,36,OpenFolder);
            tips.SetToolTip(folder,Application.ExecutablePath);

            LabelAt(this,"常规设置",276,17,260,32,heading,Palette.Ink);
            launch=Toggle("开机自动启动",55);
            launch.CheckedChanged+=delegate{if(!filling)ChangeStartup();};
            dim=Toggle("半透明显示",139);
            doze=Toggle("空闲时打盹",181);
            dim.CheckedChanged+=delegate{Apply();};
            doze.CheckedChanged+=delegate{Apply();};
            tips.SetToolTip(doze,"连续 35 秒没有键鼠操作时，小唐会闭眼休息。");
            LabelAt(this,"桌宠大小",276,97,88,36,regular,Palette.Ink);
            string[] names={"迷你","小号","中号","大号"};
            for(int i=0;i<4;i++){
                int n=i;
                sizes[i]=ButtonAt(this,names[i],382+64*i,98,60,34,delegate{
                    chosenSize=n;MarkSize();Apply();
                });
                sizes[i].AccessibleName="桌宠大小，"+names[i];
            }

            Divider(228);
            LabelAt(this,"按键颜色",276,237,210,36,heading,Palette.Ink);
            SoftButton reset=ButtonAt(this,"恢复默认",557,239,80,33,ResetColors);
            reset.Plain=true;reset.Font=small;
            tips.SetToolTip(reset,"只恢复鼠标和键盘的高亮颜色");
            for(int i=0;i<3;i++) {
                int n=i;
                LabelAt(this,colorNames[i],276,279+42*i,162,36,regular,Palette.Ink);
                colors[i]=ButtonAt(this,"",490,280+42*i,144,34,delegate{Pick(n);});
                colors[i].Font=hex;
            }
            Divider(411);
            status=LabelAt(this,"更改会自动保存",276,422,252,42,small,Palette.Muted);
            SoftButton done=ButtonAt(this,"完成",540,426,94,36,Close);
            done.Picked=true;AcceptButton=done;CancelButton=done;
            ResumeLayout(false);
            Sync();
            Activated+=delegate{Sync();};
            Shown+=delegate{preview.Demo(3);};
        }

        int Px(int value){return (int)Math.Round(value*factor);}
        Font MakeFont(float px,bool bold){return new Font("Microsoft YaHei UI",px*factor,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
        void Place(Control parent,Control item,int x,int y,int w,int h)
        {
            item.Bounds=new Rectangle(Px(x),Px(y),Px(w),Px(h));
            parent.Controls.Add(item);
        }
        Label LabelAt(Control parent,string caption,int x,int y,int w,int h,Font face,Color ink)
        {
            Label label=new Label{AutoSize=false,Text=caption,Font=face,ForeColor=ink,BackColor=parent.BackColor,
                UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,Margin=System.Windows.Forms.Padding.Empty};
            Place(parent,label,x,y,w,h);return label;
        }
        SoftButton ButtonAt(Control parent,string caption,int x,int y,int w,int h,Action click)
        {
            SoftButton b=new SoftButton{Text=caption,BackColor=parent.BackColor,Font=regular};
            b.Click+=delegate{click();};Place(parent,b,x,y,w,h);return b;
        }
        void Divider(int y){Place(this,new Panel{BackColor=Palette.Line},276,y,358,1);}
        ToggleRow Toggle(string label,int y)
        {
            ToggleRow row=new ToggleRow{Text=label,AccessibleName=label,BackColor=BackColor,Font=regular};
            Place(this,row,276,y,360,36);return row;
        }
        void MarkSize()
        {
            for(int i=0;i<sizes.Length;i++) {
                sizes[i].Picked=i==chosenSize;
                sizes[i].AccessibleDescription=i==chosenSize?"当前选中":"";
                sizes[i].Invalidate();
            }
        }
        void SetHue(int i,int value)
        {
            colors[i].Swatch=value;
            colors[i].Text="#"+value.ToString("X6");
            colors[i].AccessibleName=colorNames[i]+" "+colors[i].Text+"，点击修改";
            colors[i].Invalidate();
        }
        internal void Sync()
        {
            filling=true;
            try {
                Options input=pet.Preferences;
                chosenSize=input.Size;MarkSize();dim.Checked=input.Dim;doze.Checked=pet.model.Dozing;
                SetHue(0,input.LeftClickColor);SetHue(1,input.RightClickColor);SetHue(2,input.KeyColor);
                preview.SetColors(input.LeftClickColor,input.RightClickColor,input.KeyColor);
                ReadStartup();
            } finally {filling=false;}
        }
        void ReadStartup()
        {
            try {
                launch.Enabled=true;launch.Checked=startup.Read(out otherStartup);
                startupWarning=otherStartup?"自启项指向其他位置":"";
                tips.SetToolTip(launch,otherStartup?"点击开关可改为启动这份小唐。":"登录当前 Windows 账户时启动小唐。");
            } catch(Exception ex) {
                launch.Enabled=false;
                startupWarning="无法读取 Windows 启动项";
                tips.SetToolTip(launch,ex.Message);
            }
            if(status!=null && status.Tag==null)ReportSave(true);
        }
        void ChangeStartup()
        {
            bool desired=launch.Checked;
            try {
                if(otherStartup && desired && MessageBox.Show(this,"现有的小唐启动项指向其他位置。要切换到当前这份小唐吗？",
                    "开机自动启动",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                startup.Set(desired);
            } catch(Exception ex) {
                MessageBox.Show(this,"启动项修改失败。请检查 Windows 启动应用设置。"+Environment.NewLine+ex.Message,
                    "开机自动启动",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            } finally {
                filling=true;
                try { ReadStartup(); } finally { filling=false; }
            }
        }
        internal void ReportSave(bool ok)
        {
            if(IsDisposed || status==null)return;
            status.Tag=ok?null:(object)false;
            status.ForeColor=ok && String.IsNullOrEmpty(startupWarning)?Palette.Muted:Palette.RGB(0xa34123);
            status.Text=!ok?"设置未保存，请检查文件夹权限":String.IsNullOrEmpty(startupWarning)?"更改会自动保存":startupWarning;
        }
        void Apply()
        {
            if(filling)return;
            preview.SetColors(colors[0].Swatch,colors[1].Swatch,colors[2].Swatch);
            pet.ApplyPanel(chosenSize,dim.Checked,doze.Checked,colors[0].Swatch,colors[1].Swatch,colors[2].Swatch);
        }
        void Pick(int n)
        {
            using(ColorDialog dlg=new ColorDialog()){
                dlg.AnyColor=true;dlg.SolidColorOnly=true;dlg.FullOpen=true;
                dlg.Color=Palette.RGB(colors[n].Swatch);
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                SetHue(n,dlg.Color.ToArgb()&0xffffff);Apply();preview.Demo(n);
            }
        }
        internal void ResetColors()
        {
            SetHue(0,Art.DefaultLeftColor);SetHue(1,Art.DefaultRightColor);SetHue(2,Art.DefaultKeyColor);
            Apply();preview.Demo(3);
        }
        void OpenFolder()
        {
            try {
                Process.Start(new ProcessStartInfo(Application.StartupPath){UseShellExecute=true,Verb="open"});
            } catch(Exception ex) {
                MessageBox.Show(this,Application.StartupPath+Environment.NewLine+ex.Message,"程序所在位置");
            }
        }
        protected override void Dispose(bool disposing)
        {
            bool release=disposing && !IsDisposed;
            if(release)tips.Dispose();
            base.Dispose(disposing);
            if(release) {
                regular.Dispose();small.Dispose();heading.Dispose();brand.Dispose();hex.Dispose();
            }
        }
    }
}
