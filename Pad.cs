using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.IO;
using System.Xml.Serialization;
using System.Windows.Forms;

public class Calibration
{
    public string id;
    public double x, y, w, h;
    public bool flipX, flipY, done;
}

public class Settings
{
    public bool english = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "ko", autoStart, configured;
    public int dead = 19;
    public string target = "";
    public System.Collections.Generic.List<Calibration> profiles = new System.Collections.Generic.List<Calibration>();
    public void SelectDisplay(string id)
    {
        if (id == display)
            return;
        if (!string.IsNullOrEmpty(display))
        {
            profiles.RemoveAll(p => p.id == display);
            profiles.Add(new Calibration { id = display, x = cx, y = cy, w = w, h = h, flipX = flipX, flipY = flipY, done = calibrated });
        }

        if (!string.IsNullOrEmpty(display))
        {
            var c = profiles.Find(p => p.id == id) ?? new Calibration
            {
                x = 512,
                y = 384,
                w = 480,
                h = 300
            };
            cx = c.x;
            cy = c.y;
            w = c.w;
            h = c.h;
            flipX = c.flipX;
            flipY = c.flipY;
            calibrated = c.done;
        }

        display = id;
    }

    public int source = 0;
    public int stickSpeed = 100;
    public bool overlay = false, customCursor = false;
    public GestureRule[] combos = GestureRule.Defaults();
    public int[] swings =
    {
        6,
        7,
        8,
        9
    };
    public int rotation = 1;
    public string display = "";
    public int speed = 100, smooth = 55, extraSmoothing;
    [XmlIgnore]
    public int Steadiness
    {
        get
        {
            return smooth + extraSmoothing;
        }

        set
        {
            smooth = Math.Min(95, value);
            extraSmoothing = Math.Max(0, value - 95);
        }
    }

    public double cx = 512, cy = 384, w = 480, h = 300;
    public bool arrows = false, calibrated = false, flipX = false, flipY = false;
    public int[] actions =
    {
        1,
        2,
        4,
        5,
        6,
        7,
        8,
        9,
        17,
        19,
        1,
        10
    };
    public static string FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WiiDesk", "settings-v2.xml");
    public static Settings Load()
    {
        var path = FileName;
        bool migrate = Path.GetFileName(path) == "settings-v2.xml" && !File.Exists(path);
        if (migrate)
            path = Path.Combine(Path.GetDirectoryName(path), "settings.xml");
        try
        {
            var s = Read(path);
            if (migrate)
            {
                s.configured = true;
                s.autoStart = true;
            }

            return s;
        }
        catch
        {
            return new Settings();
        }
    }

    public static Settings Read(string path)
    {
        if (new FileInfo(path).Length > 524288)
            throw new InvalidDataException();
        using (var f = File.OpenRead(path))
        {
            var s = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(f);
            if (s.actions != null && s.actions.Length == 10)
            {
                Array.Resize(ref s.actions, 12);
                s.actions[10] = 1;
                s.actions[11] = 10;
                s.actions[8] = 17;
                s.actions[9] = 19;
            }

            if (s.target == null || !System.Text.RegularExpressions.Regex.IsMatch(s.target, "^([A-F0-9]{12})?$") || s.source < 0 || s.source > 2 || s.dead < 4 || s.dead > 45 || s.profiles == null || s.profiles.Exists(p => p == null || !(p.w >= 20 && p.h >= 20 && p.w < 5000 && p.h < 5000 && p.x >= -500 && p.x <= 1500 && p.y >= -500 && p.y <= 1500)))
                throw new InvalidDataException();
            if (s.swings == null || s.swings.Length != 4 || Array.Exists(s.swings, z => !(z == GestureRule.Desktop || z == 0 || (z >= 4 && z <= 9) || (z >= 11 && z <= 15) || Shortcut.Valid(z))))
                s.swings = new[]
                {
                    6,
                    7,
                    8,
                    9
                };
            GestureRule.Validate(s);
            if (s.rotation < 0 || s.rotation > 2)
                s.rotation = 1;
            if (s.smooth != 95 || s.extraSmoothing < 0 || s.extraSmoothing > 105)
                s.extraSmoothing = 0;
            if (s.stickSpeed < 20 || s.stickSpeed > 300)
                s.stickSpeed = 100;
            if (s.actions != null && s.actions.Length == 12 && Array.TrueForAll(s.actions, i => (i >= 0 && i < Pad.names.Length) || Shortcut.Valid(i)) && s.speed >= 40 && s.speed <= 240 && s.smooth >= 0 && s.smooth <= 95 && s.w >= 20 && s.h >= 20 && s.w < 5000 && s.h < 5000 && s.cx >= -500 && s.cx <= 1500 && s.cy >= -500 && s.cy <= 1500)
                return s;
        }

        throw new InvalidDataException();
    }

