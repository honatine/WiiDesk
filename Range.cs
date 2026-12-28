using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

class Reach
{
    public Settings cfg;
    public Rectangle screen;
    public Frame current, geometry;
    public double minX, maxX, minY, maxY;
    public bool any;
    public int corners;
    public readonly Queue<PointF> trail = new Queue<PointF>();
    double x, y, w, h;
    int speed;
    bool fx, fy;
    string id;
    public void Bind(Settings c, Rectangle bounds)
    {
        if (id != c.display || screen != bounds || x != c.cx || y != c.cy || w != c.w || h != c.h || speed != c.speed || fx != c.flipX || fy != c.flipY)
        {
            Reset();
            id = c.display;
            x = c.cx;
            y = c.cy;
            w = c.w;
            h = c.h;
            speed = c.speed;
            fx = c.flipX;
            fy = c.flipY;
        }

        cfg = c;
        screen = bounds;
    }

    public void Reset()
    {
        corners = 0;
        any = false;
        geometry = current = null;
        trail.Clear();
    }

    public void Add(Frame f)
    {
        current = f;
        if (f == null || !f.valid)
            return;
        geometry = f;
        var hit = cfg.Map(f.x, f.y);
        if ((hit.X <= .03 || hit.X >= .97) && (hit.Y <= .03 || hit.Y >= .97))
            corners |= 1 << ((hit.X >= .97 ? 1 : 0) + (hit.Y >= .97 ? 2 : 0));
        if (!any)
        {
            minX = maxX = f.x;
            minY = maxY = f.y;
            any = true;
        }

        minX = Math.Min(f.x, minX);
        maxX = Math.Max(f.x, maxX);
        minY = Math.Min(f.y, minY);
        maxY = Math.Max(f.y, maxY);
        var p = new PointF((float)f.x, (float)f.y);
        if (trail.Count >= 600)
            trail.Dequeue();
        trail.Enqueue(p);
    }

    public bool Active
    {
        get
        {
            return current != null && current.valid;
        }
    }

    public PointF Correct(double u, double v)
    {
        double a = geometry == null ? 0 : geometry.roll, co = Math.Cos(a), si = Math.Sin(a);
        return new PointF((float)(512 - (u - 512) * co - (v - 384) * si), (float)(384 + (v - 384) * co - (u - 512) * si));
    }

    public PointF[] Camera(bool both)
    {
        double dx = 0, dy = 0;
        if (both && geometry != null)
        {
            dx = Math.Abs(geometry.span * Math.Cos(geometry.roll)) * .5;
            dy = Math.Abs(geometry.span * Math.Sin(geometry.roll)) * .5;
        }

        return new[]
        {
            Correct(dx, dy),
            Correct(1023 - dx, dy),
            Correct(1023 - dx, 767 - dy),
            Correct(dx, 767 - dy)
        };
    }

    public RectangleF Target
    {
        get
        {
            double a = w * 50 / speed, b = h * 50 / speed;
            return RectangleF.FromLTRB((float)(x - a), (float)(y - b), (float)(x + a), (float)(y + b));
        }
    }

    public static float Clip(float f)
    {
        return Math.Min(1, Math.Max(0, f));
    }

    public RectangleF Limits
    {
        get
        {
            PointF a = cfg.Map(minX, minY), b = cfg.Map(maxX, maxY);
            return RectangleF.FromLTRB(Clip(Math.Min(a.X, b.X)), Clip(Math.Min(a.Y, b.Y)), Clip(Math.Max(a.X, b.X)), Clip(Math.Max(a.Y, b.Y)));
        }
    }

    public Point Pixel(double a, double b)
    {
        var p = cfg.Map(a, b);
        return new Point((int)Math.Round(Clip(p.X) * (screen.Width - 1)), (int)Math.Round(Clip(p.Y) * (screen.Height - 1)));
    }

