using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Windows.Forms;

namespace JuanJuan
{
    internal static class Desktop
    {
        public const int Raw=0xFF,Device=0xFE,ChangedDpi=0x02E0,DisplayChange=0x007E;
        [StructLayout(LayoutKind.Sequential)]
        struct Subscription
        {
            public ushort Page,Usage;
            public uint Flags;
            public IntPtr Target;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header {public uint Type, Size; public IntPtr Device,WParam;}
        [StructLayout(LayoutKind.Explicit, Size=24)]
        struct Payload
        {
            [FieldOffset(0)] public ushort MakeOrMouseFlags;
            [FieldOffset(2)] public ushort KeyFlags;
            [FieldOffset(4)] public ushort MouseButtons;
            [FieldOffset(6)] public ushort VKey;
            [FieldOffset(6)] public short Wheel;
            [FieldOffset(12)] public int Dx;
            [FieldOffset(16)] public int Dy;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Packet { public Header Head; public Payload Data; }
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterRawInputDevices([In] Subscription[] devices,uint count,uint size);
        [DllImport("user32.dll",SetLastError=true)]
        static extern uint GetRawInputData(IntPtr msg,uint cmd,out Packet buffer,ref uint size,uint headSize);
        [DllImport("user32.dll")]
        internal static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        internal static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]
        static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW",SetLastError=true)]
        static extern int SetWindowLong(IntPtr hwnd,int index,int data);
        [DllImport("user32.dll",SetLastError=true)]
        internal static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
        [DllImport("user32.dll")]
        internal static extern short GetAsyncKeyState(int key);
        public static void PassThrough(IntPtr hwnd,bool on)
        {
            int ex=GetWindowLong(hwnd,-20);
            SetWindowLong(hwnd,-20,on?ex|32:ex&~32);
        }
        public static bool Listen(IntPtr hwnd,bool on)
        {
            // Standard Raw Input subscriptions. No interception or suppression of system input.
            Subscription[] names=new Subscription[2];
            for(int i=0;i<names.Length;i++) {
                names[i].Page=1;
                names[i].Usage=(ushort)(i==0?2:6);
                names[i].Flags=on?0x2100U:1U; // INPUTSINK | DEVNOTIFY, or REMOVE
                names[i].Target=on?hwnd:IntPtr.Zero;
            }
            return RegisterRawInputDevices(names,2,(uint)Marshal.SizeOf(typeof(Subscription)));
        }
        static readonly uint HeaderBytes=(uint)Marshal.SizeOf(typeof(Header));
        static readonly uint PacketBytes=(uint)Marshal.SizeOf(typeof(Packet));
        public static int DecodeKey(int key, int scan, int flags)
        {
            return Board.Physical(key,scan,flags);
        }
        public static void ApplyKeyboard(Motion model,int key,int scan,int flags,double time)
        {
            int v=DecodeKey(key,scan,flags);
            bool down=(flags&1)==0;
            if(v==121 && down && (model.Held.Contains(162)||model.Held.Contains(163))
                && (model.Held.Contains(164)||model.Held.Contains(165))) {
                model.Privacy(!model.Private,time);return;
            }
            model.Key(v,down,time,key);
        }
        public static void Read(IntPtr msg,Motion model,double time)
        {
            Packet p; uint size=PacketBytes;
            uint bytes=GetRawInputData(msg,0x10000003,out p,ref size,HeaderBytes);
            if(bytes==uint.MaxValue || bytes<HeaderBytes+16)return;
            if(p.Head.Type==1) {
                ApplyKeyboard(model,p.Data.VKey,p.Data.MakeOrMouseFlags,p.Data.KeyFlags,time);
            } else if(p.Head.Type==0 && bytes>=HeaderBytes+24) {
                if((p.Data.MakeOrMouseFlags&1)==0)model.Move(p.Data.Dx,p.Data.Dy,time);
                model.Buttons(p.Data.MouseButtons,p.Data.Wheel,time);
            }
        }
    }

    // A single reusable premultiplied 32-bit DIB, composited by Windows per pixel.
    internal sealed class Canvas : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo
        {
            public uint Size;
            public int Width,Height;
            public ushort Planes,Depth;
            public uint Compression,ImageSize;
            public int PixelsX,PixelsY;
            public uint Colors,Important,First;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {public byte Op,Flags,Opacity,Alpha;}
        [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point pos,ref Size size,IntPtr src,ref Point origin,uint color,ref Blend blend,uint flags);
        IntPtr dc,dib,old;
        Bitmap display, artwork;
        Graphics screen,draw;
        Size size;
        public Size Size {get {return size;}}
        public Canvas(float scale)
        {
            size=new Size((int)Math.Ceiling(Art.Width*scale),(int)Math.Ceiling(Art.Height*scale));
            var info=new BitmapInfo{ Size=40, Width=size.Width, Height=-size.Height, Planes=1, Depth=32 };
            IntPtr bits;
            dc=CreateCompatibleDC(IntPtr.Zero);
            dib=CreateDIBSection(dc,ref info,0,out bits,IntPtr.Zero,0);
            if(dib==IntPtr.Zero || dc==IntPtr.Zero) {
                int code=Marshal.GetLastWin32Error(); Dispose(); throw new Win32Exception(code);
            }
            old=SelectObject(dc,dib);
            display=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,bits);
            screen=Graphics.FromImage(display);
            screen.CompositingMode=CompositingMode.SourceCopy;
            screen.InterpolationMode=InterpolationMode.HighQualityBilinear;
            screen.PixelOffsetMode=PixelOffsetMode.Half;
            int n=scale<.56f?3:scale<1.2f?2:1;
            artwork=new Bitmap(n*size.Width,n*size.Height,PixelFormat.Format32bppPArgb);
            draw=Graphics.FromImage(artwork);
        }
        public void Paint(IntPtr hwnd, Point pos, Art art, Motion model,byte opacity)
        {
            draw.Clear(Color.Transparent);
            art.Draw(draw,model,artwork.Width/(float)Art.Width);
            draw.Flush();
            if(artwork.Width==size.Width)screen.DrawImageUnscaled(artwork,0,0);
            else screen.DrawImage(artwork,new Rectangle(Point.Empty,size),0,0,artwork.Width,artwork.Height,GraphicsUnit.Pixel);
            screen.Flush();
            Point origin=Point.Empty;
            Blend blend=new Blend{Alpha=1,Opacity=opacity};
            if(!UpdateLayeredWindow(hwnd,IntPtr.Zero,ref pos,ref size,dc,ref origin,0,ref blend,2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        public void Dispose()
        {
            if(draw!=null)draw.Dispose();
            if(screen!=null)screen.Dispose();
            if(artwork!=null)artwork.Dispose();
            if(display!=null)display.Dispose();
            if(dc!=IntPtr.Zero && old!=IntPtr.Zero)SelectObject(dc,old);
            if(dib!=IntPtr.Zero)DeleteObject(dib);
            if(dc!=IntPtr.Zero)DeleteDC(dc);
            draw=null;screen=null;display=null;artwork=null;dc=dib=old=IntPtr.Zero;
        }
    }
}
