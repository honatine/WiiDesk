using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Threading;
using System.Diagnostics;
using System.Drawing;
using System.Collections.Generic;

class Frame
{
    public long stamp;
    public int buttons, ax, ay, az, n;
    public Point[] spots = new Point[4];
    public double x, y, span, roll;
    public int gravitySign;
    int contrary;
    public static double Wrap(double radians)
    {
        return Math.Atan2(Math.Sin(radians), Math.Cos(radians));
    }

    public bool valid, chuck;
    public int sx, sy;
    public Frame(byte[] b, Frame prior = null)
    {
        buttons = (b[1] << 8 | b[2]) & 0x1f9f;
        ax = b[3];
        ay = b[4];
        az = b[5];
        if (b[0] == 0x37 && b.Length >= 22)
        {
            if (!((b[16] == 255 && b[17] == 255) || (b[16] == 0 && b[17] == 0)))
            {
                chuck = true;
                sx = b[16];
                sy = b[17];
                if ((b[21] & 1) == 0)
                    buttons |= 0x2000;
                if ((b[21] & 2) == 0)
                    buttons |= 0x4000;
            }

            for (int i = 6; i < 16; i += 5)
            {
                int bits = b[i + 2];
                int x = b[i] | ((bits & 48) << 4), y = b[i + 1] | ((bits & 192) << 2);
                if (y < 768)
                    spots[n++] = new Point(x, y);
                x = b[i + 3] | ((bits & 3) << 8);
                y = b[i + 4] | ((bits & 12) << 6);
                if (y < 768)
                    spots[n++] = new Point(x, y);
            }
        }
        else
            for (int i = 6; i < 18; i += 3)
            {
                int x = b[i] | ((b[i + 2] & 48) << 4), y = b[i + 1] | ((b[i + 2] & 192) << 2);
                if (y < 768)
                    spots[n++] = new Point(x, y);
            }

        double best = 0;
        bool follow = prior != null && prior.valid;
        int learned = follow ? prior.gravitySign : 0;
        double gx = ax - 128, gz = az - 128;
        bool gravity = gx * gx + gz * gz >= 144 && gx * gx + gz * gz <= 1600;
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                Point a = spots[i], c = spots[j];
                double dx = c.X - a.X, dy = c.Y - a.Y;
                if (dx < 0)
                {
                    dx = -dx;
                    dy = -dy;
                }

                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 12)
                    continue;
                // Two identical IR lights define a line modulo 180 degrees.
                // Track its direction continuously and use gravity to reacquire polarity.
                int sign = learned;
                if (gravity && Math.Abs(gz) >= 14 && Math.Abs(gx) >= 7 && dx > .52 * d && Math.Abs(dy) > .25 * d)
                    sign = Math.Sign(dy * gx * gz);
                bool reverse = follow && dx * Math.Cos(prior.roll) + dy * Math.Sin(prior.roll) < 0;
                int conflict = 0;
                if (gravity)
                {
                    double align = (dx * gz + dy * gx * (sign == 0 ? 1 : sign)) / d;
                    if (!follow)
                        reverse = Math.Abs(gz) > 6 && dx > .25 * d ? gz < 0 : align < 0;
                    else if ((reverse ? -align : align) < -13 && (sign != 0 || dx > .75 * d))
                    {
                        conflict = prior.contrary + 1;
                        if (conflict >= 4)
                        {
                            reverse = !reverse;
                            conflict = 0;
                        }
                    }
                }

                if (reverse)
                {
                    dx = -dx;
                    dy = -dy;
                }

