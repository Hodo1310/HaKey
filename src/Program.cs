// Điểm khởi động: chạy một bản duy nhất, biểu tượng khay, nối bộ gõ với giao diện.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("HaKey")]
[assembly: AssemblyProduct("HaKey")]
[assembly: AssemblyDescription("Bộ gõ tiếng Việt tự nhận tiếng Anh")]
[assembly: AssemblyVersion("1.6.9.0")]
[assembly: AssemblyFileVersion("1.6.9.0")]

namespace HaKey
{
    static class Program
    {
        public static string StartAfterExit;
        const string MutexName = "Local\\HaKey.Instance";
        public static EventWaitHandle ShowEvent, QuitEvent;

        [STAThread]
        static void Main(string[] args)
        {
            try { Native.SetProcessDPIAware(); } catch { }
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal; } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool tray = false, uninstall = false, install = false;
            // Chụp giao diện ra ảnh (cho README): dùng cấu hình mặc định, không đọc cấu hình riêng của máy
            if (args.Length == 2 && args[0] == "--snap")
            {
                Settings.SetAppsText(Settings.DefaultAppModes); Settings.SetMacrosText(Settings.DefaultMacros);
                Theme.Init(); new AppCore(false, true).Snap(args[1]); return;
            }
            foreach (string a in args)
            {
                if (a == "--tray") tray = true;
                if (a == "--uninstall") uninstall = true;
                if (a == "--install") install = true;
            }

            ShowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\HaKey.Show");
            QuitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\HaKey.Quit");

            bool created;
            var mutex = new Mutex(true, MutexName, out created);
            if (!created)
            {
                bool takeOver = uninstall || install || (!Installer.IsRunningInstalled && Installer.DiffersFromInstalled());
                if (!takeOver) { ShowEvent.Set(); return; }
                QuitEvent.Set();
                try { if (!mutex.WaitOne(6000)) { MessageBox.Show("Bộ gõ đang chạy, chưa tắt được. Hãy thoát nó ở khay đồng hồ rồi thử lại."); return; } }
                catch (AbandonedMutexException) { }
            }

            Installer.StopOldVersion();   // bản mang tên cũ (Song Ngữ, Gõ Tiếng Việt - Hà) nếu còn chạy
            Settings.Load();
            Theme.Init();

            if (install)
            {
                // Cài im lặng (dùng cho script cài hàng loạt): chép, đăng ký, rồi chạy nền bản đã cài.
                string exe = Installer.Install();
                mutex.ReleaseMutex();
                try { Process.Start(exe, "--tray"); } catch { }
                return;
            }

