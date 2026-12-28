using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

sealed partial class PointerIcon : IDisposable
{
    const uint Normal = 32512;
    [StructLayout(LayoutKind.Sequential)]
    struct Info
    {
        public int icon, x, y;
        public IntPtr mask, color;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct BitmapInfo
    {
        public int type, width, height, stride;
        public ushort planes, bits;
        public IntPtr data;
    }

    [DllImport("user32.dll")]
    static extern IntPtr LoadCursor(IntPtr instance, IntPtr id);
    [DllImport("user32.dll")]
    static extern IntPtr CopyIcon(IntPtr cursor);
    [DllImport("user32.dll")]
    static extern bool DestroyCursor(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool GetIconInfo(IntPtr h, out Info info);
    [DllImport("user32.dll")]
    static extern IntPtr CreateIconIndirect(ref Info info);
    [DllImport("user32.dll")]
    static extern bool SetSystemCursor(IntPtr cursor, uint id);
    [DllImport("user32.dll")]
    static extern bool SystemParametersInfo(uint action, uint param, IntPtr pv, uint flags);
    [DllImport("user32.dll")]
    static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int width, int height, uint frame, IntPtr brush, uint flags);
    [DllImport("gdi32.dll")]
    static extern int GetObjectW(IntPtr h, int size, out BitmapInfo bm);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateBitmap(int width, int height, uint planes, uint bits, byte[] data);
    static IntPtr Original()
    {
        return CopyIcon(LoadCursor(IntPtr.Zero, (IntPtr)Normal));
    }

    static bool Install(IntPtr h)
    {
        if (h == IntPtr.Zero)
            return false;
        var copy = CopyIcon(h);
        return copy != IntPtr.Zero && SetSystemCursor(copy, Normal);
    }

    static bool Reset(IntPtr h)
    {
        return SystemParametersInfo(0x57, 0, IntPtr.Zero, 0) || Install(h);
    }

    static void Free(Info info)
    {
        if (info.mask != IntPtr.Zero)
            DeleteObject(info.mask);
        if (info.color != IntPtr.Zero)
            DeleteObject(info.color);
    }

    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr device);
    [DllImport("gdi32.dll")]
    static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern bool GdiFlush();
    static int[] Render(IntPtr h, int w, int height, Color bg)
    {
        IntPtr bits;
        var dc = CreateCompatibleDC(IntPtr.Zero);
        var surface = CreateDIBSection(IntPtr.Zero, new[] { 40, w, -height, 0x00200001, 0, 0, 0, 0, 0, 0 }, 0, out bits, IntPtr.Zero, 0);
        var old = SelectObject(dc, surface);
        try
        {
            if (dc == IntPtr.Zero || surface == IntPtr.Zero || bits == IntPtr.Zero || old == IntPtr.Zero)
                throw new InvalidOperationException();
            int[] rgb = new int[w * height];
            for (int i = 0; i < rgb.Length; i++)
                rgb[i] = bg.ToArgb();
            Marshal.Copy(rgb, 0, bits, rgb.Length);
            if (!DrawIconEx(dc, 0, 0, h, w, height, 0, IntPtr.Zero, 3))
                throw new InvalidOperationException();
            GdiFlush();
            Marshal.Copy(bits, rgb, 0, rgb.Length);
            return rgb;
        }
        finally
        {
            SelectObject(dc, old);
            DeleteObject(surface);
            DeleteDC(dc);
        }
    }

