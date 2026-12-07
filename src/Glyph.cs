// Vẽ biểu tượng HaKey (chữ V, chữ E) bằng nét hình học khớp điểm ảnh, không dùng phông chữ, để sắc nét ở mọi cỡ.
// Dùng chung cho biểu tượng khay (Controls.cs) và file app.ico (tools\MakeIcon.cs).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace HaKey
{
    public static class Glyph
    {
        public static readonly Color ViTop = Color.FromArgb(239, 68, 68), ViBottom = Color.FromArgb(185, 28, 28);
        public static readonly Color Vi = Color.FromArgb(220, 38, 38), En = Color.FromArgb(51, 65, 85);
        static readonly Color Badge = Color.FromArgb(30, 41, 59);

        static int R(double v) { return (int)Math.Round(v, MidpointRounding.AwayFromZero); }

        public static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        /// Chữ V trong ô (x, y, w, h) đã làm tròn về điểm ảnh.
        static void DrawV(Graphics g, int x, int y, int w, int h, Brush b)
        {
            float st = Math.Max(2f, w * 0.27f);          // độ dày nét ở đỉnh
            float cx = x + w / 2f, bot = y + h;
            var pts = new[]
            {
                new PointF(x, y), new PointF(x + st, y), new PointF(cx, bot - st * 1.2f),
                new PointF(x + w - st, y), new PointF(x + w, y),
                new PointF(cx + st * 0.62f, bot), new PointF(cx - st * 0.62f, bot)
            };
            var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPolygon(b, pts);
            g.SmoothingMode = old;
        }

        /// Chữ E bằng bốn hình chữ nhật thẳng hàng điểm ảnh: không nhoè ở cỡ nhỏ.
        static void DrawE(Graphics g, int x, int y, int w, int h, Brush b)
        {
            int t = Math.Max(1, R(h * 0.2));
            if ((h - 3 * t) % 2 != 0) h++;               // hai khe giữa các nét bằng nhau
            int mid = y + (h - t) / 2;
            var old = g.SmoothingMode; g.SmoothingMode = SmoothingMode.None;
            g.FillRectangle(b, x, y, t, h);
            g.FillRectangle(b, x, y, w, t);
            g.FillRectangle(b, x, mid, Math.Max(t + 1, R(w * 0.86)), t);
            g.FillRectangle(b, x, y + h - t, w, t);
            g.SmoothingMode = old;
        }

        static void Letter(Graphics g, bool vi, double cx, double cy, double size, Brush b)
        {
            int h = R(size * 0.56);
            int w = vi ? R(size * 0.64) : R(size * 0.44);
            int x = R(cx - w / 2.0), y = R(cy - h / 2.0);
            if (vi) DrawV(g, x, y, w, h, b); else DrawE(g, x, y, w, h, b);
        }

        // ---------- Biểu tượng khay kiểu đơn sắc (như OneDrive, Telegram) ----------
        // Không nền màu: nét trắng trên thanh tác vụ tối, nét gần đen trên thanh tác vụ sáng.
        // Việt: ô đặc, chữ V khoét rỗng. Anh: ô viền mảnh, chữ E bên trong.

        /// Vẽ một lớp mặt nạ cỡ s (trắng trên nền trong suốt), trả về độ phủ từng điểm ảnh (0..255).
        static byte[] Mask(int s, Action<Graphics> draw)
        {
            using (var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    draw(g);
                }
                var a = new byte[s * s];
                for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) a[y * s + x] = bmp.GetPixel(x, y).A;
                return a;
            }
        }

        public static Color TrayInk(bool lightTaskbar) { return lightTaskbar ? Color.FromArgb(28, 28, 28) : Color.White; }

        public static Bitmap Tray(int s, bool vi, bool lightTaskbar)
        {
            int m = Math.Max(1, R(s * 0.06)), q = s - 2 * m;                    // chừa mép như biểu tượng khay của Windows
            float rad = q * 0.26f;
            int t = Math.Max(1, R(q / 13.0));                                   // độ dày viền ô kiểu Anh
            byte[] box = Mask(s, g => { using (var p = RoundRect(new RectangleF(m, m, q, q), rad)) g.FillPath(Brushes.White, p); });
            byte[] hole = vi ? null : Mask(s, g => { using (var p = RoundRect(new RectangleF(m + t, m + t, q - 2 * t, q - 2 * t), Math.Max(1f, rad - t))) g.FillPath(Brushes.White, p); });
            byte[] letter = Mask(s, g => Letter(g, vi, s / 2.0, s / 2.0, vi ? q * 1.1 : q * 1.02, Brushes.White));
            Color ink = TrayInk(lightTaskbar);
            var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
            for (int i = 0; i < s * s; i++)
            {
                double a;
                if (vi) a = box[i] / 255.0 * (1 - letter[i] / 255.0);              // ô đặc, chữ khoét rỗng
                else a = Math.Max(box[i] / 255.0 * (1 - hole[i] / 255.0), letter[i] / 255.0);   // viền + chữ
                bmp.SetPixel(i % s, i / s, Color.FromArgb(R(a * 255), ink));
            }
            return bmp;
        }

        /// Ô vuông cỡ s: đỏ chữ V (Việt) hoặc xám chữ E (Anh).
        /// app: biểu tượng chương trình (nền đỏ chuyển màu, từ 32px có chấm tròn chữ E ở góc).
        public static Bitmap Draw(int s, bool vi, bool app)
        {
            var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                float inset = s >= 32 ? s * 0.03f : 0f;
                var r = new RectangleF(inset, inset, s - 2 * inset, s - 2 * inset);
                using (GraphicsPath p = RoundRect(r, s * 0.22f))
                {
                    if (app && vi)
                        using (var bg = new LinearGradientBrush(r, ViTop, ViBottom, LinearGradientMode.ForwardDiagonal)) g.FillPath(bg, p);
                    else
                        using (var bg = new SolidBrush(vi ? Vi : En)) g.FillPath(bg, p);
                }
                bool badge = app && s >= 32;
                if (!badge) { Letter(g, vi, s / 2.0, s / 2.0, s * 1.1, Brushes.White); return bmp; }

                // Chữ V lệch lên trái, chấm tròn chữ E ở góc dưới phải
                Letter(g, true, s * 0.44, s * 0.42, s * 0.92, Brushes.White);
                float d = R(s * 0.44), bx = s - d - R(s * 0.02), by = s - d - R(s * 0.02);
                using (var ring = new SolidBrush(Color.White)) g.FillEllipse(ring, bx - s * 0.025f, by - s * 0.025f, d + s * 0.05f, d + s * 0.05f);
                using (var bb = new SolidBrush(Badge)) g.FillEllipse(bb, bx, by, d, d);
                Letter(g, false, bx + d / 2.0, by + d / 2.0, d * 0.95, Brushes.White);
            }
            return bmp;
        }
    }
}