    public void Save()
    {
        for (int retry = 0;; retry++)
        {
            try
            {
                CommitSettings();
                return;
            }
            catch (IOException)
            {
                if (retry >= 3)
                    throw;
                System.Threading.Thread.Sleep(20 * (retry + 1));
            }
        }
    }

    private void CommitSettings()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        using (var f = File.Create(FileName + ".tmp"))
            new XmlSerializer(typeof(Settings)).Serialize(f, this);
        if (File.Exists(FileName))
            File.Replace(FileName + ".tmp", FileName, null);
        else
            File.Move(FileName + ".tmp", FileName);
    }

    public PointF Map(double x, double y)
    {
        return new PointF((float)(.5 + (x - cx) / w * speed * .01 * (flipX ? -1 : 1)), (float)(.5 + (y - cy) / h * speed * .01 * (flipY ? -1 : 1)));
    }
}

class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Input
    {
        public uint type;
        public Payload value;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Payload
    {
        public int x, y, data;
        public uint flags, time;
        public IntPtr extra;
    }

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(uint count, Input[] input, int size);
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    public static void UseDisplayPixels()
    {
        // Set per-monitor v2 before creating the first control or querying Screen.
        if (!SetProcessDpiAwarenessContext(new IntPtr(-4)))
            SetProcessDPIAware();
    }

    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr h, int id);
    public static Action<uint, int> fake = null;
    public static bool Event(uint flags, int data)
    {
        if (fake != null)
        {
            fake(flags, data);
            return true;
        }

        Input a = new Input
        {
            value = new Payload
            {
                flags = flags,
                data = data
            }
        };
        if (flags == 0)
        {
            a.type = 1;
            a.value.x = data;
            if (data == 91)
                a.value.y = 1;
            a.value.data = 0;
            Input b = a;
            b.value.y |= 2;
            return SendInput(2, new[] { a, b }, Marshal.SizeOf(a)) == 2;
        }

        return SendInput(1, new[] { a }, Marshal.SizeOf(a)) == 1;
    }
}

partial class Pad
{
    public static readonly string[] labels =
    {
        "A",
        "B",
        "▲",
        "▼",
        "◀",
        "▶",
        "＋",
        "－",
        "1",
        "2",
        "Z",
        "C"
    };
    public static readonly int[] masks =
    {
        8,
        4,
        0x800,
        0x400,
        0x100,
        0x200,
        0x1000,
        16,
        2,
        1,
        8192,
        16384
    };
    public static string[] names
    {
        get
        {
            return I.en ? englishNames : koreanNames;
        }
    }

    static readonly string[] englishNames =
    {
        "Disabled",
        "Left click",
        "Right click",
        "Middle click",
        "Scroll up",
        "Scroll down",
        "Back",
        "Forward",
        "Volume up",
        "Volume down",
        "Precision",
        "Play / pause",
        "Mute",
        "Enter",
        "Esc",
        "Space",
        "Recenter",
        "Start / pause",
        "Pin window",
        "Stick / sensor",
        "Action button"
    };
    static readonly string[] koreanNames =
    {
        "사용 안 함",
        "왼쪽 클릭",
        "오른쪽 클릭",
        "가운데 클릭",
        "휠 위",
        "휠 아래",
        "뒤로",
        "앞으로",
        "볼륨 증가",
        "볼륨 감소",
        "정밀 이동",
        "재생 / 정지",
        "음소거",
        "Enter",
        "Esc",
        "Space",
        "중앙 맞춤",
        "시작 / 일시 정지",
        "창 맨 앞 고정",
        "눈차크 / 센서바 전환",
        "액션 버튼"
    };
    public static string Buttons(int b)
    {
        string s = (b & 128) != 0 ? "HOME  " : "";
        for (int i = 0; i < masks.Length; i++)
            if ((masks[i] & b) != 0)
                s += labels[i] + "  ";
        return s.Trim();
    }

