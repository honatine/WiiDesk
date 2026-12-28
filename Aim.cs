using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

class Aim : Form
{
    public static readonly PointF[] marks =
    {
        new PointF(.5f, .5f),
        new PointF(.16f, .5f),
        new PointF(.84f, .5f),
        new PointF(.5f, .18f),
        new PointF(.5f, .82f)
    };
    public static bool Fit(Settings s, PointF[] v)
    {
        double dx = (v[2].X - v[1].X) / .68, dy = (v[4].Y - v[3].Y) / .64;
        if (Math.Abs(dx) < 24 || Math.Abs(dy) < 24 || Math.Abs((v[1].X + v[2].X) * .5 - v[0].X) > Math.Abs(dx) * .36 || Math.Abs((v[3].Y + v[4].Y) * .5 - v[0].Y) > Math.Abs(dy) * .36)
            return false;
        s.cx = v[0].X;
        s.cy = v[0].Y;
        s.w = Math.Abs(dx);
        s.h = Math.Abs(dy);
        s.flipX = dx < 0;
        s.flipY = dy < 0;
        s.speed = 100;
        s.calibrated = true;
        return true;
    }

    int step, old;
    long next;
    Settings cfg;
    PointF[] v = new PointF[5];
    List<PointF> samples = new List<PointF>();
    string msg = I.Tr("센서바 양쪽 불빛이 보이도록 조준하세요");
    public bool done;
    public Aim(Settings s, int keys, Rectangle? area = null)
    {
        old = keys;
        cfg = s;
        BackColor = Color.FromArgb(14, 26, 43);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = area ?? Screen.PrimaryScreen.Bounds;
        TopMost = true;
        DoubleBuffered = true;
        KeyDown += (o, e) =>
        {
            if (e.KeyCode == Keys.Escape)
                Close();
        };
        MouseDown += (o, e) =>
        {
            if (e.Button == MouseButtons.Right)
                Close();
        };
    }

    public void Feed(Frame f, long now)
    {
        int edge = f.buttons & ~old;
        old = f.buttons;
        if ((edge & 132) != 0)
        {
            Close();
            return;
        }

        if (!f.valid)
        {
            samples.Clear();
            msg = I.Tr("적외선 두 점이 필요합니다. 조금 뒤로 물러나세요.");
            return;
        }

        if (now < next)
            return;
        if ((edge & 8) != 0 && samples.Count >= 5)
        {
            double x = 0, y = 0;
            foreach (var p in samples)
            {
                x += p.X;
                y += p.Y;
            }

            v[step++] = new PointF((float)(x / samples.Count), (float)(y / samples.Count));
            samples.Clear();
            next = now + 320;
            if (step == 5)
            {
                if (Fit(cfg, v))
                {
                    done = true;
                    Close();
                    return;
                }

                step = 0;
                msg = I.Tr("움직임이 작거나 순서가 달라요. 중앙부터 다시 시작하세요.");
                next = now + 2000;
            }
            else
                msg = I.Tr("다음 표적으로 이동하세요");
            return;
        }

        samples.Add(new PointF((float)f.x, (float)f.y));
        if (samples.Count > 9)
            samples.RemoveAt(0);
        msg = samples.Count >= 5 ? I.Tr("표적을 가리킨 채 A를 한 번 누르세요") : I.Tr("잠시 멈춰 주세요");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (step >= 5)
            return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = ClientSize.Width, h = ClientSize.Height;
        using (var f = new Font("맑은 고딕", 17, FontStyle.Bold))
        using (var small = new Font("맑은 고딕", 12))
        using (var a = new SolidBrush(Color.FromArgb(77, 225, 201)))
        using (var pen = new Pen(a, 4))
        using (var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        }

        )
        {
            g.DrawString(I.Tr("WiiDesk    /    화면 보정     ") + (step + 1) + "  /  5", small, a, w / 2, h * .055f, sf);
            g.DrawString(msg, f, Brushes.White, w / 2, h * .68f, sf);
            g.DrawString(I.Tr("B  ·  HOME  ·  Esc  ·  마우스 오른쪽 버튼으로 취소"), small, Brushes.LightSteelBlue, w / 2, h * .945f, sf);
            float x = marks[step].X * w, y = marks[step].Y * h;
            g.DrawEllipse(pen, x - 32, y - 32, 64, 64);
            g.FillEllipse(Brushes.White, x - 7, y - 7, 14, 14);
        }
    }
}

