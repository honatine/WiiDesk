using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class GestureRule
{
    public string path;
    public int action;
    public GestureRule()
    {
    }

    public GestureRule(string p, int a)
    {
        path = p;
        action = a;
    }

    public static GestureRule[] Defaults()
    {
        return new[]
        {
            new GestureRule("0101", 12),
            new GestureRule("1010", 12),
            new GestureRule("23", Desktop)
        };
    }

    public const int Desktop = 101;
    public static readonly int[] Codes =
    {
        0,
        Desktop,
        12,
        6,
        7,
        8,
        9,
        4,
        5,
        11,
        13,
        14,
        15
    };
    public static bool Valid(string path)
    {
        return !string.IsNullOrEmpty(path) && path.Length <= 6 && Array.TrueForAll(path.ToCharArray(), d => d >= '0' && d <= '3');
    }

    public static void Validate(Settings c)
    {
        if (c.combos == null)
            c.combos = Defaults();
        var paths = new HashSet<string>();
        foreach (var rule in c.combos)
            if (rule == null || !Valid(rule.path) || rule.path.Length < 2 || !paths.Add(rule.path) || !(Array.IndexOf(Codes, rule.action) >= 0 || Shortcut.Valid(rule.action)))
                throw new System.IO.InvalidDataException();
    }

    public static int Lookup(Settings c, string path)
    {
        if (!Valid(path))
            return 0;
        if (path.Length == 1)
            return c.swings[path[0] - '0'];
        foreach (var r in c.combos)
            if (r.path == path)
                return r.action;
        return 0;
    }

    public static void Set(Settings c, string path, int code)
    {
        if (!Valid(path) || !(Array.IndexOf(Codes, code) >= 0 || Shortcut.Valid(code)))
            return;
        if (path.Length == 1)
        {
            c.swings[path[0] - '0'] = code;
            return;
        }

        var list = new List<GestureRule>(c.combos);
        int i = list.FindIndex(r => r.path == path);
        if (code == 0)
        {
            if (i >= 0)
                list.RemoveAt(i);
        }
        else if (i < 0)
            list.Add(new GestureRule(path, code));
        else
            list[i] = new GestureRule(path, code);
        c.combos = list.ToArray();
    }

    public static string Arrows(string path)
    {
        if (string.IsNullOrEmpty(path))
            return "—";
        return string.Join(" ", Array.ConvertAll(path.ToCharArray(), x => "←→↑↓"[x - '0'].ToString()));
    }

    public static string Name(int code)
    {
        return code == Desktop ? I.T("바탕 화면 보기", "Show desktop") : Shortcut.Name(code);
    }

    internal static Native.Input[] DesktopKeys()
    {
        var keys = Shortcut.Sequence(Shortcut.Encode(Keys.Control | Keys.D));
        keys[0].value.x = keys[3].value.x = 91;
        keys[0].value.y = 1;
        keys[3].value.y = 3;
        return keys;
    }

    public static bool ShowDesktop()
    {
        if (Native.fake != null)
        {
            Native.fake(0, Desktop);
            return true;
        }

        var keys = DesktopKeys();
        return Native.SendInput(4, keys, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.Input))) == 4;
    }
}

// The optical detector follows each stroke to its furthest point so that
// reversing direction does not require crossing the original starting point.
class Swing
{
    public bool held, cancelled;
    public string path = "";
    bool optical, rest;
    long start, last, lastGood, quiet, stroke;
    double x, y, prevX, prevY;
    int candidate, count, dir;
    public void Begin(Frame f, long now)
    {
        held = true;
        cancelled = false;
        path = "";
        optical = f.valid;
        x = prevX = optical ? f.x : f.ax;
        y = prevY = optical ? f.y : f.az;
        start = last = lastGood = quiet = now;
        stroke = now - 300;
        candidate = dir = -1;
        count = 0;
        rest = true;
    }

