using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using JuanJuan;

static class Tests {
    static int checkedNum;
    static void Assert(bool ok, string label)
    { if(!ok)throw new Exception("Failed: "+label);checkedNum++; }
    [DllImport("user32.dll")]static extern int GetGuiResources(IntPtr proc,int f);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetWindowLong(IntPtr hwnd,int index);
    static void Unit(){
        var m=new Motion();
        Assert(Desktop.DecodeKey(16,54,0)==161,"right shift");
        Assert(Desktop.DecodeKey(17,29,2)==163,"right ctrl");
        Assert(Desktop.DecodeKey(18,56,0)==164,"left alt");
        Assert(Desktop.DecodeKey(13,28,2)==Board.PadEnter && Desktop.DecodeKey(13,28,0)==13,"two enter keys");
        Assert(Desktop.DecodeKey(37,75,0)==100 && Desktop.DecodeKey(37,75,2)==37,"Num Lock off");
        int[] cluster={144,145,103,104,105,109,100,101,102,107,97,98,99,96,110};
        for(int i=0;i<cluster.Length;i++) Assert(Desktop.DecodeKey(cluster[i],69+i,0)==cluster[i],"number pad");
        Assert(Desktop.DecodeKey(122,87,0)==122 && Desktop.DecodeKey(123,88,0)==123,"F11/F12");
        Assert(Desktop.DecodeKey(90,21,0)==89,"physical positions, alternative layout");
        Assert(Board.All.Count==68,"68-key layout");
        Assert(Board.Has(37)&&Board.Has(38)&&Board.Has(39)&&Board.Has(40)&&Board.Has(46)&&Board.Has(33)&&Board.Has(34)&&Board.Has(35),"compact arrows and navigation");
        Assert(!Board.Has(112)&&!Board.Has(144)&&!Board.Has(96)&&!Board.Has(Board.PadEnter),"no F-row or numpad");
        PointF k0=Board.Point(Board.Length,Board.Depth), k1=Board.Point(0,Board.Depth), k2=Board.Point(Board.Length,0);
        PointF m0=DeskPlane.Mat(0,0),m1=DeskPlane.Mat(12.5f,0),m2=DeskPlane.Mat(0,7.7f);
        float ks=(k1.Y-k0.Y)/(k1.X-k0.X),ms=(m1.Y-m0.Y)/(m1.X-m0.X);
        Assert(Math.Abs(ks-DeskPlane.Slope)<.0001f && Math.Abs(ms-DeskPlane.Slope)<.0001f,"keyboard and mat parallel to desk edge");
        Assert(Math.Abs((k2.X-k0.X)/(k2.Y-k0.Y)-(m2.X-m0.X)/(m2.Y-m0.Y))<.0001f,"shared depth axis");
        Assert(Math.Abs(k0.Y-DeskPlane.EdgeAt(k0.X)-12.34375f)<.001f && m0.Y>DeskPlane.EdgeAt(m0.X),"desk objects on viewer side");
        double angle=DeskPlane.MouseAngle*Math.PI/180;
        Assert(Math.Abs(Math.Sin(angle)/-Math.Cos(angle)-DeskPlane.DepthX/DeskPlane.DepthY)<.0001,"mouse nose along mat depth");
        Assert(Board.Target(65).X>Board.Target(76).X && Board.Target(65).Y>Board.Target(76).Y,"keyboard orientation from dog seat");
        Assert(Board.Target(32).Y<Board.Target(55).Y,"spacebar faces dog");
        var centers=new System.Collections.Generic.HashSet<PointF>();
        double time=0;
        foreach(var spot in Board.All){
            Assert(centers.Add(spot.Center),"unique center");
            Assert(spot.Center.X>160 && spot.Center.X<430 && spot.Center.Y>185 && spot.Center.Y<286,"within reference keyboard");
            m.Key(spot.Code,true,time);
            m.Tick(time+.016,0,0);
            Assert(m.Lift>0,"curved transfer");
            m.Tick(time+.06,0,0);
            Assert(Math.Abs(m.Tip.X-spot.Center.X)<.001 && Math.Abs(m.Tip.Y-spot.Center.Y)<.001 && m.Lift<.001 && m.Lit(spot.Code),"actual contact "+spot.Code);
            m.Key(spot.Code,false,time+.065);
            time+=.075;
        }
        m.Tick(time+.5,0,0);m.Tick(time+.73,0,0);
        Assert(m.Focus==0 && m.Tip==Board.Rest && m.Held.Count==0,"return to rest");
        m.Key(160,true,10);m.Key(162,true,10.05);m.Key(83,true,10.1);m.Key(83,true,10.11);
        m.Tick(10.17,0,0);
        Assert(m.Held.Count==3 && m.Lit(160) && m.Lit(162) && m.Lit(83) && m.Tip==Board.Target(83),"chord & repeat");
        m.Key(83,false,10.18);m.Key(162,false,10.19);m.Key(160,false,10.2);
        m.Tick(10.8,0,0);Assert(!m.Lit(83) && m.Held.Count==0,"clear keys");
        m.Key(65,true,11);m.Privacy(true,11.02);m.Key(65,true,11.2);m.Tick(11.26,0,0);
        Assert(!m.Lit(65)&& m.Tip==Board.Rest && m.Tap>0 && m.Focus==0,"masked taps");
        m.Privacy(false,11.5);m.Move(-20,7,12);m.Tick(12.01,0,0);
        Assert(m.MouseX<0 && m.MouseY>0,"motion");
        m.Move(64,-48,12.05);m.Tick(12.07,0,0);
        Assert(m.MouseX>0 && m.MouseY<0,"positive physical mouse direction");
        m.Buttons(5,0,12.1); Assert(m.Left && m.Right,"mouse down");
        m.Buttons(10,0,12.2); Assert(!m.Left && !m.Right,"mouse up");
        m.Buttons(1024,-120,12.3);Assert(m.Wheel==-1,"wheel");
        m.Paused=true;m.Clear(13);m.Move(89,-1,13.1);m.Key(65,true,13.1);m.Tick(13.12,0,0);
        Assert(m.Focus==0 && m.MouseX==0 && m.Held.Count==0,"paused");
        m.Paused=false;
        for(int i=0;i<60;i++)m.Tick(50+i*.05,0,0);
        Assert(m.Sleep>.98,"doze");
        m.Clear(53);Assert(m.Held.Count==0 && m.Focus==0,"reset");
        for(int i=0;i<1000;i++){
            int k=65+i%26;
            double when=54+i*.03;
            Desktop.ApplyKeyboard(m,k,0,0,when);Desktop.ApplyKeyboard(m,k,0,1,when+.01);
            m.Tick(when+.025,0,0);
            if(m.Held.Count!=0 || !m.Lit(k) || m.Focus!=k)throw new Exception("fast typing state");
        }
        m.Tick(85,0,0);
        Assert(m.Focus==0 && m.Held.Count==0,"rapid inputs release");
        for(int i=0;i<2;i++) {
            Desktop.ApplyKeyboard(m,17,29,0,86+i);
            Desktop.ApplyKeyboard(m,18,56,0,86+i);
            Desktop.ApplyKeyboard(m,121,68,0,86+i);
            Assert(m.Private==(i==0) && m.Focus==0,"Ctrl+Alt+F10");
        }
        var gaze=new Motion();
        gaze.Tick(0,0,0);gaze.Move(85,-20,.01);
        for(int i=1;i<10;i++) gaze.Tick(i*.02,1,-1);
        Assert(gaze.LookX>0 && gaze.LookY<0 && gaze.HeadX>0 && gaze.HeadY<0,"mouse eyes and head follow");
        gaze.Key(65,true,.22);
        for(int i=12;i<20;i++) gaze.Tick(i*.02,-1,-1);
        Assert(gaze.LookY>0 && gaze.HeadY>0,"keyboard gaze overrides cursor briefly");
        Assert(Math.Abs(gaze.HeadTilt)<=4 && Math.Abs(gaze.HeadX)<=1 && Math.Abs(gaze.LookY)<=1,"bounded subtle head");
        gaze.Key(65,false,.41);
        for(int i=22;i<55;i++) gaze.Tick(i*.02,-1,-1);
        Assert(gaze.LookY<0 && gaze.HeadY<0,"eyes and head return to pointer");
        gaze.Paused=true;gaze.Clear(1.1);gaze.Tick(1.12,1,1);
        Assert(gaze.LookX==0 && gaze.HeadX==0,"paused gaze resets");
        // Config roundtrip without touching the user's ini; old files retain defaults.
        string config=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"XiaoTang-test-"+Guid.NewGuid().ToString("N")+".ini");
        try {
            System.IO.File.WriteAllText(config,"Size=2\nSleep=0\n");
            var opts=new Options();opts.Load(config);
            Assert(opts.LeftClickColor==Art.DefaultLeftColor&&opts.RightClickColor==Art.DefaultRightColor&&opts.Size==2,"legacy settings defaults");
            Assert(opts.KeyColor==Art.DefaultKeyColor && !opts.Sleep,"legacy keyboard default and sleep");
            opts.LeftClickColor=0x11cc55;opts.RightClickColor=0xcc44aa;opts.KeyColor=0x3249ca;
            opts.Dim=true;opts.Private=true;opts.Place=new Point(-220,124);
            Assert(opts.Save(config),"replace existing config");
            var copy=new Options();copy.Load(config);
            Assert(copy.LeftClickColor==0x11cc55&&copy.RightClickColor==0xcc44aa,"independent colors persist");
            Assert(copy.KeyColor==0x3249ca && copy.Size==2 && copy.Dim && !copy.Sleep && copy.Private,"settings persist");
            Assert(copy.Remember && copy.Place==opts.Place,"negative screen coordinates");
            System.IO.File.WriteAllText(config,"KeyColor=-1\nLeftClickColor=16777216\nSize=9\nRightClickColor=0\n");
            copy=new Options();copy.Load(config);
            Assert(copy.KeyColor==Art.DefaultKeyColor && copy.LeftClickColor==Art.DefaultLeftColor && copy.Size==1,"reject bad settings");
            Assert(copy.RightClickColor==0,"black allowed");
            System.IO.File.Delete(config);
            Assert(copy.Save(config),"first save");
        } finally {if(System.IO.File.Exists(config))System.IO.File.Delete(config);}
        string path=@"D:\小唐 桌宠\XiaoTangDesktopPet.exe";
        Assert(Startup.Command(path)=="\""+path+"\"","startup path quoted");
        Assert(Startup.Matches(Startup.Command(path),path.ToUpperInvariant()),"case-insensitive startup match");
        Assert(!Startup.Matches(Startup.Command(path)+" --settings",path),"other commands are distinct");
        bool different;
        Startup fake=new Startup(true);
        Assert(!fake.Read(out different) && !different,"startup default is off");
        fake.Set(true); Assert(fake.Read(out different) && !different,"enable in memory");
        fake.Set(false); Assert(!fake.Read(out different) && !different,"remove in memory");
        using(var art=new Art())using(var bitmap=new Bitmap(Art.Width,Art.Height)){
            art.LeftClickColor=0x11cc55;art.RightClickColor=0xcc44aa;
            var click=new Motion();click.Buttons(1|4,0,.02);click.Tick(.03,0,0);
            using(var graphics=Graphics.FromImage(bitmap))art.Draw(graphics,click,1);
            int lc=0,rc=0;
            for(int y=175;y<251;y++)for(int x=48;x<130;x++){
                int rgb=bitmap.GetPixel(x,y).ToArgb()&0xffffff;
                if(rgb==0x11cc55)lc++;if(rgb==0xcc44aa)rc++;
            }
            Console.WriteLine("Colored mouse pixels: "+lc+" / "+rc);
            Assert(lc>90&&rc>90,"large independently colored button regions");
            art.KeyColor=0x45d760;
            click.Key(32,true,.05);click.Key(65,true,.05);click.Tick(.12,0,0);
            using(var graphics=Graphics.FromImage(bitmap))art.Draw(graphics,click,1);
            int kc=0;
            for(int y=185;y<286;y++)for(int x=160;x<430;x++)
                if((bitmap.GetPixel(x,y).ToArgb()&0xffffff)==art.KeyColor)kc++;
            Assert(kc>50,"keyboard color rendered");
        }
        Console.WriteLine("Model assertions passed: "+checkedNum);
    }
    [STAThread]
    public static int Main(string[] args){
        if(args.Length>0 && args[0]=="--model"){try{Unit();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try{
            Unit();
            using(var pet=new Pet(null,true)){
                IntPtr f=Desktop.GetForegroundWindow();
                pet.Show();Application.DoEvents();pet.Frame();Application.DoEvents();
                Console.WriteLine("Bounds "+pet.Bounds+"  listener "+pet.IsListening+"  dpi "+Desktop.GetDpiForWindow(pet.Handle));
                Assert(pet.Visible && pet.IsListening,"listening");
                Assert(Desktop.GetForegroundWindow()!=pet.Handle && f!=pet.Handle,"no activate");
                int style=GetWindowLong(pet.Handle,-20);
                Assert((style&0x8080088)==0x8080088,"layered topmost toolwindow");
                pet.TogglePass();Assert((GetWindowLong(pet.Handle,-20)&32)!=0,"pass through");pet.Recall();
                Assert((GetWindowLong(pet.Handle,-20)&32)==0,"reset pass");
                pet.TogglePause();Assert(!pet.IsListening,"pause");
                pet.TogglePause();Assert(pet.IsListening,"resume");
                pet.HidePet();Assert(!pet.IsListening && !pet.Visible,"hide");
                pet.Recall();Assert(pet.IsListening && pet.Visible,"recall");
                pet.TogglePrivacy();Assert(pet.model.Private,"privacy");
                pet.TogglePrivacy();
                Assert(pet.Width==(int)Math.Ceiling(189.0*Desktop.GetDpiForWindow(pet.Handle)/96.0),"small default size");
                pet.OpenSettings();Application.DoEvents();
                SettingsWindow window=pet.PanelWindow;
                Assert(window!=null && window.Visible,"modeless settings visible");
                pet.OpenSettings();Assert(Object.ReferenceEquals(window,pet.PanelWindow),"reuse window");
                pet.ApplyPanel(2,true,false,0x003322,0x116644,0xcc2345);window.Sync();
                Assert(pet.Preferences.Dim && pet.Preferences.Size==2 && !pet.model.Dozing,"apply appearance");
                Assert(pet.Preferences.KeyColor==0xcc2345 && pet.Preferences.LeftClickColor==0x003322,"apply all colors");
                pet.ApplyPanel(7,false,true,1,2,3);
                Assert(pet.Preferences.Size==2 && pet.Preferences.KeyColor==0xcc2345,"reject invalid selection");
                window.ResetColors();
                Assert(pet.Preferences.KeyColor==Art.DefaultKeyColor && pet.Preferences.RightClickColor==Art.DefaultRightColor && pet.Preferences.Dim,"colors reset only");
                window.Close();Application.DoEvents();
                Assert(pet.Visible && pet.PanelWindow==null,"closing settings keeps pet");
                pet.HidePet();pet.OpenSettings();Application.DoEvents();
                Assert(pet.PanelWindow.Visible && !pet.Visible,"settings work when hidden");
                pet.PanelWindow.Close();pet.Recall();
                pet.ApplyPanel(1,false,true,Art.DefaultLeftColor,Art.DefaultRightColor,Art.DefaultKeyColor);
                var proc=Process.GetCurrentProcess();
                int handles=GetGuiResources(proc.Handle,0);
                var sw=Stopwatch.StartNew();
                for(int i=0;i<125;i++){
                    pet.model.Key(65+(i%2),true,pet.model.T);
                    pet.model.Move((float)(Math.Cos(i*.06)*17),(float)(Math.Sin(i*.06)*7),pet.model.T);
                    pet.Frame();pet.model.Key(65+(i%2),false,pet.model.T);Application.DoEvents();
                }
                int end=GetGuiResources(proc.Handle,0);
                Console.WriteLine("Mean draw time "+sw.Elapsed.TotalMilliseconds/125+" ms, GDI "+handles+" -> "+end);
                Assert(end-handles<12,"no GDI leak");
                pet.Close();
            }
            Console.WriteLine("Passed "+checkedNum+" assertions.");return 0;
        }catch(Exception e){Console.WriteLine(e.ToString());return 1;}
    }
}