    public Settings cfg;
    public bool live, tracking, blocked, stick;
    public Action beforeMouse = () =>
    {
    };
    public bool dragging
    {
        get
        {
            return held != 0;
        }
    }

    public Func<Point> cursor = () => Cursor.Position;
    public Action<Point> move = p => Cursor.Position = p;
    public Rectangle screen;
    public Point position;
    public Action switched = () =>
    {
    };
    public Action front = () =>
    {
    };
    bool pendingTwo;
    int prev, held, ignore;
    long[] repeat = new long[12];
    long seen = -1000, click = -1000;
    int baseX = 128, baseY = 128;
    bool centered;
    bool precision;
    int direction;
    long since, previousTime;
    double accumX, accumY;
    long lastAimTime;
    double fx, fy, anchorX, anchorY, originX, originY;
    int good;
    public Pad(Settings settings, Rectangle area)
    {
        cfg = settings;
        screen = area;
    }

    public void Enable(bool enabled, int keys)
    {
        Release();
        swing.End();
        feedback = null;
        pendingTwo = false;
        prev = ignore = keys;
        stick = false;
        direction = 0;
        accumX = accumY = 0;
        live = enabled;
        tracking = false;
        good = 0;
        precision = false;
        blocked = false;
    }

    void Release()
    {
        for (int i = 1; i <= 3; i++)
            Button(i, false);
        Array.Clear(repeat, 0, repeat.Length);
    }

    void Button(int a, bool down)
    {
        int m = 1 << a;
        if (((held & m) != 0) == down)
            return;
        uint flag = (uint)(2 << ((a - 1) * 2));
        if (!down)
            flag *= 2;
        if (down)
            beforeMouse();
        if (!Native.Event(flag, 0))
        {
            blocked = true;
            return;
        }

        if (down)
            held |= m;
        else
            held &= ~m;
    }

    public void Watch(long now)
    {
        if (now - seen > 160)
        {
            if (tracking)
                ignore |= prev;
            if (swing.held && now - seen > 160)
            {
                swing.End();
                feedback = null;
            }

            Release();
            tracking = false;
            good = 0;
            precision = false;
        }
    }

    void Tap(int action)
    {
        bool ok = true;
        if (action >= 4 && action <= 7)
            beforeMouse();
        if (action == 4 || action == 5)
            ok = Native.Event(0x800, action == 4 ? 120 : -120);
        else if (action == 6 || action == 7)
        {
            int d = action - 5;
            ok = Native.Event(128, d);
            ok = Native.Event(256, d) && ok;
        }
        else if (action == 8 || action == 9)
            ok = Native.Event(0, action == 8 ? 175 : 174);
        else if (action >= 11 && action <= 15)
            ok = Native.Event(0, new[] { 179, 173, 13, 27, 32 }[action - 11]);
        if (!ok)
            blocked = true;
    }

