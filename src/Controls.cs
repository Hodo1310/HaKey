// Các điều khiển tự vẽ cho giao diện: công tắc, nút chọn, thẻ, nút phẳng.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HaKey
{
    static class Theme
    {
        public static float Scale = 1f;
        public static int S(float v) { return (int)Math.Round(v * Scale); }

        public static readonly Color Bg = Color.FromArgb(243, 245, 250);
        public static readonly Color Card = Color.White;
        public static readonly Color Text = Color.FromArgb(17, 24, 39);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Border = Color.FromArgb(226, 232, 240);
        public static readonly Color Primary = Color.FromArgb(37, 99, 235);
        public static readonly Color PrimaryHover = Color.FromArgb(29, 78, 216);
        public static readonly Color Vi = Color.FromArgb(220, 38, 38);
        public static readonly Color En = Color.FromArgb(51, 65, 85);
        public static readonly Color Track = Color.FromArgb(203, 213, 225);
        public static readonly Color Soft = Color.FromArgb(241, 245, 249);
        public static readonly Color Field = Color.FromArgb(248, 250, 252);
        public static readonly Color Header = Color.FromArgb(15, 23, 42);
        public static readonly Color Green = Color.FromArgb(22, 163, 74);
        public static readonly Color Cad = Color.FromArgb(124, 58, 237);

        public static void Init()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Scale = g.DpiX / 96f;
        }

        public static Font Font(float pt, FontStyle st) { return new Font("Segoe UI", pt, st, GraphicsUnit.Point); }
        public static Font Font(float pt) { return Font(pt, FontStyle.Regular); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            if (d > r.Height) d = r.Height;
            if (d > r.Width) d = r.Width;
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }

    class SmoothControl : Control
    {
        protected bool hover;
        public SmoothControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected void PaintParentBg(Graphics g)
        {
            using (var b = new SolidBrush(Parent != null ? Parent.BackColor : Theme.Card)) g.FillRectangle(b, ClientRectangle);
        }
    }

    /// Công tắc bật/tắt.
    class ToggleSwitch : SmoothControl
    {
        bool on;
        public event EventHandler Changed;
        public ToggleSwitch() { Size = new Size(Theme.S(44), Theme.S(24)); }
        public bool Checked
        {
            get { return on; }
            set { if (on != value) { on = value; Invalidate(); } }
        }
        protected override void OnClick(EventArgs e)
        {
            on = !on; Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
            base.OnClick(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; PaintParentBg(g); Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color c = on ? (hover ? Theme.PrimaryHover : Theme.Primary) : (hover ? Theme.Mix(Theme.Track, Color.Black, 0.1f) : Theme.Track);
            using (GraphicsPath p = Theme.Round(r, r.Height / 2)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
            float d = Height - Theme.S(6);
            float x = on ? Width - d - Theme.S(3) : Theme.S(3);
            using (var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0))) g.FillEllipse(sh, x, Theme.S(3) + 1, d, d);
            g.FillEllipse(Brushes.White, x, Theme.S(3), d, d);
        }
    }

    /// Nhóm nút chọn một (segmented).
    class Pills : SmoothControl
    {
        public string[] Items;
        int sel, hot = -1;
        public event EventHandler Changed;
        public Font BoldFont = Theme.Font(9f, FontStyle.Bold);
        public Pills(params string[] items) { Items = items; Font = Theme.Font(9f); }
        public int Selected { get { return sel; } set { sel = value; Invalidate(); } }

        int IndexAt(int x) { int n = Items.Length; int i = x * n / Math.Max(1, Width); return Math.Max(0, Math.Min(n - 1, i)); }
        protected override void OnMouseMove(MouseEventArgs e) { int h = IndexAt(e.X); if (h != hot) { hot = h; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = IndexAt(e.X);
            if (i != sel) { sel = i; Invalidate(); if (Changed != null) Changed(this, EventArgs.Empty); }
            base.OnMouseDown(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; PaintParentBg(g); Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath p = Theme.Round(r, Theme.S(8))) using (var b = new SolidBrush(Theme.Soft)) g.FillPath(b, p);
            int n = Items.Length;
            float w = (Width - Theme.S(6)) / (float)n;
            for (int i = 0; i < n; i++)
            {
                var cell = new RectangleF(Theme.S(3) + i * w, Theme.S(3), w, Height - Theme.S(6));
                if (i == sel)
                {
                    using (GraphicsPath p = Theme.Round(cell, Theme.S(6)))
                    {
                        using (var sh = new Pen(Color.FromArgb(30, 15, 23, 42))) { g.TranslateTransform(0, 1); g.DrawPath(sh, p); g.TranslateTransform(0, -1); }
                        g.FillPath(Brushes.White, p);
                    }
                }
                else if (i == hot)
                {
                    using (GraphicsPath p = Theme.Round(cell, Theme.S(6))) using (var b = new SolidBrush(Color.FromArgb(226, 232, 240))) g.FillPath(b, p);
                }
                TextRenderer.DrawText(g, Items[i], i == sel ? BoldFont : Font, Rectangle.Round(cell), i == sel ? Theme.Primary : Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }
        }
    }

    /// Nút bo góc.
    class FlatButton : SmoothControl
    {
        public Color Fill = Theme.Primary, HoverFill = Theme.PrimaryHover, Fore = Color.White, Outline = Color.Empty;
        public int Radius = 8;
        public FlatButton(string text) { Text = text; Font = Theme.Font(9.5f, FontStyle.Bold); }
        public static FlatButton Secondary(string text)
        {
            var b = new FlatButton(text);
            b.Fill = Color.White; b.HoverFill = Theme.Soft; b.Fore = Theme.Text; b.Outline = Theme.Border;
            return b;
        }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; PaintParentBg(g); Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath p = Theme.Round(r, Theme.S(Radius)))
            {
                using (var b = new SolidBrush(hover ? HoverFill : Fill)) g.FillPath(b, p);
                if (Outline != Color.Empty) using (var pen = new Pen(Outline)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Fore : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    /// Thẻ nền trắng bo góc.
    class Card : Panel
    {
        public Color Fill = Theme.Card;
        public Color Outline = Theme.Border;
        public int Radius = 12;
        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
        }
        public static Card FieldBox()
        {
            var c = new Card(); c.Fill = Theme.Field; c.BackColor = Theme.Field; c.Radius = 8; return c;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var b = new SolidBrush(Parent != null ? Parent.BackColor : Theme.Bg)) g.FillRectangle(b, ClientRectangle);
            Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath p = Theme.Round(r, Theme.S(Radius)))
            {
                using (var b = new SolidBrush(Fill)) g.FillPath(b, p);
                if (Outline != Color.Empty) using (var pen = new Pen(Outline)) g.DrawPath(pen, p);
            }
        }
    }

    /// Nút lớn hiện chế độ Việt / Anh.
    class ModeButton : SmoothControl
    {
        bool vi = true;
        public bool Vietnamese { get { return vi; } set { vi = value; Invalidate(); } }
        public string Hotkey = "Ctrl + Shift";
        Font big = Theme.Font(15f, FontStyle.Bold), small = Theme.Font(9f), letter = Theme.Font(17f, FontStyle.Bold);
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; PaintParentBg(g); Theme.Smooth(g);
            Color c = vi ? Theme.Vi : Theme.En;
            if (hover) c = Theme.Mix(c, Color.Black, 0.08f);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath p = Theme.Round(r, Theme.S(14)))
            using (var b = new LinearGradientBrush(r, Theme.Mix(c, Color.White, 0.08f), Theme.Mix(c, Color.Black, 0.12f), LinearGradientMode.ForwardDiagonal))
                g.FillPath(b, p);
            int d = Height - Theme.S(24);
            var circle = new Rectangle(Theme.S(14), Theme.S(12), d, d);
            using (var b = new SolidBrush(Color.FromArgb(50, 255, 255, 255))) g.FillEllipse(b, circle);
            TextRenderer.DrawText(g, vi ? "V" : "E", letter, circle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            int x = circle.Right + Theme.S(14);
            TextRenderer.DrawText(g, vi ? "TIẾNG VIỆT" : "ENGLISH", big, new Point(x, Theme.S(12)), Color.White);
            TextRenderer.DrawText(g, (vi ? "Bấm để chuyển sang tiếng Anh" : "Bấm để chuyển sang tiếng Việt") + "  ·  " + Hotkey, small,
                new Point(x + Theme.S(1), Theme.S(42)), Color.FromArgb(230, 255, 255, 255));
        }
    }

    /// Danh sách các từ bộ gõ vừa tự chọn Anh/Việt; bấm vào để đổi.
    class RecentList : SmoothControl
    {
        public List<Decision> Items = new List<Decision>();
        public event Action<Decision> Flip;
        int hot = -1;
        int RowH { get { return Theme.S(27); } }
        Font bold = Theme.Font(9.5f, FontStyle.Bold), normal = Theme.Font(8.5f);
        public RecentList() { BackColor = Theme.Card; }

        int Rows { get { return Math.Max(1, Height / RowH); } }
        int RowAt(int y) { int i = y / RowH; return i < Math.Min(Rows, Items.Count) ? i : -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int h = RowAt(e.Y); if (h != hot) { hot = h; Invalidate(); } Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = RowAt(e.Y);
            if (i >= 0 && Flip != null) Flip(Items[i]);
            base.OnMouseClick(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; PaintParentBg(g); Theme.Smooth(g);
            if (Items.Count == 0)
            {
                TextRenderer.DrawText(g, "Chưa có từ nào. Gõ thử vào ô phía trên, ví dụ: meeting, test, max.", normal, ClientRectangle, Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }
            int n = Math.Min(Rows, Items.Count);
            for (int i = 0; i < n; i++)
            {
                Decision d = Items[i];
                var row = new Rectangle(0, i * RowH, Width - 1, RowH - Theme.S(3));
                if (i == hot) using (GraphicsPath p = Theme.Round(row, Theme.S(6))) using (var b = new SolidBrush(Theme.Soft)) g.FillPath(b, p);
                var tag = new Rectangle(Theme.S(8), row.Y + Theme.S(4), Theme.S(28), row.Height - Theme.S(8));
                using (GraphicsPath p = Theme.Round(tag, Theme.S(4))) using (var b = new SolidBrush(d.English ? Theme.En : Theme.Vi)) g.FillPath(b, p);
                TextRenderer.DrawText(g, d.English ? "EN" : "VI", normal, tag, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, d.Text, bold, new Rectangle(tag.Right + Theme.S(8), row.Y, Theme.S(130), row.Height), Theme.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                string other = d.English ? "đổi thành “" + d.Viet + "”" : "đổi thành “" + d.Raw + "”";
                TextRenderer.DrawText(g, other + "  ›", normal, new Rectangle(tag.Right + Theme.S(140), row.Y, Width - tag.Right - Theme.S(150), row.Height),
                    i == hot ? Theme.Primary : Theme.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }
        }
    }

    /// Thông báo nhỏ góc màn hình khi đổi chế độ; không lấy focus.
    class Osd : Form
    {
        readonly Timer timer = new Timer();
        string text = ""; Color color = Theme.Vi;
        readonly Font font = Theme.Font(12f, FontStyle.Bold);
        public Osd()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            Size = new Size(Theme.S(190), Theme.S(50));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            timer.Tick += delegate { timer.Stop(); Hide(); };
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width, Height), Theme.S(12))) Region = new Region(p);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80 | 0x8; return cp; }
        }
        public void Flash(string t, Color c, int ms)
        {
            text = t; color = c;
            int w = Math.Max(Theme.S(190), TextRenderer.MeasureText(t, font).Width + Theme.S(40));
            if (w != Width)
            {
                Width = w;
                using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width, Height), Theme.S(12))) Region = new Region(p);
            }
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(wa.Right - Width - Theme.S(18), wa.Bottom - Height - Theme.S(18));
            if (!Visible) Show();
            Invalidate();
            timer.Stop(); timer.Interval = ms; timer.Start();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Smooth(g);
            using (var b = new SolidBrush(color)) g.FillRectangle(b, ClientRectangle);
            TextRenderer.DrawText(g, text, font, ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    static class Icons
    {
        /// Vẽ biểu tượng khay: ô đỏ chữ V (Việt) hoặc ô xám chữ E (Anh).
        public static Icon Tray(bool vi)
        {
            int s = SystemInformation.SmallIconSize.Width;
            using (var bmp = new Bitmap(s, s))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, s - 0.5f, s - 0.5f), s * 0.22f))
                    using (var b = new SolidBrush(vi ? Theme.Vi : Theme.En)) g.FillPath(b, p);
                    using (var f = new Font("Segoe UI", s * 0.66f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString(vi ? "V" : "E", f, Brushes.White, new RectangleF(0, s * 0.03f, s, s), sf);
                }
                IntPtr h = bmp.GetHicon();
                Icon ic = (Icon)Icon.FromHandle(h).Clone();
                Native.DestroyIcon(h);
                return ic;
            }
        }
    }
}
