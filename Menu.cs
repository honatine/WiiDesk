using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;

class Bubble : Button
{
    public int kind;
    public string detail = "";
    public Bubble()
    {
        DoubleBuffered = true;
    }

    public static GraphicsPath Round(Rectangle r, int d)
    {
        var p = new GraphicsPath();
        d = Math.Min(d, r.Height - 1);
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent.BackColor);
        bool hot = Enabled && (Focused || ClientRectangle.Contains(PointToClient(Cursor.Position)));
        bool primary = Enabled && ForeColor == Color.White;
        var r = new Rectangle(2, 2, Width - 5, Height - 7);
        using (var p = Round(r, kind > 0 ? 40 : 32))
        {
            g.TranslateTransform(0, 3);
            g.FillPath(Brushes.LightBlue, p);
            g.ResetTransform();
            using (var fill = new LinearGradientBrush(r, primary ? ControlPaint.Light(BackColor, .25f) : Color.White, primary ? BackColor : hot ? Color.FromArgb(211, 244, 255) : Color.FromArgb(240, 249, 254), 90f))
                g.FillPath(fill, p);
            using (var edge = new Pen(hot ? Color.DeepSkyBlue : primary ? BackColor : Color.FromArgb(142, 202, 231), hot ? 3 : 1))
                g.DrawPath(edge, p);
        }

        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        if (kind != 0)
        {
            g.TranslateTransform(Width / 2, Height / 2 - 26);
            DrawSymbol(g, kind);
            g.ResetTransform();
            r = new Rectangle(3, Height / 2 + 5, Width - 6, 31);
            using (var f = new Font(Font.FontFamily, 13, GraphicsUnit.Pixel))
                TextRenderer.DrawText(g, detail, f, new Rectangle(4, r.Bottom, Width - 8, 28), Color.SlateGray, flags);
        }

        TextRenderer.DrawText(g, Text, Font, r, Enabled ? ForeColor : Color.SlateGray, flags);
    }

    public static void DrawSymbol(Graphics g, int n)
    {
        using (var p = new Pen(Color.FromArgb(25, 157, 213), 2.6f))
        using (var fill = new SolidBrush(Color.FromArgb(215, 246, 255)))
        {
            p.LineJoin = LineJoin.Round;
            p.StartCap = p.EndCap = LineCap.Round;
            if (n == 1 || n == 7)
            {
                using (var path = Round(new Rectangle(-14, -26, 28, 50), 12))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(p, path);
                }

                if (n == 7)
                {
                    g.DrawRectangle(p, -9, -5, 18, 23);
                    g.FillEllipse(Brushes.Crimson, -6, -21, 12, 12);
                }
                else
                {
                    g.DrawLine(p, -6, -15, 6, -15);
                    g.DrawLine(p, 0, -21, 0, -9);
                    g.DrawEllipse(p, -5, -4, 10, 10);
                    for (int i = 0; i < 4; i++)
                        g.FillRectangle(i == 0 ? Brushes.DodgerBlue : Brushes.LightBlue, i * 5 - 9, 16, 3, 4);
                    g.DrawArc(p, 12, -21, 13, 20, -53, 106);
                    g.DrawArc(p, 14, -28, 20, 34, -55, 110);
                }
            }
            else if (n == 2)
            {
                using (var path = Round(new Rectangle(-31, -24, 62, 40), 12))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(p, path);
                }

                g.DrawLine(p, 0, 16, 0, 23);
                g.DrawLine(p, -14, 23, 14, 23);
                g.DrawEllipse(p, 0, -14, 17, 17);
                g.DrawLine(p, 8, -18, 8, 7);
                g.DrawLine(p, -4, -6, 20, -6);
            }
            else if (n == 3 || n == 6)
            {
                g.FillRectangle(fill, -9, -24, 18, 48);
                g.FillRectangle(fill, -24, -9, 48, 18);
                for (int i = 0; i < 4; i++)
                {
                    g.DrawLines(p, new[] { new Point(-9, -9), new Point(-9, -24), new Point(9, -24), new Point(9, -9) });
                    g.RotateTransform(90);
                }

                g.FillEllipse(Brushes.DeepSkyBlue, -4, -4, 8, 8);
                if (n == 3)
                {
                    g.TranslateTransform(-10, 0);
                    g.DrawEllipse(p, 40, -16, 12, 12);
                    g.DrawEllipse(p, 40, 5, 12, 12);
                }
            }
            else if (n == 4)
            {
                for (int i = 0; i < 3; i++)
                {
                    int y = 17 * i - 17, x = i == 1 ? 9 : -13 + i * 4;
                    g.DrawLine(p, -26, y, 26, y);
                    g.FillEllipse(Brushes.White, x - 6, y - 6, 12, 12);
                    g.DrawEllipse(p, x - 6, y - 6, 12, 12);
                }
            }
            else
            {
                using (var path = Round(new Rectangle(-16, -25, 32, 50), 32))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(p, path);
                }

                g.DrawEllipse(p, -10, -19, 20, 20);
                g.DrawEllipse(p, -5, -14, 10, 10);
                g.DrawLine(p, -4, 12, 4, 12);
            }
        }
    }
}