    public void End()
    {
        held = false;
    }

    public void Cancel()
    {
        cancelled = true;
    }

    public bool Expired(long now)
    {
        return now - last > 160 || now - start > 6000;
    }

    public string Finish(long now)
    {
        if (Expired(now))
            Cancel();
        End();
        return cancelled ? "" : path;
    }

    public void Read(Frame f, long now)
    {
        if (!held || cancelled)
            return;
        if (Expired(now))
        {
            Cancel();
            return;
        }

        last = now;
        if (optical && !f.valid)
        {
            if (now - lastGood > 200)
                Cancel();
            candidate = -1;
            return;
        }

        lastGood = now;
        double px = optical ? f.x : f.ax, py = optical ? f.y : f.az;
        if (optical)
        {
            if (Math.Abs(prevX - px) + Math.Abs(prevY - py) > 6)
                quiet = now;
            prevX = px;
            prevY = py;
            bool forward = dir == 0 && px < x || dir == 1 && px > x || dir == 2 && py < y || dir == 3 && py > y;
            if (dir >= 0 && forward)
            {
                if (dir < 2)
                    x = px;
                else
                    y = py;
            }

            if (now - quiet > 190)
            {
                dir = -1;
                x = px;
                y = py;
                quiet = now;
            }
        }
        else if (!rest)
        {
            if (Math.Abs(px - x) < 8 && Math.Abs(py - y) < 8)
            {
                if (now - quiet >= 65 && now - stroke >= 145)
                    rest = true;
            }
            else
                quiet = now;
            return;
        }

        double dx = px - x, dy = optical ? py - y : y - py;
        double a = Math.Abs(dx), b = Math.Abs(dy);
        if (Math.Max(a, b) < (optical ? 66 : 14) || Math.Max(a, b) < Math.Min(a, b) * 1.28)
        {
            candidate = -1;
            count = 0;
            return;
        }

        int side = a > b ? (dx < 0 ? 0 : 1) : (dy < 0 ? 2 : 3);
        if (side == dir && optical)
            return;
        if (side != candidate)
        {
            candidate = side;
            count = 1;
            return;
        }

        if (++count < 2 || now - start < 20 || now - stroke < (optical ? 65 : 145))
            return;
        if (path.Length >= 6)
        {
            Cancel();
            return;
        }

        path += (char)('0' + side);
        stroke = quiet = now;
        candidate = -1;
        dir = side;
        if (optical)
        {
            x = px;
            y = py;
        }
        else
            rest = false;
    }
}

class GestureState
{
    public string path;
    public bool held, cancelled, testing;
    public int code;
    public long stamp;
    public GestureState(Swing s, int result, long time, bool preview = false)
    {
        path = s.path;
        held = s.held;
        cancelled = s.cancelled;
        testing = preview;
        code = result;
        stamp = time;
    }

    public string Caption()
    {
        if (cancelled)
            return I.T("취소됨", "Cancelled");
        string label = code == 0 ? I.T("일치하는 조합 없음", "No matching gesture") : GestureRule.Name(code);
        if (held)
            return path.Length == 0 ? I.T("동작을 입력하세요", "Make a gesture") : code == 0 ? I.T("다음 동작 대기", "Listening…") : I.T("놓으면 실행   ·   ", "Release for   ·   ") + label;
        return path.Length == 0 ? I.T("동작 없음", "No motion") : label;
    }
}