    public static Color blue = Color.FromArgb(60, 193, 255), mint = Color.FromArgb(59, 239, 210), gold = Color.FromArgb(255, 193, 82), night = Color.FromArgb(18, 39, 62);
    static void Grid(Graphics g, RectangleF r, int cols, int rows)
    {
        using (var pen = new Pen(Color.FromArgb(49, 74, 98)))
        {
            for (int i = 1; i < cols; i++)
                g.DrawLine(pen, r.Left + r.Width * i / cols, r.Top, r.Left + r.Width * i / cols, r.Bottom);
            for (int i = 1; i < rows; i++)
                g.DrawLine(pen, r.Left, r.Top + r.Height * i / rows, r.Right, r.Top + r.Height * i / rows);
        }
    }

    static void Box(Graphics g, RectangleF r, Color color, bool dashed)
    {
        using (var p = new Pen(color, dashed ? 1.5f : 2))
        {
            if (dashed)
                p.DashStyle = DashStyle.Dash;
            g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }
    }

    static void CursorDot(Graphics g, PointF p)
    {
        using (var pen = new Pen(mint, 2))
        {
            g.DrawEllipse(pen, p.X - 7, p.Y - 7, 14, 14);
            g.DrawLine(pen, p.X - 12, p.Y, p.X + 12, p.Y);
            g.DrawLine(pen, p.X, p.Y - 12, p.X, p.Y + 12);
        }

        g.FillEllipse(Brushes.White, p.X - 2, p.Y - 2, 4, 4);
    }

    public RectangleF drawnView, viewport, drawn;
    public float scaleUsed;
    public Point? output;
    public void Draw(Graphics g, Rectangle area, bool monitor)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(night))
            g.FillRectangle(brush, area);
        if (cfg == null)
            return;
        var saved = g.Save();
        g.SetClip(area);
        PointF[] outer = Camera(false);
        var t = Target;
        var full = monitor ? new RectangleF(0, 0, screen.Width, screen.Height) : t;
        if (!monitor)
            foreach (var p in outer)
                full = RectangleF.Union(full, new RectangleF(p.X, p.Y, 0, 0));
        if (!monitor && !viewport.IsEmpty)
            full = viewport;
        float scale = Math.Min((area.Width - 26) / full.Width, (area.Height - 26) / full.Height);
        Func<PointF, PointF> project = p => new PointF(area.Left + area.Width / 2f + (p.X - full.Left - full.Width / 2) * scale, area.Top + area.Height / 2f + (p.Y - full.Top - full.Height / 2) * scale);
        Func<PointF, PointF> plot = p =>
        {
            if (!monitor)
                return project(p);
            var m = cfg.Map(p.X, p.Y);
            return project(new PointF(Clip(m.X) * screen.Width, Clip(m.Y) * screen.Height));
        };
        var corner = project(monitor ? PointF.Empty : t.Location);
        var rect = new RectangleF(corner.X, corner.Y, (monitor ? screen.Width : t.Width) * scale, (monitor ? screen.Height : t.Height) * scale);
        if (!monitor)
        {
            drawnView = full;
            drawn = rect;
            scaleUsed = scale;
            var points = Array.ConvertAll(outer, p => project(p));
            using (var fill = new SolidBrush(Color.FromArgb(38, 64, 90)))
                g.FillPolygon(fill, points);
            using (var pen = new Pen(Color.LightSteelBlue, 1.4f))
                g.DrawPolygon(pen, points);
            if (geometry != null)
            {
                var poly = Array.ConvertAll(Camera(true), p => project(p));
                using (var pen = new Pen(gold, 1.5f))
                {
                    pen.DashStyle = DashStyle.Dash;
                    g.DrawPolygon(pen, poly);
                }
            }
        }

        using (var fill = new SolidBrush(Color.FromArgb(54, blue)))
            g.FillRectangle(fill, rect);
        Grid(g, rect, 4, 4);
        Box(g, rect, blue, false);
        if (monitor && any)
        {
            var l = Limits;
            Box(g, new RectangleF(rect.Left + l.Left * rect.Width, rect.Top + l.Top * rect.Height, Math.Max(.5f, l.Width * rect.Width), Math.Max(.5f, l.Height * rect.Height)), mint, true);
        }

        using (var brush = new SolidBrush(Color.FromArgb(105, mint)))
            foreach (var dot in trail)
            {
                var p = plot(dot);
                g.FillRectangle(brush, p.X - 1, p.Y - 1, 2, 2);
            }

        if (!monitor && current != null)
            for (int i = 0; i < current.n; i++)
            {
                Point raw = current.spots[i];
                var p = project(Correct(raw.X, raw.Y));
                g.FillEllipse(Brushes.Orange, p.X - 3, p.Y - 3, 6, 6);
            }

        if (monitor)
            for (int i = 0; i < 4; i++)
            {
                float left = ((i & 1) == 0 ? rect.Left : rect.Right) - 5, top = ((i & 2) == 0 ? rect.Top : rect.Bottom) - 5;
                g.FillEllipse((corners & (1 << i)) != 0 ? Brushes.SpringGreen : Brushes.SlateGray, left, top, 10, 10);
                g.DrawEllipse(Pens.White, left, top, 10, 10);
            }

        if (Active)
            CursorDot(g, plot(new PointF((float)current.x, (float)current.y)));
        if (monitor && output.HasValue && screen.Contains(output.Value))
        {
            var cur = output.Value;
            float px = rect.Left + rect.Width * (cur.X - screen.Left) / (screen.Width - 1);
            float py = rect.Top + rect.Height * (cur.Y - screen.Top) / (screen.Height - 1);
            g.FillEllipse(Brushes.HotPink, px - 4, py - 4, 8, 8);
            g.DrawEllipse(Pens.White, px - 4, py - 4, 8, 8);
        }

        g.Restore(saved);
    }
}