class Scope : Control
{
    public bool arrows;
    public Reach model;
    public int? previewAngle;
    public bool useCustom;
    public Frame current;
    public Scope()
    {
        DoubleBuffered = true;
        BackColor = Reach.night;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        model.Draw(e.Graphics, ClientRectangle, false);
        if (previewAngle.HasValue)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (useCustom)
                PointerIcon.DrawPreview(g, Width - 42, Height / 2, previewAngle.Value);
            else
                Halo.DrawArrow(g, Width - 46, Height / 2 - 14, previewAngle.Value, false, false);
            TextRenderer.DrawText(g, previewAngle.Value + "°", Font, new Rectangle(Width - 92, Height - 35, 92, 25), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        TextRenderer.DrawText(e.Graphics, "IR   X 0–1023   Y 0–767", Font, new Point(4, 1), Color.White, Reach.night);
    }
}

sealed class Tilt
{
    public float angle;
    long at = -10000;
    int gravitySign = 1;
    public void Feed(Frame f)
    {
        double target;
        if (f.valid)
        {
            if (f.gravitySign != 0)
                gravitySign = f.gravitySign;
            target = f.roll * 180 / Math.PI;
        }
        else
        {
            double x = f.ax - 128, z = f.az - 128;
            double mag = x * x + z * z;
            if (mag < 144 || mag > 1600)
                return;
            target = Math.Atan2(x * gravitySign, z) * 180 / Math.PI;
        }

        double change = Frame.Wrap((target - angle) * Math.PI / 180) * 180 / Math.PI;
        long delta = f.stamp - at;
        if (delta > 300 || delta < 0)
            angle = (float)target;
        else if (Math.Abs(change) > .55)
            angle += (float)(change * (1 - Math.Exp(-Math.Max(1, delta) / 43.0)));
        if (angle > 180)
            angle -= 360;
        if (angle <= -180)
            angle += 360;
        at = f.stamp;
    }
}

sealed class Halo : Form
{
    bool waiting, turn, companion;
    int degrees;
    const int pivot = 46;
    public Halo()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = TransparencyKey = Color.Magenta;
        TopMost = true;
        DoubleBuffered = true;
        ClientSize = new Size(92, 92);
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
            var p = base.CreateParams;
            p.ExStyle |= 0x080800A0;
            return p;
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

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.None;
        if (turn)
        {
            DrawArrow(g, pivot, pivot, degrees, companion, waiting);
            return;
        }

        g.TranslateTransform(pivot - 20, pivot - 20);
        using (var dark = new Pen(Color.FromArgb(8, 28, 51), 6))
        using (var light = new Pen(waiting ? Color.FromArgb(255, 170, 38) : Color.FromArgb(59, 245, 233), 3))
        {
            g.DrawEllipse(dark, 7, 7, 26, 26);
            g.DrawEllipse(light, 7, 7, 26, 26);
            g.FillEllipse(Brushes.Black, 16, 16, 9, 9);
            g.FillEllipse(Brushes.White, 18, 18, 5, 5);
            g.FillRectangle(Brushes.White, 19, 1, 3, 7);
            g.FillRectangle(Brushes.White, 19, 33, 3, 7);
        }
    }

    public static void DrawArrow(Graphics g, int x, int y, int angle, bool companion, bool lost)
    {
        var state = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(angle + (companion ? 35 : -22));
        var shape = new[]
        {
            new Point(0, 0),
            new Point(14, 29),
            new Point(5, 25),
            new Point(5, 38),
            new Point(-5, 38),
            new Point(-5, 25),
            new Point(-14, 29)
        };
        using (var outer = new Pen(Color.FromArgb(5, 40, 74), 5))
        using (var border = new Pen(Color.White, 2))
        using (var fill = new SolidBrush(lost ? Color.Orange : Color.FromArgb(0, 175, 231)))
        {
            border.LineJoin = outer.LineJoin = LineJoin.Round;
            g.FillPolygon(fill, shape);
            g.DrawPolygon(outer, shape);
            g.DrawPolygon(border, shape);
            g.FillPolygon(Brushes.White, new[] { new Point(0, 7), new Point(4, 20), new Point(0, 18), new Point(-4, 20) });
        }

        g.Restore(state);
    }

    public void At(Point p, bool lost, bool rotate = false, int tilt = 0, bool alongside = false)
    {
        if (waiting != lost || turn != rotate || degrees != tilt || companion != alongside)
        {
            waiting = lost;
            turn = rotate;
            degrees = tilt;
            companion = alongside;
            Invalidate();
        }

        if (Left != p.X - pivot || Top != p.Y - pivot)
            Location = new Point(p.X - pivot, p.Y - pivot);
        if (!Visible)
            Show();
    }
}

class PointerBridge
{
    public Func<Point> read = () => Cursor.Position;
    public Action<Point> write = p => Cursor.Position = p;
    public Func<bool> separate;
    public Point target;
    public Rectangle bounds;
    Point saved, placed;
    bool borrowed;
    long until;
    public long now;
    public Point Position()
    {
        var p = separate() ? target : read();
        if (!bounds.Contains(p))
            p = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        return p;
    }

    public void Move(Point p, bool drag)
    {
        target = p;
        if (!separate())
            write(p);
        else if (drag && borrowed)
        {
            placed = p;
            write(p);
        }
    }

    public void Before()
    {
        if (!separate())
            return;
        if (!borrowed)
        {
            saved = read();
            borrowed = true;
        }

        placed = Position();
        write(placed);
        until = now + 55;
    }

    public void Finish(bool held, bool force = false)
    {
        if (!borrowed || held || (!force && now < until))
            return;
        borrowed = false;
        Point z = read();
        if (Math.Abs(z.X - placed.X) <= 2 && Math.Abs(z.Y - placed.Y) <= 2)
            write(saved);
    }
}