partial class Pad
{
    readonly Swing swing = new Swing();
    public volatile GestureState feedback;
    bool HandleSwing(Frame f, int edge, long now)
    {
        int k = Array.IndexOf(cfg.actions, 20);
        if (k < 0)
            return false;
        int mask = masks[k], b = f.buttons;
        if ((edge & mask) != 0)
        {
            if (dragging)
            {
                ignore |= mask;
                return false;
            }

            swing.Begin(f, now);
            feedback = new GestureState(swing, 0, now);
        }

        if (!swing.held)
            return false;
        seen = now;
        if ((b & ~mask) != 0 || ((mask & 0x6000) != 0 && !f.chuck))
            swing.Cancel();
        if ((b & mask) == 0)
        {
            int action = GestureRule.Lookup(cfg, swing.Finish(now));
            ignore |= b;
            good = 0;
            tracking = false;
            if (action == GestureRule.Desktop)
            {
                if (!GestureRule.ShowDesktop())
                    blocked = true;
            }
            else if (Shortcut.Valid(action))
            {
                if (!Shortcut.Send(action))
                    blocked = true;
            }
            else if (action != 0)
                Tap(action);
            feedback = new GestureState(swing, action, now);
            return true;
        }

        string old = swing.path;
        bool cancelled = swing.cancelled;
        swing.Read(f, now);
        if (old != swing.path || cancelled != swing.cancelled)
            feedback = new GestureState(swing, GestureRule.Lookup(cfg, swing.path), now);
        return true;
    }
}

sealed class GestureHud : Form
{
    GestureState state;
    Font title = new Font("맑은 고딕", 15, FontStyle.Bold, GraphicsUnit.Pixel);
    public GestureHud()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(404, 104);
        DoubleBuffered = true;
        BackColor = TransparencyKey = Color.Magenta;
        using (var p = Bubble.Round(new Rectangle(0, 0, 404, 104), 38))
            Region = new Region(p);
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x080800A0;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x84)
        {
            m.Result = (IntPtr)(-1);
            return;
        }

        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            title.Dispose();
        base.Dispose(disposing);
    }

    public void UpdateState(GestureState next, Rectangle area, bool show)
    {
        if (next == null)
        {
            if (Visible)
                Hide();
            state = null;
            return;
        }

        if (state != next)
        {
            state = next;
            Invalidate();
        }

        Point p = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - 32);
        if (Location != p)
            Location = p;
        if (show && !Visible)
            Show();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(16, 42, 66));
        if (state == null)
            return;
        var accent = state.cancelled || (!state.held && state.code == 0) ? Color.Orange : state.held ? Color.DeepSkyBlue : Color.Turquoise;
        using (var pen = new Pen(accent, 2))
        using (var border = Bubble.Round(new Rectangle(2, 2, 399, 99), 34))
            g.DrawPath(pen, border);
        for (int i = 0; i < 6; i++)
        {
            bool filled = i < state.path.Length;
            int cx = 52 + i * 60;
            using (var shape = Bubble.Round(new Rectangle(cx - 24, 12, 48, 46), 22))
            using (var brush = new SolidBrush(filled ? accent : Color.FromArgb(35, 67, 93)))
                g.FillPath(brush, shape);
            if (!filled)
            {
                g.FillEllipse(Brushes.SlateGray, cx - 3, 32, 6, 6);
                continue;
            }

            var saved = g.Save();
            g.TranslateTransform(cx, 35);
            g.RotateTransform(new[] { -90, 90, 0, 180 }[state.path[i] - '0']);
            using (var p = new Pen(Color.FromArgb(10, 44, 69), 4))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, 0, -11, 0, 11);
                g.DrawLines(p, new[] { new Point(-10, -1), new Point(0, -11), new Point(10, -1) });
            }

            g.Restore(saved);
        }

        string s = state.testing ? I.T("연습   ·   ", "Test   ·   ") + (state.code == 0 ? I.T("동작 확인", "Preview") : GestureRule.Name(state.code)) : state.Caption();
        if (state.cancelled)
            s = state.Caption();
        TextRenderer.DrawText(g, s, title, new Rectangle(9, 61, 386, 34), Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
    }
}

