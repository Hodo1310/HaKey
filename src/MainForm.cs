// Bảng điều khiển chính.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HaKey
{
    class MainForm : Form
    {
        readonly AppCore core;
        Panel header, footer;
        Pills tabs;
        readonly List<Panel> pages = new List<Panel>();

        // Trang Bộ gõ
        ModeButton mode;
        Pills charset;
        Label charsetHint, clipSummary, methodLabel;
        ToggleSwitch tModern, tStartup, tOsd, tAuto, tCap, tUndo;
        // Trang Anh-Việt
        RecentList recent;
        TextBox tryBox, enBox, viBox;
        // Trang Chuyển mã
        Pills convFrom, convTo, convCase;
        ToggleSwitch tNoMarks, tKeepNames;
        Label convStatus, caseHint;
        TextBox convIn, convOut;
        // Trang Cài đặt
        Pills method, otherCharset, hotkey;
        Label installStatus, footerText, toast;
        FlatButton installBtn, uninstallBtn, footerBtn;

        readonly Timer saveTimer = new Timer(), toastTimer = new Timer(), macroTimer = new Timer();
        // Gõ tắt, phần mềm, cập nhật
        ToggleSwitch tPerApp, tAutoUpdate, tMacro;
        Label appsSummary, updateStatus;
        FlatButton updateBtn;
        TextBox macroBox;
        public const int PageTyping = 0, PageAuto = 1, PageMacro = 2, PageConvert = 3, PageSettings = 4;
        bool loading;

        const int HK_CONVERT = 1, HK_TOOL = 2;
        const uint MOD_CTRL_SHIFT = 0x2 | 0x4 | 0x4000;
        public bool HotkeysOk;

        static int S(float v) { return Theme.S(v); }
        const int W = 460, H = 640;

        public MainForm(AppCore core)
        {
            this.core = core;
            Text = Installer.AppName;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(S(W), S(H));
            BackColor = Theme.Bg;
            Font = Theme.Font(9.5f);
            ShowInTaskbar = true;
            KeyPreview = true;
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BuildHeader();
            BuildTabs();
            pages.Add(BuildTypingPage());
            pages.Add(BuildAutoPage());
            pages.Add(BuildMacroPage());
            pages.Add(BuildConvertPage());
            pages.Add(BuildSettingsPage());
            BuildFooter();
            foreach (Panel p in pages) Controls.Add(p);
            ShowPage(0);
            saveTimer.Interval = 700;
            saveTimer.Tick += delegate { saveTimer.Stop(); SaveListsFromBoxes(); };
            toastTimer.Interval = 3000;
            toastTimer.Tick += delegate { toastTimer.Stop(); toast.Visible = false; };
            RefreshAll();
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }  // bóng đổ
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int round = 2; Native.DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch { }
            // Phím tắt giống UniKey: Ctrl+Shift+F9 chuyển mã nhanh, Ctrl+Shift+F6 mở công cụ chuyển mã
            HotkeysOk = Native.RegisterHotKey(Handle, HK_CONVERT, MOD_CTRL_SHIFT, 0x78);
            Native.RegisterHotKey(Handle, HK_TOOL, MOD_CTRL_SHIFT, 0x75);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            Native.UnregisterHotKey(Handle, HK_CONVERT);
            Native.UnregisterHotKey(Handle, HK_TOOL);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == HK_CONVERT) core.ConvertClipboardNow();
                else if (id == HK_TOOL) { ShowMain(); ShowPage(PageConvert); }
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !core.Exiting) { e.Cancel = true; Hide(); SaveListsFromBoxes(); SaveMacrosFromBox(); }
            base.OnFormClosing(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Hide(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.Border)) e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        // ---------- Dựng giao diện ----------
        static Label Lbl(Control parent, string text, int x, int y, int w, int h, Font f, Color c)
        {
            var l = new Label();
            l.Text = text; l.Font = f; l.ForeColor = c; l.AutoSize = false;
            l.Bounds = new Rectangle(S(x), S(y), S(w), S(h));
            l.BackColor = parent.BackColor;
            parent.Controls.Add(l);
            return l;
        }

        static T Put<T>(Control parent, T c, int x, int y, int w, int h) where T : Control
        {
            c.Bounds = new Rectangle(S(x), S(y), S(w), S(h));
            parent.Controls.Add(c);
            return c;
        }

        static Card NewCard(Control parent, int x, int y, int w, int h)
        {
            return Put(parent, new Card(), x, y, w, h);
        }

        static TextBox Field(Control parent, int x, int y, int w, int h, bool multi)
        {
            Card box = Put(parent, Card.FieldBox(), x, y, w, h);
            var t = new TextBox();
            t.BorderStyle = BorderStyle.None; t.BackColor = Theme.Field; t.ForeColor = Theme.Text;
            t.Multiline = multi; t.Font = Theme.Font(10f);
            if (multi) { t.ScrollBars = ScrollBars.None; t.AcceptsReturn = true; t.WordWrap = true; }
            int pad = S(8);
            int th = multi ? box.Height - pad * 2 : t.PreferredHeight;
            t.Bounds = new Rectangle(pad, multi ? pad : (box.Height - th) / 2, box.Width - pad * 2, th);
            box.Controls.Add(t);
            return t;
        }

        static void Cue(TextBox t, string text) { Native.SendMessage(t.Handle, 0x1501, new IntPtr(1), System.Runtime.InteropServices.Marshal.StringToHGlobalUni(text)); }

        static Label Link(Control parent, string text, int x, int y, int w, int h, EventHandler click)
        {
            Label l = Lbl(parent, text, x, y, w, h, Theme.Font(9f, FontStyle.Bold), Theme.Primary);
            l.Cursor = Cursors.Hand;
            l.Click += click;
            return l;
        }

        void BuildHeader()
        {
            header = new Panel();
            header.Bounds = new Rectangle(0, 0, S(W), S(56));
            header.BackColor = Theme.Header;
            header.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics; Theme.Smooth(g);
                var logo = new Rectangle(S(16), S(12), S(32), S(32));
                using (var p = Theme.Round(logo, S(8))) using (var b = new SolidBrush(Theme.Vi)) g.FillPath(b, p);
                TextRenderer.DrawText(g, "V", Theme.Font(13f, FontStyle.Bold), logo, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, Installer.AppName, Theme.Font(12.5f, FontStyle.Bold), new Point(S(56), S(8)), Color.White);
                TextRenderer.DrawText(g, "Bộ gõ tiếng Việt tự nhận tiếng Anh", Theme.Font(8.5f), new Point(S(57), S(31)), Color.FromArgb(148, 163, 184));
            };
            header.MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) { Native.ReleaseCapture(); Native.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); }
            };
            var close = new FlatButton("✕");
            close.Fill = Theme.Header; close.HoverFill = Color.FromArgb(220, 38, 38); close.Font = Theme.Font(10f); close.Radius = 6;
            close.Bounds = new Rectangle(S(W - 48), S(12), S(34), S(32));
            close.Click += delegate { Hide(); SaveListsFromBoxes(); };
            var min = new FlatButton("—");
            min.Fill = Theme.Header; min.HoverFill = Color.FromArgb(51, 65, 85); min.Font = Theme.Font(10f); min.Radius = 6;
            min.Bounds = new Rectangle(S(W - 86), S(12), S(34), S(32));
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            header.Controls.Add(close); header.Controls.Add(min);
            Controls.Add(header);
        }

        void BuildTabs()
        {
            tabs = Put(this, new Pills("Bộ gõ", "Anh ↔ Việt", "Gõ tắt", "Chuyển mã", "Cài đặt"), 16, 68, W - 32, 36);
            tabs.Font = Theme.Font(9.5f); tabs.BoldFont = Theme.Font(9.5f, FontStyle.Bold);
            tabs.BackColor = Theme.Bg;
            tabs.Changed += delegate { ShowPage(tabs.Selected); };
        }

        Panel NewPage()
        {
            var p = new Panel();
            p.Bounds = new Rectangle(0, S(114), S(W), S(H - 114 - 52));
            p.BackColor = Theme.Bg;
            p.Visible = false;
            return p;
        }

        public void ShowPage(int i)
        {
            tabs.Selected = i;
            for (int k = 0; k < pages.Count; k++) pages[k].Visible = k == i;
        }

        // ----- Trang 1: Bộ gõ -----
        Panel BuildTypingPage()
        {
            Panel page = NewPage();
            mode = Put(page, new ModeButton(), 16, 0, W - 32, 72);
            mode.Click += delegate { core.Typer.Toggle(); };

            Card c1 = NewCard(page, 16, 84, W - 32, 116);
            Lbl(c1, "Bảng mã", 16, 9, 160, 22, Theme.Font(10f, FontStyle.Bold), Theme.Text);
            methodLabel = Lbl(c1, "", 180, 11, W - 228, 20, Theme.Font(8.5f), Theme.Muted);
            methodLabel.TextAlign = ContentAlignment.TopRight;
            charset = Put(c1, new Pills("Unicode", "TCVN3 (ABC)"), 16, 36, W - 64, 40);
            charset.Font = Theme.Font(10.5f); charset.BoldFont = Theme.Font(10.5f, FontStyle.Bold);
            charset.Changed += delegate
            {
                if (loading) return;
                Settings.Charset = charset.Selected == 1 ? Charset.TCVN3 : Charset.Unicode; Changed();
            };
            charsetHint = Lbl(c1, "", 16, 82, W - 64, 28, Theme.Font(8.5f), Theme.Muted);

            Card c2 = NewCard(page, 16, 212, W - 32, 104);
            Lbl(c2, "Chuyển mã clipboard", 16, 9, 220, 22, Theme.Font(10f, FontStyle.Bold), Theme.Text);
            Link(c2, "Tuỳ chỉnh ›", W - 32 - 16 - 100, 10, 100, 20, delegate { ShowPage(PageConvert); }).TextAlign = ContentAlignment.TopRight;
            clipSummary = Lbl(c2, "", 16, 38, 230, 22, Theme.Font(10f, FontStyle.Bold), Theme.Primary);
            Lbl(c2, "Ctrl+C  →  Ctrl+Shift+F9  →  Ctrl+V", 16, 62, 236, 36, Theme.Font(8.5f), Theme.Muted);
            var go = Put(c2, new FlatButton("Chuyển ngay"), W - 32 - 16 - 140, 42, 140, 40);
            go.Click += delegate { core.ConvertClipboardNow(); };

            Card c3 = NewCard(page, 16, 324, W - 32, 148);
            tCap = OptionRow(c3, 4, "Tự viết hoa đầu câu", "sau . ! ? và Enter");
            tCap.Changed += delegate { Settings.AutoCap = tCap.Checked; Changed(); };
            tUndo = OptionRow(c3, 32, "Xoá lùi từng phím", "Đăng ⌫ thành Đang");
            tUndo.Changed += delegate { Settings.UndoBackspace = tUndo.Checked; Changed(); };
            tModern = OptionRow(c3, 60, "Bỏ dấu kiểu mới", "hoà, thuỷ");
            tModern.Changed += delegate { Settings.ModernTone = tModern.Checked; Changed(); };
            tStartup = OptionRow(c3, 88, "Khởi động cùng Windows", "chạy nền khi mở máy");
            tStartup.Changed += delegate { Settings.Startup = tStartup.Checked; Installer.SetStartup(Settings.Startup); Changed(); };
            tOsd = OptionRow(c3, 116, "Hiện thông báo nhỏ", "khi đổi Việt/Anh");
            tOsd.Changed += delegate { Settings.ShowOsd = tOsd.Checked; Changed(); };
            return page;
        }

        /// Một dòng tuỳ chọn: tên đậm, ghi chú nhỏ bên cạnh, công tắc bên phải.
        ToggleSwitch OptionRow(Card card, int y, string title, string hint)
        {
            Lbl(card, title, 16, y, 176, 28, Theme.Font(9.5f, FontStyle.Bold), Theme.Text).TextAlign = ContentAlignment.MiddleLeft;
            Lbl(card, hint, 194, y, 160, 28, Theme.Font(8.5f), Theme.Muted).TextAlign = ContentAlignment.MiddleLeft;
            return Put(card, new ToggleSwitch(), W - 32 - 16 - 44, y + 3, 44, 22);
        }

        // ----- Trang 2: Anh ↔ Việt -----
        Panel BuildAutoPage()
        {
            Panel page = NewPage();
            Card c1 = NewCard(page, 16, 0, W - 32, 112);
            c1.Fill = Color.FromArgb(239, 246, 255); c1.BackColor = c1.Fill; c1.Outline = Color.FromArgb(191, 219, 254);
            Lbl(c1, "Tự nhận tiếng Anh / tiếng Việt", 16, 10, 320, 24, Theme.Font(10.5f, FontStyle.Bold), Theme.Primary);
            tAuto = Put(c1, new ToggleSwitch(), W - 32 - 16 - 44, 10, 44, 24);
            tAuto.Changed += delegate { Settings.AutoEnglish = tAuto.Checked; Changed(); };
            Lbl(c1, "Gõ “meeting” vẫn ra meeting, gõ “tieengs” ra tiếng. Từ gõ kiểu nào cũng có nghĩa " +
                    "(max / mã, car / cả) thì bộ gõ xem từ đứng trước là Anh hay Việt. " +
                    "Chọn sai thì bấm vào từ đó ở danh sách dưới, lần sau bộ gõ sẽ nhớ.",
                16, 38, W - 64, 68, Theme.Font(9f), Color.FromArgb(30, 64, 175));

            tryBox = Field(page, 16, 122, W - 32, 40, false);
            tryBox.HandleCreated += delegate { Cue(tryBox, "Gõ thử ở đây: ngayf mai cos meeting ddaays"); };

            Card c2 = NewCard(page, 16, 172, W - 32, 150);
            Lbl(c2, "Vừa tự chọn", 16, 9, 200, 22, Theme.Font(10f, FontStyle.Bold), Theme.Text);
            Lbl(c2, "bấm vào một dòng để đổi và ghi nhớ", 200, 11, W - 248, 20, Theme.Font(8.5f), Theme.Muted).TextAlign = ContentAlignment.TopRight;
            recent = Put(c2, new RecentList(), 8, 36, W - 48, 108);
            recent.Items = core.Typer.Recent;
            recent.Flip += FlipWord;

            Card c3 = NewCard(page, 16, 332, W - 32, 142);
            Lbl(c3, "Luôn giữ tiếng Anh", 16, 9, 190, 20, Theme.Font(9.5f, FontStyle.Bold), Theme.En);
            Lbl(c3, "Luôn giữ tiếng Việt", 222, 9, 190, 20, Theme.Font(9.5f, FontStyle.Bold), Theme.Vi);
            enBox = Field(c3, 16, 32, 190, 100, true);
            viBox = Field(c3, 222, 32, 190, 100, true);
            enBox.TextChanged += delegate { if (!loading) { saveTimer.Stop(); saveTimer.Start(); } };
            viBox.TextChanged += delegate { if (!loading) { saveTimer.Stop(); saveTimer.Start(); } };
            return page;
        }

        // ----- Trang 3: Chuyển mã (giống công cụ của UniKey) -----
        Panel BuildConvertPage()
        {
            Panel page = NewPage();
            Card c = NewCard(page, 16, 0, W - 32, 300);
            Lbl(c, "Chuyển mã clipboard", 16, 9, 220, 22, Theme.Font(10.5f, FontStyle.Bold), Theme.Text);
            Lbl(c, "Ctrl+Shift+F9 ở mọi nơi", 230, 11, W - 278, 20, Theme.Font(8.5f), Theme.Muted).TextAlign = ContentAlignment.TopRight;

            Lbl(c, "Nguồn", 16, 38, 56, 32, Theme.Font(9.5f, FontStyle.Bold), Theme.Muted).TextAlign = ContentAlignment.MiddleLeft;
            convFrom = Put(c, new Pills(ClipConv.FromNames), 72, 38, 290, 32);
            convFrom.Changed += delegate { if (loading) return; Settings.ConvFrom = convFrom.Selected; ConvChanged(); };
            Lbl(c, "Đích", 16, 76, 56, 32, Theme.Font(9.5f, FontStyle.Bold), Theme.Muted).TextAlign = ContentAlignment.MiddleLeft;
            convTo = Put(c, new Pills(ClipConv.ToNames), 72, 76, 290, 32);
            convTo.Changed += delegate { if (loading) return; Settings.ConvTo = convTo.Selected; Settings.ConvNoMarks = false; ConvChanged(); };
            var swap = Put(c, FlatButton.Secondary("⇅"), W - 32 - 16 - 42, 55, 42, 36);
            swap.Font = Theme.Font(13f, FontStyle.Bold);
            swap.Click += delegate { SwapConv(); };

            Lbl(c, "Chữ", 16, 114, 56, 32, Theme.Font(9.5f, FontStyle.Bold), Theme.Muted).TextAlign = ContentAlignment.MiddleLeft;
            convCase = Put(c, new Pills(ClipConv.CaseNames), 72, 114, W - 32 - 16 - 72, 32);
            convCase.Changed += delegate { if (loading) return; Settings.ConvCase = convCase.Selected; ConvChanged(); };
            caseHint = Lbl(c, "", 72, 148, W - 32 - 16 - 72, 18, Theme.Font(8f), Theme.Muted);

            tKeepNames = Put(c, new ToggleSwitch(), 16, 172, 44, 24);
            tKeepNames.Changed += delegate { Settings.ConvKeepNames = tKeepNames.Checked; ConvChanged(); };
            Lbl(c, "Giữ tên riêng, viết tắt", 66, 170, 160, 28, Theme.Font(9f, FontStyle.Bold), Theme.Text).TextAlign = ContentAlignment.MiddleLeft;
            Link(c, "Danh sách ›", 226, 175, 90, 20, delegate { EditNames(); });
            Lbl(c, "Bỏ dấu", 300, 170, 56, 28, Theme.Font(9f, FontStyle.Bold), Theme.Text).TextAlign = ContentAlignment.MiddleRight;
            tNoMarks = Put(c, new ToggleSwitch(), W - 32 - 16 - 44, 172, 44, 24);
            tNoMarks.Changed += delegate { Settings.ConvNoMarks = tNoMarks.Checked; ConvChanged(); };

            var run = Put(c, new FlatButton("Chuyển mã clipboard"), 16, 208, W - 64, 44);
            run.Font = Theme.Font(10.5f, FontStyle.Bold);
            run.Click += delegate { core.ConvertClipboardNow(); };
            convStatus = Lbl(c, "", 16, 256, W - 64, 38, Theme.Font(8.5f), Theme.Muted);

            Card c2 = NewCard(page, 16, 310, W - 32, 164);
            Lbl(c2, "Xem trước", 16, 8, 200, 22, Theme.Font(10f, FontStyle.Bold), Theme.Text);
            var paste = Put(c2, FlatButton.Secondary("Dán"), W - 32 - 16 - 150, 5, 70, 26);
            paste.Font = Theme.Font(9f, FontStyle.Bold);
            paste.Click += delegate { try { if (Clipboard.ContainsText()) convIn.Text = Clipboard.GetText(); } catch { } };
            var copy = Put(c2, new FlatButton("Chép"), W - 32 - 16 - 72, 5, 72, 26);
            copy.Font = Theme.Font(9f, FontStyle.Bold);
            copy.Click += delegate
            {
                try { if (convOut.Text.Length > 0) { Clipboard.SetText(convOut.Text); ShowToast("Đã chép kết quả."); } } catch { }
            };
            convIn = Field(c2, 16, 36, W - 64, 58, true);
            convIn.TextChanged += delegate { Preview(); };
            convIn.HandleCreated += delegate { Cue(convIn, "Dán chữ vào đây để xem trước"); };
            convOut = Field(c2, 16, 100, W - 64, 58, true);
            convOut.ReadOnly = true;
            return page;
        }

        static readonly string[] CaseHints = {
            "Giữ nguyên chữ hoa, chữ thường như bản gốc.",
            "VIẾT HOA TẤT CẢ.",
            "viết thường tất cả (vẫn giữ tên riêng nếu bật bên dưới).",
            "Viết hoa đầu câu, còn lại viết thường.",
            "Viết Hoa Chữ Đầu Mỗi Từ." };

        void EditNames()
        {
            using (var f = new Form())
            {
                f.Text = "Tên riêng luôn viết hoa";
                f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MinimizeBox = false; f.MaximizeBox = false;
                f.StartPosition = FormStartPosition.CenterParent; f.ShowInTaskbar = false;
                f.ClientSize = new Size(S(380), S(460)); f.BackColor = Theme.Bg; f.Font = Theme.Font(9.5f);
                var tip = new Label();
                tip.Text = "Mỗi dòng một tên hoặc cụm từ, viết đúng như muốn hiện ra (ví dụ: Hà Nội, Sông Đà, Ủy ban nhân dân). " +
                           "Chữ viết tắt như UBND, TCVN tự giữ nguyên, không cần thêm.";
                tip.Bounds = new Rectangle(S(12), S(10), S(356), S(54)); tip.ForeColor = Theme.Muted;
                var box = new TextBox();
                box.Multiline = true; box.ScrollBars = ScrollBars.Vertical; box.AcceptsReturn = true; box.Font = Theme.Font(10f);
                box.Bounds = new Rectangle(S(12), S(68), S(356), S(332));
                box.Text = string.Join(Environment.NewLine, TextCase.Names.ToArray());
                var save = new FlatButton("Lưu"); save.Bounds = new Rectangle(S(12), S(410), S(170), S(38));
                var reset = FlatButton.Secondary("Về mặc định"); reset.Bounds = new Rectangle(S(198), S(410), S(170), S(38));
                save.Click += delegate
                {
                    TextCase.Names.Clear();
                    foreach (string line in box.Text.Split(new[] { (char)13, (char)10 }, StringSplitOptions.RemoveEmptyEntries))
                        if (line.Trim().Length > 0) TextCase.Names.Add(line.Trim());
                    Settings.SaveNames();
                    f.DialogResult = DialogResult.OK;
                };
                reset.Click += delegate { box.Text = string.Join(Environment.NewLine, TextCase.DefaultNames); };
                f.Controls.Add(tip); f.Controls.Add(box); f.Controls.Add(save); f.Controls.Add(reset);
                if (f.ShowDialog(this) == DialogResult.OK) { ShowToast("Đã lưu " + TextCase.Names.Count + " tên riêng."); Preview(); }
            }
        }

        // ----- Trang 4: Cài đặt -----
        Panel BuildSettingsPage()
        {
            Panel page = NewPage();
            Card c0 = NewCard(page, 16, 0, W - 32, 140);
            SettingRow(c0, 8, "Kiểu gõ");
            method = Put(c0, new Pills("Telex", "VNI"), W - 32 - 16 - 200, 8, 200, 32);
            method.Changed += delegate { if (loading) return; Settings.Method = (InputMethod)method.Selected; Changed(); };
            SettingRow(c0, 52, "Bảng mã khác");
            otherCharset = Put(c0, new Pills("Unicode tổ hợp", "VNI Windows"), W - 32 - 16 - 200, 52, 200, 32);
            otherCharset.Changed += delegate
            {
                if (loading) return;
                Settings.Charset = otherCharset.Selected == 0 ? Charset.UnicodeCompound : Charset.VNIWin; Changed();
            };
            SettingRow(c0, 96, "Phím đổi Việt/Anh");
            hotkey = Put(c0, new Pills("Ctrl + Shift", "Alt + Z"), W - 32 - 16 - 200, 96, 200, 32);
            hotkey.Changed += delegate { if (loading) return; Settings.HotkeyAltZ = hotkey.Selected == 1; Changed(); };

            // Nhớ Việt/Anh theo phần mềm
            Card c1 = NewCard(page, 16, 152, W - 32, 118);
            Lbl(c1, "Việt/Anh theo phần mềm", 16, 9, 300, 22, Theme.Font(10f, FontStyle.Bold), Theme.Text);
            tPerApp = Put(c1, new ToggleSwitch(), W - 32 - 16 - 44, 9, 44, 24);
            tPerApp.Changed += delegate { Settings.PerApp = tPerApp.Checked; Changed(); };
            Lbl(c1, "Phần mềm trong danh sách tự đổi theo danh sách. Phần mềm khác gõ theo chế độ bạn tự chọn bằng phím tắt.",
                16, 34, W - 64, 36, Theme.Font(8.5f), Theme.Muted);
            appsSummary = Lbl(c1, "", 16, 70, W - 64, 20, Theme.Font(8.5f), Theme.Text);
            appsSummary.AutoEllipsis = true;
            Link(c1, "Chọn phần mềm đang mở ›", 16, 92, 200, 20, delegate { PickApps(); });
            Link(c1, "Sửa danh sách ›", W - 32 - 16 - 110, 92, 110, 20, delegate { EditApps(); }).TextAlign = ContentAlignment.TopRight;

            // Cài đặt, gỡ, cập nhật
            Card c2 = NewCard(page, 16, 282, W - 32, 192);
            Lbl(c2, "Cài vào máy", 16, 9, 200, 22, Theme.Font(10f, FontStyle.Bold), Theme.Text);
            Lbl(c2, "Phiên bản " + Installer.Version, 200, 11, W - 248, 20, Theme.Font(8.5f), Theme.Muted).TextAlign = ContentAlignment.TopRight;
            installStatus = Lbl(c2, "", 16, 34, W - 64, 40, Theme.Font(8.5f), Theme.Muted);
            installBtn = Put(c2, new FlatButton("Cài đặt"), 16, 76, 190, 36);
            installBtn.Click += delegate { core.InstallAndRestart(); };
            uninstallBtn = Put(c2, FlatButton.Secondary("Gỡ cài đặt"), 222, 76, 190, 36);
            uninstallBtn.Click += delegate { core.UninstallAndExit(); };
            updateBtn = Put(c2, FlatButton.Secondary("Kiểm tra bản mới"), 16, 124, 190, 34);
            updateBtn.Click += delegate
            {
                if (core.PendingUpdate != null) core.InstallUpdate();
                else { updateStatus.Text = "Đang kiểm tra..."; core.CheckUpdate(true); }
            };
            Lbl(c2, "Tự báo bản mới", 222, 124, 130, 34, Theme.Font(9f, FontStyle.Bold), Theme.Text).TextAlign = ContentAlignment.MiddleLeft;
            tAutoUpdate = Put(c2, new ToggleSwitch(), W - 32 - 16 - 44, 129, 44, 24);
            tAutoUpdate.Changed += delegate { Settings.AutoUpdate = tAutoUpdate.Checked; Changed(); };
            updateStatus = Lbl(c2, "", 16, 162, W - 64, 24, Theme.Font(8.5f), Theme.Muted);
            return page;
        }

        /// Đã kiểm tra bản mới: hiện kết quả ở tab Cài đặt.
        public void SetUpdateStatus(UpdateInfo info, string message, bool manual)
        {
            if (info != null)
            {
                updateBtn.Text = "Cập nhật lên " + info.Version;
                updateBtn.Fill = Theme.Primary; updateBtn.HoverFill = Theme.PrimaryHover; updateBtn.Fore = Color.White; updateBtn.Outline = Color.Empty;
                updateStatus.Text = message ?? ("Có bản " + info.Version + " mới. Bấm nút bên trên để tải và cài.");
                updateStatus.ForeColor = Theme.Green;
            }
            else if (manual)
            {
                updateStatus.Text = message == null ? "Bạn đang dùng bản mới nhất (" + Installer.Version + ")." : "Không kiểm tra được: " + message;
                updateStatus.ForeColor = message == null ? Theme.Green : Theme.Vi;
            }
            updateBtn.Invalidate();
        }

        // ----- Trang Gõ tắt -----
        Panel BuildMacroPage()
        {
            Panel page = NewPage();
            Card c1 = NewCard(page, 16, 0, W - 32, 100);
            Lbl(c1, "Gõ tắt", 16, 10, 200, 24, Theme.Font(10.5f, FontStyle.Bold), Theme.Text);
            tMacro = Put(c1, new ToggleSwitch(), W - 32 - 16 - 44, 10, 44, 24);
            tMacro.Changed += delegate { Settings.MacroEnabled = tMacro.Checked; Changed(); };
            Lbl(c1, "Gõ cụm bên trái rồi bấm cách hoặc dấu câu, bộ gõ thay bằng cụm bên phải. " +
                    "Viết hoa chữ đầu thì cụm thay cũng viết hoa: Ko → Không, KO → KHÔNG.", 16, 38, W - 64, 56, Theme.Font(8.5f), Theme.Muted);

            Card c2 = NewCard(page, 16, 112, W - 32, 362);
            Lbl(c2, "Mỗi dòng một cụm:  ko = không", 16, 9, 260, 22, Theme.Font(9.5f, FontStyle.Bold), Theme.Text);
            var reset = Put(c2, FlatButton.Secondary("Về mặc định"), W - 32 - 16 - 110, 5, 110, 28);
            reset.Font = Theme.Font(9f, FontStyle.Bold);
            reset.Click += delegate { macroBox.Text = Settings.DefaultMacros.Replace("\n", Environment.NewLine); };
            macroBox = Field(c2, 16, 40, W - 64, 312, true);
            macroBox.ScrollBars = ScrollBars.Vertical;
            macroBox.TextChanged += delegate { if (!loading) { macroTimer.Stop(); macroTimer.Start(); } };
            macroTimer.Interval = 700;
            macroTimer.Tick += delegate { macroTimer.Stop(); SaveMacrosFromBox(); };
            return page;
        }

        void SaveMacrosFromBox()
        {
            if (macroBox == null) return;
            Settings.SetMacrosText(macroBox.Text);
            Settings.SaveMacros();
        }

        /// Hộp sửa danh sách dạng văn bản, dùng cho danh sách phần mềm.
        string EditText(string title, string tip, string text, string defaults)
        {
            using (var f = new Form())
            {
                f.Text = title;
                f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MinimizeBox = false; f.MaximizeBox = false;
                f.StartPosition = FormStartPosition.CenterParent; f.ShowInTaskbar = false;
                f.ClientSize = new Size(S(380), S(460)); f.BackColor = Theme.Bg; f.Font = Theme.Font(9.5f);
                var tipLbl = new Label();
                tipLbl.Text = tip; tipLbl.Bounds = new Rectangle(S(12), S(10), S(356), S(54)); tipLbl.ForeColor = Theme.Muted;
                var box = new TextBox();
                box.Multiline = true; box.ScrollBars = ScrollBars.Vertical; box.AcceptsReturn = true; box.Font = Theme.Font(10f);
                box.Bounds = new Rectangle(S(12), S(68), S(356), S(332));
                box.Text = text.Replace("\r", "").Replace("\n", Environment.NewLine);
                var save = new FlatButton("Lưu"); save.Bounds = new Rectangle(S(12), S(410), S(170), S(38));
                var reset = FlatButton.Secondary("Về mặc định"); reset.Bounds = new Rectangle(S(198), S(410), S(170), S(38));
                save.Click += delegate { f.DialogResult = DialogResult.OK; };
                reset.Click += delegate { box.Text = defaults.Replace("\n", Environment.NewLine); };
                f.Controls.Add(tipLbl); f.Controls.Add(box); f.Controls.Add(save); f.Controls.Add(reset);
                return f.ShowDialog(this) == DialogResult.OK ? box.Text : null;
            }
        }

        void EditApps()
        {
            string t = EditText("Việt/Anh theo phần mềm",
                "Mỗi dòng: tên phần mềm = English, Việt, Game hoặc CAD. Tên phần mềm là tên file chạy, không cần .exe " +
                "(acad là AutoCAD, winword là Word, excel, zalo...).",
                Settings.AppsText, Settings.DefaultAppModes);
            if (t == null) return;
            Settings.SetAppsText(t);
            Settings.SaveApps();
            RefreshAll();
            ShowToast("Đã lưu danh sách " + Settings.AppModes.Count + " phần mềm.");
        }

        /// Phần mềm đang mở cửa sổ (tên file chạy viết thường → tiêu đề cửa sổ), bỏ HaKey và phần vỏ Windows.
        static SortedDictionary<string, string> RunningApps()
        {
            // Duyệt mọi cửa sổ đang hiện (không dùng Process.MainWindowHandle: phần mềm nhiều tiến trình như Claude,
            // ChatGPT, Zalo hay báo trống nên lúc có lúc không trong danh sách). Tên phần mềm lấy như lúc bắt phím.
            var d = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string own = System.Diagnostics.Process.GetCurrentProcess().ProcessName.ToLowerInvariant();
            var names = new Dictionary<uint, string>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                try
                {
                    if (!Native.IsWindowVisible(h) || Native.GetWindow(h, 4 /* GW_OWNER */) != IntPtr.Zero) return true;
                    int cloaked;
                    if (Native.DwmGetWindowAttribute(h, 14 /* DWMWA_CLOAKED */, out cloaked, 4) == 0 && cloaked != 0) return true;
                    var sb = new System.Text.StringBuilder(256);
                    if (Native.GetWindowText(h, sb, 256) == 0) return true;
                    uint pid; Native.GetWindowThreadProcessId(h, out pid);
                    string name;
                    if (!names.TryGetValue(pid, out name)) { name = Typer.FastProcessName(pid); names[pid] = name; }
                    if (name == null || name == own || name == "explorer" || name == "shellexperiencehost" || name == "searchhost"
                        || name == "textinputhost" || name == "applicationframehost" || name == "systemsettings") return true;
                    if (!d.ContainsKey(name)) d[name] = sb.ToString();
                }
                catch { }
                return true;
            }, IntPtr.Zero);
            return d;
        }

        /// Chụp hộp chọn phần mềm ra ảnh (dùng cho --snap khi kiểm tra giao diện).
        public void SnapPickApps(string path)
        {
            var t = new Timer(); t.Interval = 300;
            t.Tick += delegate
            {
                t.Stop();
                foreach (Form f in Application.OpenForms)
                {
                    if (f == this) continue;
                    using (var bmp = new Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                        bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    f.Close();
                    break;
                }
            };
            t.Start();
            PickApps();
            t.Dispose();
        }

        /// Hộp chọn phần mềm đang mở (và phần mềm đã có trong danh sách) để đặt gõ tiếng Anh hay tiếng Việt.
        void PickApps()
        {
            bool changed = false;
            using (var f = new Form())
            {
                f.Text = "Chọn phần mềm";
                f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MinimizeBox = false; f.MaximizeBox = false;
                f.StartPosition = FormStartPosition.CenterParent; f.ShowInTaskbar = false;
                f.ClientSize = new Size(S(420), S(480)); f.BackColor = Theme.Bg; f.Font = Theme.Font(9.5f);
                var tip = new Label();
                tip.Text = "Mở phần mềm cần đặt trước, chọn nó trong danh sách rồi bấm một kiểu gõ. " +
                           "Game: gõ tiếng Anh, Enter mở chat thì gõ tiếng Việt, Enter gửi hoặc Esc thì về tiếng Anh. " +
                           "CAD: gõ lệnh tiếng Anh, sửa chữ MTEXT, TEXT thì gõ tiếng Việt.";
                tip.Bounds = new Rectangle(S(12), S(10), S(396), S(76)); tip.ForeColor = Theme.Muted;
                var list = new ListView();
                list.View = View.Details; list.FullRowSelect = true; list.MultiSelect = true; list.HideSelection = false;
                list.HeaderStyle = ColumnHeaderStyle.Nonclickable; list.Font = Theme.Font(9.5f);
                list.Bounds = new Rectangle(S(12), S(90), S(396), S(282));
                list.Columns.Add("Phần mềm", S(110));
                list.Columns.Add("Cửa sổ", S(196));
                list.Columns.Add("Gõ", S(64));

                Action fill = delegate
                {
                    var keep = new HashSet<string>();
                    foreach (ListViewItem it in list.SelectedItems) keep.Add(it.Text);
                    list.BeginUpdate();
                    list.Items.Clear();
                    var running = RunningApps();
                    var names = new SortedDictionary<string, string>(running, StringComparer.OrdinalIgnoreCase);
                    foreach (string k in Settings.AppModes.Keys) if (!names.ContainsKey(k)) names[k] = "(chưa mở)";
                    foreach (var kv in names)
                    {
                        string mode = Settings.AppModeName(kv.Key);
                        var it = new ListViewItem(new[] { kv.Key, kv.Value, mode });
                        if (mode == Settings.ModeEn) it.ForeColor = Theme.En;
                        else if (mode == Settings.ModeVi) it.ForeColor = Theme.Vi;
                        else if (mode == Settings.ModeGame) it.ForeColor = Theme.Green;
                        else if (mode == Settings.ModeCad) it.ForeColor = Theme.Cad;
                        if (!running.ContainsKey(kv.Key)) it.ForeColor = Theme.Muted;
                        it.Selected = keep.Contains(kv.Key);
                        list.Items.Add(it);
                    }
                    list.EndUpdate();
                };

                Action<string> apply = delegate(string mode)
                {
                    if (list.SelectedItems.Count == 0) { MessageBox.Show(f, "Chọn một phần mềm trong danh sách trước.", Installer.AppName); return; }
                    foreach (ListViewItem it in list.SelectedItems) Settings.SetAppMode(it.Text, mode);
                    changed = true;
                    fill();
                    RefreshAll();
                };

                int bw = S(72), by = S(384), gap = S(8);
                var en = new FlatButton("English"); en.Bounds = new Rectangle(S(12), by, bw, S(36));
                var vn = new FlatButton("Việt"); vn.Bounds = new Rectangle(S(12) + bw + gap, by, bw, S(36));
                vn.Fill = Theme.Vi; vn.HoverFill = Color.FromArgb(185, 28, 28);
                var gm = new FlatButton("Game"); gm.Bounds = new Rectangle(S(12) + 2 * (bw + gap), by, bw, S(36));
                gm.Fill = Theme.Green; gm.HoverFill = Color.FromArgb(21, 128, 61);
                var cd = new FlatButton("CAD"); cd.Bounds = new Rectangle(S(12) + 3 * (bw + gap), by, bw, S(36));
                cd.Fill = Theme.Cad; cd.HoverFill = Color.FromArgb(109, 40, 217);
                var rm = FlatButton.Secondary("Bỏ"); rm.Bounds = new Rectangle(S(12) + 4 * (bw + gap), by, S(408) - (S(12) + 4 * (bw + gap)), S(36));
                en.Click += delegate { apply(Settings.ModeEn); };
                vn.Click += delegate { apply(Settings.ModeVi); };
                gm.Click += delegate { apply(Settings.ModeGame); };
                cd.Click += delegate { apply(Settings.ModeCad); };
                rm.Click += delegate { apply(null); };
                int hw = (S(396) - gap) / 2;
                var rf = FlatButton.Secondary("Làm mới"); rf.Bounds = new Rectangle(S(12), S(430), hw, S(36));
                rf.Click += delegate { fill(); };
                var close = FlatButton.Secondary("Đóng"); close.Bounds = new Rectangle(S(12) + hw + gap, S(430), S(396) - hw - gap, S(36));
                close.Click += delegate { f.Close(); };
                f.Controls.Add(tip); f.Controls.Add(list);
                f.Controls.Add(en); f.Controls.Add(vn); f.Controls.Add(gm); f.Controls.Add(cd); f.Controls.Add(rm); f.Controls.Add(rf); f.Controls.Add(close);
                fill();
                f.ShowDialog(this);
            }
            if (changed) ShowToast("Đã lưu danh sách " + Settings.AppModes.Count + " phần mềm.");
        }

        static string AppsSummary()
        {
            var en = new List<string>(); var vi = new List<string>(); var game = new List<string>(); var cad = new List<string>();
            foreach (var kv in Settings.AppModes)
                (Settings.GameApps.Contains(kv.Key) ? game : Settings.CadApps.Contains(kv.Key) ? cad : kv.Value ? vi : en).Add(kv.Key);
            string s = game.Count > 0 ? "Game: " + string.Join(", ", game.ToArray()) + "   " : "";
            if (cad.Count > 0) s += "CAD: " + string.Join(", ", cad.ToArray()) + "   ";
            s += "English: " + (en.Count == 0 ? "(không có)" : string.Join(", ", en.ToArray()));
            if (vi.Count > 0) s += "   Việt: " + string.Join(", ", vi.ToArray());
            return s;
        }

        void SettingRow(Card c, int y, string title)
        {
            Lbl(c, title, 16, y, 180, 32, Theme.Font(9.5f, FontStyle.Bold), Theme.Text).TextAlign = ContentAlignment.MiddleLeft;
        }

        void BuildFooter()
        {
            footer = new Panel();
            footer.Bounds = new Rectangle(0, S(H - 52), S(W), S(52));
            footer.BackColor = Theme.Bg;
            footerText = Lbl(footer, "", 18, 0, 280, 52, Theme.Font(8.5f), Theme.Muted);
            footerText.TextAlign = ContentAlignment.MiddleLeft;
            footerBtn = Put(footer, new FlatButton("Cài đặt ngay"), W - 16 - 140, 9, 140, 34);
            footerBtn.Click += delegate { core.InstallAndRestart(); };
            toast = Lbl(footer, "", 16, 9, W - 32, 34, Theme.Font(9f, FontStyle.Bold), Color.White);
            toast.BackColor = Theme.Green; toast.TextAlign = ContentAlignment.MiddleCenter; toast.Visible = false;
            toast.BringToFront();
            Controls.Add(footer);
        }

        // ---------- Hành vi ----------
        void Changed()
        {
            if (loading) return;
            Settings.Save();
            core.Typer.Reset();
            RefreshAll();
            core.RefreshTray();
        }

        void ConvChanged()
        {
            if (loading) return;
            Settings.Save();
            RefreshAll();
            Preview();
        }

        void SwapConv()
        {
            // Đích hiện tại thành nguồn; nguồn (nếu không phải Tự đoán) thành đích
            int newFrom = Settings.ConvTo + 1;                // Unicode=1, TCVN3=2, VNI=3, Tổ hợp=4
            int newTo = Settings.ConvFrom == 0 ? 0 : Settings.ConvFrom - 1;
            if (Settings.ConvFrom == 0 && Settings.ConvTo == 0) newTo = 1;   // Tự đoán→Unicode thành Unicode→TCVN3
            Settings.ConvFrom = newFrom; Settings.ConvTo = newTo;
            ConvChanged();
        }

        public void RefreshAll()
        {
            loading = true;
            mode.Vietnamese = Settings.Enabled;
            mode.Hotkey = Settings.HotkeyAltZ ? "Alt + Z" : "Ctrl + Shift";
            mode.Invalidate();

            charset.Selected = Settings.Charset == Charset.Unicode ? 0 : Settings.Charset == Charset.TCVN3 ? 1 : -1;
            switch (Settings.Charset)
            {
                case Charset.Unicode: charsetHint.Text = "Cho Zalo, Chrome, Word, Excel dùng font thường."; break;
                case Charset.TCVN3: charsetHint.Text = "Cho văn bản font .VnTime, .VnArial (chữ hoa: .VnTimeH)."; break;
                case Charset.VNIWin: charsetHint.Text = "Đang dùng VNI Windows (đổi ở tab Cài đặt)."; break;
                default: charsetHint.Text = "Đang dùng Unicode tổ hợp (đổi ở tab Cài đặt)."; break;
            }
            clipSummary.Text = ClipConv.Summary();
            methodLabel.Text = "Kiểu gõ: " + (Settings.Method == InputMethod.Telex ? "Telex" : "VNI");
            tModern.Checked = Settings.ModernTone;
            tStartup.Checked = Settings.Startup;
            tOsd.Checked = Settings.ShowOsd;
            tCap.Checked = Settings.AutoCap;
            tUndo.Checked = Settings.UndoBackspace;
            tPerApp.Checked = Settings.PerApp;
            tAutoUpdate.Checked = Settings.AutoUpdate;
            tMacro.Checked = Settings.MacroEnabled;
            appsSummary.Text = AppsSummary();
            if (!macroBox.Focused) macroBox.Text = Settings.MacrosText.Replace("\r", "").Replace("\n", Environment.NewLine);
            tAuto.Checked = Settings.AutoEnglish;

            convFrom.Selected = Settings.ConvFrom;
            convTo.Selected = Settings.ConvNoMarks ? -1 : Settings.ConvTo;
            convCase.Selected = Settings.ConvCase;
            tNoMarks.Checked = Settings.ConvNoMarks;
            tKeepNames.Checked = Settings.ConvKeepNames;
            caseHint.Text = CaseHints[Settings.ConvCase];
            if (convStatus.Tag == null)
                convStatus.Text = HotkeysOk ? "Bôi đen chữ, Ctrl+C, bấm nút trên (hoặc Ctrl+Shift+F9), rồi Ctrl+V để dán."
                                            : "Phím Ctrl+Shift+F9 đang bị phần mềm khác (có thể là UniKey) chiếm. Vẫn dùng được nút trên.";

            method.Selected = (int)Settings.Method;
            otherCharset.Selected = Settings.Charset == Charset.UnicodeCompound ? 0 : Settings.Charset == Charset.VNIWin ? 1 : -1;
            hotkey.Selected = Settings.HotkeyAltZ ? 1 : 0;

            if (!enBox.Focused) enBox.Text = string.Join("\r\n", Settings.Sorted(Lang.UserEn).ToArray());
            if (!viBox.Focused) viBox.Text = string.Join("\r\n", Settings.Sorted(Lang.UserVi).ToArray());
            recent.Invalidate();

            bool inst = Installer.IsInstalled, here = Installer.IsRunningInstalled;
            if (here)
            {
                installStatus.Text = "Đã cài trên máy này, chạy nền ở khay đồng hồ" + (Settings.Startup ? " và tự mở khi bật máy." : ".");
                installBtn.Text = "Tạo lại lối tắt";
                footerText.Text = "Đang chạy nền ở khay đồng hồ. Đóng cửa sổ này vẫn gõ được.";
                footerBtn.Visible = false;
            }
            else if (inst)
            {
                installStatus.Text = "Máy đã có bộ gõ này, bạn đang mở bản khác. Bấm Cập nhật để thay bằng bản này.";
                installBtn.Text = "Cập nhật";
                footerText.Text = "Bạn đang mở bản chưa cài.";
                footerBtn.Text = "Cập nhật"; footerBtn.Visible = true;
            }
            else
            {
                installStatus.Text = "Đang chạy thử, chưa cài. Bấm Cài đặt để chép vào máy, tạo lối tắt, tự mở khi bật máy.";
                installBtn.Text = "Cài đặt";
                footerText.Text = "Đang chạy thử, chưa cài vào máy.";
                footerBtn.Text = "Cài đặt ngay"; footerBtn.Visible = true;
            }
            uninstallBtn.Enabled = inst;
            uninstallBtn.Invalidate();
            loading = false;
        }

        public void SetConvStatus(string text, bool ok)
        {
            convStatus.Text = text;
            convStatus.Tag = "set";
            convStatus.ForeColor = ok ? Theme.Green : Theme.Vi;
            if (Visible) ShowToast(text);
        }

        void Preview()
        {
            if (convIn == null || convOut == null) return;
            Charset src;
            convOut.Text = ClipConv.Apply(convIn.Text, out src);
        }

        public void OnDecided()
        {
            if (Visible) recent.Invalidate();
        }

        void FlipWord(Decision d)
        {
            string lr = d.Raw.ToLowerInvariant(), lv = d.Viet.ToLowerInvariant();
            if (d.English)
            {
                Lang.UserEn.Remove(lr); Lang.UserVi.Add(lr);
                d.English = false; d.Text = d.Viet;
                ShowToast("Đã nhớ: gõ “" + d.Raw + "” sẽ ra “" + d.Viet + "”");
            }
            else
            {
                Lang.UserVi.Remove(lr); Lang.UserVi.Remove(lv); Lang.UserEn.Add(lr);
                d.English = true; d.Text = d.Raw;
                ShowToast("Đã nhớ: gõ “" + d.Raw + "” sẽ giữ tiếng Anh");
            }
            Settings.SaveLists();
            RefreshAll();
        }

        void SaveListsFromBoxes()
        {
            if (enBox == null) return;
            Fill(Lang.UserEn, enBox.Text);
            Fill(Lang.UserVi, viBox.Text);
            Settings.SaveLists();
        }

        static void Fill(HashSet<string> set, string text)
        {
            set.Clear();
            foreach (string line in text.Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string w = line.Trim().ToLowerInvariant();
                if (w.Length > 0) set.Add(w);
            }
        }

        void ShowToast(string text)
        {
            toast.Text = text; toast.Visible = true; toast.BringToFront();
            toastTimer.Stop(); toastTimer.Start();
        }

        public void ShowMain()
        {
            RefreshAll();
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }
    }
}