partial class SensorWindow : Form
{
    Reach data;
    Button clear;
    Font small, normal, heading;
    public SensorWindow(Reach model, Icon icon)
    {
        data = model;
        Icon = icon;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(235, 248, 254);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(814, 638);
        small = new Font("맑은 고딕", 13, GraphicsUnit.Pixel);
        normal = new Font("맑은 고딕", 15, FontStyle.Bold, GraphicsUnit.Pixel);
        heading = new Font("맑은 고딕", 22, FontStyle.Bold, GraphicsUnit.Pixel);
        clear = new Bubble
        {
            Bounds = new Rectangle(635, 12, 158, 46),
            Font = normal,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(0, 132, 203)
        };
        clear.Click += (o, e) =>
        {
            data.Reset();
            Invalidate();
        };
        Controls.Add(clear);
        InitEditor();
        RefreshText();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            small.Dispose();
            normal.Dispose();
            heading.Dispose();
        }

        base.Dispose(disposing);
    }

    public void RefreshText()
    {
        Text = "WiiDesk  ·  " + I.T("센서 범위", "Sensor range");
        clear.Text = I.T("측정 초기화", "Reset readings");
        EditorText();
    }

    protected override bool ProcessCmdKey(ref Message m, Keys key)
    {
        if (key == Keys.Escape)
        {
            if (preview != null)
                CancelEdit();
            else
                Close();
            return true;
        }

        return base.ProcessCmdKey(ref m, key);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var d = preview ?? data;
        Color ink = Color.FromArgb(25, 70, 107), sub = Color.FromArgb(67, 95, 118), teal = Color.FromArgb(0, 120, 130);
        Action<string, int, int, Font, Color> text = (s, x, y, f, c) => TextRenderer.DrawText(g, s, f, new Point(x, y), c, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        text(I.T("센서 범위", "Sensor range"), 22, 18, heading, ink);
        text((d.Active ? I.T("추적 중", "Tracking") : I.T("두 점을 비춰 주세요", "Aim at both lights")) + "    ·    IR  " + (d.current == null ? 0 : d.current.n) + "    ·    " + d.cfg.speed + "%" + I.T("   보정 ", "   Filter ") + d.cfg.Steadiness, 218, 25, normal, teal);
        for (int i = 0; i < 2; i++)
            g.FillRectangle(Brushes.White, 20 + i * 391, 68, 383, 412);
        text(I.T("센서 원본", "Raw IR") + "    X 0–1023    Y 0–767", 32, 80, normal, ink);
        text(I.T("선택 화면", "Display") + "    " + d.screen.Width + " × " + d.screen.Height + " px", 423, 80, normal, ink);
        d.Draw(g, new Rectangle(30, 110, 363, 256), false);
        HandlesOn(g, d);
        d.Draw(g, new Rectangle(421, 110, 363, 256), true);
        text(I.T("파랑  화면    ·    노랑 점선  두 점 추적 가능 범위 추정", "Blue  display    ·    Gold dashes  estimated tracking"), 32, 375, small, sub);
        text(I.T("점선  측정 범위   ·   십자  조준   ·   분홍  보정 후", "Dashes  span   ·   Cross  aim   ·   Pink  filtered"), 423, 375, small, sub);
        var target = d.Target;
        text((d.cfg.calibrated ? I.T("화면", "Display") : I.T("미보정", "Default")) + string.Format("   X {0:F0}–{1:F0}   Y {2:F0}–{3:F0}", target.Left, target.Right, target.Top, target.Bottom), 32, 405, normal, ink);
        string aim = "—", pixel = "—";
        if (d.Active)
        {
            var pt = d.Pixel(d.current.x, d.current.y);
            aim = string.Format("X {0:F1}   Y {1:F1}", d.current.x, d.current.y);
            var m = d.cfg.Map(d.current.x, d.current.y);
            pixel = string.Format("X {0}   Y {1} px", pt.X, pt.Y);
            if (m.X < 0 || m.X > 1 || m.Y < 0 || m.Y > 1)
                pixel += I.T("  ·  바깥", "  ·  Outside");
        }

        text(I.T("보정 조준   ", "Aim   ") + aim, 32, 440, normal, teal);
        text(I.T("화면 조준   ", "Aim   ") + pixel, 423, 405, normal, teal);
        var l = d.Limits;
        text(I.T("도달 폭   ", "Span   ") + (d.any ? string.Format("X {0:F1}%     Y {1:F1}%", 100 * l.Width, 100 * l.Height) : "—"), 423, 440, normal, ink);
        text(I.T("조준 최솟값 ~ 최댓값", "Aim min to max"), 22, 495, normal, ink);
        text(d.any ? string.Format("X  {0:F1} ~ {1:F1}      Y  {2:F1} ~ {3:F1}", d.minX, d.maxX, d.minY, d.maxY) : "—", 22, 523, normal, teal);
        text(I.T("아직 닿지 않은 거리  (px)", "Remaining to edges  (px)"), 423, 495, normal, ink);
        text(d.any ? string.Format("← {0:F0}      → {1:F0}      ↑ {2:F0}      ↓ {3:F0}", l.Left * (d.screen.Width - 1), (1 - l.Right) * (d.screen.Width - 1), l.Top * (d.screen.Height - 1), (1 - l.Bottom) * (d.screen.Height - 1)) : "—", 423, 523, normal, teal);
        int hits = 0;
        for (int i = 0; i < 4; i++)
            if ((d.corners & (1 << i)) != 0)
                hits++;
        text(I.T("화면 크기 / 센서 크기", "Display / sensor") + string.Format("   X {0:F1}%   Y {1:F1}%", 100 * target.Width / 1023, 100 * target.Height / 767), 22, 562, small, sub);
        text(I.T("초록색  모서리 도달 (각 축 3% 이내)", "Green  corners reached (within 3% per axis)") + "   " + hits + " / 4", 423, 562, small, sub);
        text(preview == null ? I.T("안쪽을 끌어 이동하고, 테두리나 모서리를 끌어 크기를 조절하세요.", "Drag the blue area to move it. Drag any edge or corner to resize.") : I.T("미리보기 중  ·  적용 후 시작 버튼으로 재개", "Preview  ·  Resume after applying"), 22, 601, small, sub);
    }
}

partial class Desk
{
    Reach reach = new Reach();
    SensorWindow sensor;
    void OpenRange()
    {
        if (sensor != null && !sensor.IsDisposed)
        {
            sensor.WindowState = FormWindowState.Normal;
            sensor.Activate();
            return;
        }

        reach.Bind(cfg, pad.screen);
        sensor = new SensorWindow(reach, Icon);
        sensor.onEdit = EditMode;
        sensor.onApply = ApplyArea;
        sensor.Show(this);
    }
}