partial class Desk
{
    Button swingConfig;
    Swing tester;
    Label testResult;
    int testMask;
    GestureHud hud = new GestureHud();
    GestureState training;
    Action<string> recordPath;
    Action<Form> checkEditor = null;
    bool initialHold;
    void PaintHud(long now)
    {
        var state = tester != null ? training : pad.live ? pad.feedback : null;
        if (state == null || (!state.held && now - state.stamp > 1250) || (state.held && now - state.stamp > 7200))
        {
            if (hud.Visible)
                hud.UpdateState(null, Rectangle.Empty, false);
            return;
        }

        hud.UpdateState(state, Screen.FromRectangle(pad.screen).WorkingArea, Native.fake == null);
    }

    void TrySwing(Frame f)
    {
        if (tester == null || testMask == 0)
            return;
        bool down = (f.buttons & testMask) != 0;
        if (initialHold)
        {
            initialHold = down;
            return;
        }

        if (!tester.held && !down)
            return;
        if (!tester.held)
            tester.Begin(f, f.stamp);
        if ((f.buttons & ~testMask) != 0 || ((testMask & 0x6000) != 0 && !f.chuck))
            tester.Cancel();
        if (down)
            tester.Read(f, f.stamp);
        else
            tester.Finish(f.stamp);
        if (training != null && training.held == tester.held && training.path == tester.path && training.cancelled == tester.cancelled)
            return;
        int id = GestureRule.Lookup(cfg, tester.path);
        training = new GestureState(tester, id, f.stamp, true);
        testResult.Text = tester.cancelled ? T("취소됨 · 다시 시도하세요", "Cancelled · Try again") : GestureRule.Arrows(tester.path) + "    " + (id != 0 ? GestureRule.Name(id) : T("미등록", "Unassigned"));
        if (!down && !tester.cancelled && tester.path.Length > 0)
            recordPath(tester.path);
    }