class SyncPic : Control
{
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TranslateTransform(Width / 2, Height / 2);
        e.Graphics.ScaleTransform(2.5f, 2.5f);
        Bubble.DrawSymbol(e.Graphics, 7);
    }
}

partial class Desk
{
    static string T(string k, string e)
    {
        return I.T(k, e);
    }

    Panel surface;
    Button lang, home, primary, ir, stickButton;
    int section = -1, previous;
    volatile bool guiding;
    bool verified;
    Label note, liveText;
    ComboBox adapters, devices;
    List<Pair.Radio> radios = new List<Pair.Radio>();
    List<Pair.Device> found = new List<Pair.Device>();
    CancellationTokenSource pending;
    Dictionary<Control, string> originals = new Dictionary<Control, string>();
    void Remember(Control c)
    {
        if (c is Button || c is CheckBox || c is Label)
            originals[c] = c.Text;
        foreach (Control child in c.Controls)
            Remember(child);
    }

    void InitMenu()
    {
        Remember(this);
        surface = Put(this, new Panel { BackColor = Color.White }, 44, 141, 572, 390);
        home = B(this, "", 484, 94, 132, 40, () => Go(0));
        lang.Text = I.en ? "한국어" : "English";
        Dirty();
        Go(cfg.configured ? 0 : 3);
        if (cfg.english)
            SwitchLanguage();
    }

    string ActionKey(int action)
    {
        int i = Array.IndexOf(cfg.actions, action);
        return i < 0 ? "–" : Pad.labels[i];
    }

    void SwitchLanguage()
    {
        lock (inputGate)
        {
            cfg.english = I.en = !I.en;
        }

        lang.Text = I.en ? "한국어" : "English";
        foreach (var item in originals)
            if (item.Value.Length > 0)
                item.Key.Text = I.Tr(item.Value);
        ready = false;
        foreach (var c in combos)
        {
            c.Items.Clear();
            c.Items.AddRange(Pad.names);
        }

        RotationNames();
        sourceMode.Items.Clear();
        foreach (var label in new[]
        {
            "자동 · 조준 / 스틱",
            "센서바 조준 고정",
            "눈차크 스틱 고정"
        }

        )
            sourceMode.Items.Add(I.Tr(label));
        RefreshDisplays();
        Sync();
        Dirty();
        int j = 0;
        foreach (var s in new[]
        {
            "WiiDesk 열기",
            "마우스 시작 / 정지",
            "완전 종료"
        }

        )
            tray.ContextMenuStrip.Items[j++].Text = I.Tr(s);
        if (worker != null)
            PublishTasks();
        Text = "WiiDesk 2.0" + (TopMost ? I.Tr("   ·   맨 앞 고정") : "");
        if (section == 3)
        {
            ApplyPairText();
            if (pending == null)
            {
                int index = devices.SelectedIndex;
                for (int i = 0; i < devices.Items.Count; i++)
                {
                    var d = found[i];
                    devices.Items[i] = d.name + "   ·   …" + d.addr.ToString("X12").Substring(8) + (d.auth != 0 ? T("   등록됨", "   Paired") : "");
                }

                devices.SelectedIndex = index;
                note.Text = radios.Count == 0 ? T("블루투스를 켜고 다시 검색하세요.", "Turn on Bluetooth and scan again.") : T("리모컨을 선택하거나 검색하세요.", "Select a remote or scan.");
            }
            else
                note.Text = T("처리 중…", "Working…");
        }
        else
        {
            bool keep = verified;
            Go(section);
            verified = keep;
        }
    }

