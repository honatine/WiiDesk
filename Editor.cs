using System;
using System.Drawing;
using System.Windows.Forms;

partial class SensorWindow
{
    public Action<bool> onEdit;
    public Action<Settings> onApply;
    public Reach preview;
    Button apply, undo;
    RectangleF startRect;
    Point origin;
    int drag;
    float zoom;
    public void InitEditor()
    {
        apply = new Bubble
        {
            Bounds = new Rectangle(665, 585, 130, 48),
            Font = normal,
            BackColor = Color.FromArgb(0, 132, 203),
            ForeColor = Color.White
        };
        undo = new Bubble
        {
            Bounds = new Rectangle(544, 585, 115, 48),
            Font = normal,
            ForeColor = Color.DarkSlateBlue
        };
        Controls.Add(apply);
        Controls.Add(undo);
        apply.Click += (o, e) => Commit();
        undo.Click += (o, e) => CancelEdit();
        FormClosed += (o, e) => CancelEdit();
        MouseCaptureChanged += (o, e) =>
        {
            if (!Capture)
                drag = 0;
        };
    }

    void EditorText()
    {
        apply.Text = I.T("적용", "Apply");
        undo.Text = I.T("취소", "Cancel");
        apply.Visible = undo.Visible = preview != null;
        clear.Enabled = preview == null;
        if (preview != null)
        {
            preview.current = data.current;
            if (data.screen != preview.screen || data.cfg.display != preview.cfg.display)
                CancelEdit();
        }
    }

    public void PreviewFrame(Frame f)
    {
        if (preview != null)
            preview.Add(f);
    }

    public void CancelEdit()
    {
        if (preview == null)
            return;
        drag = 0;
        Capture = false;
        preview = null;
        if (onEdit != null)
            onEdit(false);
        if (!IsDisposed)
        {
            EditorText();
            Invalidate();
        }
    }

    public void Commit()
    {
        if (preview == null)
            return;
        if (data.screen == preview.screen && data.cfg.display == preview.cfg.display && onApply != null)
            onApply(preview.cfg);
        CancelEdit();
    }

    static PointF HandlePoint(RectangleF r, int mask)
    {
        return new PointF((mask & 1) != 0 ? r.Left : (mask & 2) != 0 ? r.Right : r.Left + r.Width / 2, (mask & 4) != 0 ? r.Top : (mask & 8) != 0 ? r.Bottom : r.Top + r.Height / 2);
    }

    static readonly int[] handles =
    {
        5,
        6,
        9,
        10,
        1,
        2,
        4,
        8
    };
    RectangleF editorRect, editorView;
    float editorZoom;
    int hover;
    void HandlesOn(Graphics g, Reach d)
    {
        editorRect = d.drawn;
        editorZoom = d.scaleUsed;
        editorView = d.drawnView;
        var r = editorRect;
        int hot = drag == 0 ? hover : drag;
        using (var p = new Pen(Color.Gold, 3))
        {
            if ((hot & 1) != 0)
                g.DrawLine(p, r.Left, r.Top, r.Left, r.Bottom);
            if ((hot & 2) != 0)
                g.DrawLine(p, r.Right, r.Top, r.Right, r.Bottom);
            if ((hot & 4) != 0)
                g.DrawLine(p, r.Left, r.Top, r.Right, r.Top);
            if ((hot & 8) != 0)
                g.DrawLine(p, r.Left, r.Bottom, r.Right, r.Bottom);
            if (hot == 16)
                g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }

        foreach (var i in handles)
        {
            if ((i == 1 || i == 2) && r.Height < 55 || (i == 4 || i == 8) && r.Width < 55)
                continue;
            var p = HandlePoint(r, i);
            float size = hot == i ? 12 : 10;
            g.FillEllipse(Brushes.MidnightBlue, p.X - size - 1, p.Y - size - 1, 2 * size + 2, 2 * size + 2);
            g.FillEllipse(hot == i ? Brushes.Gold : Brushes.White, p.X - size, p.Y - size, 2 * size, 2 * size);
            g.FillEllipse(Brushes.DodgerBlue, p.X - 5, p.Y - 5, 10, 10);
        }
    }