    void ConfigureSwing()
    {
        Pause();
        capturing = true;
        training = null;
        int k = Array.IndexOf(cfg.actions, 20);
        testMask = k < 0 ? 0 : Pad.masks[k];
        initialHold = (KeysNow() & testMask) != 0;
        using (var dialog = new Form
        {
            Text = T("휘두르기 조합", "Gesture sequences"),
            Font = Face(14),
            BackColor = paper,
            Icon = Icon,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(724, 535),
            MaximizeBox = false,
            MinimizeBox = false,
            AutoScaleMode = AutoScaleMode.None
        }

        )
        {
            L(dialog, T("휘두르기 조합", "Gesture sequences"), 24, 10, 394, 44, 22, true).ForeColor = teal;
            L(dialog, T("액션 버튼    ", "Action button    ") + (k < 0 ? T("미할당", "Off") : Pad.labels[k]), 424, 12, 274, 40, 16, true).TextAlign = ContentAlignment.MiddleRight;
            L(dialog, k < 0 ? T("먼저 조합을 만들 수 있어요. 키 할당에서 원하는 키에 ‘액션 버튼’을 지정하면 사용할 수 있습니다.", "Build sequences now. To enable them, assign Action button in Buttons.") : T("액션 버튼을 누른 채 움직인 다음 놓으세요. 이 창에서는 실행 없이 인식한 순서만 입력합니다.", "Hold the action button, move, then release. This window records gestures without running them."), 25, 54, 672, 46);
            var left = Put(dialog, new Panel { BackColor = Color.White }, 22, 110, 284, 337);
            var right = Put(dialog, new Panel { BackColor = Color.White }, 318, 110, 384, 337);
            L(left, T("저장된 조합", "Saved gestures"), 13, 7, 253, 36, 16, true);
            var list = Put(left, new ListBox { BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 39, IntegralHeight = false, Font = Face(14) }, 7, 45, 270, 281);
            list.DrawItem += (o, e) =>
            {
                if (e.Index < 0 || e.Index >= list.Items.Count)
                    return;
                bool selected = (e.State & DrawItemState.Selected) != 0;
                var path = (string)list.Items[e.Index];
                int id = GestureRule.Lookup(cfg, path);
                using (var fill = new SolidBrush(selected ? Color.FromArgb(210, 241, 255) : Color.White))
                    e.Graphics.FillRectangle(fill, e.Bounds);
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(e.Graphics, GestureRule.Arrows(path), list.Font, new Rectangle(4, e.Bounds.Y, 122, e.Bounds.Height), teal, flags);
                TextRenderer.DrawText(e.Graphics, GestureRule.Name(id), list.Font, new Rectangle(127, e.Bounds.Y, e.Bounds.Width - 131, e.Bounds.Height), ink, flags);
                if ((e.State & DrawItemState.Focus) != 0)
                    e.DrawFocusRectangle();
            };
            string draft = "", recorded = "";
            int action = 0;
            Action<string> editDraft = null;
            L(right, T("동작 순서", "Sequence"), 15, 8, 190, 32, 16, true);
            var counter = L(right, "", 268, 8, 100, 32);
            counter.TextAlign = ContentAlignment.MiddleRight;
            var slots = new Button[6];
            for (int slot = 0; slot < 6; slot++)
            {
                int ix = slot;
                slots[slot] = B(right, "", 13 + slot * 60, 42, 56, 55, () =>
                {
                    if (ix < draft.Length)
                        editDraft(draft.Remove(ix, 1));
                });
                slots[slot].TabStop = false;
            }

            var choices = Put(right, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Face(15) }, 15, 210, 224, 32);
            Button save = null, remove = null;
            var note = L(dialog, "", 23, 453, 680, 31, 14, true);
            note.ForeColor = teal;
            Action update = () =>
            {
                for (int i = 0; i < 6; i++)
                {
                    bool filled = i < draft.Length;
                    slots[i].Text = filled ? "←→↑↓"[draft[i] - 48].ToString() : (i + 1).ToString();
                    slots[i].Enabled = filled;
                    slots[i].ForeColor = filled ? Color.White : sub;
                    slots[i].BackColor = filled ? teal : paper;
                    slots[i].AccessibleName = I.T("동작 삭제 ", "Remove step ") + (i + 1);
                }

                counter.Text = draft.Length + " / 6";
                int old = GestureRule.Lookup(cfg, draft);
                save.Enabled = draft != "" && action != 0;
                save.Text = old == 0 ? T("저장", "Save") : T("변경 저장", "Update");
                remove.Enabled = old != 0;
                note.Text = draft == "" ? T("화살표 버튼으로 동작을 추가하세요.", "Use the arrows to add a motion.") : old == 0 ? T("새 조합   ·   실행할 기능을 선택하세요. 입력한 화살표를 누르면 한 칸을 지웁니다.", "New gesture   ·   Choose an action. Click a filled slot to remove it.") : T("저장된 동작   ·   ", "Saved action   ·   ") + GestureRule.Name(old);
            };
            Action refreshAction = () =>
            {
                choices.Items.Clear();
                foreach (int id in GestureRule.Codes)
                    choices.Items.Add(GestureRule.Name(id));
                if (Shortcut.Valid(action))
                {
                    choices.Items.Add(Shortcut.Name(action));
                    choices.SelectedIndex = GestureRule.Codes.Length;
                }
                else
                    choices.SelectedIndex = Array.IndexOf(GestureRule.Codes, action);
                update();
            };
            Action<string> load = path =>
            {
                draft = path;
                action = GestureRule.Lookup(cfg, path);
                refreshAction();
            };
            Action<string> showList = path =>
            {
                list.BeginUpdate();
                list.Items.Clear();
                for (int i = 0; i < 4; i++)
                    if (cfg.swings[i] != 0)
                        list.Items.Add(i.ToString());
                foreach (var r in cfg.combos)
                    if (r.action != 0)
                        list.Items.Add(r.path);
                list.SelectedIndex = list.Items.IndexOf(path);
                list.EndUpdate();
                load(path);
            };
            editDraft = path =>
            {
                list.ClearSelected();
                load(path);
            };
            var useTest = B(dialog, T("연습 불러오기", "Use test"), 407, 483, 157, 44, () =>
            {
                if (recorded != "")
                    editDraft(recorded);
            });
            useTest.Enabled = false;
            recordPath = path =>
            {
                recorded = path;
                useTest.Enabled = true;
            };
            list.SelectedIndexChanged += (o, e) =>
            {
                if (list.SelectedIndex >= 0)
                    load((string)list.SelectedItem);
            };
            list.Click += (o, e) =>
            {
                if (list.SelectedIndex >= 0)
                    load((string)list.SelectedItem);
            };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                B(right, "←→↑↓"[i].ToString(), 13 + i * 59, 103, 56, 51, () =>
                {
                    if (draft.Length < 6)
                    {
                        list.ClearSelected();
                        load(draft + index.ToString());
                    }
                }).Font = Face(21, true);
            }