    Bubble Tile(int kind, string name, string desc, int x, int y, int w, int h, Action fn)
    {
        var b = (Bubble)B(surface, name, x, y, w, h, fn);
        b.kind = kind;
        b.Font = Face(18, true);
        b.detail = desc;
        return b;
    }

    string Source()
    {
        return cfg.arrows ? T("십자키", "D-pad") : cfg.source == 2 || pad.stick ? T("눈차크", "Nunchuk") : cfg.source == 1 ? T("센서바", "Sensor bar") : T("자동", "Auto");
    }

    void Go(int to)
    {
        if (aim != null)
            return;
        if (section != to)
            CancelSearch();
        if (section == 4 && to != 4 && !verified && remote.target != cfg.target)
        {
            remote.target = cfg.target;
            remote.restart = true;
            last = null;
        }

        bool guard = to >= 3;
        lock (inputGate)
        {
            if (guard || guiding || to == 2)
            {
                startOnConnect = false;
                Pause();
            }

            guiding = guard;
            previous = KeysNow();
        }

        if (homeStatus != null)
        {
            homeStatus.Dispose();
            homeStatus = null;
        }

        section = to;
        SuspendLayout();
        surface.SuspendLayout();
        while (surface.Controls.Count > 0)
            surface.Controls[0].Dispose();
        primary = ir = stickButton = null;
        liveText = note = null;
        surface.BackColor = to == 0 ? paper : Color.White;
        surface.Visible = to != 1 && to != 2;
        ShowButtons(to == 2);
        page.Visible = to == 1;
        swingConfig.Visible = to == 2;
        nav.Visible = false;
        home.Visible = to != 0;
        home.Text = T("‹   홈", "‹   Home");
        sourceMode.Visible = overlay.Visible = rotation.Visible = to == 1 || to == 2;
        trackingLabel.Visible = false;
        display.Visible = to == 1 || to == 5;
        subtitle.Width = display.Visible ? 126 : to == 2 ? 205 : 420;
        subtitle.Text = new[]
        {
            T("채널", "Channels"),
            T("포인터", "Pointer"),
            T("키 할당", "Buttons"),
            T("연결   ·   1 / 4", "Connection   ·   1 / 4"),
            T("입력 확인   ·   2 / 4", "Input test   ·   2 / 4"),
            T("조작  3/4", "Mode  3/4"),
            T("연습   ·   4 / 4", "Practice   ·   4 / 4"),
            T("설정", "Settings")
        }[to];
        if (to == 0)
        {
            Tile(1, T("연결", "Connection"), T("블루투스 등록과 입력 확인", "Bluetooth pairing and test"), 0, 0, 280, 184, () => Go(3));
            Tile(2, T("포인터", "Pointer"), T("화면 보정과 이동 감도", "Display, calibration and speed"), 292, 0, 280, 184, () => Go(1));
            Tile(3, T("키 할당", "Buttons"), T("클릭, 스크롤, 키보드 단축키", "Clicks, scrolling and shortcuts"), 0, 196, 280, 184, () => Go(2));
            Tile(4, T("설정", "Settings"), T("시작 옵션, 백업과 진단", "Startup, backup and diagnostics"), 292, 196, 280, 184, () => Go(7));
            liveText = L(this, "", 204, 93, 412, 40, 14, true);
            liveText.TextAlign = ContentAlignment.MiddleRight;
            liveText.ForeColor = teal;
            homeStatus = liveText;
        }
        else if (to == 3)
            PairPage();
        else if (to == 4)
        {
            verified = false;
            L(surface, T("1번 불빛을 확인하고 A를 눌러 주세요", "Check LED 1 and press A"), 25, 26, 530, 52, 22, true);
            L(surface, T("테스트 중에는 Windows로 클릭을 보내지 않습니다.", "Clicks stay inside WiiDesk during this test."), 25, 79, 530, 42);
            liveText = L(surface, "", 25, 130, 520, 96, 16, true);
            B(surface, T("‹   연결", "‹   Connection"), 24, 303, 150, 54, () => Go(3));
            B(surface, T("다시 열기", "Retry input"), 182, 303, 160, 54, () =>
            {
                remote.restart = true;
                last = null;
                verified = false;
            });
            primary = B(surface, T("조작 선택   ›", "Controls   ›"), 350, 303, 194, 54, () => Go(5), true);
            primary.Enabled = false;
        }
        else if (to == 5)
        {
            L(surface, T("위에서 화면을 고르고 조작 방식을 선택하세요", "Choose a display above, then a control"), 18, 12, 540, 50, 19, true);
            ir = Tile(2, T("센서바", "Sensor bar"), T("표적 5점 보정", "5 targets"), 12, 80, 177, 172, Calibrate);
            stickButton = Tile(5, T("눈차크", "Nunchuk"), T("스틱을 놓으세요", "Release stick"), 197, 80, 177, 172, () => Choose(2));
            Tile(6, T("십자키", "D-pad"), T("추가 장치 없이", "No accessory"), 382, 80, 177, 172, () => Choose(3));
            liveText = L(surface, "", 24, 270, 530, 95);
            ir.Enabled = stickButton.Enabled = false;
            minX = minY = 255;
            maxX = maxY = neutral = 0;
        }
        else if (to == 6)
        {
            practice = new Practice();
            Put(surface, practice, 22, 68, 528, 173);
            L(surface, T("A 클릭 및 드래그   ·   ↑ ↓ 스크롤   ·   연습 전용", "Practice only   ·   A click and drag   ·   ↑ ↓ scroll"), 20, 10, 540, 45, 16, true);
            liveText = L(surface, "", 24, 242, 530, 46);
            B(surface, T("‹   조작 선택", "‹   Controls"), 20, 306, 155, 54, () => Go(5));
            B(surface, T("일시 정지로 완료", "Finish paused"), 180, 306, 180, 54, () => Finish(false));
            primary = B(surface, T("마우스 시작", "Start mouse"), 365, 306, 185, 54, () => Finish(true), true);
        }
        else if (to == 7)
            Preferences();
        if (to != 0 && homeStatus != null)
        {
            homeStatus.Dispose();
            homeStatus = null;
        }

        surface.ResumeLayout();
        ResumeLayout();
        painted = -1000;
    }

