using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

sealed partial class PointerIcon
{
    static Bitmap art;
    internal static Point hotspot;
    static int generation;
    public static bool HasCustom { get { return art != null; } }
    static string Cache { get { return Path.Combine(Path.GetDirectoryName(Settings.FileName), "custom-cursor.dat"); } }

    static void SetArt(Bitmap image, Point p)
    {
        if (art != null) art.Dispose();
        art = image;
        hotspot = p;
        generation++;
    }

    static Bitmap Decode(Stream stream)
    {
        using (var img = Image.FromStream(stream))
        {
            if (img.RawFormat.Guid != ImageFormat.Png.Guid || img.Width > 2048 || img.Height > 2048)
                throw new InvalidDataException();
            return new Bitmap(img);
        }
    }

    internal static Bitmap Import(string path, out Point p)
    {
        if (new FileInfo(path).Length > 16777216) throw new InvalidDataException();
        if (Path.GetExtension(path).Equals(".cur", StringComparison.OrdinalIgnoreCase))
        {
            var h = LoadImageW(IntPtr.Zero, path, 2, 0, 0, 16);
            if (h == IntPtr.Zero) throw new InvalidDataException();
            try { return Capture(h, out p); }
            finally { DestroyCursor(h); }
        }
        using (var f = File.OpenRead(path))
        {
            var image = Decode(f);
            p = new Point(image.Width / 2, image.Height / 2);
            return image;
        }
    }

    static bool VisiblePixel(Bitmap image)
    {
        var bits = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new int[image.Width];
            for (int y = 0; y < image.Height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(bits.Scan0, bits.Stride * y), row, 0, row.Length);
                if (Array.Exists(row, c => ((uint)c >> 24) > 28)) return true;
            }
            return false;
        }
        finally { image.UnlockBits(bits); }
    }

    internal static void Store(Bitmap image, Point p)
    {
        if (!new Rectangle(Point.Empty, image.Size).Contains(p) || !VisiblePixel(image)) throw new InvalidDataException();
        Directory.CreateDirectory(Path.GetDirectoryName(Cache));
        string tmp = Cache + ".tmp";
        using (var writer = new BinaryWriter(File.Create(tmp)))
        using (var data = new MemoryStream())
        {
            writer.Write(p.X);
            writer.Write(p.Y);
            image.Save(data, ImageFormat.Png);
            writer.Write(data.ToArray());
        }
        if (File.Exists(Cache)) File.Replace(tmp, Cache, null);
        else File.Move(tmp, Cache);
        SetArt(new Bitmap(image), p);
    }

    public static void LoadCustom()
    {
        SetArt(null, Point.Empty);
        if (!File.Exists(Cache)) return;
        try
        {
            using (var r = new BinaryReader(File.OpenRead(Cache)))
            {
                if (r.BaseStream.Length > 20000000) return;
                var p = new Point(r.ReadInt32(), r.ReadInt32());
                using (var data = new MemoryStream(r.ReadBytes((int)r.BaseStream.Length - 8)))
                using (var image = Decode(data))
                    if (new Rectangle(Point.Empty, image.Size).Contains(p) && VisiblePixel(image))
                        SetArt(new Bitmap(image), p);
            }
        }
        catch (Exception) { /* Invalid local cache. Keep the Windows cursor. */ }
    }

    public static void DrawPreview(Graphics g, int x, int y, int degrees)
    {
        if (!HasCustom) return;
        var state = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(degrees);
        float k = 52f / Math.Max(art.Width, art.Height);
        g.DrawImage(art, -art.Width*k/2, -art.Height*k/2, art.Width*k, art.Height*k);
        g.Restore(state);
    }

    public static bool Choose(Form owner)
    {
        try
        {
            using (var picker = new OpenFileDialog { Filter = "PNG / CUR|*.png;*.cur", RestoreDirectory = true })
            {
                if (picker.ShowDialog(owner) != DialogResult.OK) return false;
                Point p;
                using (var image = Import(picker.FileName, out p))
                using (var form = new Form {
                    Text = I.T("내 커서", "Custom cursor"), ClientSize = new Size(388, 408),
                    FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
                    MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = Color.White })
                {
                    var panel = new Panel { Bounds = new Rectangle(44, 48, 300, 300), Cursor = Cursors.Cross, BackColor = Color.AliceBlue };
                    var ok = new Button { Text = I.T("적용", "Apply"), Bounds = new Rectangle(196, 360, 100, 34), DialogResult = DialogResult.OK };
                    var cancel = new Button { Text = I.T("취소", "Cancel"), Bounds = new Rectangle(88, 360, 100, 34), DialogResult = DialogResult.Cancel };
                    form.Controls.AddRange(new Control[] { panel, ok, cancel, new Label {
                        Text = I.T("클릭할 지점을 그림 위에서 선택하세요.", "Click the image to set the pointer tip."),
                        TextAlign = ContentAlignment.MiddleCenter, Bounds = new Rectangle(0, 4, 388, 40) } });
                    form.AcceptButton = ok;
                    form.CancelButton = cancel;
                    float scale = 280f / Math.Max(image.Width, image.Height);
                    float left = 150 - image.Width * scale / 2, top = 150 - image.Height * scale / 2;
                    panel.Paint += (o,e) => {
                        e.Graphics.DrawImage(image, left, top, image.Width * scale, image.Height * scale);
                        float x = left + (p.X + .5f)*scale, y = top + (p.Y + .5f)*scale;
                        e.Graphics.DrawEllipse(Pens.White, x-6, y-6, 12, 12);
                        e.Graphics.DrawEllipse(Pens.Crimson, x-5, y-5, 10, 10);
                        e.Graphics.FillEllipse(Brushes.Crimson, x-1, y-1, 3, 3);
                    };
                    panel.MouseDown += (o,e) => {
                        var point = new Point((int)Math.Floor((e.X-left)/scale), (int)Math.Floor((e.Y-top)/scale));
                        if (new Rectangle(Point.Empty, image.Size).Contains(point)) p = point;
                        panel.Invalidate();
                    };
                    if (form.ShowDialog(owner) != DialogResult.OK) return false;
                    Store(image, p);
                    return true;
                }
            }
        }
        catch (Exception)
        {
            MessageBox.Show(owner, I.T("커서를 불러오거나 저장할 수 없습니다. PNG(최대 2048×2048) 또는 CUR 파일을 확인하세요.",
                "Cannot load or save this cursor. Check the PNG (up to 2048×2048) or CUR file."), "WiiDesk");
            return false;
        }
    }
}