            if (!uninstall && !tray && !Installer.IsRunningInstalled)
            {
                // Bấm đúp file tải về: tự cài vào máy (lối tắt Start và Desktop, tự mở khi bật máy) rồi chạy bản đã cài.
                string exe = null;
                try { exe = Installer.Install(); }
                catch (Exception ex)
                {
                    MessageBox.Show("Không cài được: " + ex.Message + "\n\nBộ gõ vẫn chạy thử được, bấm Cài đặt trong cửa sổ để thử lại.",
                        Installer.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                if (exe != null)
                {
                    mutex.ReleaseMutex();
                    try { Process.Start(exe); } catch { }
                    MessageBox.Show("Đã cài " + Installer.AppName + ". Lối tắt có ở màn hình và menu Start, bộ gõ tự mở khi bật máy.\n\n" +
                        "File vừa tải về không cần nữa, bạn xoá được.", Installer.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            if (uninstall)
            {
                var r = MessageBox.Show("Gỡ " + Installer.AppName + " khỏi máy này?", Installer.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes)
                {
                    Installer.Uninstall();
                    MessageBox.Show("Đã gỡ " + Installer.AppName + ".", Installer.AppName);
                }
                mutex.ReleaseMutex();
                return;
            }

            var core = new AppCore(!tray);
            Application.Run(core);
            try { mutex.ReleaseMutex(); } catch { }
            mutex.Dispose();
            if (StartAfterExit != null) { try { Process.Start(StartAfterExit); } catch { } }
        }
    }

    class AppCore : ApplicationContext
    {
        public readonly Typer Typer = new Typer();
        public bool Exiting;
        readonly MainForm form;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Osd osd = new Osd();
        Icon iconVi = Icons.Tray(true), iconEn = Icons.Tray(false);

        void OnUserPreference(object s, Microsoft.Win32.UserPreferenceChangedEventArgs e)
        {
            if (e.Category != Microsoft.Win32.UserPreferenceCategory.General && e.Category != Microsoft.Win32.UserPreferenceCategory.VisualStyle) return;
            try { form.BeginInvoke((MethodInvoker)OnThemeChanged); } catch { }
        }

        void OnDisplayChanged(object s, EventArgs e) { try { form.BeginInvoke((MethodInvoker)OnThemeChanged); } catch { } }

        /// Đổi màu thanh tác vụ sáng/tối hoặc đổi độ phóng màn hình: vẽ lại biểu tượng khay.
        void OnThemeChanged()
        {
            if (Exiting) return;
            Icon v = Icons.Tray(true), e = Icons.Tray(false);
            Icon ov = iconVi, oe = iconEn;
            iconVi = v; iconEn = e;
            RefreshTray();
            ov.Dispose(); oe.Dispose();
        }
        ContextMenuStrip menu;
        ToolStripMenuItem miEnabled, miTelex, miVni, miAuto, miModern;
        ToolStripMenuItem[] miCharset;

        public AppCore(bool showWindow) : this(showWindow, false) { }

        /// Chụp từng trang giao diện ra PNG để kiểm tra (không bắt phím, không hiện khay).
        public void Snap(string dir)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-4000, -4000);
            form.Show();
            for (int i = 0; i < 5; i++)
            {
                form.ShowPage(i);
                Application.DoEvents();
                using (var bmp = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                    bmp.Save(System.IO.Path.Combine(dir, "page" + i + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            form.ShowPage(4);
            form.SnapPickApps(System.IO.Path.Combine(dir, "chon-phan-mem.png"));
            Exiting = true;
            form.Close();
        }

        public AppCore(bool showWindow, bool headless)
        {
            form = new MainForm(this);
            IntPtr h = form.Handle;   // tạo handle để nhận BeginInvoke
            if (headless) return;
            BuildMenu();
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Typer.Toggle(); };
            tray.MouseDoubleClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Typer.Toggle(); form.ShowMain(); } };
            // Hai sự kiện này có thể đến từ luồng bắt phím: chuyển về luồng giao diện, không làm chậm việc gõ
            Typer.Toggled += delegate { try { form.BeginInvoke((MethodInvoker)OnToggled); } catch { } };
            Typer.Decided += delegate(Decision d)
            {
                try
                {
                    form.BeginInvoke((MethodInvoker)delegate
                    {
                        Typer.Recent.Insert(0, d);
                        if (Typer.Recent.Count > 40) Typer.Recent.RemoveAt(Typer.Recent.Count - 1);
                        form.OnDecided();
                    });
                }
                catch { }
            };
            // Chuyển sang phần mềm khác → bộ gõ tự đổi chế độ theo danh sách, hoặc về chế độ người dùng tự chọn
            Typer.AppSwitched += delegate
            {
                try
                {
                    form.BeginInvoke((MethodInvoker)delegate
                    {
                        RefreshTray();
                        form.RefreshAll();
                        // Trong game không hiện bảng báo (tránh làm game toàn màn hình bị thu nhỏ), trong AutoCAD cũng không vì đổi liên tục
                        if (Settings.ShowOsd && !Typer.AutoSwitching) osd.Flash(Settings.Enabled ? "Tiếng Việt" : "English", Settings.Enabled ? Theme.Vi : Theme.En, 700);
                    });
                }
                catch { }
            };
            RefreshTray();
            tray.Visible = true;
            Typer.Install();
            WatchUserFiles();
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreference;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

            var t = new Thread(WaitSignals);
            t.IsBackground = true;
            t.Start();

            tray.BalloonTipClicked += delegate { if (PendingUpdate != null) { form.ShowMain(); form.ShowPage(HaKey.MainForm.PageSettings); } };
            CleanUpdateTemp();
            if (Settings.AutoUpdate)
            {
                updateTimer.Interval = 20000;   // kiểm tra lần đầu sau 20 giây, sau đó mỗi ngày một lần
                updateTimer.Tick += delegate { updateTimer.Interval = 24 * 3600 * 1000; CheckUpdate(false); };
                updateTimer.Start();
            }

            if (showWindow) form.ShowMain();
        }

        // ---------- Cập nhật từ GitHub ----------
        readonly System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer();
        public UpdateInfo PendingUpdate;

        /// manual: người dùng bấm "Kiểm tra bản mới" (báo cả khi đang là bản mới nhất hoặc lỗi mạng).
        public void CheckUpdate(bool manual)
        {
            if (!manual && !Settings.AutoUpdate) return;
            var th = new Thread(delegate()
            {
                string err;
                UpdateInfo info = Updater.CheckNewer(out err);
                try
                {
                    form.BeginInvoke((MethodInvoker)delegate
                    {
                        PendingUpdate = info;
                        form.SetUpdateStatus(info, manual ? err : null, manual);
                        if (info != null && !manual) Notify("Có bản " + Installer.AppName + " " + info.Version + " mới. Bấm vào đây để cập nhật.");
                    });
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        public void InstallUpdate()
        {
            if (PendingUpdate == null) return;
            try
            {
                form.SetUpdateStatus(PendingUpdate, "Đang tải bản " + PendingUpdate.Version + "...", true);
                Application.DoEvents();
                Updater.DownloadAndInstall(PendingUpdate);   // bản mới sẽ bảo bản này thoát rồi cài đè
            }
            catch (Exception ex)
            {
                MessageBox.Show(form, "Không tải được bản mới: " + ex.Message + "\n\nCó thể tải tay ở trang " + Updater.ReleasesPage,
                    Installer.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// Xoá file tải về ở lần cập nhật trước (trừ khi đang chạy chính file đó).
        static void CleanUpdateTemp()
        {
            try
            {
                string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "HaKey-update");
                if (System.IO.Directory.Exists(dir) && !Installer.CurrentExe.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
                    System.IO.Directory.Delete(dir, true);
            }
            catch { }
        }

        // ---------- Sửa tay phan-mem.txt, go-tat.txt bằng Notepad lúc đang chạy: tự đọc lại ----------
        System.IO.FileSystemWatcher userWatch;
        readonly System.Windows.Forms.Timer reloadTimer = new System.Windows.Forms.Timer();

        void WatchUserFiles()
        {
            try
            {
                System.IO.Directory.CreateDirectory(Settings.UserDir);
                reloadTimer.Interval = 600;   // Notepad ghi file nhiều lần liền nhau: chờ ghi xong mới đọc
                reloadTimer.Tick += delegate
                {
                    reloadTimer.Stop();
                    if (Settings.ReloadUserFiles())
                    {
                        Typer.Reset();
                        form.RefreshAll();
                        Notify("Đã đọc lại danh sách phần mềm và gõ tắt.");
                    }
                };
                userWatch = new System.IO.FileSystemWatcher(Settings.UserDir, "*.txt");
                userWatch.NotifyFilter = System.IO.NotifyFilters.LastWrite | System.IO.NotifyFilters.FileName | System.IO.NotifyFilters.Size;
                System.IO.FileSystemEventHandler on = delegate(object s, System.IO.FileSystemEventArgs e)
                {
                    string n = e.Name.ToLowerInvariant();
                    if (n != "phan-mem.txt" && n != "go-tat.txt") return;
                    try { form.BeginInvoke((MethodInvoker)delegate { reloadTimer.Stop(); reloadTimer.Start(); }); } catch { }
                };
                userWatch.Changed += on; userWatch.Created += on;
                userWatch.Renamed += delegate(object s, System.IO.RenamedEventArgs e) { on(s, e); };
                userWatch.EnableRaisingEvents = true;
            }
            catch { }
        }

        void WaitSignals()
        {
            var handles = new WaitHandle[] { Program.ShowEvent, Program.QuitEvent };
            while (true)
            {
                int i = WaitHandle.WaitAny(handles);
                try
                {
                    if (i == 0) form.BeginInvoke((MethodInvoker)delegate { form.ShowMain(); });
                    else { form.BeginInvoke((MethodInvoker)delegate { ExitApp(); }); return; }
                }
                catch { return; }
            }
        }

        void OnToggled()
        {
            Settings.Save();
            RefreshTray();
            form.RefreshAll();
            if (Settings.ShowOsd && !Typer.InGame) osd.Flash(Settings.Enabled ? "Tiếng Việt" : "English", Settings.Enabled ? Theme.Vi : Theme.En, 900);
        }

        ToolStripMenuItem Item(string text, EventHandler click)
        {
            var mi = new ToolStripMenuItem(text);
            if (click != null) mi.Click += click;
            return mi;
        }

        void BuildMenu()
        {
            menu = new ContextMenuStrip();
            menu.Font = Theme.Font(9.5f);
            miEnabled = Item("Gõ tiếng Việt", delegate { Typer.Toggle(); });
            miTelex = Item("Telex", delegate { Settings.Method = InputMethod.Telex; AfterMenuChange(); });
            miVni = Item("VNI", delegate { Settings.Method = InputMethod.VNI; AfterMenuChange(); });
            // Bảng mã hay dùng để ngay ngoài; VNI và Unicode tổ hợp cất vào mục "Khác"
            string[] names = { "Unicode", "Unicode tổ hợp", "TCVN3 (ABC)", "VNI Windows" };
            miCharset = new ToolStripMenuItem[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                miCharset[i] = Item(names[i], delegate { Settings.Charset = (Charset)k; AfterMenuChange(); });
            }
            var other = Item("Khác", null);
            other.DropDownItems.Add(Item("Kiểu gõ", null));
            other.DropDownItems[0].Enabled = false;
            other.DropDownItems.Add(miTelex);
            other.DropDownItems.Add(miVni);
            other.DropDownItems.Add(new ToolStripSeparator());
            other.DropDownItems.Add(miCharset[1]);
            other.DropDownItems.Add(miCharset[3]);
            miAuto = Item("Tự nhận tiếng Anh", delegate { Settings.AutoEnglish = !Settings.AutoEnglish; AfterMenuChange(); });
            miModern = Item("Bỏ dấu kiểu mới (hoà)", delegate { Settings.ModernTone = !Settings.ModernTone; AfterMenuChange(); });
            var quick = Item("Chuyển mã clipboard", delegate { ConvertClipboardNow(); });
            quick.ShortcutKeyDisplayString = "Ctrl+Shift+F9";
            quick.Font = Theme.Font(9.5f, FontStyle.Bold);
            var tool = Item("Công cụ chuyển mã...", delegate { form.ShowMain(); form.ShowPage(HaKey.MainForm.PageConvert); });
            tool.ShortcutKeyDisplayString = "Ctrl+Shift+F6";
            menu.Items.Add(miEnabled);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miCharset[0]);
            menu.Items.Add(miCharset[2]);
            menu.Items.Add(other);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(quick);
            menu.Items.Add(tool);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miAuto);
            menu.Items.Add(miModern);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("Bảng điều khiển", delegate { form.ShowMain(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("Thoát", delegate { ExitApp(); }));
            menu.Opening += delegate { RefreshMenu(); };
        }

        /// Chuyển mã clipboard (nút, menu khay, Ctrl+Shift+F9) và báo kết quả.
        public void ConvertClipboardNow()
        {
            bool ok;
            string msg = ClipConv.ConvertClipboard(out ok);
            form.SetConvStatus(msg, ok);
            if (!form.Visible)
            {
                string shortMsg = ok ? "Đã chuyển mã: " + ClipConv.Summary() : msg;
                if (Settings.ShowOsd || !ok) osd.Flash(shortMsg, ok ? Theme.Green : Theme.Vi, ok ? 1500 : 3000);
            }
        }

        void AfterMenuChange()
        {
            Settings.Save();
            Typer.Reset();
            RefreshTray();
            form.RefreshAll();
        }

        void RefreshMenu()
        {
            miEnabled.Checked = Settings.Enabled;
            miEnabled.Text = "Gõ tiếng Việt  (" + (Settings.HotkeyAltZ ? "Alt+Z" : "Ctrl+Shift") + ")";
            miTelex.Checked = Settings.Method == InputMethod.Telex;
            miVni.Checked = Settings.Method == InputMethod.VNI;
            for (int i = 0; i < miCharset.Length; i++) miCharset[i].Checked = (int)Settings.Charset == i;
            miAuto.Checked = Settings.AutoEnglish;
            miModern.Checked = Settings.ModernTone;
        }

        public void RefreshTray()
        {
            tray.Icon = Settings.Enabled ? iconVi : iconEn;
            string cs = Settings.Charset == Charset.Unicode ? "Unicode" : Settings.Charset == Charset.TCVN3 ? "TCVN3" :
                        Settings.Charset == Charset.VNIWin ? "VNI Win" : "Tổ hợp";
            tray.Text = Installer.AppName + ": " + (Settings.Enabled ? "Tiếng Việt" : "English") + " · " +
                        (Settings.Method == InputMethod.Telex ? "Telex" : "VNI") + " · " + cs;
        }

        public void Notify(string text)
        {
            tray.BalloonTipTitle = Installer.AppName;
            tray.BalloonTipText = text;
            tray.ShowBalloonTip(2500);
        }

        public void InstallAndRestart()
        {
            try
            {
                string exe = Installer.Install();
                if (Installer.IsRunningInstalled)
                {
                    form.RefreshAll();
                    MessageBox.Show(form, "Đã tạo lại lối tắt và đăng ký khởi động.", Installer.AppName);
                    return;
                }
                MessageBox.Show(form, "Đã cài xong. Bộ gõ sẽ chạy nền ở khay đồng hồ (biểu tượng V / E).\n\n" +
                    "Có thể xoá file vừa tải về, máy đã có bản cài.", Installer.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Program.StartAfterExit = exe;
                ExitApp();
            }
            catch (Exception ex)
            {
                MessageBox.Show(form, "Không cài được: " + ex.Message, Installer.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void UninstallAndExit()
        {
            if (!Installer.IsInstalled) return;
            var r = MessageBox.Show(form, "Gỡ " + Installer.AppName + " khỏi máy này? Lối tắt và mục tự khởi động sẽ bị xoá.", Installer.AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            Installer.Uninstall();
            ExitApp();
        }

        public void ExitApp()
        {
            if (Exiting) return;
            Exiting = true;
            Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreference;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            Typer.Uninstall();
            Settings.Save();
            tray.Visible = false;
            tray.Dispose();
            osd.Close();
            form.Close();
            ExitThread();
        }
    }
}