    Label homeStatus;
    void Choose(int source)
    {
        cfg.arrows = source == 3;
        cfg.source = cfg.arrows ? 0 : source;
        Sync();
        Dirty();
        Go(6);
    }

    void Finish(bool run)
    {
        cfg.configured = true;
        Dirty();
        Go(0);
        if (run && last != null)
            SetLive(true, KeysNow());
    }

    Button search, systemBt, reuse;
    Label prompt;
    void PairPage()
    {
        Put(surface, new SyncPic(), 12, 9, 105, 143);
        prompt = L(surface, "", 128, 12, 424, 116, 15, true);
        adapters = Put(surface, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 128, 143, 414, 34);
        devices = Put(surface, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 128, 184, 414, 34);
        L(surface, "Bluetooth", 26, 143, 100, 29, 14, true);
        L(surface, "Remote", 26, 184, 100, 29, 14, true);
        note = L(surface, "", 25, 216, 526, 57, 14);
        search = B(surface, "", 21, 277, 168, 49, () =>
        {
            if (pending == null)
                Discover(true);
            else
                CancelSearch();
        });
        primary = B(surface, "", 197, 277, 162, 49, ConnectSelected, true);
        reuse = B(surface, "", 367, 277, 184, 49, () => Go(4));
        systemBt = B(surface, "", 21, 331, 530, 44, () =>
        {
            try
            {
                Process.Start("ms-settings:bluetooth");
            }
            catch
            {
                Explain(T("Windows 설정에서 Bluetooth를 켜세요.", "Enable Bluetooth in Windows Settings."));
            }
        });
        adapters.SelectedIndexChanged += (o, e) =>
        {
            if (pending == null && adapters.SelectedIndex >= 0)
                Discover(false);
        };
        devices.SelectedIndexChanged += (o, e) =>
        {
            if (devices.SelectedIndex >= 0)
            {
                var d = found[devices.SelectedIndex];
                if (d.name != "Nintendo RVL-CNT-01-TR")
                    note.Text = T("미지원 모델입니다. TR 버전이 필요합니다.", "Unsupported model. Use RVL-CNT-01-TR.");
            }
        };
        ApplyPairText();
        Discover(false);
    }

