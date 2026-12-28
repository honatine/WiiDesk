using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Concurrent;
using System.Reflection;

[assembly: AssemblyTitle("WiiDesk")]
[assembly: AssemblyVersion("2.0.7.0")]
partial class Desk : Form
{
    static Color ink = Color.FromArgb(28, 77, 115), sub = Color.FromArgb(79, 97, 120), teal = Color.FromArgb(0, 132, 203), paper = Color.FromArgb(235, 248, 254);
    static Font Face(float n, bool bold = false)
    {
        return new Font("맑은 고딕", n, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    }

    T Put<T>(Control parent, T c, int x, int y, int w, int h)
        where T : Control
    {
        c.SetBounds(x, y, w, h);
        parent.Controls.Add(c);
        return c;
    }

    Label L(Control p, string text, int x, int y, int w, int h, float size = 14, bool bold = false)
    {
        return Put(p, new Label { Text = text, Font = Face(size, bold), TextAlign = ContentAlignment.MiddleLeft, ForeColor = bold ? ink : sub, AutoEllipsis = true }, x, y, w, h);
    }

    Button B(Control p, string text, int x, int y, int w, int h, Action act, bool main = false)
    {
        var b = Put(p, new Bubble { Text = text, Font = Face(14, true), BackColor = main ? teal : Color.FromArgb(226, 235, 244), ForeColor = main ? Color.White : ink, FlatStyle = FlatStyle.Flat, Cursor = PointerIcon.Link }, x, y, w, h);
        b.FlatAppearance.BorderSize = 0;
        b.Click += (o, e) => act();
        return b;
    }

    static EventWaitHandle reopen;
    Settings cfg = Settings.Load();
    Pad pad;
    Remote remote = new Remote();
    Thread worker;
    ConcurrentQueue<Frame> frames = new ConcurrentQueue<Frame>();
    volatile int power = -1;
    volatile string status = I.Tr("연결 확인 중");
    Frame last;
    Aim aim;
    Stopwatch sw = Stopwatch.StartNew();
    long received = -10000, painted = -1000, saved = -1, logAt = -1000;
    int fps, rate, disconnected;
    long interval;
    Label link, mode, info, keys, speedText, smoothText, foot, subtitle;
    TrackBar speed, stickSpeed, smooth;
    Label stickText;
    int modeChanged;
    CheckBox flipX, flipY, arrows;
    ComboBox overlay;
    Halo halo = new Halo();
    PointerIcon systemArrow = new PointerIcon();
    PointerBridge bridge = new PointerBridge();
    ComboBox sourceMode, rotation;
    Tilt tilt = new Tilt();
    void RotationNames()
    {
        overlay.Items.Clear();
        overlay.Items.AddRange(new string[] { "Windows", I.T("Wii 전용 커서", "Wii overlay") });
        if (PointerIcon.HasCustom)
            overlay.Items.Add(I.T("내 커서", "Custom"));
        overlay.Items.Add(I.T("파일 선택…", "Choose file…"));
        rotation.Items.Clear();
        rotation.Items.AddRange(new string[] { I.T("커서 회전 끔", "Rotation off"), I.T("커서 회전 켬", "Rotate cursor"), I.T("커서 회전 반대로", "Reverse rotation") });
    }

    Label trackingLabel;
    ComboBox display;
    Screen[] monitors;
    bool refreshing;
    ComboBox[] combos = new ComboBox[12];
    Panel page, buttons;
    Scope scope;
    Button toggle, nav, cal;
    NotifyIcon tray;
    bool ready, hotkey, closing, startOnConnect;
    System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer
    {
        Interval = 10
    };
    public Desk()
    {
        I.en = false;
        remote.target = cfg.target;
        DoubleBuffered = true;
        Text = "WiiDesk 2.0";
        Font = Face(14);
        BackColor = paper;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(660, 656);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        pad = new Pad(cfg, Screen.PrimaryScreen.Bounds);
        pad.switched = () => Interlocked.Exchange(ref modeChanged, 1);
        pad.front = () => Interlocked.Exchange(ref pinRequest, 1);
        bridge.separate = () => cfg.overlay;
        pad.cursor = bridge.Position;
        pad.move = p => bridge.Move(p, pad.dragging);
        pad.beforeMouse = () =>
        {
            if (Native.fake == null)
                bridge.Before();
        };
        var header = Put(this, new Panel { BackColor = Color.White }, 0, 0, 660, 80);
        L(header, "WiiDesk 2.0", 30, 6, 196, 40, 26, true).ForeColor = teal;
        link = L(header, "", 32, 43, 455, 28, 13);
        mode = L(header, "", 208, 10, 258, 36, 15, true);
        lang = B(header, "", 488, 18, 143, 43, SwitchLanguage);
        nav = B(this, "", 484, 94, 132, 38, () => Go(section == 2 ? 1 : 2));
        subtitle = L(this, "", 44, 90, 125, 42, 19, true);
        display = Put(this, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Face(15) }, 172, 98, 298, 32);
        display.SelectedIndexChanged += (o, e) =>
        {
            if (refreshing || display.SelectedIndex < 0)
                return;
            Pause();
            var chosen = monitors[display.SelectedIndex];
            pad.screen = chosen.Bounds;
            bridge.target = new Point(pad.screen.X + pad.screen.Width / 2, pad.screen.Y + pad.screen.Height / 2);
            cfg.SelectDisplay(chosen.DeviceName);
            Sync();
            PlaceWindow();
            Dirty();
        };
        RefreshDisplays();
        page = Put(this, new Panel { BackColor = Color.White }, 44, 141, 572, 340);
        scope = Put(page, new Scope { model = reach, Cursor = PointerIcon.Link }, 16, 16, 288, 180);
        L(page, I.Tr("실시간 입력"), 322, 16, 110, 25, 15, true);
        B(page, I.Tr("범위 보기"), 437, 7, 119, 40, OpenRange, true);
        scope.Click += (o, e) => OpenRange();
        info = L(page, "", 322, 45, 239, 48);
        keys = L(page, "", 322, 94, 236, 26, 14, true);
        cal = B(page, I.Tr("화면 보정"), 322, 134, 108, 40, Calibrate);
        B(page, I.Tr("중앙 맞춤"), 440, 134, 112, 40, Center);
        speedText = L(page, "", 17, 198, 155, 30, 14, true);
        smoothText = L(page, "", 17, 260, 155, 30, 14, true);
        speed = Put(page, new TrackBar { Minimum = 40, Maximum = 240, TickStyle = TickStyle.None, AutoSize = false }, 175, 201, 380, 28);
        smooth = Put(page, new TrackBar { Minimum = 0, Maximum = 200, TickStyle = TickStyle.None, AutoSize = false }, 175, 263, 380, 28);
        stickText = L(page, "", 17, 229, 155, 30, 14, true);
        stickSpeed = Put(page, new TrackBar { Minimum = 20, Maximum = 300, TickStyle = TickStyle.None, AutoSize = false }, 175, 232, 380, 28);
        stickSpeed.ValueChanged += (o, e) => Change();
        flipX = Put(page, new CheckBox { Text = I.Tr("좌우 반전") }, 20, 294, 116, 32);
        flipY = Put(page, new CheckBox { Text = I.Tr("상하 반전") }, 150, 294, 120, 32);
        arrows = Put(page, new CheckBox { Text = I.Tr("방향키 모드") }, 268, 294, 130, 32);
        B(page, I.Tr("포인터 초기화"), 407, 292, 145, 34, ResetAim);
        MakeKeyPage();
        overlay = Put(this, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Face(15) }, 44, 495, 148, 32);
        overlay.SelectedIndexChanged += (o, e) =>
        {
            if (!ready || overlay.SelectedIndex < 0)
                return;
            bool was = pad.live;
            Pause();
            if (overlay.SelectedIndex == overlay.Items.Count - 1)
            {
                capturing = true;
                try
                {
                    if (PointerIcon.Choose(this))
                    {
                        cfg.overlay = false;
                        cfg.customCursor = true;
                        Dirty();
                    }
                }
                finally
                {
                    capturing = false;
                    ready = false;
                    RotationNames();
                    Sync();
                    if (was) SetLive(true, KeysNow());
                }
                return;
            }
            cfg.overlay = overlay.SelectedIndex == 1;
            cfg.customCursor = overlay.SelectedIndex == 2;
            Dirty();
            if (was)
                SetLive(true, KeysNow());
        };
        sourceMode = Put(this, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Face(15) }, 204, 495, 195, 32);
        sourceMode.Items.AddRange(new string[] { I.Tr("자동 · 조준 / 스틱"), I.Tr("센서바 조준 고정"), I.Tr("눈차크 스틱 고정") });
        sourceMode.SelectedIndexChanged += (o, e) =>
        {
            if (!ready)
                return;
            bool keep = pad.live;
            Pause();
            cfg.source = sourceMode.SelectedIndex;
            cfg.arrows = false;
            Sync();
            Dirty();
            if (keep)
                SetLive(true, KeysNow());
        };
        rotation = Put(this, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Face(15) }, 414, 495, 202, 32);
        PointerIcon.LoadCustom();
        RotationNames();
        rotation.SelectedIndexChanged += (o, e) =>
        {
            if (ready && rotation.SelectedIndex >= 0)
            {
                cfg.rotation = rotation.SelectedIndex;
                Dirty();
            }
        };
        trackingLabel = L(this, "", 414, 490, 202, 40, 13, true);
        toggle = B(this, I.Tr("마우스 시작"), 44, 550, 214, 49, Toggle, true);
        B(this, I.Tr("작업표시줄로"), 271, 550, 170, 49, MinimizeDesk);
        B(this, I.Tr("사용법"), 454, 550, 162, 49, HelpBox);
        foot = L(this, "", 44, 605, 574, 36, 13);
        Sync();
        speed.ValueChanged += (o, e) => Change();
        smooth.ValueChanged += (o, e) => Change();
        flipX.CheckedChanged += (o, e) => Change();
        flipY.CheckedChanged += (o, e) => Change();
        arrows.CheckedChanged += (o, e) =>
        {
            if (ready)
            {
                bool was = pad.live;
                Pause();
                cfg.arrows = arrows.Checked;
                scope.arrows = cfg.arrows;
                scope.Invalidate();
                Dirty();
                if (was)
                    SetLive(true, KeysNow());
            }
        };
        var menu = new ContextMenuStrip();
        menu.Items.Add(I.Tr("WiiDesk 열기"), null, (o, e) => Restore());
        menu.Items.Add(I.Tr("마우스 시작 / 정지"), null, (o, e) => Toggle());
        menu.Items.Add(I.Tr("완전 종료"), null, (o, e) => ExitDesk());
        tray = new NotifyIcon
        {
            Icon = Icon,
            Text = "WiiDesk",
            ContextMenuStrip = menu,
            Visible = true
        };
        tray.DoubleClick += (o, e) => Restore();
        ShowInTaskbar = true;
        timer.Tick += (o, e) => Tick();
        InitMenu();
        Shown += StartController;
    }

    void StartController(object o, EventArgs e)
    {
        PlaceWindow();
        PublishTasks();
        Start();
    }

    void PlaceWindow()
    {
        var wa = monitors[display.SelectedIndex].WorkingArea;
        Location = new Point(wa.Left + Math.Max(0, (wa.Width - Width) / 2), wa.Top + Math.Max(0, (wa.Height - Height) / 2));
    }

    void RefreshDisplays()
    {
        refreshing = true;
        monitors = Screen.AllScreens;
        int selected = 0;
        display.Items.Clear();
        for (int i = 0; i < monitors.Length; i++)
        {
            var m = monitors[i];
            var rect = m.Bounds;
            display.Items.Add((m.Primary ? I.Tr("주 화면") : rect.Left < 0 ? I.Tr("왼쪽 화면") : rect.Top < 0 ? I.Tr("위쪽 화면") : I.Tr("보조 화면")) + "  " + (i + 1) + "     " + rect.Width + " × " + rect.Height);
            if (m.Primary)
                selected = i;
        }

        if (cfg.configured && string.IsNullOrEmpty(cfg.display))
            for (int i = 0; i < monitors.Length; i++)
                if (monitors[i].Bounds.Left < 0)
                {
                    selected = i;
                    break;
                }

        for (int i = 0; i < monitors.Length; i++)
            if (monitors[i].DeviceName == cfg.display)
                selected = i;
        display.SelectedIndex = selected;
        cfg.SelectDisplay(monitors[selected].DeviceName);
        pad.screen = monitors[selected].Bounds;
        bridge.target = new Point(pad.screen.X + pad.screen.Width / 2, pad.screen.Y + pad.screen.Height / 2);
        refreshing = false;
    }

    void PinWindow()
    {
        bool pin = !TopMost || !Visible || WindowState == FormWindowState.Minimized;
        Restore();
        TopMost = pin;
        BringToFront();
        Activate();
        Text = "WiiDesk 2.0" + (pin ? I.Tr("   ·   맨 앞 고정") : "");
    }

    string ToggleKey()
    {
        int i = Array.IndexOf(cfg.actions, 17);
        return i < 0 ? "" : Pad.labels[i];
    }

    void Restore()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    bool launchPaused;
    void Start()
    {
        startOnConnect = !launchPaused && cfg.autoStart && cfg.configured && !guiding;
        hotkey = Native.RegisterHotKey(Handle, 17, 0x4003, 0x77);
        bool firstFrame = true;
        remote.frame = f =>
        {
            if (firstFrame)
            {
                SetLive(false, f.buttons);
                previous = f.buttons;
                firstFrame = false;
            }

            Receive(f);
        };
        watchdog = new System.Threading.Timer(CheckInput, null, 30, 30);
        remote.state = s =>
        {
            status = s;
            if (s != "연결됨")
                firstFrame = true;
            if (s != "연결됨")
            {
                power = -1;
                firstFrame = true;
                SetLive(false, latestKeys);
                Interlocked.Exchange(ref disconnected, 1);
            }
        };
        remote.battery = v => power = v;
        worker = new Thread(remote.Run)
        {
            IsBackground = true
        };
        worker.Start();
        timer.Start();
    }

    protected override void WndProc(ref Message m)
    {
        if (!exiting && (m.Msg == 0x10 || (m.Msg == 0x112 && (m.WParam.ToInt64() & 0xFFF0) == 0xF060)))
        {
            MinimizeDesk();
            return;
        }

        if (m.Msg == 0x312 && m.WParam.ToInt32() == 17)
        {
            startOnConnect = false;
            if (editingRange && sensor != null)
                sensor.CancelEdit();
            if (aim != null)
                aim.Close();
            Pause();
            Restore();
            return;
        }

        base.WndProc(ref m);
    }

    void Sync()
    {
        ready = false;
        rotation.SelectedIndex = cfg.rotation;
        overlay.SelectedIndex = cfg.overlay ? 1 : cfg.customCursor && PointerIcon.HasCustom ? 2 : 0;
        sourceMode.SelectedIndex = Math.Max(0, Math.Min(2, cfg.source));
        speed.Value = cfg.speed;
        stickSpeed.Value = cfg.stickSpeed;
        smooth.Value = cfg.Steadiness;
        flipX.Checked = cfg.flipX;
        flipY.Checked = cfg.flipY;
        arrows.Checked = cfg.arrows;
        scope.arrows = cfg.arrows;
        scope.Invalidate();
        for (int i = 0; i < combos.Length; i++)
            SetChoice(i);
        ready = true;
        Labels();
    }

    void Labels()
    {
        stickText.Text = I.Tr("눈차크 감도   ") + cfg.stickSpeed + "%";
        speedText.Text = I.Tr("센서바 감도   ") + cfg.speed + "%";
        smoothText.Text = I.Tr("손떨림 보정    ") + cfg.Steadiness;
    }

    void Change()
    {
        if (!ready)
            return;
        cfg.speed = speed.Value;
        cfg.stickSpeed = stickSpeed.Value;
        cfg.Steadiness = smooth.Value;
        cfg.flipX = flipX.Checked;
        cfg.flipY = flipY.Checked;
        Labels();
        Dirty();
    }

    void Dirty()
    {
        saved = sw.ElapsedMilliseconds + 400;
    }

    bool writeFailed;
    void Save()
    {
        try
        {
            cfg.Save();
            writeFailed = false;
        }
        catch
        {
            writeFailed = true;
        }

        saved = -1;
    }

    void ResetAim()
    {
        Pause();
        cfg.cx = 512;
        cfg.cy = 384;
        cfg.w = 480;
        cfg.h = 300;
        cfg.source = 0;
        cfg.arrows = cfg.flipX = cfg.flipY = cfg.calibrated = false;
        cfg.speed = 100;
        cfg.stickSpeed = 100;
        cfg.Steadiness = 55;
        Sync();
        Dirty();
    }

    void ShowButtons(bool show)
    {
        if (show)
        {
            Pause();
            startOnConnect = false;
        }

        buttons.Visible = show;
        PaintKeys();
        page.Visible = !show;
        nav.Text = show ? I.Tr("포인터 설정") : I.Tr("키 할당");
        subtitle.Text = show ? I.Tr("키 할당") : I.Tr("포인터");
    }

    int KeysNow()
    {
        return latestKeys;
    }

    void Pause()
    {
        SetLive(false, KeysNow());
        systemArrow.Restore();
        if (!halo.IsDisposed)
            halo.Hide();
    }

    void Toggle()
    {
        if (!editingRange && !guiding && aim == null && last != null && sw.ElapsedMilliseconds - received < 400)
            SetLive(!pad.live, KeysNow());
    }

    void Center()
    {
        if (last != null && last.valid)
        {
            cfg.cx = last.x;
            cfg.cy = last.y;
            Dirty();
        }
        else
            Explain(I.Tr("리모컨으로 화면 중앙을 가리킨 채 적외선 두 점이 잡히면 다시 누르세요."));
    }

    void Calibrate()
    {
        if (aim != null)
            return;
        bool resumeAim = pad.live;
        Pause();
        aim = new Aim(cfg, KeysNow(), pad.screen);
        aim.FormClosed += (o, e) =>
        {
            if (aim.done)
            {
                cfg.source = 1;
                cfg.arrows = false;
                Sync();
                Dirty();
            }

            bool complete = aim.done;
            aim = null;
            Pause();
            if (complete && guiding)
                Go(6);
            else if (complete && last != null && cfg.configured && resumeAim)
                SetLive(true, KeysNow());
        };
        aim.Show(this);
    }

    void Explain(string s)
    {
        Pause();
        MessageBox.Show(this, s, "WiiDesk", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void HelpBox()
    {
        Explain(I.T("연결에서 빨간 SYNC 버튼으로 등록하거나 기존 연결을 확인하세요. 센서바를 화면 중앙 위나 아래에 놓고 두 점을 비춘 다음 표적 5개에서 A를 누르세요. 눈차크나 십자키로도 움직일 수 있습니다.\n\n기본 키   A 클릭 및 드래그, B 우클릭, Z 클릭, C 정밀 이동, 1 시작 및 정지, 2 모드 전환, HOME 시작 메뉴. 키 할당에서 바꿀 수 있습니다.\n\n×는 최소화합니다. 작업표시줄 아이콘을 우클릭해 종료하세요.", "Open Connection to pair with SYNC or test a paired remote. Center the bar above or below your display. Aim at both lights and press A on five targets. You can also use a Nunchuk or the D-pad.\n\nDefaults   A click and drag, B right-click, Z click, C precision, 1 start or pause, 2 switch modes, HOME Start menu. Edit these under Buttons.\n\nX minimizes. Right-click the taskbar icon to quit."));
    }

    public static string diagnostic;
    int tracked, total, buttonSeen;
    void Tick()
    {
        long now = sw.ElapsedMilliseconds;
        if (quitSignal != null && quitSignal.WaitOne(0))
        {
            ExitDesk();
            return;
        }

        if (toggleSignal != null && toggleSignal.WaitOne(0))
            Toggle();
        if (reopen != null && reopen.WaitOne(0))
            Restore();
        if (Interlocked.Exchange(ref modeChanged, 0) != 0)
        {
            Sync();
            Dirty();
        }

        if (Interlocked.Exchange(ref pinRequest, 0) != 0)
            PinWindow();
        if (Interlocked.Exchange(ref centerChanged, 0) != 0)
            Dirty();
        if (Interlocked.Exchange(ref disconnected, 0) != 0)
        {
            Pause();
            last = null;
            verified = false;
        }

        reach.Bind(cfg, pad.screen);
        Frame f;
        while (frames.TryDequeue(out f))
        {
            if (now - f.stamp > 180)
                continue;
            last = f;
            tilt.Feed(f);
            TrySwing(f);
            if (aim == null)
            {
                reach.Add(f);
                if (editingRange)
                    sensor.PreviewFrame(f);
            }

            received = f.stamp;
            fps++;
            total++;
            buttonSeen |= f.buttons;
            if (f.valid)
                tracked++;
            if (aim != null)
            {
                previous = f.buttons;
                aim.Feed(f, received);
            }
            else if (!editingRange)
                MenuFrame(f);
        }

        if (last != null && now - received > 400)
            last = null;
        bool lockOn = pad.tracking && (cfg.arrows || pad.stick || (last != null && last.valid));
        bool rotate = cfg.rotation != 0;
        int angle = (int)Math.Round(tilt.angle) * (cfg.rotation == 2 ? -1 : 1);
        scope.useCustom = cfg.customCursor && PointerIcon.HasCustom && !cfg.overlay;
        scope.previewAngle = rotate && last != null ? (int? )angle : scope.useCustom ? (int? )0 : null;
        bool customMode = cfg.customCursor && PointerIcon.HasCustom;
        systemArrow.Update(!cfg.overlay && (customMode || rotate && lockOn && pad.screen.Contains(Cursor.Position)) && last != null && pad.live && aim == null && Native.fake == null, rotate ? angle : 0, now, customMode);
        if (cfg.overlay && pad.live && aim == null && Native.fake == null)
            halo.At(bridge.Position(), !lockOn, rotate, rotate ? angle : 0, false);
        else if (halo.Visible)
            halo.Hide();
        if (saved >= 0 && now >= saved)
            Save();
        if (now - interval >= 1000)
        {
            var screens = Screen.AllScreens;
            bool changed = screens.Length != monitors.Length;
            for (int j = 0; !changed && j < screens.Length; j++)
                changed = screens[j].Bounds != monitors[j].Bounds || screens[j].DeviceName != monitors[j].DeviceName;
            if (changed)
            {
                Pause();
                if (aim != null)
                    aim.Close();
                RefreshDisplays();
                Sync();
                Dirty();
            }

            rate = (int)(fps * 1000 / (now - interval));
            fps = 0;
            interval = now;
        }

        if (now - painted < (Visible ? 50 : 250))
            return;
        painted = now;
        PaintKeys();
        if (aim != null)
            aim.Invalidate();
        bool ok = last != null, valid = ok && last.valid;
        if (diagnostic != null && now < 1200000 && now - logAt > 1000)
        {
            logAt = now;
            try
            {
                File.WriteAllText(diagnostic, string.Format("ms={0} frames={1} ir={2} buttons={3:X4} live={4} hz={5} dots={6} x={7:F1} y={8:F1} battery={9} aim={10} hotkey={11} status={12}", now, total, tracked, buttonSeen, pad.live, rate, ok ? last.n : 0, valid ? last.x : 0, valid ? last.y : 0, power, cfg.calibrated, hotkey, status) + " display=" + pad.screen + " pos=" + pad.position + " cal=" + (aim != null) + " blocked=" + pad.blocked + " rotation=" + angle + " style=" + (customMode ? "custom" : cfg.overlay ? "overlay" : "system") + " cursorError=" + systemArrow.Failed + " separate=" + cfg.overlay + " overlay=" + halo.Visible + " tracking=" + lockOn + " source=" + cfg.source + " nunchuk=" + (ok && last.chuck) + " stick=" + pad.stick + " tasks=" + taskCount + " window=" + WindowState + " dragging=" + pad.dragging + " axis=" + (ok ? last.sx + "," + last.sy : "-"));
            }
            catch
            {
            }
        }

        link.Text = ok ? "RVL-CNT-01-TR    •    " + I.T("배터리 ", "Battery ") + (power < 0 ? I.Tr("확인 중") : Math.Min(100, (int)Math.Round(power * 100 / 192.0)) + I.Tr("% (추정)")) : I.Tr(status);
        mode.Text = pad.live ? (pad.stick ? I.Tr("눈차크 사용 중") : cfg.arrows ? I.Tr("방향키 사용 중") : valid ? I.Tr("마우스 사용 중") : I.Tr("조준 대기")) : I.Tr("일시 정지");
        mode.ForeColor = pad.live ? teal : sub;
        trackingLabel.Text = !pad.live ? I.Tr("멈춤 · 시작 버튼 사용") : lockOn ? (cfg.overlay ? I.Tr("전용 커서 작동 중") : I.Tr("Windows 마우스 작동 중")) : cfg.source == 2 ? I.Tr("눈차크 연결 대기") : I.Tr("센서바 신호 대기");
        trackingLabel.ForeColor = !pad.live ? sub : lockOn ? teal : Color.FromArgb(151, 74, 0);
        if (tray.Text != "WiiDesk  ·  " + mode.Text)
            tray.Text = "WiiDesk  ·  " + mode.Text;
        toggle.Text = (pad.live ? I.Tr("정지    ") : I.Tr("시작    ")) + ToggleKey();
        toggle.Enabled = ok && !guiding && !editingRange;
        toggle.ForeColor = ok ? Color.White : Color.Black;
        toggle.BackColor = !ok ? Color.FromArgb(206, 217, 227) : pad.live ? Color.FromArgb(170, 59, 49) : teal;
        cal.Enabled = ok;
        cal.Text = cfg.calibrated ? I.Tr("다시 보정") : I.Tr("화면 보정");
        info.Text = pad.stick ? I.Tr("눈차크 스틱 이동\nZ·C 설정은 키 할당에서") : cfg.arrows ? I.Tr("십자키로 포인터 이동\n2를 누르고 스크롤 / 탐색") : !ok ? I.Tr("연결되면 자동으로 인식합니다") : (I.Tr("적외선  ") + last.n + I.Tr("점    ") + (valid ? I.Tr("추적 중") : I.Tr("조준 대기")) + "\n" + (valid ? string.Format("X   {0,4:F0}      Y   {1,4:F0}", last.x, last.y) : I.Tr("바 양쪽을 함께 비춰 주세요")));
        keys.Text = (ok && last.chuck ? I.Tr("눈차크   ") : I.Tr("버튼   ")) + (KeysNow() == 0 ? "—" : Pad.Buttons(KeysNow()));
        PaintHud(now);
        MenuTick(ok);
        reach.Bind(cfg, pad.screen);
        reach.current = last;
        scope.current = last;
        if (page.Visible)
            scope.Invalidate();
        if (sensor != null && !sensor.IsDisposed && sensor.Visible)
        {
            reach.output = pad.live && pad.tracking && !pad.stick && !cfg.arrows && valid ? (Point? )pad.position : null;
            sensor.RefreshText();
            sensor.Invalidate();
        }

        foot.Text = cfg.arrows ? I.Tr("십자키로 이동   ·   2 + 십자키로 스크롤 / 탐색   ·   2 단독은 모드 전환") : writeFailed ? I.Tr("설정 저장 실패 · 폴더 권한을 확인하세요") : pad.blocked ? I.Tr("Windows가 입력을 제한했습니다. 일반 권한 창에서 확인하세요.") : (hotkey ? I.Tr("긴급 정지   Ctrl + Alt + F8") : I.Tr("정지   ") + ToggleKey()) + "      ·      " + (cfg.calibrated ? I.Tr("화면 보정 적용됨") : I.Tr("첫 사용 시 화면 보정을 권장합니다."));
        if (systemArrow.Failed && rotate && !cfg.overlay)
            foot.Text = I.T("커서 회전 불가 · Wii 전용 커서를 사용할 수 있습니다.", "Cursor rotation unavailable. Try Wii cursor.");
        else if (!writeFailed && !pad.blocked)
        {
            if (guiding)
                foot.Text = I.T("Windows 입력 차단 중   ·   홈으로 돌아가면 마우스를 시작할 수 있습니다.", "Desktop input paused   ·   Return home to start the mouse.");
            else if (section == 0)
                foot.Text = (hotkey ? I.Tr("긴급 정지   Ctrl + Alt + F8") : I.T("긴급 정지 키 사용 불가", "Hotkey unavailable")) + "     ·     " + ActionKey(1) + I.T("  클릭     ", "  Click     ") + ActionKey(19) + I.T("  모드 전환", "  Switch mode");
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            MinimizeDesk();
            return;
        }

        if (!closing)
        {
            closing = true;
            CancelSearch();
            timer.Stop();
            stopInput = true;
            if (watchdog != null)
                watchdog.Dispose();
            Pause();
            remote.stop = true;
            if (hotkey)
                Native.UnregisterHotKey(Handle, 17);
            systemArrow.Dispose();
            hud.Dispose();
            halo.Dispose();
            tray.Visible = false;
            tray.Dispose();
            if (saved >= 0)
                Save();
            if (worker != null)
                worker.Join(850);
        }

        base.OnFormClosing(e);
    }

    [STAThread]
    static void Main(string[] args)
    {
        Native.UseDisplayPixels();
        if (args.Length > 0 && args[0] == "--cursor-watch")
        {
            PointerIcon.Guard(args);
            return;
        }

        SetCurrentProcessExplicitAppUserModelID("WiiDesk.Remote.Desktop");
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool own;
        using (var mutex = new Mutex(true, "Local\\WiiDesk_0330", out own))
        {
            reopen = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\WiiDesk_Show_0330");
            quitSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\WiiDesk_Quit_0330");
            toggleSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\WiiDesk_Toggle_0330");
            if (Array.IndexOf(args, "--exit") >= 0)
            {
                if (!own)
                    quitSignal.Set();
                return;
            }

            if (!own && Array.IndexOf(args, "--toggle") >= 0)
            {
                toggleSignal.Set();
                return;
            }

            if (!own)
            {
                reopen.Set();
                return;
            }

            if (Array.IndexOf(args, "--diagnostic") >= 0)
                diagnostic = Path.Combine(Environment.CurrentDirectory, "WiiDesk.status.txt");
            using (var app = new Desk())
            {
                Application.ThreadException += (o, e) =>
                {
                    if (diagnostic != null)
                    {
                        try
                        {
                            File.WriteAllText(diagnostic + ".error", e.Exception.GetType().Name);
                        }
                        catch
                        {
                        }
                    }

                    app.Pause();
                    app.ExitDesk();
                };
                if (Array.IndexOf(args, "--pointer") >= 0)
                    app.Shown += (o, e) => app.Go(1);
                if (Array.IndexOf(args, "--keys") >= 0)
                    app.Shown += (o, e) => app.Go(2);
                if (Array.IndexOf(args, "--paused") >= 0)
                    app.launchPaused = true;
                if (Array.IndexOf(args, "--range") >= 0)
                    app.Shown += (o, e) =>
                    {
                        app.Go(1);
                        app.OpenRange();
                    };
                if (Array.IndexOf(args, "--steady") >= 0 && app.cfg.Steadiness == 95)
                    app.smooth.Value = 155;
                if (Array.IndexOf(args, "--gestures") >= 0)
                    app.Shown += (o, e) =>
                    {
                        app.Go(2);
                        app.BeginInvoke((Action)app.ConfigureSwing);
                    };

                Application.Run(app);
            }
        }
    }
}
