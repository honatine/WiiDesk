using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

class Tests
{
    static int count;
    static void Check(bool v, string s)
    {
        if (!v)
            throw new Exception(s);
        Console.WriteLine("PASS " + s);
        count++;
    }

    static Frame Make(int b = 0, int x = 512, int y = 384, int n = 2)
    {
        var bytes = new byte[22];
        bytes[0] = 0x33;
        bytes[1] = (byte)(b >> 8);
        bytes[2] = (byte)b;
        for (int i = 6; i < 18; i++)
            bytes[i] = 255;
        for (int i = 0; i < n; i++)
        {
            int u = 1024 - x + (i == 0 ? -60 : 60);
            int j = 6 + i * 3;
            bytes[j] = (byte)u;
            bytes[j + 1] = (byte)y;
            bytes[j + 2] = (byte)(((u >> 8) << 4) | ((y >> 8) << 6));
        }

        return new Frame(bytes);
    }

    static long t = 0;
    static Pad p;
    static void F(int b = 0, int x = 512, int y = 384, int n = 2)
    {
        var sample = Make(b, x, y, n);
        sample.buttons |= b & 0x6000;
        p.Feed(sample, t += 15);
    }

    static void Main()
    {
        try
        {
            Run();
        }
        catch (Exception ex)
        {
            Console.WriteLine("FAIL " + ex.Message);
            Environment.ExitCode = 1;
        }
    }

    static Frame Rolled(double degrees, Frame prior, bool swap, int axis)
    {
        double t = degrees * Math.PI / 180, co = Math.Cos(t), si = Math.Sin(t);
        var report = new byte[22];
        report[0] = 0x33;
        report[3] = (byte)Math.Round(128 + axis * 26 * si);
        report[5] = (byte)Math.Round(128 + 26 * co);
        for (int i = 6; i < 18; i++)
            report[i] = 255;
        for (int i = 0; i < 2; i++)
        {
            double along = -50 + ((i == 0) ^ swap ? 80 : -80);
            int x = (int)Math.Round(512 + along * co - 30 * si);
            int y = (int)Math.Round(384 + along * si + 30 * co);
            int j = 6 + i * 3;
            report[j] = (byte)x;
            report[j + 1] = (byte)y;
            report[j + 2] = (byte)(((x >> 8) << 4) | ((y >> 8) << 6));
        }

        return new Frame(report, prior);
    }

    static void RotationTests()
    {
        foreach (int side in new[]
        {
            1,
            -1
        }

        )
            foreach (int sign in new[]
            {
                1,
                -1
            }

            )
            {
                Frame last = null;
                bool valid = true;
                var tilt = new Tilt();
                for (int i = 0; i <= 720; i += 3)
                {
                    var f = Rolled(i * side, last, i % 2 == 0, sign);
                    f.stamp = 1000 + i * 5;
                    tilt.Feed(f);
                    valid &= f.valid && Math.Abs(f.x - 562) < 1.5 && Math.Abs(f.y - 414) < 1.5 && Math.Abs(Frame.Wrap(f.roll - i * side * Math.PI / 180)) < .02 && Math.Abs(Frame.Wrap((tilt.angle - i * side) * Math.PI / 180)) < .21;
                    last = f;
                }

                Check(valid, "720 degree sweep, swapped dots, orientation " + side + " / " + sign);
            }

        var inverse = Rolled(180, null, true, 1);
        Check(inverse.valid && Math.Abs(inverse.x - 562) < 1 && Math.Abs(inverse.y - 414) < 1 && Math.Abs(inverse.roll) > 3.13, "upside-down initial lock");
        var jump = Rolled(0, null, false, 1);
        for (int i = 0; i < 5; i++)
            jump = Rolled(180, jump, false, 1);
        Check(Math.Abs(jump.roll) > 3.13, "gravity corrects after a sudden flip");
        var tiltTest = new Tilt();
        tiltTest.Feed(new Frame(new byte[22]) { ax = 128, az = 102, stamp = 1000 });
        Check(Math.Abs(tiltTest.angle) > 179, "upside-down accelerometer fallback");
    }