    void ApplyPairText()
    {
        prompt.Text = T("처음 등록할 때는 뒷면의 빨간 SYNC를 누르세요.\n불빛이 깜빡이면 검색 후 리모컨을 선택하세요.\nWindows PIN 창은 닫으세요. 기존 등록은 유지됩니다.", "For a new remote, press the red SYNC on the back.\nWhile the lights blink, scan and choose your remote.\nClose the Windows PIN prompt. Paired devices stay paired.");
        search.Text = pending == null ? T("리모컨 검색", "Scan") : T("취소", "Cancel");
        primary.Text = T("선택한 기기 연결", "Connect");
        reuse.Text = T("현재 입력 확인", "Test current input");
        systemBt.Text = T("Windows 블루투스 설정 열기", "Open Windows Bluetooth settings");
        subtitle.Text = T("연결   ·   1 / 4", "Connection   ·   1 / 4");
    }

    void CancelSearch()
    {
        var old = pending;
        pending = null;
        if (old != null)
        {
            old.Cancel();
            if (section == 3 && !closing)
            {
                ApplyPairText();
                note.Text = T("취소 요청됨. 진행 중인 Windows 작업은 완료될 수 있습니다.", "Cancelled. An active Windows operation may still complete.");
            }
        }
    }

    async void Discover(bool scan)
    {
        if (pending != null)
            return;
        var c = pending = new CancellationTokenSource();
        var token = c.Token;
        int index = adapters.SelectedIndex;
        ulong selected = index < 0 ? 0 : radios[index].address;
        devices.Items.Clear();
        ApplyPairText();
        note.Text = scan ? T("검색 중… 빨간 SYNC를 누르세요.", "Scanning… Press the red SYNC button.") : T("기존 등록 확인 중…", "Checking paired devices…");
        try
        {
            var list = await Task.Run(() => Pair.Radios());
            if (token.IsCancellationRequested)
                return;
            radios = list;
            adapters.Items.Clear();
            foreach (var item in list)
                adapters.Items.Add((adapters.Items.Count + 1) + "   " + item.name);
            if (list.Count == 0)
            {
                note.Text = T("블루투스를 켜고 다시 검색하세요.", "Turn on Bluetooth and scan again.");
                return;
            }

            adapters.SelectedIndex = Math.Max(0, radios.FindIndex(a => a.address == selected));
            selected = radios[adapters.SelectedIndex].address;
            var result = await Task.Run(() =>
            {
                var elapsed = Stopwatch.StartNew();
                List<Pair.Device> items;
                do
                {
                    token.ThrowIfCancellationRequested();
                    items = Pair.Find(selected, scan, token);
                }
                while (scan && elapsed.ElapsedMilliseconds < 15500 && !items.Exists(d => d.auth == 0));
                return items;
            });
            if (token.IsCancellationRequested)
                return;
            found = result;
            foreach (var item in found)
                devices.Items.Add(item.name + "   ·   …" + item.addr.ToString("X12").Substring(8) + (item.auth != 0 ? T("   등록됨", "   Paired") : ""));
            note.Text = found.Count == 0 ? T("검색 결과가 없습니다. SYNC를 누르고 다시 검색하세요.", "No remote found. Press SYNC and scan again.") : T("연결할 리모컨을 선택하세요. 이미 연결했다면 현재 입력을 확인하세요.", "Choose a remote or test the current connection.");
            if (found.Count == 1)
                devices.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
                Failure(ex);
        }
        finally
        {
            if (c == pending)
            {
                pending = null;
                ApplyPairText();
            }

            c.Dispose();
        }
    }