    public void Feed(Frame f, long now)
    {
        if (!f.chuck)
            centered = false;
        else if (!centered && Math.Abs(f.sx - 128) <= 16 && Math.Abs(f.sy - 128) <= 16)
        {
            baseX = f.sx;
            baseY = f.sy;
            centered = true;
        }

        int b = f.buttons;
        ignore &= b;
        int edge = b & ~prev & ~ignore;
        prev = b;
        if ((edge & 128) != 0)
        {
            Release();
            swing.End();
            feedback = null;
            ignore |= b;
            if (!Native.Event(0, 91))
                blocked = true;
            return;
        }

        int special = edge;
        if (cfg.arrows && (cfg.actions[9] == 19 || cfg.actions[9] == 18 || cfg.actions[9] == 17))
        {
            if ((edge & 1) != 0)
                pendingTwo = true;
            if ((b & 0xf00) != 0)
                pendingTwo = false;
            special &= ~1;
            if ((b & 1) == 0 && pendingTwo)
            {
                special |= 1;
                pendingTwo = false;
            }
        }

        if (Pressed(19, special))
        {
            bool useIR = cfg.source == 2 || (cfg.source == 0 && stick);
            Enable(live, b);
            cfg.source = useIR ? 1 : 2;
            cfg.arrows = false;
            switched();
            return;
        }

        if (Pressed(18, special))
            front();
        if (Pressed(17, special))
        {
            Enable(!live, b);
            return;
        }

        Watch(now);
        if (!live)
            return;
        if (HandleSwing(f, edge, now))
            return;
        for (int i = 0; i < masks.Length; i++)
        {
            if ((edge & masks[i]) == 0 || !Shortcut.Valid(cfg.actions[i]))
                continue;
            if (cfg.arrows && (i == 9 || (i >= 2 && i <= 5 && (b & 1) == 0)))
                continue;
            if (!Shortcut.Send(cfg.actions[i]))
                blocked = true;
        }

        if (stick && !f.chuck)
        {
            Release();
            ignore |= b;
            tracking = false;
            stick = false;
            good = 0;
            return;
        }

        if (!cfg.arrows && cfg.source == 2 && !f.chuck)
        {
            Release();
            tracking = false;
            ignore |= b;
            return;
        }

        if (f.chuck && !cfg.arrows && cfg.source != 1 && (stick || cfg.source == 2 || Math.Abs(f.sx - baseX) > Math.Max(28, cfg.dead) || Math.Abs(f.sy - baseY) > Math.Max(28, cfg.dead)))
        {
            if (!stick)
            {
                stick = true;
                accumX = accumY = 0;
                previousTime = now;
                position = cursor();
                move(position);
            }

            seen = now;
            tracking = true;
            double dxs = f.sx - baseX, dys = baseY - f.sy, r = Math.Sqrt(dxs * dxs + dys * dys);
            double stride = Math.Pow(Math.Min(1, Math.Max(0, r - cfg.dead) / (88 - cfg.dead)), 1.65) * 1.55 * Math.Max(1, Math.Min(32, now - previousTime)) * cfg.stickSpeed / 100;
            if (Pressed(10, b))
                stride *= .25;
            previousTime = now;
            if (stride > 0)
            {
                accumX += dxs * stride / r;
                accumY += dys * stride / r;
                int mx = (int)accumX, my = (int)accumY;
                accumX -= mx;
                accumY -= my;
                position = new Point(Math.Max(screen.Left, Math.Min(screen.Right - 1, position.X + mx)), Math.Max(screen.Top, Math.Min(screen.Bottom - 1, position.Y + my)));
                if (mx != 0 || my != 0)
                    move(position);
            }

            Actions(b & ~ignore, edge, now);
            return;
        }

        if (cfg.arrows)
        {
            if (!tracking)
            {
                position = cursor();
                move(position);
            }

            seen = now;
            tracking = true;
            Arrow(b & ~ignore, edge, now);
            return;
        }

        if (!f.valid)
        {
            good = 0;
            ignore |= b & edge;
            for (int a = 1; a <= 3; a++)
                if (!Pressed(a, b))
                    Button(a, false);
            return;
        }

        seen = now;
        if (++good < 3)
        {
            ignore |= edge;
            for (int a = 1; a <= 3; a++)
                if (!Pressed(a, b))
                    Button(a, false);
            return;
        }

        b &= ~ignore;
        for (int i = 0; i < masks.Length; i++)
            if (cfg.actions[i] == 16 && (edge & masks[i]) != 0)
            {
                cfg.cx = f.x;
                cfg.cy = f.y;
                tracking = false;
            }

        PointF p = cfg.Map(f.x, f.y);
        double x = p.X * (screen.Width - 1), y = p.Y * (screen.Height - 1);
        bool fine = Pressed(10, b);
        if (!tracking)
        {
            fx = x;
            fy = y;
            precision = false;
            tracking = true;
        }

        if (fine)
        {
            if (!precision)
            {
                anchorX = fx;
                anchorY = fy;
                originX = x;
                originY = y;
            }

            x = anchorX + (x - originX) * .27;
            y = anchorY + (y - originY) * .27;
        }

        precision = fine;
        x = Math.Max(0, Math.Min(screen.Width - 1, x));
        y = Math.Max(0, Math.Min(screen.Height - 1, y));
        double dx = x - fx, dy = y - fy, dist = Math.Sqrt(dx * dx + dy * dy);
        bool press = false;
        for (int a = 1; a <= 3; a++)
            if (Pressed(a, edge))
                press = true;
        if (press)
            click = now;
        // Preserve the original scale. Above 95 increase damping at rest, then
        // reduce it on deliberate sweeps. Account for variable HID report rates.
        int amount = cfg.Steadiness;
        int original = Math.Min(95, amount);
        double boost = Math.Max(0, amount - 95) / 105.0;
        double dt = Math.Max(1, Math.Min(40, now - lastAimTime));
        lastAimTime = now;
        double dead = (original * .055 + boost * 3.5) * (fine ? .5 : 1);
        if (dist > dead && !(now - click < 100 && dist < 24))
        {
            double alpha = 1 - (original * .009) / (1 + dist * .02);
            if (boost > 0)
            {
                double span = fine ? 35 : 92;
                double ratio = dist / span;
                double weight = 1 - Math.Pow(1 - boost, 3);
                double tau = 5 + (45 + 175 * boost) / (1 + ratio * ratio * ratio);
                double slow = 1 - Math.Exp(-dt / tau);
                alpha += (Math.Min(alpha, slow) - alpha) * weight;
            }

            fx += dx * alpha;
            fy += dy * alpha;
        }

        double snap = Math.Max(5, dead + .1);
        if (Math.Abs(dx) < snap && (x == 0 || x == screen.Width - 1))
            fx = x;
        if (Math.Abs(dy) < snap && (y == 0 || y == screen.Height - 1))
            fy = y;
        var dest = new Point(screen.Left + (int)Math.Round(fx), screen.Top + (int)Math.Round(fy));
        if (dest != position || press || good == 3)
        {
            move(dest);
            position = dest;
        }

        Actions(b, edge, now);
    }