    public static int HitRect(RectangleF r, Point pt)
    {
        if (r.IsEmpty || !RectangleF.Inflate(r, 19, 19).Contains(pt))
            return 0;
        float dx = pt.X - r.Left - r.Width / 2, dy = pt.Y - r.Top - r.Height / 2;
        float tx = Math.Min(16, r.Width * .28f), ty = Math.Min(16, r.Height * .28f);
        int mask = 0;
        if (Math.Abs(dx) >= r.Width / 2 - tx)
            mask |= dx < 0 ? 1 : 2;
        if (Math.Abs(dy) >= r.Height / 2 - ty)
            mask |= dy < 0 ? 4 : 8;
        return mask == 0 ? 16 : mask;
    }

    int Hit(Point pt)
    {
        return HitRect(editorRect, pt);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = 0;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        int mask = Hit(e.Location);
        if (mask == 0)
            return;
        if (preview == null)
        {
            if (onEdit != null)
                onEdit(true);
            var s = data.cfg;
            var copy = new Settings
            {
                display = s.display,
                speed = s.speed,
                Steadiness = s.Steadiness,
                cx = s.cx,
                cy = s.cy,
                w = s.w,
                h = s.h,
                calibrated = true,
                flipX = s.flipX,
                flipY = s.flipY
            };
            preview = new Reach();
            preview.Bind(copy, data.screen);
            preview.geometry = data.geometry;
            preview.drawn = editorRect;
            preview.scaleUsed = editorZoom;
            preview.viewport = editorView;
            EditorText();
        }

        origin = e.Location;
        startRect = preview.Target;
        zoom = editorZoom;
        drag = mask;
        Capture = true;
        Invalidate();
    }

    public static RectangleF DragArea(RectangleF r, int mask, float dx, float dy, int speed)
    {
        float min = Math.Max(2001f / speed, 42);
        float w = Math.Max(min, Math.Min(r.Width, 1023)), h = Math.Max(min, Math.Min(r.Height, 767));
        float l = Math.Max(0, Math.Min(1023 - w, r.Left)), t = Math.Max(0, Math.Min(767 - h, r.Top)), right = l + w, b = t + h;
        if (mask == 16)
            return new RectangleF(Math.Max(0, Math.Min(1023 - w, l + dx)), Math.Max(0, Math.Min(767 - h, t + dy)), w, h);
        if ((mask & 1) != 0)
            l = Math.Max(0, Math.Min(right - min, l + dx));
        if ((mask & 2) != 0)
            right = Math.Min(1023, Math.Max(l + min, right + dx));
        if ((mask & 4) != 0)
            t = Math.Max(0, Math.Min(b - min, t + dy));
        if ((mask & 8) != 0)
            b = Math.Min(767, Math.Max(t + min, b + dy));
        return RectangleF.FromLTRB(l, t, right, b);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (drag == 0)
        {
            int h = Hit(e.Location);
            if (hover != h)
            {
                hover = h;
                Invalidate();
            }

            Cursor = h == 16 ? Cursors.SizeAll : h == 0 ? Cursors.Default : h < 4 ? Cursors.SizeWE : h == 4 || h == 8 ? Cursors.SizeNS : h == 5 || h == 10 ? Cursors.SizeNWSE : Cursors.SizeNESW;
            return;
        }

        if (preview == null || zoom <= 0)
            return;
        var cfg = preview.cfg;
        var r = DragArea(startRect, drag, (e.X - origin.X) / zoom, (e.Y - origin.Y) / zoom, cfg.speed);
        cfg.cx = r.Left + r.Width / 2;
        cfg.cy = r.Top + r.Height / 2;
        cfg.w = r.Width * cfg.speed / 100.0;
        cfg.h = r.Height * cfg.speed / 100.0;
        preview.Bind(cfg, data.screen);
        preview.geometry = data.geometry;
        preview.current = data.current;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (drag != 0)
        {
            OnMouseMove(e);
            drag = 0;
            Capture = false;
            Invalidate();
        }

        base.OnMouseUp(e);
    }
}

partial class Desk
{
    volatile bool editingRange;
    void EditMode(bool active)
    {
        lock (inputGate)
        {
            editingRange = active;
            startOnConnect = false;
            Pause();
        }

        if (!closing)
            foreach (Control c in Controls)
                c.Enabled = !active;
    }

    void ApplyArea(Settings c)
    {
        lock (inputGate)
        {
            if (c.display != cfg.display || cfg.speed != c.speed)
                return;
            cfg.cx = c.cx;
            cfg.cy = c.cy;
            cfg.w = c.w;
            cfg.h = c.h;
            cfg.calibrated = true;
            reach.Bind(cfg, pad.screen);
        }

        Sync();
        Save();
    }
}