    internal static Bitmap Capture(IntPtr h, out Point hot)
    {
        Info info;
        if (!GetIconInfo(h, out info))
            throw new InvalidOperationException();
        hot = new Point(info.x, info.y);
        try
        {
            BitmapInfo dim;
            if (GetObjectW(info.mask, Marshal.SizeOf(typeof(BitmapInfo)), out dim) == 0)
                throw new InvalidOperationException();
            int w = dim.width, height = dim.height / (info.color == IntPtr.Zero ? 2 : 1);
            if (w < 4 || height < 4 || w > 512 || height > 512)
                throw new InvalidOperationException();
            var black = Render(h, w, height, Color.Black);
            var white = Render(h, w, height, Color.White);
            {
                var image = new Bitmap(w, height, PixelFormat.Format32bppArgb);
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var b = Color.FromArgb(black[y * w + x]);
                        var a = Math.Min(255, 255 - Color.FromArgb(white[y * w + x]).R + b.R);
                        if (a > 0)
                            image.SetPixel(x, y, Color.FromArgb(a, Math.Min(255, b.R * 255 / a), Math.Min(255, b.G * 255 / a), Math.Min(255, b.B * 255 / a)));
                    }

                return image;
            }
        }
        finally
        {
            Free(info);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern IntPtr LoadImageW(IntPtr module, string path, uint type, int w, int h, uint flags);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateDIBSection(IntPtr dc, int[] info, uint usage, out IntPtr bits, IntPtr section, uint offset);
    static Cursor standardHand;
    public static Cursor Link
    {
        get
        {
            if (standardHand == null)
                standardHand = new Cursor(LoadCursor(IntPtr.Zero, (IntPtr)32649));
            return standardHand;
        }
    }

    sealed class Pixels
    {
        public int w, h, x, y;
        public int[] data;
        public IntPtr Create()
        {
            var info = new Info
            {
                x = x,
                y = y
            };
            try
            {
                IntPtr bits;
                info.color = CreateDIBSection(IntPtr.Zero, new[] { 40, w, -h, 0x00200001, 0, 0, 0, 0, 0, 0 }, 0, out bits, IntPtr.Zero, 0);
                if (info.color == IntPtr.Zero || bits == IntPtr.Zero)
                    throw new InvalidOperationException();
                Marshal.Copy(data, 0, bits, data.Length);
                int stride = ((w + 15) / 16) * 2;
                var mask = new byte[stride * h];
                for (int row = 0; row < h; row++)
                    for (int col = 0; col < w; col++)
                        if ((data[row * w + col] >> 24) == 0)
                            mask[row * stride + col / 8] |= (byte)(128 >> (col % 8));
                info.mask = CreateBitmap(w, h, 1, 1, mask);
                if (info.mask == IntPtr.Zero)
                    throw new InvalidOperationException();
                var result = CreateIconIndirect(ref info);
                if (result == IntPtr.Zero)
                    throw new InvalidOperationException();
                return result;
            }
            finally
            {
                Free(info);
            }
        }
    }

    // Sample from the installed theme at high resolution exactly once per angle.
    // A fixed native-size canvas avoids a second scaling pass by Windows.
    sealed class Style : IDisposable
    {
        public uint id;
        public IntPtr backup;
        readonly string key;
        int width, height, sw, sh;
        public bool custom;
        double displayW, displayH;
        public int Quality
        {
            get
            {
                return sw;
            }
        }

        double anchorX, anchorY, centerX, centerY;
        int[] pixels;
        Dictionary<int, Pixels> frames = new Dictionary<int, Pixels>();
        public Style(uint kind, string name)
        {
            id = kind;
            key = name;
        }

        public void Prepare()
        {
            if (pixels != null)
                return;
            IntPtr live = LoadCursor(IntPtr.Zero, (IntPtr)id);
            backup = CopyIcon(live);
            if (backup == IntPtr.Zero)
                throw new InvalidOperationException();
            Point hot;
            using (var native = Capture(live, out hot))
            {
                width = native.Width;
                height = native.Height;
                displayW = width;
                displayH = height;
                if (custom)
                {
                    double scale = 52.0 / Math.Max(art.Width, art.Height);
                    displayW = art.Width * scale;
                    displayH = art.Height * scale;
                    width = height = 80;
                    Read(art, hotspot);
                    if (pixels == null) throw new InvalidOperationException("Empty custom cursor");

                    return;
                }

                // The live cursor may be hidden. Use the saved scheme in that case.
                Read(native, hot);
                IntPtr large = IntPtr.Zero;
                try
                {
                    using (var scheme = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
                    {
                        string path = scheme == null ? null : scheme.GetValue(key) as string;
                        if (!string.IsNullOrEmpty(path) && path.EndsWith(".cur", StringComparison.OrdinalIgnoreCase) && path.Length > 3 && path[1] == ':' && System.IO.File.Exists(path))
                            large = LoadImageW(IntPtr.Zero, path, 2, 256, 256, 16);
                    }
                }
                catch
                {
                }

                if (large != IntPtr.Zero)
                {
                    try
                    {
                        Point hot2;
                        using (var hi = Capture(large, out hot2))
                        {
                            if (pixels == null || hi.Width >= width && hi.Height >= height && Math.Abs(hot2.X * (double)width / hi.Width - hot.X) <= 2 && Math.Abs(hot2.Y * (double)height / hi.Height - hot.Y) <= 2)
                                Read(hi, hot2);
                        }
                    }
                    finally
                    {
                        DestroyCursor(large);
                    }
                }


                if (pixels == null) Read(native, hot);
                if (pixels == null) throw new InvalidOperationException("Empty system cursor " + id);
            }
        }

        void Read(Bitmap b, Point hot)
        {
            sw = b.Width;
            sh = b.Height;
            anchorX = (hot.X + .5) * displayW / sw;
            anchorY = (hot.Y + .5) * displayH / sh;
            int loX = sw, loY = sh, hiX = 0, hiY = 0;
            pixels = new int[sw * sh];
            var bits = b.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                for (int y = 0; y < sh; y++)
                    Marshal.Copy(IntPtr.Add(bits.Scan0, bits.Stride * y), pixels, y * sw, sw);
            }
            finally
            {
                b.UnlockBits(bits);
            }

            for (int i = 0; i < pixels.Length; i++)
                if ((uint)pixels[i] >> 24 > 28)
                {
                    int x = i % sw, y = i / sw;
                    loX = Math.Min(x, loX);
                    hiX = Math.Max(x, hiX);
                    loY = Math.Min(y, loY);
                    hiY = Math.Max(y, hiY);
                }

            if (loX == sw)
            {
                pixels = null;
                return;
            }
            centerX = ((loX + hiX) * .5 - hot.X) * displayW / sw;
            centerY = ((loY + hiY) * .5 - hot.Y) * displayH / sh;
        }

        public Pixels Build(int angle)
        {
            Prepare();
            Pixels image;
            if (frames.TryGetValue(angle, out image))
                return image;
            double rad = angle * Math.PI / 180, co = Math.Cos(rad), si = Math.Sin(rad);
            int hx = (int)Math.Round((width - 1) * .5 - centerX * co + centerY * si);
            int hy = (int)Math.Round((height - 1) * .5 - centerX * si - centerY * co);
            hx = Math.Min(width - 1, Math.Max(0, hx));
            hy = Math.Min(height - 1, Math.Max(0, hy));
            image = new Pixels
            {
                w = width,
                h = height,
                x = hx,
                y = hy,
                data = new int[width * height]
            };
            int samples = sw >= width * 6 ? 6 : 4;
            int total = samples * samples;
            double sx = sw / displayW, sy = sh / displayH;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int a = 0, r = 0, g = 0, b = 0;
                    for (int j = 0; j < samples; j++)
                    {
                        double dy = y - hy - .5 + (j + .5) / samples;
                        double dx = x - hx - .5 + .5 / samples;
                        double u = (anchorX + co * dx + si * dy) * sx, v = (anchorY - si * dx + co * dy) * sy;
                        for (int i = 0; i < samples; i++, u += co * sx / samples, v -= si * sy / samples)
                        {
                            if (u < 0 || u >= sw || v < 0 || v >= sh)
                                continue;
                            int color = pixels[(int)v * sw + (int)u];
                            a += (int)((uint)color >> 24);
                            r += (color >> 16) & 255;
                            g += (color >> 8) & 255;
                            b += color & 255;
                        }
                    }

                    int bias = total / 2;
                    if (a > 0)
                        image.data[y * width + x] = ((a + bias) / total << 24) | (Math.Min(255, (r * 255 + a / 2) / a) << 16) | (Math.Min(255, (g * 255 + a / 2) / a) << 8) | Math.Min(255, (b * 255 + a / 2) / a);
                }

            if (frames.Count >= 180 || frames.Count * width * height > 250000)
                frames.Clear();
            frames.Add(angle, image);
            return image;
        }

        public void Apply(int turn)
        {
            var h = Build(turn).Create();
            if (h == IntPtr.Zero || !SetSystemCursor(h, id))
                throw new InvalidOperationException();
        }

        public void Dispose()
        {
            if (backup != IntPtr.Zero)
                DestroyCursor(backup);
            backup = IntPtr.Zero;
            frames.Clear();
            pixels = null;
        }
    }

