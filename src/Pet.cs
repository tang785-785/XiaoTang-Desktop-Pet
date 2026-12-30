using System;
using System.Drawing;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("小唐桌宠")]
[assembly: AssemblyDescription("XiaoTang Desktop Pet — local keyboard and mouse animation")]
[assembly: AssemblyProduct("小唐桌宠")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

namespace JuanJuan
{
    internal sealed class Options
    {
        public int Size=1;
        public int LeftClickColor=Art.DefaultLeftColor, RightClickColor=Art.DefaultRightColor, KeyColor=Art.DefaultKeyColor;
        public bool Dim, Private, Sleep=true, Remember;
        public Point Place;
        public static readonly float[] Scales={.32f,.421875f,.515625f,.64f};
        static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"XiaoTangDesktopPet");
        static readonly string FileName=Path.Combine(Folder,"settings.ini");
        public void Load()
        {
            if(File.Exists(FileName)) { Load(FileName); return; }
            string legacy=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"JuanJuan-Gaze.ini");
            if(File.Exists(legacy)) { Load(legacy); return; }
            // A previous portable install may have been left at the root of D:.
            try {
                if(new DriveInfo("D").DriveType==DriveType.Fixed && File.Exists(@"D:\桌宠.exe"))
                    Load(@"D:\JuanJuan-Gaze.ini");
            } catch(IOException){} catch(UnauthorizedAccessException){} catch(System.Security.SecurityException){}
        }
        internal void Load(string path)
        {
            try {
                if(!File.Exists(path))return;
                using(var reader=new StreamReader(path)){
                    for(int i=0;i<32;i++){
                        string line=reader.ReadLine();if(line==null)break;
                        string[] p=line.Split(new char[]{'='}, StringSplitOptions.None);int n;
                        if(p.Length!=2 || !int.TryParse(p[1],out n))continue;
                        switch(p[0]) {
                            case "Size": if(n>=0 && n<Scales.Length)Size=n;break;

                            case "Dim": Dim=n==1;break;
                            case "Private": Private=n==1;break;
                            case "Sleep": Sleep=n!=0;break;
                            case "LeftClickColor": if(n>=0 && n<=0xffffff)LeftClickColor=n;break;
                            case "RightClickColor": if(n>=0 && n<=0xffffff)RightClickColor=n;break;
                            case "KeyColor": if(n>=0 && n<=0xffffff)KeyColor=n;break;
                            case "Left": Place.X=n;break;
                            case "Top": Place.Y=n;Remember=true;break;
                        }
                    }
                }
            } catch(IOException){} catch(UnauthorizedAccessException){}
        }
        public bool Save(){return Save(FileName);}
        internal bool Save(string path)
        {
            string tmp=null;
            try {
                string[] lines={"Size="+Size,"Dim="+(Dim?1:0),"Private="+(Private?1:0),
                    "Sleep="+(Sleep?1:0),"Left="+Place.X,"Top="+Place.Y,"LeftClickColor="+LeftClickColor,
                    "RightClickColor="+RightClickColor,"KeyColor="+KeyColor};
                string parent=Path.GetDirectoryName(Path.GetFullPath(path));
                Directory.CreateDirectory(parent);
                tmp=Path.Combine(parent,Guid.NewGuid().ToString("N")+".tmp");
                File.WriteAllLines(tmp,lines);
                if(File.Exists(path))File.Replace(tmp,path,null);
                else File.Move(tmp,path);
                tmp=null;
                return true;
            } catch(IOException){} catch(UnauthorizedAccessException){} catch(System.Security.SecurityException){}
            finally {
                if(tmp!=null)try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
            }
            return false;
        }
    }

    internal sealed class MenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground {get{return Color.White;}}
        public override Color ImageMarginGradientBegin {get{return ToolStripDropDownBackground;}}
        public override Color ImageMarginGradientMiddle {get{return ToolStripDropDownBackground;}}
        public override Color ImageMarginGradientEnd {get{return ToolStripDropDownBackground;}}
        public override Color MenuItemSelected {get{return Color.Gainsboro;}}
        public override Color MenuItemSelectedGradientBegin {get{return MenuItemSelected;}}
        public override Color MenuItemSelectedGradientEnd {get{return MenuItemSelected;}}
        public override Color CheckBackground {get{return Color.Gainsboro;}}
        public override Color CheckSelectedBackground {get{return MenuItemSelected;}}
        public override Color MenuBorder {get{return Color.Black;}}
        public override Color MenuItemBorder {get{return Color.Gray;}}
        public override Color SeparatorDark {get{return Color.Gainsboro;}}
        public override Color SeparatorLight {get{return ToolStripDropDownBackground;}}
    }

    internal sealed class Pet : Form
    {
        readonly Art art=new Art();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
        readonly Options opt=new Options();
        internal readonly Motion model=new Motion();
        readonly NotifyIcon tray=new NotifyIcon();
        readonly ContextMenuStrip pop=new ContextMenuStrip();
        readonly bool testMode;
        readonly Font menuFont=new Font("Microsoft YaHei UI",10F);
        readonly Font titleFont=new Font("Microsoft YaHei UI",10F,FontStyle.Bold);
        readonly Icon icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        readonly EventWaitHandle recall;
        internal EventWaitHandle SettingsRequest;
        internal SettingsWindow PanelWindow;
        bool saveFailed;
        Canvas surface;
        bool ready, sizing, dragging, pass, listening, cleanup, stale=true, hasPoint, changed;
        bool locked;
        Point down, start, previous;
        int lastDpi;
        double checkedAt, sampled, saveAt;
        ToolStripMenuItem maskItem,throughItem,fadeItem,sleepItem,hideItem,pauseItem;
        ToolStripMenuItem[] sizes;
        ToolStripMenuItem leftColorItem,rightColorItem;

        public Pet(EventWaitHandle wake,bool testing)
        {
            recall=wake;testMode=testing;
            if(!testMode)opt.Load();
            model.Private=opt.Private;model.Dozing=opt.Sleep;
            art.LeftClickColor=opt.LeftClickColor;art.RightClickColor=opt.RightClickColor;art.KeyColor=opt.KeyColor;

            Text="小唐桌宠";Icon=icon;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None; MaximizeBox=MinimizeBox=false;
            Size=new Size(189,125);
            Location=opt.Remember ? KeepVisible(opt.Place,Size):Corner(Size);
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque|ControlStyles.StandardDoubleClick,true);
            MakeMenu();
            tray.Icon=icon;tray.Text="小唐桌宠 · 右键设置";
            tray.ContextMenuStrip=pop;
            tray.MouseClick+=delegate(object sender, MouseEventArgs e){
                if(e.Button!=MouseButtons.Left)return;
                if(!Visible || pass) Recall();
                else HidePet();
            };
            timer.Interval=16;timer.Tick+=delegate{Frame();};
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {
            get {
                CreateParams p=base.CreateParams;
                p.ExStyle|=0x80000|0x8000000|0x80; // layered, no-activate, tool window
                return p;
            }
        }
        static Point Corner(Size size)
        {
            Rectangle a=Screen.PrimaryScreen.WorkingArea;
            return new Point(a.Right-size.Width-24,a.Bottom-size.Height-15);
        }
        static Point KeepVisible(Point p,Size size)
        {
            Rectangle a=Screen.FromRectangle(new Rectangle(p,size)).WorkingArea;
            return new Point(Math.Max(a.Left,Math.Min(p.X,a.Right-size.Width)),Math.Max(a.Top,Math.Min(p.Y,a.Bottom-size.Height)));
        }
        double Now {get{return clock.Elapsed.TotalSeconds;}}
        void SaveSoon()
        {
            if(testMode)return;
            changed=true;saveAt=Now+.4;
        }
        void SaveSettings()
        {
            if(!changed||testMode)return;
            opt.Place=Location;opt.Private=model.Private;opt.Sleep=model.Dozing;
            bool success=opt.Save();
            if(!success && !saveFailed)
                tray.ShowBalloonTip(3500,"小唐桌宠","无法保存偏好，请检查本地应用数据文件夹的权限或空间。",ToolTipIcon.Warning);
            saveFailed=!success;changed=false;
            if(PanelWindow!=null)PanelWindow.ReportSave(success);
        }
        ToolStripMenuItem Item(ToolStripItemCollection list, string label, Action action)
        {
            var item=new ToolStripMenuItem(label);
            item.ForeColor=Color.Black;
            item.Padding=new Padding(3,4,5,4);
            if(action!=null)item.Click+=delegate{
                action();
                if(PanelWindow!=null && !PanelWindow.IsDisposed)PanelWindow.Sync();
            };
            list.Add(item);
            return item;
        }
        ToolStripMenuItem[] Choices(string title,string[] labels,Action<int> choose)
        {
            var parent=Item(pop.Items,title,null);
            var group=new ToolStripMenuItem[labels.Length];
            for(int i=0;i<labels.Length;i++) {
                int n=i;
                group[i]=Item(parent.DropDownItems,labels[i],delegate{choose(n);SaveSoon();stale=true;});
            }
            return group;
        }
        void MakeMenu()
        {
            pop.Font=menuFont;
            pop.Renderer=new ToolStripProfessionalRenderer(new MenuColors()){RoundedEdges=false};
            pop.ShowImageMargin=false;pop.ShowCheckMargin=true;
            ToolStripMenuItem title=Item(pop.Items,"设置…",OpenSettings);
            title.Font=titleFont;title.ForeColor=Color.Black;
            pop.Items.Add(new ToolStripSeparator());
            maskItem=Item(pop.Items,"隐藏具体键位",TogglePrivacy);
            maskItem.ShortcutKeyDisplayString="Ctrl+Alt+F10";
            pauseItem=Item(pop.Items,"暂停键鼠联动",TogglePause);
            throughItem=Item(pop.Items,"鼠标穿透",TogglePass);
            pop.Items.Add(new ToolStripSeparator());

            sizes=Choices("大小",new[]{"迷你  ·  144 px","小号  ·  189 px","中号  ·  231 px","大号  ·  287 px"},delegate(int n){opt.Size=n;ResizePet(false,false);});
            var mouseColors=Item(pop.Items,"鼠标点击颜色",null);
            leftColorItem=Item(mouseColors.DropDownItems,"左键颜色…",delegate{ChooseMouseColor(true);});
            rightColorItem=Item(mouseColors.DropDownItems,"右键颜色…",delegate{ChooseMouseColor(false);});
            Item(mouseColors.DropDownItems,"恢复默认点击颜色",delegate{SetMouseColors(Art.DefaultLeftColor,Art.DefaultRightColor);});
            fadeItem=Item(pop.Items,"半透明",delegate{opt.Dim=!opt.Dim;SaveSoon();stale=true;});
            sleepItem=Item(pop.Items,"空闲时打盹",delegate{model.Dozing=!model.Dozing;SaveSoon();});
            pop.Items.Add(new ToolStripSeparator());
            Item(pop.Items,"回到屏幕右下角",Home);
            hideItem=Item(pop.Items,"收起到托盘",delegate{if(Visible)HidePet();else Recall();});
            Item(pop.Items,"退出小唐桌宠",Close);
            pop.Opening+=delegate{
                leftColorItem.Text="左键颜色… #"+opt.LeftClickColor.ToString("X6");
                rightColorItem.Text="右键颜色… #"+opt.RightClickColor.ToString("X6");
                maskItem.Checked=model.Private;
                pauseItem.Text=model.Paused?"恢复键鼠联动":"暂停键鼠联动";
                throughItem.Checked=pass;
                throughItem.Enabled=Visible;
                fadeItem.Checked=opt.Dim;sleepItem.Checked=model.Dozing;
                hideItem.Text=Visible?"收起到托盘":"显示小唐桌宠";
                for(int i=0;i<sizes.Length;i++)sizes[i].Checked=opt.Size==i;

            };
        }
        internal void OpenSettings()
        {
            if(cleanup)return;
            if(PanelWindow==null || PanelWindow.IsDisposed) {
                PanelWindow=new SettingsWindow(this,icon,testMode);
                PanelWindow.FormClosed+=delegate{ PanelWindow=null; };
                PanelWindow.Show();
            } else {
                if(PanelWindow.WindowState==FormWindowState.Minimized)
                    PanelWindow.WindowState=FormWindowState.Normal;
                PanelWindow.Show();
                PanelWindow.BringToFront();
                PanelWindow.Activate();
            }
            PanelWindow.Sync();
            if(saveFailed)PanelWindow.ReportSave(false);
        }
        internal Options Preferences {get{return opt;}}
        internal void ApplyPanel(int size,bool dim,bool sleep,int left,int right,int key)
        {
            if(size<0 || size>=Options.Scales.Length || key<0 || key>0xffffff ||
               left<0 || left>0xffffff || right<0 || right>0xffffff)return;
            bool resize=opt.Size!=size;
            opt.Size=size; opt.Dim=dim; model.Dozing=opt.Sleep=sleep;
            art.KeyColor=opt.KeyColor=key;
            SetMouseColors(left,right);
            if(resize)ResizePet(false,false);
            SaveSettings();
        }
        internal void SetMouseColors(int left,int right) {
            if(left<0 || left>0xffffff || right<0 || right>0xffffff)return;
            opt.LeftClickColor=art.LeftClickColor=left;
            opt.RightClickColor=art.RightClickColor=right;
            stale=true;SaveSoon();
        }
        void ChooseMouseColor(bool left) {
            using(var picker=new ColorDialog()){
                int value=left?opt.LeftClickColor:opt.RightClickColor;
                picker.Color=Color.FromArgb(unchecked((int)0xff000000)|value);
                picker.FullOpen=true;picker.AllowFullOpen=true;picker.AnyColor=true;picker.SolidColorOnly=true;
                if(picker.ShowDialog(this)==DialogResult.OK){
                    int chosen=picker.Color.ToArgb()&0xffffff;
                    SetMouseColors(left?chosen:opt.LeftClickColor,left?opt.RightClickColor:chosen);
                }
            }
        }
        internal void TogglePrivacy()
        {
            model.Privacy(!model.Private,Now);stale=true;SaveSoon();
        }
        internal void TogglePause()
        {
            model.Paused=!model.Paused;model.Clear(Now);

            UpdateInput();stale=true;
        }
        internal void TogglePass()
        {
            pass=!pass;Desktop.PassThrough(Handle,pass);
            UpdateInput();
            stale=true;
        }
        internal void HidePet()
        {
            Hide();model.Clear(Now);UpdateInput();
        }
        internal void Home()
        {
            Recall();ResizePet(false,true);SaveSoon();
        }
        internal void Recall()
        {
            if(pass)TogglePass();
            if(!Visible)Show();
            ResizePet(false,false);
            UpdateInput();stale=true;
        }
        void UpdateInput()
        {
            bool want=ready && Visible && !locked && !model.Paused && !cleanup;
            if(want!=listening) {
                if(!Desktop.Listen(Handle,want)) {
                    if(want) {
                        model.Paused=true;
                        if(!testMode)tray.ShowBalloonTip(3000,"小唐桌宠","键鼠未连接，可以从右键菜单重试。",ToolTipIcon.Info);

                    }
                } else listening=want;
                hasPoint=false;
            }
            tray.Text=model.Paused?"小唐桌宠 · 已暂停  |  右键设置":!Visible?"小唐桌宠 · 单击显示":pass?"小唐桌宠 · 单击取消穿透":"小唐桌宠 · 单击收起  |  右键设置";
        }
        int Dpi()
        {
            try{uint d=Desktop.GetDpiForWindow(Handle);return d>0?(int)d:96;}
            catch(EntryPointNotFoundException){return 96;}
        }
        internal void ResizePet(bool first, bool reset)
        {
            if(sizing || !ready)return;
            sizing=true;
            try {
                int dpi=Dpi();lastDpi=dpi;
                float scale=Options.Scales[opt.Size]*Math.Min(3f,dpi/96f);
                Rectangle wa=Screen.FromControl(this).WorkingArea;
                scale=Math.Min(scale,Math.Min((wa.Width-12f)/Art.Width,(wa.Height-12f)/Art.Height));
                Canvas old=surface;
                surface=new Canvas(Math.Max(.28f,scale));
                Point p;
                if(reset || (first && !opt.Remember))p=Corner(surface.Size);
                else if(first)p=opt.Place;
                else p=new Point(Left+(Width-surface.Size.Width)/2,Bottom-surface.Size.Height);
                p=KeepVisible(p,surface.Size);
                if(old!=null)old.Dispose();
                Desktop.SetWindowPos(Handle,new IntPtr(-1),p.X,p.Y,surface.Size.Width,surface.Size.Height,0x10);
                stale=true;
            } finally{sizing=false;}
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);ready=true;ResizePet(true,false);
            tray.Visible=!testMode;


            UpdateInput();
            Microsoft.Win32.SystemEvents.SessionSwitch+=SessionSwitch;
            Frame();timer.Start();
        }
        void SessionSwitch(object sender,Microsoft.Win32.SessionSwitchEventArgs e)
        {
            if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionLock)locked=true;
            else if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionUnlock)locked=false;
            else return;
            model.Clear(Now);UpdateInput();stale=true;
        }
        internal bool IsListening {get{return listening;}}
        internal void Frame()
        {
            if(!ready||cleanup)return;
            double now=Now;
            if(recall!=null && recall.WaitOne(0))Recall();
            if(SettingsRequest!=null && SettingsRequest.WaitOne(0))OpenSettings();
            if(changed && now>=saveAt)SaveSettings();
            if(locked || !Visible || surface==null) {timer.Interval=150;return;}
            Point pos=Point.Empty;
            if(listening && !testMode && !Desktop.GetCursorPos(out pos)) {model.Clear(now);hasPoint=false;return;}
            if(StandalonePointer(now,pos))model.Move(pos.X-previous.X,pos.Y-previous.Y,now);
            previous=pos;hasPoint=true;sampled=now;
            if(listening && !testMode && now-checkedAt>.22) {
                checkedAt=now;
                if(now-model.LastTap>.2) {
                    // Correct lost releases only for keys that are already down.
                    for(int i=model.Held.Count-1;i>=0;i--) {
                        int k=model.Held[i];
                        if(Desktop.GetAsyncKeyState(model.Logical[k])>=0)model.Key(k,false,now);
                    }
                }
                if(model.Left && Desktop.GetAsyncKeyState(1)>=0)model.Left=false;
                if(model.Right && Desktop.GetAsyncKeyState(2)>=0)model.Right=false;
                if(model.Mid && Desktop.GetAsyncKeyState(4)>=0)model.Mid=false;
            }
            bool active=now-model.LastAction<.68 || (model.Sleep>.02 && model.Sleep<.99) || dragging;
            timer.Interval=active?15:model.Sleep>.98?140:65;
            if(!stale && !active && now-model.T<(model.Sleep>.98?.095:.047))return;
            float gazeX=listening?Motion.Clip((pos.X-Left-Width*.48)/(Width*1.15),-1,1):0;
            float gazeY=listening?Motion.Clip((pos.Y-Top-Height*.52)/(Height*1.4),-1,1):0;
            model.Tick(now,gazeX,gazeY);
            surface.Paint(Handle,Location,art,model,(byte)(opt.Dim?173:255));stale=false;
            if(opt.Private!=model.Private){opt.Private=model.Private;SaveSoon();}
        }
        bool StandalonePointer(double now,Point p)
        {
            return !testMode && listening && hasPoint && previous!=p && model.LastMove<sampled && now-sampled<.25;
        }

        protected override void WndProc(ref Message msg)
        {
            if(msg.Msg==0x0021){msg.Result=new IntPtr(3);return;} // MA_NOACTIVATE
            if(msg.Msg==Desktop.Raw && listening && !testMode && !cleanup && Visible && !locked && !model.Paused) {
                Desktop.Read(msg.LParam,model,Now);
                if(timer.Interval>15)timer.Interval=15;
            }
            if(msg.Msg==Desktop.Device && msg.WParam.ToInt64()==2 && ready)model.Clear(Now);
            base.WndProc(ref msg);
            if(ready && !cleanup && !sizing && (msg.Msg==Desktop.DisplayChange || msg.Msg==Desktop.ChangedDpi))
                BeginInvoke((Action)delegate{if(!dragging && !cleanup)ResizePet(false,false);});
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left && e.Clicks==1) {
                dragging=true;down=Cursor.Position; start=Location;Capture=true;
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if(!dragging || (e.Button&MouseButtons.Left)==0)return;
            Point p=Cursor.Position;
            p=KeepVisible(new Point(start.X+p.X-down.X,start.Y+p.Y-down.Y),Size);
            Desktop.SetWindowPos(Handle,IntPtr.Zero,p.X,p.Y,0,0,0x15);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if(e.Button==MouseButtons.Left && dragging) {
                dragging=false;Capture=false;
                if(lastDpi!=Dpi())ResizePet(false,false);
                if(start!=Location)SaveSoon();
            }
            if(e.Button==MouseButtons.Right)pop.Show(Cursor.Position);
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if(!Capture)dragging=false;
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if(e.Button==MouseButtons.Left)TogglePrivacy();
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveSettings();
            if(PanelWindow!=null)PanelWindow.Close();
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing && !cleanup) {
                cleanup=true;
                Microsoft.Win32.SystemEvents.SessionSwitch-=SessionSwitch;
                if(listening)Desktop.Listen(IntPtr.Zero,false);
                if(PanelWindow!=null)PanelWindow.Dispose();
                timer.Dispose();tray.Visible=false;tray.Dispose();
                pop.Dispose();menuFont.Dispose();titleFont.Dispose();
                if(surface!=null)surface.Dispose();art.Dispose();icon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
    static class Program
    {
        const string WakeName=@"Local\JuanJuan_Gaze_DesktopPet_0240";
        const string SettingsName=@"Local\XiaoTangDesktopPet_OpenSettings_130";
        // Called only after the user accepts the installer's shortcut prompt.
        static void DesktopShortcut()
        {
            try {
                string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if(String.IsNullOrEmpty(desktop))throw new DirectoryNotFoundException();
                string file=Path.Combine(desktop,"小唐桌宠.lnk");
                if(File.Exists(file))return;
                Type shellType=Type.GetTypeFromProgID("WScript.Shell",true);
                object shell=Activator.CreateInstance(shellType);
                object link=shellType.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{file});
                Type t=link.GetType();
                t.InvokeMember("TargetPath",BindingFlags.SetProperty,null,link,new object[]{Application.ExecutablePath});
                t.InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,link,new object[]{Application.StartupPath});
                t.InvokeMember("Description",BindingFlags.SetProperty,null,link,new object[]{"小唐桌宠 · 右键打开设置"});
                t.InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);
                if(!File.Exists(file))throw new IOException();
            } catch(Exception) {
                MessageBox.Show("未能添加桌面快捷方式，仍可打开小唐。程序位置为"+Environment.NewLine+Application.ExecutablePath,
                    "小唐桌宠",MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
        }
        [STAThread]
        public static void Main(string[] args)
        {
            bool settings=Array.IndexOf(args,"--settings")>=0;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            if(Array.IndexOf(args,"--shortcut")>=0)DesktopShortcut();
            try {
                while(true) {
                    bool first;
                    using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,WakeName,out first)){
                        if(first) {
                            using(var requests=new EventWaitHandle(false,EventResetMode.AutoReset,SettingsName))
                            using(Pet pet=new Pet(wake,false)) {
                                pet.SettingsRequest=requests;
                                if(settings)pet.Shown+=delegate{pet.BeginInvoke((Action)pet.OpenSettings);};
                                Application.Run(pet);
                            }
                            return;
                        }
                        wake.Set();
                        if(!settings)return;
                        try {
                            using(var requests=EventWaitHandle.OpenExisting(SettingsName))requests.Set();
                            return;
                        } catch(WaitHandleCannotBeOpenedException) {}
                    }
                    // Release our handle first so closing v1.2.7 can remove the old event.
                    if(MessageBox.Show("旧版小唐仍在运行。请右键小唐或托盘图标，选择“退出小唐桌宠”，然后点“重试”。",
                        "小唐桌宠 · 切换到新版",MessageBoxButtons.RetryCancel,MessageBoxIcon.Information)!=DialogResult.Retry)return;
                }
            } catch(Exception ex) {
                MessageBox.Show("小唐桌宠无法继续运行。\r\n"+ex.Message,"小唐桌宠",MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
        }
    }
}
