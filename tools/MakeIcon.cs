// Vẽ biểu tượng app.ico (16, 24, 32, 48, 64, 256 px) cho file exe.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

static class MakeIcon
{
    static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    static Bitmap Draw(int s)
    {
        var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);
            var r = new RectangleF(s * 0.03f, s * 0.03f, s * 0.94f, s * 0.94f);
            using (GraphicsPath p = Round(r, s * 0.22f))
            using (var b = new LinearGradientBrush(r, Color.FromArgb(239, 68, 68), Color.FromArgb(185, 28, 28), LinearGradientMode.ForwardDiagonal))
                g.FillPath(b, p);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using (var f = new Font("Segoe UI", s * 0.62f, FontStyle.Bold, GraphicsUnit.Pixel))
                g.DrawString("V", f, Brushes.White, new RectangleF(-s * 0.06f, s * 0.0f, s, s), sf);
            if (s >= 24)
            {
                var badge = new RectangleF(s * 0.56f, s * 0.56f, s * 0.38f, s * 0.38f);
                using (var b = new SolidBrush(Color.FromArgb(30, 41, 59))) g.FillEllipse(b, badge);
                using (var f = new Font("Segoe UI", s * 0.22f, FontStyle.Bold, GraphicsUnit.Pixel))
                    g.DrawString("e", f, Brushes.White, new RectangleF(badge.X, badge.Y - s * 0.02f, badge.Width, badge.Height), sf);
            }
        }
        return bmp;
    }

    static byte[] Dib(Bitmap bmp)
    {
        int s = bmp.Width;
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        int maskRow = ((s + 31) / 32) * 4;
        w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32); w.Write(0);
        w.Write(s * s * 4 + maskRow * s); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (int y = s - 1; y >= 0; y--)
            for (int x = 0; x < s; x++) { Color c = bmp.GetPixel(x, y); w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A); }
        w.Write(new byte[maskRow * s]);
        return ms.ToArray();
    }

    static int Main(string[] args)
    {
        int[] sizes = { 16, 24, 32, 48, 64, 256 };
        var images = new List<byte[]>();
        foreach (int s in sizes)
        {
            using (Bitmap b = Draw(s))
            {
                if (s == 256) { var ms = new MemoryStream(); b.Save(ms, ImageFormat.Png); images.Add(ms.ToArray()); }
                else images.Add(Dib(b));
            }
        }
        using (var w = new BinaryWriter(File.Create(args[0])))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] img in images) w.Write(img);
        }
        using (Bitmap b = Draw(256)) b.Save(Path.ChangeExtension(args[0], ".png"), ImageFormat.Png);
        return 0;
    }
}