    readonly Style[] styles =
    {
        new Style(32512, "Arrow"),
        new Style(32649, "Hand"),
        new Style(32513, "IBeam")
    };
    int revision;
    bool currentCustom;
    void SelectStyle(bool custom)
    {
        if (custom == currentCustom && revision == generation)
            return;
        Restore();
        foreach (var s in styles)
        {
            s.Dispose();
            s.custom = custom && s.id != 32513;
        }

        revision = generation;
        currentCustom = custom;
    }

    // The helper owns an independent copy of the original cursor. It changes
    // nothing unless the main process exits while the replacement is armed.
    Process helper;
    EventWaitHandle armed, ready;
    bool active, failed;
    int last;
    long changed;
    public bool Failed
    {
        get
        {
            return failed;
        }
    }

    static string Prefix(string token)
    {
        return @"Local\WiiDeskArrow_" + token;
    }

    public static void Guard(string[] args)
    {
        IntPtr backup = IntPtr.Zero;
        try
        {
            int id;
            Guid token;
            if (args.Length != 3 || !int.TryParse(args[1], out id) || !Guid.TryParseExact(args[2], "N", out token))
                return;
            using (var parent = Process.GetProcessById(id))
            using (var flag = EventWaitHandle.OpenExisting(Prefix(args[2]) + "_active"))
            using (var signal = EventWaitHandle.OpenExisting(Prefix(args[2]) + "_ready"))
            {
                if (parent.MainModule.FileName != Application.ExecutablePath)
                    return;
                backup = Original();
                if (backup == IntPtr.Zero)
                    return;
                signal.Set();
                parent.WaitForExit();
                if (flag.WaitOne(0))
                    Reset(backup);
            }
        }
        catch
        {
        }
        finally
        {
            if (backup != IntPtr.Zero)
                DestroyCursor(backup);
        }
    }