            B(right, T("한 칸 삭제", "Undo"), 251, 103, 119, 51, () =>
            {
                if (draft.Length > 0)
                {
                    list.ClearSelected();
                    load(draft.Substring(0, draft.Length - 1));
                }
            });
            L(right, T("실행할 기능", "Action"), 15, 163, 350, 36, 15, true);
            choices.SelectionChangeCommitted += (o, e) =>
            {
                if (choices.SelectedIndex >= 0 && choices.SelectedIndex < GestureRule.Codes.Length)
                {
                    action = GestureRule.Codes[choices.SelectedIndex];
                    update();
                }
            };
            B(right, T("키 지정", "Set key"), 250, 200, 120, 46, () =>
            {
                using (var input = new CaptureKey(T("조합", "Gesture"), action == GestureRule.Desktop ? 0 : action))
                {
                    if (input.ShowDialog(dialog) == DialogResult.OK && Shortcut.Valid(input.result))
                    {
                        action = input.result;
                        refreshAction();
                    }
                }
            });
            B(right, T("새 조합", "New"), 13, 269, 106, 50, () => showList(""));
            remove = B(right, T("삭제", "Delete"), 125, 269, 99, 50, () =>
            {
                if (MessageBox.Show(dialog, GestureRule.Arrows(draft) + T(" 조합을 지울까요?", "  ·  Delete this gesture?"), "WiiDesk", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
                GestureRule.Set(cfg, draft, 0);
                Save();
                showList("");
                note.Text = writeFailed ? T("저장 실패", "Save failed") : T("삭제했습니다.", "Deleted.");
            });
            save = B(right, T("저장", "Save"), 230, 269, 140, 50, () =>
            {
                GestureRule.Set(cfg, draft, action);
                Save();
                showList(draft);
                note.Text = writeFailed ? T("저장 실패", "Save failed") : T("저장 완료   ", "Saved   ") + GestureRule.Arrows(draft) + "   ·   " + GestureRule.Name(action);
            }, true);
            testResult = L(dialog, k < 0 ? T("연습 비활성   ·   액션 버튼을 지정하세요.", "Test off   ·   Assign an action button first.") : T("연습 대기 중   ·   최대 6동작, 6초", "Ready   ·   Up to six motions in six seconds"), 23, 488, 378, 36);
            dialog.CancelButton = B(dialog, T("닫기", "Close"), 574, 483, 129, 44, () => dialog.Close());
            tester = new Swing();
            showList("");
            foreach (var slot in slots)
                slot.Font = Face(18, true);
            if (checkEditor != null)
                dialog.Shown += (o, e) => checkEditor(dialog);
            try
            {
                dialog.ShowDialog(this);
            }
            finally
            {
                tester = null;
                training = null;
                recordPath = null;
                capturing = false;
                if (!closing)
                {
                    Pause();
                    hud.Hide();
                }
            }
        }
    }
}