    void Failure(Exception ex)
    {
        var error = ex as System.ComponentModel.Win32Exception;
        int n = error == null ? 0 : error.NativeErrorCode;
        note.Text = (n == 170 || n == 1238 ? T("Windows 장치 추가 창을 닫고 다시 검색하세요.", "Close Add device in Windows and retry.") : T("블루투스를 확인하고 SYNC를 누른 뒤 다시 시도하세요.", "Check Bluetooth, press SYNC and retry.")) + "  (" + n + ")";
    }

    async void ConnectSelected()
    {
        if (pending != null || devices.SelectedIndex < 0 || adapters.SelectedIndex < 0)
            return;
        var d = found[devices.SelectedIndex];
        var a = radios[adapters.SelectedIndex];
        if (d.name != "Nintendo RVL-CNT-01-TR")
            return;
        var c = pending = new CancellationTokenSource();
        var token = c.Token;
        note.Text = T("인증과 HID 입력 서비스 확인 중…", "Checking authentication and HID service…");
        ApplyPairText();
        try
        {
            await Task.Run(() => Pair.Connect(a.address, d, token));
            if (token.IsCancellationRequested)
                return;
            lock (inputGate)
            {
                remote.target = d.addr.ToString("X12");
                remote.restart = true;
                last = null;
                Frame f;
                while (frames.TryDequeue(out f))
                {
                }
            }

            Go(4);
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
                Failure(ex);
        }
        finally
        {
            if (c == pending)
            {
                pending = null;
                ApplyPairText();
            }

            c.Dispose();
        }
    }

    int neutral, minX, minY, maxX, maxY;
    Practice practice;
    void MenuFrame(Frame f)
    {
        int edge = f.buttons & ~previous;
        previous = f.buttons;
        if (section == 4 && !remote.restart && (edge & 8) != 0 && !verified)
        {
            verified = true;
            cfg.target = remote.target;
            Dirty();
            primary.Focus();
            return;
        }

        if (section == 5)
        {
            if (f.chuck && Math.Abs(f.sx - 128) <= 16 && Math.Abs(f.sy - 128) <= 16)
            {
                minX = Math.Min(f.sx, minX);
                maxX = Math.Max(f.sx, maxX);
                minY = Math.Min(f.sy, minY);
                maxY = Math.Max(f.sy, maxY);
                neutral++;
            }
            else if (neutral < 25)
            {
                neutral = 0;
                minX = minY = 255;
                maxX = maxY = 0;
            }
        }

        if (section == 6)
        {
            practice.Feed(f, edge, cfg);
            if ((edge & 2) != 0 && cfg.actions[8] == 17 && ContainsFocus)
                Finish(true);
            return;
        }

        if (pad.live || !ContainsFocus || capturing || section == 2)
            return;
        if ((edge & 4) != 0 && section != 0)
        {
            Go(0);
            return;
        }

        if (!surface.Visible)
            return;
        if ((edge & 0xf00) != 0)
        {
            if (section == 0)
            {
                int i = surface.Controls.IndexOf(ActiveControl);
                surface.Controls[i < 0 ? 0 : (i ^ ((edge & 0xc00) != 0 ? 2 : 1))].Focus();
            }
            else
                surface.SelectNextControl(ActiveControl, (edge & 0x600) != 0, true, true, true);
        }

        if ((edge & 8) != 0 && ActiveControl is Bubble && ActiveControl.Parent == surface)
            ((Bubble)ActiveControl).PerformClick();
    }