    static void Run()
    {
        RotationTests();
        var s = new Settings();
        var seen = new List<string>();
        Native.fake = (a, b) => seen.Add(a + "/" + b);
        p = new Pad(s, new Rectangle(0, 0, 1920, 1200));
        Point loc = Point.Empty;
        p.move = point => loc = point;
        Check(Marshal.SizeOf(typeof(Native.Input)) == (IntPtr.Size == 8 ? 40 : 28), "Win32 INPUT layout");
        Check(Make(0x1f9f, 295, 610).buttons == 0x1f9f && Make(0, 295, 610).x == 295 && Make(0, 295, 610).y == 610, "IR unpack + buttons");
        Check(!Make(0, 512, 384, 1).valid && !Make(0, 512, 384, 0).valid, "missing spot");
        F(8);
        F();
        F();
        Check(seen.Count == 0 && loc.IsEmpty, "starts paused");
        F(2);
        F();
        F();
        F();
        Check(p.live && Math.Abs(loc.X - 960) <= 1 && Math.Abs(loc.Y - 600) <= 1, "1 and screen center");
        F(8);
        F(8, 600);
        Check(loc.X > 1100 && seen.Count == 1 && seen[0] == "2/0", "drag");
        F();
        Check(seen[1] == "4/0", "release");
        F(4);
        F();
        s.actions[8] = 3;
        F(2);
        F();
        s.actions[8] = 17;
        Check(string.Join(",", seen).EndsWith("8/0,16/0,32/0,64/0"), "right and middle click");
        F(0x800);
        for (int i = 0; i < 28; i++)
            F(0x800);
        F();
        F(0x400);
        F();
        Check(string.Join(",", seen).EndsWith("2048/120,2048/120,2048/-120"), "wheel repeat");
        F(0x100);
        F();
        F(0x200);
        F();
        Check(string.Join(",", seen).EndsWith("128/1,256/1,128/2,256/2"), "browser");
        F(4096);
        F();
        F(16);
        F();
        Check(string.Join(",", seen).EndsWith("0/175,0/174"), "volume");
        F(8);
        F(8, 512, 384, 0);
        t += 190;
        F(8, 512, 384, 0);
        int z = seen.Count;
        F(8);
        F(8);
        F(8);
        Check(seen.Count == z && seen[z - 1] == "4/0", "lost drag releases without re-click");
        F();
        F(8);
        F(10);
        Check(!p.live && seen[seen.Count - 1] == "4/0", "pause releases");
        F(0);
        F(2);
        F();
        F();
        F();
        F(16384);
        F(16384, 592);
        Check(loc.X > 960 && loc.X < 1060, "precision");
        F();
        F(8);
        p.Watch(t + 200);
        Check(!p.tracking && seen[seen.Count - 1] == "4/0", "stale signal");
        PointF[] v = new PointF[5];
        for (int i = 0; i < 5; i++)
            v[i] = new PointF(510 - (Aim.marks[i].X - .5f) * 420, 300 + (Aim.marks[i].Y - .5f) * 200);
        Check(Aim.Fit(s, v) && s.flipX && !s.flipY && Math.Abs(s.Map(v[1].X, v[1].Y).X - .16) < .001, "calibration direction");
        Check(!Aim.Fit(s, new PointF[5]), "reject invalid calibration");
        s.actions[0] = 11;
        Settings.FileName = System.IO.Path.GetFullPath("work/testconfig.xml");
        s.Save();
        s.Save();
        var copy = Settings.Load();
        Check(copy.actions[0] == 11 && copy.calibrated && copy.cx == 510, "save reload");
        p.Enable(true, 0);
        F();
        F();
        F();
        F(8);
        Check(seen[seen.Count - 1] == "0/179", "remap");
        for (int i = 0; i < 40; i++)
            F(0, 900, 700);
        Check(loc.X == 0 && loc.Y == 1199, "screen edges");
        s.arrows = true;
        s.actions = new Settings().actions;
        loc = new Point(900, 500);
        p.cursor = () => loc;
        p.Enable(true, 0);
        seen.Clear();
        for (int i = 0; i < 20; i++)
            F(0x200, 0, 0, 0);
        Check(loc.X > 950 && loc.Y == 500 && seen.Count == 0, "d-pad movement without IR");
        F(0, 0, 0, 0);
        F(8, 0, 0, 0);
        F(0, 0, 0, 0);
        Check(string.Join(",", seen) == "2/0,4/0", "d-pad clicking");
        F(1, 0, 0, 0);
        F(0x801, 0, 0, 0);
        F(0, 0, 0, 0);
        Check(seen[2] == "2048/120", "d-pad modifiers");
        F(8, 0, 0, 0);
        p.Enable(false, 8);
        p.Enable(true, 8);
        z = seen.Count;
        F(8, 0, 0, 0);
        Check(z == seen.Count && seen[z - 1] == "4/0", "reconnect while held");
        byte[] ext =
        {
            55,
            0,
            0,
            129,
            127,
            154,
            196,
            128,
            86,
            60,
            128,
            255,
            255,
            255,
            255,
            255,
            128,
            128,
            0,
            0,
            0,
            255
        };
        var ch = new Frame(ext);
        Check(ch.valid && ch.x == 512 && ch.y == 384 && ch.chuck && ch.buttons == 0, "0x37 basic IR and Nunchuk");
        var np = new Pad(new Settings(), new Rectangle(-1920, 50, 1920, 1080));
        Point where = new Point(-960, 590);
        np.cursor = () => where;
        np.move = pt => where = pt;
        np.Enable(true, 0);
        ext[16] = 200;
        seen.Clear();
        for (int j = 0; j < 10; j++)
            np.Feed(new Frame(ext), t += 15);
        Check(np.stick && where.X > -960 && where.Y == 590, "stick movement");
        ext[16] = 128;
        ext[21] = 254;
        np.Feed(new Frame(ext), t += 15);
        ext[21] = 253;
        np.Feed(new Frame(ext), t += 15);
        np.Feed(Make(), t += 15);
        Check(np.live && !np.dragging && string.Join(",", seen) == "2/0,4/0", "Nunchuk signal loss releases Z without pausing");
        ext[21] = 255;
        ext[16] = 128;
        ext[17] = 128;
        var blind = (byte[])ext.Clone();
        for (int i = 6; i < 16; i++)
            blind[i] = 255;
        np.Enable(true, 0);
        np.Feed(new Frame(blind), t += 15);
        Check(!np.stick && !np.tracking, "no automatic switch on missing IR");
        np.cfg.source = 1;
        ext[16] = 220;
        for (int i = 0; i < 4; i++)
            np.Feed(new Frame(ext), t += 15);
        Check(np.tracking && !np.stick, "IR lock ignores stick");
        np.Enable(true, 0);
        np.cfg.source = 2;
        np.Feed(new Frame(blind), t += 15);
        Check(np.stick && np.tracking, "stick lock without IR");
        var proxy = new PointerBridge();
        Point sys = new Point(300, 400);
        proxy.read = () => sys;
        proxy.write = pt => sys = pt;
        proxy.separate = () => true;
        proxy.bounds = np.screen;
        proxy.Move(where, false);
        Check(sys.X == 300 && sys.Y == 400, "independent pointer");
        proxy.Before();
        Check(sys == where, "click targeting");
        proxy.Move(new Point(-300, 400), true);
        proxy.now = 120;
        proxy.Finish(true);
        Check(sys.X == -300, "drag follows halo");
        proxy.Finish(false);
        Check(sys.X == 300 && sys.Y == 400, "cursor restoration");
        proxy.Before();
        sys = new Point(60, 50);
        proxy.Finish(false, true);
        Check(sys.X == 60 && sys.Y == 50, "respect manual movement");
        int chord = Shortcut.Encode(System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.T);
        Check(Shortcut.Valid(chord) && Shortcut.Name(chord) == "Ctrl + Shift + T", "keyboard shortcut display");
        var seq = Shortcut.Sequence(chord);
        Check(seq.Length == 6 && seq[0].value.x == 17 && seq[1].value.x == 16 && seq[2].value.x == 84 && seq[3].value.y == 2 && seq[4].value.x == 16 && seq[5].value.x == 17 && seq[5].value.y == 2, "balanced shortcut sequence");
        var old = new Settings
        {
            calibrated = true,
            cx = 569.125,
            source = 1,
            smooth = 91
        };
        Array.Resize(ref old.actions, 10);
        old.actions[2] = 13;
        old.Save();
        var migrated = Settings.Load();
        Check(migrated.actions.Length == 12 && migrated.actions[10] == 1 && migrated.actions[11] == 10 && migrated.actions[2] == 13 && migrated.calibrated && migrated.cx == 569.125 && migrated.smooth == 91, "existing calibration and ten mappings migrated");
        migrated.actions[10] = chord;
        migrated.actions[11] = 0;
        migrated.Save();
        var reload = Settings.Load();
        Check(reload.actions[10] == chord && reload.actions[11] == 0, "custom bindings reload");
        var kb = new Pad(reload, new Rectangle(0, 0, 500, 500));
        kb.move = pt =>
        {
        };
        kb.Enable(true, 0);
        seen.Clear();
        blind[21] = 254;
        for (int j = 0; j < 12; j++)
            kb.Feed(new Frame(blind), t += 15);
        Check(seen.Count == 1 && seen[0] == "0/" + chord, "Z chord once without IR");
        blind[21] = 253;
        kb.Feed(new Frame(blind), t += 15);
        Check(seen.Count == 1, "disabled C");
        ext[21] = 254;
        ext[16] = 128;
        for (int j = 0; j < 10; j++)
            kb.Feed(new Frame(ext), t += 15);
        Check(seen.Count == 2 && seen[1] == "0/" + chord, "Z overrides left click");
        kb.Enable(false, 0);
        kb.Feed(new Frame(ext), t += 15);
        Check(seen.Count == 2, "paused shortcut stays silent");
        var special = new Pad(new Settings(), np.screen);
        int pins = 0;
        special.front = () => pins++;
        seen.Clear();
        special.Feed(Make(128, 0, 0, 0), t += 15);
        special.Feed(Make(128, 0, 0, 0), t += 15);
        Check(seen.Count == 1 && seen[0] == "0/91" && !special.live, "HOME sends one Windows key when paused");
        special.Feed(Make(1, 0, 0, 0), t += 15);
        special.Feed(Make(1, 0, 0, 0), t += 15);
        Check(pins == 0 && !special.live && special.cfg.source == 2, "2 switches to stick once without IR while paused");
        special.Feed(Make(), t += 15);
        special.Feed(Make(1), t += 15);
        Check(special.cfg.source == 1, "2 switches back to IR");
        special.cfg.actions[9] = 18;
        special.cfg.actions[8] = 19;
        special.Feed(Make(), t += 15);
        special.Feed(Make(1), t += 15);
        special.Feed(Make(2), t += 15);
        Check(pins == 1 && special.cfg.source == 2, "source button remapping and pin action");
        special.cfg.actions = new Settings().actions;
        special.Feed(Make(), t += 15);
        special.Feed(Make(2, 0, 0, 0), t += 15);
        Check(special.live, "1 resumes without IR");
        special.Feed(Make(128, 0, 0, 0), t += 15);
        Check(special.live && seen.Count == 2, "HOME does not pause the pointer");
        int[] dist = new int[3];
        for (int j = 0; j < 3; j++)
        {
            var st = new Settings
            {
                source = 2,
                stickSpeed = j == 0 ? 50 : 100,
                speed = j == 2 ? 200 : 100
            };
            var movePad = new Pad(st, new Rectangle(0, 0, 1920, 1080));
            Point cur = new Point(400, 400);
            movePad.cursor = () => cur;
            movePad.move = pt => cur = pt;
            movePad.Enable(true, 0);
            ext[16] = 200;
            ext[17] = 128;
            ext[21] = 255;
            for (int k = 0; k < 20; k++)
                movePad.Feed(new Frame(ext), t += 12);
            dist[j] = cur.X - 400;
        }

        Check(dist[0] > 0 && Math.Abs(dist[0] * 2 - dist[1]) <= 2 && dist[1] == dist[2], "stick speed independent of sensor slider");
        double previousNoise = double.MaxValue;
        foreach (int setting in new[]
        {
            95,
            155,
            200
        }

        )
        {
            var opt = new Settings
            {
                Steadiness = setting,
                w = 480,
                h = 300
            };
            var testPad = new Pad(opt, new Rectangle(0, 0, 1921, 1201));
            Point pos = Point.Empty;
            testPad.move = pt => pos = pt;
            testPad.Enable(true, 0);
            long tick = 1000;
            for (int i = 0; i < 8; i++)
                testPad.Feed(Make(), tick += 12);
            double sum = 0;
            for (int i = 0; i < 250; i++)
            {
                int offset = (int)Math.Round(5 * Math.Sin(i * 2 * Math.PI * 9 * .012));
                testPad.Feed(Make(0, 512 + offset), tick += 12);
                sum += (pos.X - 960) * (pos.X - 960);
            }

            double rms = Math.Sqrt(sum / 250);
            Console.WriteLine("Simulated 9 Hz shake, strength {0}, RMS {1:F2} px", setting, rms);
            Check(rms < previousNoise, "jitter attenuation " + setting);
            previousNoise = rms;
            testPad.Feed(Make(0, 670), tick += 12);
            Check(pos.X > 1450 && pos.X <= 1592, "fast sweep " + setting);
            for (int i = 0; i < 60; i++)
                testPad.Feed(Make(0, 830, 610), tick += 12);
            Check(pos.X == 1920 && pos.Y == 1200, "edge reachable " + setting);
            testPad.Feed(Make(8, 830, 610), tick += 12);
            testPad.Feed(Make(8, 600, 400), tick += 12);
            Check(testPad.dragging && pos.X < 1500, "drag with smoothing " + setting);
            testPad.Feed(Make(0, 600, 400), tick += 12);
            Check(!testPad.dragging, "button releases without smoothing delay " + setting);
        }

        var gestures = new Settings();
        Check(Array.IndexOf(gestures.actions, 20) < 0, "no gesture trigger by default");
        gestures.actions[11] = 20;
        gestures.swings[1] = Shortcut.Encode(System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.C);
        var gp = new Pad(gestures, new Rectangle(0, 0, 1920, 1080));
        int moved = 0;
        gp.move = pt => moved++;
        gp.Enable(true, 0);
        seen.Clear();
        for (int j = 0; j < 6; j++)
            gp.Feed(Make(), t += 12);
        int initialMoves = moved;
        Action<int, int, int> hold = (xx, yy, n) =>
        {
            for (int i = 0; i < n; i++)
            {
                var f = Make(0, xx, yy);
                f.chuck = true;
                f.sx = f.sy = 128;
                f.buttons = 16384;
                gp.Feed(f, t += 12);
            }
        };
        Action upKey = () =>
        {
            var f = Make();
            f.chuck = true;
            f.sx = f.sy = 128;
            gp.Feed(f, t += 12);
        };
        hold(512, 384, 2);
        hold(605, 384, 8);
        Check(seen.Count == 0 && moved == initialMoves && gp.feedback.path == "1", "gesture waits for release with frozen pointer");
        upKey();
        Check(seen.Count == 1 && seen[0] == "0/" + gestures.swings[1], "single gesture shortcut");
        seen.Clear();
        hold(512, 384, 2);
        hold(512, 294, 9);
        Check(seen.Count == 0 && gp.feedback.path == "2", "up does not fire early");
        hold(512, 400, 10);
        Check(gp.feedback.path == "23" && seen.Count == 0, "up down preview");
        upKey();
        upKey();
        Check(seen.Count == 1 && seen[0] == "0/101", "desktop only once on release");
        var keyEvents = GestureRule.DesktopKeys();
        Check(keyEvents.Length == 4 && keyEvents[0].value.x == 91 && keyEvents[1].value.x == 68 && keyEvents[2].value.y == 2 && keyEvents[3].value.y == 3, "Win+D press and release");
        foreach (int sign in new[]
        {
            -1,
            1
        }

        )
        {
            seen.Clear();
            hold(512, 384, 2);
            for (int j = 0; j < 4; j++)
                hold(512 + sign * (j % 2 == 0 ? 100 : -100), 384, 8);
            Check(seen.Count == 0 && gp.feedback.path.Length == 4, "alternating preview");
            upKey();
            Check(seen.Count == 1 && seen[0] == "0/173", "repeat to mute");
        }

        seen.Clear();
        hold(512, 384, 2);
        hold(512, 300, 9);
        hold(610, 300, 9);
        upKey();
        Check(seen.Count == 0 && gp.feedback.path == "21", "unknown combo has no partial trigger");
        hold(512, 384, 3);
        hold(512, 380, 10);
        upKey();
        Check(seen.Count == 0, "no action on small movements");
        hold(512, 384, 2);
        hold(612, 384, 10);
        t += 210;
        upKey();
        Check(seen.Count == 0, "stale gesture cancelled");
        hold(512, 384, 2);
        hold(612, 384, 8);
        gp.Enable(false, 0);
        gp.Enable(true, 0);
        upKey();
        Check(seen.Count == 0 && gp.feedback == null, "pause cancels sequence");
        for (int j = 0; j < 4; j++)
        {
            var f = Make(0, 512, 384, 0);
            f.chuck = true;
            f.sx = f.sy = 128;
            f.buttons = 16384;
            f.ax = 128;
            f.az = j == 0 ? 154 : 175;
            gp.Feed(f, t += 12);
        }

        upKey();
        Check(seen.Count == 1 && seen[0] == "0/175", "accelerometer fallback");
        gp.Enable(false, 0);
        hold(512, 384, 1);
        hold(725, 384, 7);
        upKey();
        Check(seen.Count == 1, "paused gestures blocked");
        GestureRule.Set(gestures, "21", gestures.swings[1]);
        gestures.Save();
        var restored = Settings.Load();
        Check(GestureRule.Lookup(restored, "21") == gestures.swings[1] && GestureRule.Lookup(restored, "23") == 101, "persist custom sequence");
        GestureRule.Set(restored, "21", 0);
        restored.Save();
        Check(GestureRule.Lookup(Settings.Load(), "21") == 0, "delete sequence");
        var dummy = new Swing();
        dummy.Begin(Make(), 1000);
        for (int j = 1; j < 550; j++)
            dummy.Read(Make(), 1000 + j * 12);
        Check(dummy.cancelled, "six second time limit");
        Native.fake = null;
        Check(Native.Event(1, 0), "Windows SendInput zero movement");
        Console.WriteLine("passed " + count);
    }
}