                double score = d;
                if (gravity && n > 2)
                    score /= 1 + Math.Abs(dx * gx * (sign == 0 ? 1 : sign) - dy * gz) / d / 10;
                if (n > 2 && prior != null && prior.valid)
                {
                    double px = ((a.X + c.X) * .5 - 512), py = ((a.Y + c.Y) * .5 - 384);
                    double offX = 512 - (px * dx + py * dy) / d - prior.x, offY = 384 + (py * dx - px * dy) / d - prior.y;
                    score = 1.0 / (1.0 + Math.Sqrt(offX * offX + offY * offY) / 50 + Math.Abs(d - prior.span) * 6 / prior.span + Math.Abs(Wrap(Math.Atan2(dy, dx) - prior.roll)) * 4);
                }

                if (score <= best)
                    continue;
                best = score;
                gravitySign = sign;
                contrary = conflict;
                valid = true;
                span = d;
                roll = Math.Atan2(dy, dx);
                double u = (a.X + c.X) * .5 - 512, v = (a.Y + c.Y) * .5 - 384;
                x = 512 - (u * dx + v * dy) / d;
                y = 384 + (v * dx - u * dy) / d;
            }
    }
}

class Remote
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid g, string id, [Out] char[] list, int size, int flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string path, uint access, int share, IntPtr sa, int mode, int flags, IntPtr t);
    public volatile bool stop;
    public Action<Frame> frame;
    public Action<string> state;
    public Action<int> battery;
    public volatile string target = "";
    public volatile bool restart;
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Locate_DevNodeW(out uint dev, string id, uint flags);
    [DllImport("cfgmgr32.dll")]
    static extern int CM_Get_Parent(out uint parent, uint dev, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_IDW(uint dev, System.Text.StringBuilder id, int len, uint flags);
    public static bool Matches(string path, string target)
    {
        int end = path.LastIndexOf("#{");
        uint node;
        if (end < 5 || CM_Locate_DevNodeW(out node, path.Substring(4, end - 4).Replace('#', '\\'), 0) != 0)
            return false;
        for (int i = 0; i < 6; i++)
        {
            var id = new System.Text.StringBuilder(512);
            if (CM_Get_Device_IDW(node, id, 512, 0) != 0)
                break;
            if (id.ToString().StartsWith("BTHENUM", StringComparison.OrdinalIgnoreCase) && System.Text.RegularExpressions.Regex.IsMatch(id.ToString().ToUpperInvariant(), @"(?:[&_]|\\)" + target + @"(?:[^A-F0-9]|$)"))
                return true;
            if (CM_Get_Parent(out node, node, 0) != 0)
                break;
        }

        return false;
    }

    public static string PathName(string target = "")
    {
        var g = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        var buf = new char[65536];
        int err = CM_Get_Device_Interface_ListW(ref g, null, buf, buf.Length, 0);
        if (err != 0)
            throw new Exception("HID " + err);
        string found = null;
        foreach (string p in new string (buf).Split('\0'))
            if (p.ToLowerInvariant().Contains("vid&0002057e_pid&0330"))
            {
                if (target.Length != 0)
                {
                    if (Matches(p, target))
                        return p;
                    continue;
                }

                if (found != null)
                    throw new Exception(I.T("연결 메뉴에서 리모컨을 선택하세요", "Choose a remote in Connection"));
                found = p;
            }

        return found;
    }

    static void Send(FileStream f, params byte[] data)
    {
        Array.Resize(ref data, 22);
        f.Write(data, 0, 22);
        f.Flush();
        Thread.Sleep(60);
    }

    static void Mem(FileStream f, byte address, params byte[] bytes)
    {
        var b = new byte[22];
        b[0] = 0x16;
        b[1] = 4;
        b[2] = 0xb0;
        b[4] = address;
        b[5] = (byte)bytes.Length;
        bytes.CopyTo(b, 6);
        Send(f, b);
    }

    static void Mode(FileStream f, bool ext = false)
    {
        Send(f, 0x12, 4, (byte)(ext ? 0x37 : 0x33));
    }

    static void Switch(FileStream f, bool ext)
    {
        Mem(f, 0x33, (byte)(ext ? 1 : 3));
        Mem(f, 0x30, 8);
        Mode(f, ext);
    }

    static void Init(FileStream f)
    {
        Send(f, 0x11, 16);
        Send(f, 0x13, 4);
        Send(f, 0x1a, 4);
        Mem(f, 0x30, 8);
        Mem(f, 0, 0, 0, 0, 0, 0, 0, 0x90, 0, 0x41);
        Mem(f, 0x1a, 0x40, 0);
        Mem(f, 0x33, 3);
        Mem(f, 0x30, 8);
        Mode(f);
        Send(f, 0x15, 0);
    }

    public void Run()
    {
        while (!stop)
        {
            try
            {
                restart = false;
                var path = PathName(target);
                if (path == null)
                    throw new Exception("리모컨 대기 중 · A를 눌러 깨우세요");
                using (var h = CreateFile(path, 0xc0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
                {
                    if (h.IsInvalid)
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    using (var f = new FileStream(h, FileAccess.ReadWrite, 22, true))
                    {
                        Init(f);
                        var b = new byte[22];
                        var sw = Stopwatch.StartNew();
                        bool ready = false;
                        Frame prior = null;
                        int missing = 0;
                        bool attached = false, ext = false, waiting = false;
                        while (!stop && !restart)
                        {
                            var a = f.BeginRead(b, 0, 22, null, null);
                            if (!a.IsCompleted)
                            {
                                if (!a.AsyncWaitHandle.WaitOne(1800))
                                    throw new IOException("응답 대기 중");
                            }

                            int n = f.EndRead(a);
                            if (n < 3)
                                throw new IOException("연결 끊김");
                            if (b[0] == 0x22 && n >= 5 && b[4] != 0 && !waiting)
                                throw new IOException("초기화 실패 " + b[3] + " / " + b[4]);
                            if (b[0] == 0x20 && n >= 7)
                            {
                                battery(b[6]);
                                if ((b[3] & 8) == 0)
                                    throw new IOException("적외선 카메라 다시 연결 중");
                                bool has = (b[3] & 2) != 0;
                                if (has && !attached)
                                {
                                    attached = waiting = true;
                                    Send(f, 0x16, 4, 0xa4, 0, 0xf0, 1, 0x55);
                                    Send(f, 0x16, 4, 0xa4, 0, 0xfb, 1, 0);
                                    Send(f, 0x17, 4, 0xa4, 0, 0xfa, 0, 6);
                                    Mode(f, ext);
                                }
                                else if (!has && attached)
                                {
                                    attached = waiting = ext = false;
                                    Switch(f, false);
                                }
                                else
                                    Mode(f, ext);
                            }

                            if (b[0] == 0x21 && waiting && n >= 12 && b[5] == 0xfa)
                            {
                                waiting = false;
                                ext = (b[3] & 15) == 0 && b[8] == 0xa4 && b[9] == 0x20 && b[10] == 0 && b[11] == 0;
                                Switch(f, ext);
                            }

                            if ((b[0] == 0x33 && !ext && n >= 18) || (b[0] == 0x37 && ext && n >= 22))
                            {
                                if (!ready)
                                {
                                    state("연결됨");
                                    ready = true;
                                }

                                var reading = new Frame(b, prior);
                                if (reading.valid)
                                {
                                    prior = reading;
                                    missing = 0;
                                }
                                else if (++missing > 9)
                                    prior = null;
                                if (!restart)
                                    frame(reading);
                            }

                            if (sw.ElapsedMilliseconds > 60000)
                            {
                                Send(f, 0x15, 0);
                                sw.Restart();
                            }
                        }

                        if (stop)
                        {
                            Send(f, 0x12, 0, 0x30);
                            Send(f, 0x13, 0);
                            Send(f, 0x1a, 0);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                if (!stop)
                    state(e.Message);
            }

            for (int i = 0; i < 15 && !stop; i++)
                Thread.Sleep(100);
        }
    }
}