    void MenuTick(bool ok)
    {
        if (power >= 0 && power < 37)
            link.Text += T("   ·   배터리 부족", "   ·   Low battery");
        if (section == 0)
            liveText.Text = Source() + "   ·   " + (!ok ? T("리모컨 대기", "Waiting for remote") : pad.live ? trackingLabel.Text : T("미리보기만 작동 중", "Preview only"));
        if (section == 3)
        {
            search.Enabled = true;
            adapters.Enabled = devices.Enabled = pending == null;
            reuse.Enabled = ok && pending == null;
            primary.Enabled = pending == null && devices.SelectedIndex >= 0 && found[devices.SelectedIndex].name == "Nintendo RVL-CNT-01-TR";
        }
        else if (section == 4)
        {
            if (!ok || remote.restart)
                verified = false;
            primary.Enabled = ok && verified;
            liveText.Text = !ok ? T("입력 대기 중입니다. A로 깨우거나 다른 리모컨 앱을 닫으세요.", "Waiting for reports. Press A to wake or close other remote apps.") : verified ? T("✓  A 입력 확인 완료", "✓  A received") : T("신호 수신 중   ·   A를 한 번 누르세요", "Receiving reports   ·   Press A once");
        }
        else if (section == 5)
        {
            ir.Enabled = ok && last.valid;
            stickButton.Enabled = ok && last.chuck && neutral >= 25;
            liveText.Text = (ir.Enabled ? T("센서바 준비 완료", "Sensor bar ready") : ok && last.n == 1 ? T("한 점만 보입니다. 뒤로 물러나세요.", "One light. Step back.") : T("센서바 전원과 방향을 확인하세요.", "Check sensor bar power and aim.")) + "\n" + (stickButton.Enabled ? T("스틱 중심 흔들림   ", "Stick variation   ") + Math.Max(maxX - minX, maxY - minY) : T("눈차크를 연결하고 스틱을 놓으세요.", "Plug in a Nunchuk and release the stick."));
        }
        else if (section == 6)
        {
            primary.Enabled = ok;
            liveText.Text = practice.Summary();
        }
        else if (section == 7)
            liveText.Text = Report();
    }

    string Report()
    {
        return "WiiDesk 2.0 beta   ·   TR   ·   " + rate + " Hz   ·   IR " + (last == null ? "–" : last.n.ToString()) + "   ·   Nunchuk " + (last != null && last.chuck ? "✓" : "–") + "\n" + Source() + "   ·   " + pad.screen.Width + " × " + pad.screen.Height + "   ·   " + (last != null ? "HID OK" : "HID –") + "   ·   Ctrl + Alt + F8 " + (hotkey ? "✓" : "–");
    }

    void Preferences()
    {
        var start = Put(surface, new CheckBox { Text = T("앱 실행 시 리모컨이 연결되면 마우스 자동 시작", "Start mouse on launch when connected"), Checked = cfg.autoStart }, 24, 13, 510, 41);
        start.CheckedChanged += (o, e) =>
        {
            cfg.autoStart = start.Checked;
            Dirty();
        };
        var dz = L(surface, "", 24, 63, 225, 38, 15, true);
        var range = Put(surface, new TrackBar { Minimum = 4, Maximum = 45, Value = cfg.dead, TickStyle = TickStyle.None }, 241, 69, 300, 42);
        Action update = () => dz.Text = T("스틱 데드존    ", "Stick dead zone    ") + cfg.dead;
        update();
        range.ValueChanged += (o, e) =>
        {
            cfg.dead = range.Value;
            update();
            Dirty();
        };
        L(surface, T("스틱을 놓아도 커서가 흐르면 올리고, 반응이 늦으면 낮추세요.", "Raise to prevent drift. Lower for a quicker response."), 25, 96, 523, 24, 13);
        B(surface, T("설정 내보내기", "Export settings"), 20, 124, 256, 52, () => Transfer(false));
        B(surface, T("설정 가져오기", "Import settings"), 288, 124, 256, 52, () => Transfer(true));
        L(surface, T("진단 미리보기", "Diagnostic preview"), 25, 191, 503, 38, 16, true);
        liveText = L(surface, "", 25, 230, 521, 62);
        B(surface, T("진단 복사", "Copy diagnostics"), 20, 309, 256, 51, () =>
        {
            try
            {
                Clipboard.SetText(liveText.Text);
            }
            catch
            {
                Explain(T("다시 시도하세요.", "Try again."));
            }
        });
        B(surface, T("완전 종료", "Quit WiiDesk"), 288, 309, 256, 51, ExitDesk);
    }