    void Arrow(int b, int edge, long now)
    {
        const int dirs = 0xf00;
        // Hold 2 to use the configured scroll and navigation shortcuts instead of movement.
        int d = (b & 1) == 0 ? b & dirs : 0;
        if (d != direction)
        {
            since = now;
            direction = d;
            accumX = accumY = 0;
        }

        if (d != 0)
        {
            int dx = ((d & 512) != 0 ? 1 : 0) - ((d & 256) != 0 ? 1 : 0);
            int dy = ((d & 1024) != 0 ? 1 : 0) - ((d & 2048) != 0 ? 1 : 0);
            double distance = Math.Min(30, Math.Max(1, now - previousTime)) * (.11 + Math.Min(1.45, (now - since) * .0017)) * cfg.speed / 100.0;
            if (dx * dy != 0)
                distance *= .7071;
            if (now == since)
                distance = 1.5;
            accumX += dx * distance;
            accumY += dy * distance;
            int mx = (int)accumX, my = (int)accumY;
            accumX -= mx;
            accumY -= my;
            var z = cursor();
            position = new Point(Math.Min(screen.Right - 1, Math.Max(screen.Left, z.X + mx)), Math.Min(screen.Bottom - 1, Math.Max(screen.Top, z.Y + my)));
            if (mx != 0 || my != 0)
                move(position);
        }

        previousTime = now;
        if ((b & 1) == 0)
        {
            b &= ~dirs;
            edge &= ~dirs;
        }

        Actions(b & ~1, edge & ~1, now);
    }

    void Actions(int b, int edge, long now)
    {
        for (int a = 1; a <= 3; a++)
            Button(a, Pressed(a, b));
        for (int i = 0; i < masks.Length; i++)
        {
            int a = cfg.actions[i];
            if ((b & masks[i]) == 0)
            {
                repeat[i] = 0;
                continue;
            }

            if ((edge & masks[i]) != 0)
            {
                Tap(a);
                repeat[i] = now + 400;
            }
            else if ((a == 4 || a == 5 || a == 8 || a == 9) && repeat[i] != 0 && now >= repeat[i])
            {
                Tap(a);
                repeat[i] = now + 100;
            }
        }
    }

    bool Pressed(int a, int b)
    {
        for (int i = 0; i < masks.Length; i++)
            if (cfg.actions[i] == a && (b & masks[i]) != 0)
                return true;
        return false;
    }
}
