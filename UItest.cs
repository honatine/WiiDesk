using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Desk
{
    static int checks;
    static void Assert(bool ok, string name)
    {
        if (!ok)
            throw new Exception(name);
        Console.WriteLine("PASS " + name);
        checks++;
    }

    void Shot(string name)
    {
        using (var bmp = new Bitmap(Width, Height))
        {
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
            bmp.Save(Path.Combine("work", name + ".png"));
        }
    }

    void Sample(int btn)
    {
        byte[] data =
        {
            51,
            0,
            (byte)btn,
            129,
            127,
            154,
            196,
            128,
            81,
            60,
            128,
            97,
            255,
            255,
            255,
            255,
            255,
            255
        };
        Receive(new Frame(data));
        painted = -100;
        Tick();
    }

    void EditorShot(string name)
    {
        bool ok = false;
        checkEditor = dialog =>
        {
            dialog.Opacity = 0;
            dialog.BeginInvoke((Action)(() =>
            {
                try
                {
                    ListBox list = null;
                    foreach (Control c in dialog.Controls)
                        foreach (Control item in c.Controls)
                            if (item is ListBox)
                                list = (ListBox)item;
                    list.SelectedIndex = list.Items.Count - 1;
                    using (var image = new Bitmap(dialog.Width, dialog.Height))
                    {
                        dialog.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                        image.Save(Path.Combine("work", name + ".png"));
                    }

                    ok = list.Items.Count >= 7;
                    if (I.en)
                    {
                        Func<string, Button> find = text =>
                        {
                            foreach (Control parent in dialog.Controls)
                            {
                                if (parent is Button && parent.Text == text)
                                    return (Button)parent;
                                foreach (Control child in parent.Controls)
                                    if (child is Button && child.Text == text && child.Top > 90)
                                        return (Button)child;
                            }

                            throw new Exception("Missing button " + text);
                        };
                        find("New").PerformClick();
                        find("↑").PerformClick();
                        find("→").PerformClick();
                        recordPath("23");
                        Assert(find("Use test").Enabled && !find("Save").Enabled, "test does not overwrite draft");
                        find("Use test").PerformClick();
                        Assert(find("Update").Enabled, "import recorded gesture");
                        find("Update").PerformClick();
                        Assert(GestureRule.Lookup(Settings.Load(), "23") == 101, "editor save and reload");
                    }
                }
                finally
                {
                    dialog.Close();
                }
            }));
        };
        ConfigureSwing();
        checkEditor = null;
        Assert(ok && !capturing, "editor opens with saved rules " + name);
    }

    void RunUi()
    {
        Shown -= StartController;
        Opacity = 0;
        Show();
        hotkey = true;
        Go(1);
        power = 180;
        status = "연결됨";
        var clicks = new List<uint>();
        Native.fake = (flag, data) => clicks.Add(flag);
        Point pos = Point.Empty;
        pad.move = x => pos = x;
        Assert(!cfg.overlay, "default Windows pointer");
        startOnConnect = true;
        Sample(0);
        Sample(0);
        Sample(0);
        Assert(pad.live && pad.screen.Contains(pos), "auto start with real pointer output");
        Sample(2);
        Assert(!pad.live, "1 stops initial session");
        Sample(0);
        Assert(toggle.Enabled && scope.current.valid, "IR frame to UI");
        Sample(2);
        Sample(0);
        Sample(0);
        Sample(0);
        Assert(pad.live && pad.screen.Contains(pos) && pos != Point.Empty, "1 to pointer");
        Sample(8);
        Assert(clicks.Count == 1 && clicks[0] == 2, "button to mouse");
        var origin = pos;
        var t = new System.Threading.Thread(() =>
        {
            for (int i = 0; i < 70; i++)
            {
                int u = 450 + i;
                byte[] packet =
                {
                    51,
                    0,
                    8,
                    129,
                    127,
                    154,
                    (byte)u,
                    128,
                    81,
                    (byte)(u + 120),
                    128,
                    97,
                    255,
                    255,
                    255,
                    255,
                    255,
                    255
                };
                Receive(new Frame(packet));
                System.Threading.Thread.Sleep(10);
            }
        });
        t.Start();
        t.Join();
        Assert(pad.live && pad.dragging && pos != origin && clicks.Count == 1, "700ms blocked UI still moves and holds mouse");
        Tick();
        Assert(pad.live && pad.dragging, "old preview packets cannot pause drag");
        var up = new Frame(new byte[22]);
        Receive(up);
        Assert(pad.live && !pad.dragging && clicks.Count == 2 && clicks[1] == 4, "release handled before next UI tick");
        Sample(0);
        Sample(0);
        Sample(0);
        clicks.Clear();
        Sample(8);
        Shot("panel");
        disconnected = 1;
        status = "연결 끊김";
        Tick();
        Assert(!pad.live && clicks.Count == 2 && clicks[1] == 4 && last == null, "disconnect releases and pauses");
        Sample(0);
        Assert(!pad.live && last != null, "reconnect paused");
        Go(section == 1 ? 2 : 1);
        Assert(buttons.Visible && !page.Visible, "settings page");
        Shot("mapping");
        using (var capture = new CaptureKey("Z", 1))
        {
            capture.Record(Keys.Control | Keys.C);
            Assert(Shortcut.Name(capture.result) == "Ctrl + C", "capture Ctrl+C");
            Assign(10, capture.result);
            Save();
            Assert(combos[10].Text == "Ctrl + C" && Settings.Load().actions[10] == capture.result, "Z keyboard binding rendered and saved");
            undoKeys.PerformClick();
            Assert(cfg.actions[10] == 1 && combos[10].SelectedIndex == 1, "undo shortcut");
        }

        Sample(8);
        Assert(chips[0].BackColor == teal && !pad.live, "paused physical button highlight");
        Sample(0);
        combos[0].SelectedIndex = 2;
        Assert(cfg.actions[0] == 2, "edit mapping");
        Go(section == 1 ? 2 : 1);
        speed.Value = 135;
        stickSpeed.Value = 177;
        smooth.Value = 27;
        flipY.Checked = true;
        arrows.Checked = true;
        Assert(!pad.live && cfg.arrows, "alternate mode");
        Save();
        var config = Settings.Load();
        Assert(config.arrows && config.flipY && config.stickSpeed == 177 && config.speed == 135 && config.smooth == 27 && config.actions[0] == 2, "UI settings persisted");
        ResetAim();
        Assert(!cfg.arrows && !cfg.flipY && cfg.speed == 100, "reset");
        Sample(1);
        Assert(sourceMode.SelectedIndex == 2 && cfg.source == 2, "2 updates UI to stick");
        Sample(0);
        Sample(1);
        Assert(sourceMode.SelectedIndex == 1, "2 updates UI to IR");
        Sample(0);
        cfg.actions[9] = 18;
        Hide();
        pad.front = PinWindow;
        Sample(1);
        Assert(Visible && TopMost, "2 restores hidden window and pins it");
        Sample(0);
        Sample(1);
        Assert(!TopMost, "2 unpins");
        Sample(0);
        Restore();
        Assert(Visible && WindowState == FormWindowState.Normal, "restore");
        if (Screen.AllScreens.Length > 1)
        {
            var chosen = display.SelectedIndex;
            display.SelectedIndex = (chosen + 1) % Screen.AllScreens.Length;
            Assert(pad.screen == monitors[display.SelectedIndex].Bounds && !pad.live, "monitor switching");
            display.SelectedIndex = chosen;
            Assert(pad.screen.Left < 0 || !Array.Exists(monitors, sc => sc.Bounds.Left < 0), "left display preferred");
            using (var overlay = new Aim(cfg, 0, pad.screen))
                Assert(overlay.Bounds == pad.screen, "target overlay bounds");
        }

        var model = new Settings();
        var screen = new Aim(model, 0);
        long time = 0;
        foreach (PointF target in Aim.marks)
        {
            int x = 510 + (int)((target.X - .5) * 400), y = 330 + (int)((target.Y - .5) * 240);
            for (int j = 0; j < 11; j++)
            {
                byte[] packet = new byte[22];
                var item = new Frame(packet)
                {
                    x = x,
                    y = y,
                    valid = true,
                    buttons = j == 10 ? 8 : 0
                };
                screen.Feed(item, time += 16);
            }

            time += 400;
        }

        Assert(screen.done && model.calibrated && Math.Abs(model.w - 400) < 5 && Math.Abs(model.h - 240) < 5, "5 target A-button sequence");
        screen.Dispose();
        Sample(0);
        Sample(2);
        Sample(0);
        Sample(0);
        Sample(0);
        Sample(8);
        var m = Message.Create(Handle, 0x312, (IntPtr)17, IntPtr.Zero);
        WndProc(ref m);
        Assert(!pad.live && clicks[clicks.Count - 1] == 16, "emergency stop releases mapped right click");
        hotkey = false;
        Sample(0);
        Sample(2);
        Sample(0);
        Sample(0);
        Sample(0);
        Close();
        Assert(!IsDisposed && ShowInTaskbar && Visible && WindowState == FormWindowState.Minimized, "X keeps taskbar button");
        Assert(pad.live, "minimization keeps controller active");
        Restore();
        Pause();
        Sample(0);
        Go(0);
        Sample(0);
        var savedActions = cfg.actions;
        cfg.actions = new Settings().actions;
        hotkey = true;
        Sample(0);
        Shot("home");
        SwitchLanguage();
        Sample(0);
        Shot("english");
        hotkey = false;
        cfg.actions = savedActions;
        Sync();
        Assert(I.en && combos[0].Text == "Right click", "English labels preserve assignments");
        Go(2);
        Sample(0);
        Shot("keysEN");
        EditorShot("gesturesEN");
        SwitchLanguage();
        EditorShot("gesturesKO");
        SwitchLanguage();
        I.en = false;
        var sampleHud = new Swing
        {
            path = "0101",
            held = true
        };
        hud.UpdateState(new GestureState(sampleHud, 12, 0), pad.screen, false);
        using (var bmp = new Bitmap(hud.Width, hud.Height))
        {
            hud.DrawToBitmap(bmp, new Rectangle(Point.Empty, bmp.Size));
            bmp.Save(Path.Combine("work", "gesture-hud.png"));
            I.en = true;
        }

        Go(1);
        Sample(0);
        smooth.Value = 200;
        Save();
        Assert(Settings.Load().Steadiness == 200 && Settings.Load().smooth == 95, "enhanced smoothing saved with legacy value");
        Shot("pointerEN");
        using (var sample = new Bitmap(48, 32))
        {
            using (var g = Graphics.FromImage(sample)) g.FillEllipse(Brushes.Blue, 1, 1, 28, 28);
            var path = Path.GetFullPath("work/test.png");
            sample.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            Point p;
            using (var img = PointerIcon.Import(path, out p))
                PointerIcon.Store(img, new Point(14, 12));
            PointerIcon.LoadCustom();
            Assert(PointerIcon.HasCustom && PointerIcon.hotspot == new Point(14,12), "cursor cache");
            ready = false;
            RotationNames();
            Sync();
            overlay.SelectedIndex = 2;
            Sample(0);
            Save();
            Assert(!cfg.overlay && cfg.customCursor && scope.useCustom && Settings.Load().customCursor, "custom cursor persists");
            overlay.SelectedIndex = 0;
            Sample(0);
        }

        Go(7);
        Sample(0);
        Shot("prefs");
        Go(3);
        Sample(0);
        Shot("pair");
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (pending != null && timeout.ElapsedMilliseconds < 5000)
        {
            Application.DoEvents();
            System.Threading.Thread.Sleep(15);
        }

        Assert(pending == null && search.Enabled, "Bluetooth inventory returns to UI");
        Console.WriteLine("Inventory adapters " + radios.Count + ", remotes " + found.Count);
        SwitchLanguage();
        SwitchLanguage();
        Assert(section == 3 && I.en, "pairing language switch " + section + " / " + I.en);
        Discover(false);
        CancelSearch();
        Assert(pending == null, "cancel inventory query");
        Go(4);
        int before = clicks.Count;
        Sample(0);
        Sample(8);
        Sample(0);
        Assert(verified && primary.Enabled && !pad.live && clicks.Count == before, "A test isolated from Windows");
        Go(5);
        Sample(0);
        Shot("control");
        Choose(3);
        Sample(8);
        Sample(0);
        Assert(!pad.live && clicks.Count == before, "practice is local only");
        Shot("practice");
        Finish(false);
        SwitchLanguage();
        Sample(0);
        Assert(!I.en && combos[0].Text == "오른쪽 클릭", "Korean restored");
        var modelRange = new Reach();
        var sampleSettings = new Settings
        {
            w = 600,
            h = 360,
            cx = 512,
            cy = 384,
            calibrated = true
        };
        modelRange.Bind(sampleSettings, new Rectangle(-1920, 0, 1920, 1080));
        Assert(modelRange.Target.Left == 212 && modelRange.Target.Top == 204, "sensor screen bounds");
        var packetRange = new Frame(new byte[22])
        {
            n = 2,
            valid = true,
            span = 180,
            roll = .08
        };
        var raw = modelRange.Correct(220, 128);
        modelRange.Add(packetRange);
        Assert(Math.Abs(modelRange.Camera(true)[0].X - modelRange.Camera(false)[0].X) > 80, "dual dot margin");
        modelRange.Reset();
        for (int i = 0; i <= 350; i++)
        {
            double a = 2 * Math.PI * i / 350;
            packetRange.x = 495 + 289 * Math.Cos(a);
            packetRange.y = 380 + 165 * Math.Sin(a);
            packetRange.spots[0] = new Point((int)(1024 - packetRange.x - 90), (int)packetRange.y - 24);
            packetRange.spots[1] = new Point((int)(1024 - packetRange.x + 90), (int)packetRange.y - 10);
            modelRange.Add(packetRange);
        }

        Assert(modelRange.Limits.Left == 0 && modelRange.Limits.Right < 1 && modelRange.Limits.Width > .95, "observed reach clipped to display");
        Assert(modelRange.Pixel(0, 1000) == new Point(0, 1079), "clamp outside monitor");
        using (var window = new SensorWindow(modelRange, Icon))
        {
            window.Opacity = 0;
            window.Show(this);
            using (var bmp = new Bitmap(window.Width, window.Height))
            {
                window.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                bmp.Save(Path.Combine("work", "range.png"));
            }
        }

        Assert(modelRange.corners == 0, "axis reach is not a corner hit");
        packetRange.x = 212;
        packetRange.y = 204;
        modelRange.Add(packetRange);
        Assert(modelRange.corners == 1, "top left reached");
        modelRange.Add(null);
        Assert(!modelRange.Active && modelRange.any && modelRange.minX == 206, "signal loss keeps range");
        sampleSettings.flipX = true;
        modelRange.Bind(sampleSettings, modelRange.screen);
        Assert(!modelRange.any && modelRange.Pixel(0, 1000).X == 1919, "inversion and reset");
        sampleSettings.speed = 200;
        modelRange.Bind(sampleSettings, modelRange.screen);
        Assert(modelRange.Target.Width == 300, "sensitivity changes target width");
        OpenRange();
        Sample(0);
        Assert(sensor.Visible && scope.model.Active, "real range window attached");
        using (var iconCheck = new PointerIcon())
            Assert(iconCheck.CheckImage() && iconCheck.CheckImage(true), "rotated Windows cursor alpha and hotspot");
        var tiltTest = new Tilt();
        tiltTest.Feed(new Frame(new byte[22]) { valid = true, roll = Math.PI / 6, stamp = 1500 });
        Assert(Math.Abs(tiltTest.angle - 30) < .1, "rotation from sensor line");
        tiltTest.Feed(new Frame(new byte[22]) { valid = false, ax = 106, az = 150, stamp = 2500 });
        Assert(Math.Abs(tiltTest.angle + 45) < .1, "rotation from gravity");
        rotation.SelectedIndex = 2;
        Save();
        Assert(Settings.Load().rotation == 2, "reverse rotation saved");
        rotation.SelectedIndex = 1;
        Go(1);
        Sample(0);
        double oldCenter = cfg.cx, oldWidth = cfg.w;
        var areaCheck = new RectangleF(45, 120, 240, 90);
        Assert(SensorWindow.HitRect(areaCheck, new Point(100, 107)) == 4, "whole top edge accepts near misses");
        Assert(SensorWindow.HitRect(areaCheck, new Point(298, 225)) == 10, "enlarged corner grab radius");
        sensor.DragTest(16, 12, 6);
        Assert(editingRange && sensor.preview.cfg.cx > oldCenter && cfg.cx == oldCenter, "drag only changes preview");
        Sample(2);
        Sample(0);
        Assert(!pad.live, "remote locked during edit");
        sensor.CancelEdit();
        Assert(!editingRange && cfg.cx == oldCenter, "cancel area movement");
        sensor.DragTest(10, 14, 8);
        Assert(editingRange && sensor.preview.cfg.w > oldWidth, "corner resize preview");
        sensor.Commit();
        Assert(!editingRange && cfg.calibrated && Settings.Load().w > oldWidth, "corner applied to settings");
        var limited = SensorWindow.DragArea(new RectangleF(0, 0, 300, 200), 16, 9999, 9999, 100);
        Assert(limited.Right == 1023 && limited.Bottom == 767, "drag constrained to sensor");
        Assert(SensorWindow.DragArea(limited, 5, 9999, 9999, 40).Width >= 50, "resize respects minimum");
        sensor.Close();
        var multi = new Settings
        {
            display = "one",
            cx = 350,
            calibrated = true
        };
        multi.SelectDisplay("two");
        Assert(!multi.calibrated, "new monitor independent");
        multi.cx = 400;
        multi.SelectDisplay("one");
        Assert(multi.calibrated && multi.cx == 350, "restore monitor");
        multi.SelectDisplay("two");
        Assert(multi.cx == 400, "restore second display");
        var originalPath = Settings.FileName;
        var testFolder = Path.Combine(Path.GetDirectoryName(originalPath), "migration");
        Directory.CreateDirectory(testFolder);
        Settings.FileName = Path.Combine(testFolder, "settings.xml");
        multi.stickSpeed = 137;
        multi.Save();
        var oldBytes = File.ReadAllText(Settings.FileName);
        Settings.FileName = Path.Combine(testFolder, "settings-v2.xml");
        if (File.Exists(Settings.FileName))
            File.Delete(Settings.FileName);
        var upgraded = Settings.Load();
        Assert(upgraded.configured && upgraded.stickSpeed == 137 && upgraded.autoStart, "migrate v1 into v2");
        upgraded.stickSpeed = 100;
        upgraded.Save();
        Assert(oldBytes == File.ReadAllText(Path.Combine(testFolder, "settings.xml")), "v1 settings untouched");
        Settings.FileName = originalPath;
        exiting = true;
        Close();
    }

    [STAThread]
    public static void UiTest()
    {
        Native.UseDisplayPixels();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        foreach (var monitor in Screen.AllScreens)
            Console.WriteLine("Monitor " + monitor.Bounds);
        Settings.FileName = Path.GetFullPath("work/ui-test.xml");
        new Settings
        {
            configured = true,
            english = false
        }.Save();
        try
        {
            using (var test = new Desk())
                test.RunUi();
            Console.WriteLine("passed " + checks);
        }
        catch (Exception e)
        {
            Console.WriteLine("FAIL " + e);
            Environment.ExitCode = 1;
        }
    }
}

class ScreenTests
{
    [STAThread]
    static void Main()
    {
        Desk.UiTest();
    }
}

partial class SensorWindow
{
    public void DragTest(int mask, int dx, int dy)
    {
        using (var bmp = new Bitmap(Width, Height))
            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
        Point p = Point.Round(HandlePoint(editorRect, mask));
        using (var smallBmp = new Bitmap(288, 180))
        using (var graphics = Graphics.FromImage(smallBmp))
            data.Draw(graphics, new Rectangle(0, 0, 288, 180), false);
        OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, p.X, p.Y, 0));
        OnMouseMove(new MouseEventArgs(MouseButtons.Left, 1, p.X + dx, p.Y + dy, 0));
        OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, p.X + dx, p.Y + dy, 0));
    }
}