    void Transfer(bool import)
    {
        using (FileDialog dlg = import ? (FileDialog)new OpenFileDialog() : new SaveFileDialog())
        {
            dlg.Filter = "WiiDesk XML|*.xml";
            dlg.FileName = "WiiDesk-backup.xml";
            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                if (import)
                {
                    var next = Settings.Read(dlg.FileName);
                    if (MessageBox.Show(this, T("현재 설정을 교체할까요?", "Replace current settings?"), "WiiDesk", MessageBoxButtons.YesNo) != DialogResult.Yes)
                        return;
                    next.target = cfg.target;
                    next.configured = cfg.configured;
                    lock (inputGate)
                    {
                        cfg = pad.cfg = next;
                    }

                    undoMap = null;
                    RefreshDisplays();
                    Sync();
                    Dirty();
                    if (cfg.english != I.en)
                        SwitchLanguage();
                    else
                        Go(7);
                }
                else
                {
                    Save();
                    if (writeFailed)
                        throw new IOException();
                    var copy = Settings.Read(Settings.FileName);
                    copy.target = "";
                    using (var f = File.Create(dlg.FileName))
                        new System.Xml.Serialization.XmlSerializer(typeof(Settings)).Serialize(f, copy);
                }
            }
            catch
            {
                Explain(T("파일 또는 권한을 확인하세요.", "Check the settings file and permissions."));
            }
        }
    }
}

class Practice : Control
{
    double x = 264, y = 85;
    int clicks, scroll;
    double startX, startY;
    bool dragged;
    public Practice()
    {
        DoubleBuffered = true;
        BackColor = Color.AliceBlue;
    }

    public void Feed(Frame f, int edge, Settings cfg)
    {
        if (cfg.arrows)
        {
            x += ((f.buttons & 512) != 0 ? 2 : 0) - ((f.buttons & 256) != 0 ? 2 : 0);
            y += ((f.buttons & 1024) != 0 ? 2 : 0) - ((f.buttons & 2048) != 0 ? 2 : 0);
        }
        else if (cfg.source == 2 && f.chuck)
        {
            if (Math.Abs(f.sx - 128) > cfg.dead)
                x += (f.sx - 128) * .05;
            if (Math.Abs(f.sy - 128) > cfg.dead)
                y -= (f.sy - 128) * .05;
        }
        else if (cfg.source == 1 && f.valid)
        {
            var p = cfg.Map(f.x, f.y);
            x = p.X * Width;
            y = p.Y * Height;
        }

        x = Math.Max(10, Math.Min(Width - 10, x));
        y = Math.Max(10, Math.Min(Height - 10, y));
        if ((edge & 8) != 0)
        {
            clicks++;
            startX = x;
            startY = y;
        }

        if ((f.buttons & 8) != 0 && Math.Abs(x - startX) + Math.Abs(y - startY) > 24)
            dragged = true;
        if ((edge & 0xc00) != 0)
            scroll++;
        Invalidate();
    }

    public string Summary()
    {
        return I.T("클릭   ", "Clicks   ") + clicks + I.T("      드래그   ", "      Drag   ") + (dragged ? "✓" : "–") + I.T("      스크롤   ", "      Scroll   ") + scroll;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < Width; i += 20)
            for (int j = scroll * 5 % 20; j < Height; j += 20)
                g.FillEllipse(Brushes.LightBlue, i, j, 3, 3);
        g.FillEllipse(Brushes.DodgerBlue, (int)x - 10, (int)y - 10, 20, 20);
    }
}