    bool SafeToStart()
    {
        if (helper == null)
        {
            string key = Guid.NewGuid().ToString("N");
            ready = new EventWaitHandle(false, EventResetMode.ManualReset, Prefix(key) + "_ready");
            armed = new EventWaitHandle(false, EventResetMode.ManualReset, Prefix(key) + "_active");
            helper = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--cursor-watch " + Process.GetCurrentProcess().Id + " " + key) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden });
        }

        if (helper.HasExited)
            throw new InvalidOperationException();
        return ready.WaitOne(0);
    }

    public void Update(bool enabled, int degrees, long now, bool custom = false)
    {
        if (!enabled || failed)
        {
            Restore();
            return;
        }

        custom = custom && HasCustom;
        int turn = (int)Math.Round(degrees / 2.0) * 2;
        if (Math.Abs(turn) == 180)
            turn = 180;
        try
        {
            SelectStyle(custom);
            if (turn == 0 && !custom && !active)
                return;
            if (!SafeToStart() || (active && last == turn) || now - changed < 22)
                return;
            foreach (var style in styles)
                style.Prepare();
            armed.Set();
            active = true;
            foreach (var style in styles)
                style.Apply(turn);
            last = turn;
            changed = now;
        }
        catch
        {
            failed = true;
            Restore();
        }
    }

    public void Restore()
    {
        if (!active)
            return;
        bool ok = SystemParametersInfo(0x57, 0, IntPtr.Zero, 0);
        if (!ok)
        {
            ok = true;
            foreach (var s in styles)
                if (s.backup != IntPtr.Zero)
                    ok = SetSystemCursor(CopyIcon(s.backup), s.id) && ok;
        }

        if (ok)
        {
            active = false;
            last = 0;
            armed.Reset();
        }
    }

    public bool CheckImage(bool useCustom = false)
    {
        SelectStyle(useCustom);
        foreach (var style in styles)
        {
            foreach (int angle in new[]
            {
                34,
                90,
                180,
                -120
            }

            )
            {
                var image = style.Build(angle);
                var h = image.Create();
                if (h == IntPtr.Zero)
                    return false;
                try
                {
                    Point origin;
                    using (var rendered = Capture(h, out origin))
                    {
                        int opaque = 0, clear = 0;
                        for (int y = 0; y < rendered.Height; y++)
                            for (int x = 0; x < rendered.Width; x++)
                            {
                                int a = rendered.GetPixel(x, y).A;
                                if (a > 180)
                                    opaque++;
                                if (a == 0)
                                    clear++;
                            }

                        if (origin.X != image.x || origin.Y != image.y || opaque < 15 || clear < rendered.Width * rendered.Height / 5)
                            throw new Exception(string.Format("Cursor {0} angle {1} size {2} origin {3} expected {4},{5} opaque {6} clear {7}", style.id, angle, rendered.Size, origin, image.x, image.y, opaque, clear));
                    }
                }
                finally
                {
                    DestroyCursor(h);
                }
            }
        }

        return true;
    }

    public void Dispose()
    {
        Restore();
        foreach (var style in styles)
            style.Dispose();
        if (helper != null)
            helper.Dispose();
        if (armed != null)
            armed.Dispose();
        if (ready != null)
            ready.Dispose();
    }
}
