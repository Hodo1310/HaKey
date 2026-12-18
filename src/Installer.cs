// Tự cài vào máy (không cần quyền Admin): chép vào %LOCALAPPDATA%\Programs\HaKey,
// tạo lối tắt, khởi động cùng Windows, ghi mục gỡ cài đặt trong Settings > Apps.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HaKey
{
    public static class Installer
    {
        public const string AppName = "HaKey";
        public const string Version = "1.6.8";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\HaKey";

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "HaKey"); }
        }
        public static string InstalledExe { get { return Path.Combine(InstallDir, "HaKey.exe"); } }
        public static string CurrentExe { get { return Application.ExecutablePath; } }
        public static bool IsInstalled { get { return File.Exists(InstalledExe); } }
        public static bool IsRunningInstalled
        {
            get { return string.Equals(Path.GetFullPath(CurrentExe), Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase); }
        }

        static string StartMenuLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); }
        }
        static string DesktopLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); }
        }

        public static bool DiffersFromInstalled()
        {
            try
            {
                if (!IsInstalled) return false;
                var a = new FileInfo(CurrentExe); var b = new FileInfo(InstalledExe);
                if (a.Length != b.Length) return true;
                byte[] x = File.ReadAllBytes(a.FullName), y = File.ReadAllBytes(b.FullName);
                for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return true;
                return false;
            }
            catch { return false; }
        }

        /// Chép file và đăng ký. Trả về đường dẫn exe đã cài.
        public static string Install()
        {
            Directory.CreateDirectory(InstallDir);
            // Bản cũ vừa được bảo thoát có thể chưa nhả file exe: chờ và thử lại tới 10 giây
            if (!IsRunningInstalled)
                for (int i = 0; ; i++)
                {
                    try { File.Copy(CurrentExe, InstalledExe, true); break; }
                    catch (IOException) { if (i >= 40) throw; Thread.Sleep(250); }
                    catch (UnauthorizedAccessException) { if (i >= 40) throw; Thread.Sleep(250); }
                }
            CreateShortcut(StartMenuLink, InstalledExe);
            CreateShortcut(DesktopLink, InstalledExe);
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", AppName);
                k.SetValue("DisplayIcon", InstalledExe);
                k.SetValue("InstallLocation", InstallDir);
                k.SetValue("UninstallString", "\"" + InstalledExe + "\" --uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
            }
            SetStartup(Settings.Startup);
            RemoveOldVersion();
            RefreshIcons(InstalledExe);
            return InstalledExe;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(int eventId, uint flags, string item1, IntPtr item2);

        /// Báo Windows vẽ lại biểu tượng của exe vừa cài, để lối tắt (kể cả lối tắt người dùng tự tạo) đổi theo biểu tượng mới.
        static void RefreshIcons(string exe)
        {
            try
            {
                SHChangeNotify(0x00002000, 0x0005 | 0x1000, exe, IntPtr.Zero);     // SHCNE_UPDATEITEM, SHCNF_PATHW | SHCNF_FLUSH
                SHChangeNotify(0x08000000, 0x0000 | 0x1000, null, IntPtr.Zero);    // SHCNE_ASSOCCHANGED, SHCNF_IDLIST | SHCNF_FLUSH
            }
            catch { }
        }

        // ---------- Các bản cũ cùng bộ gõ, mang tên trước đây ----------
        // Mã nội bộ (tên exe, thư mục, khoá registry) và tên lối tắt của từng tên cũ.
        public static readonly string[] OldIds = { "GoTiengVietHa", "SongNgu" };
        static readonly string[] OldLinks = { "Gõ Tiếng Việt - Hà.lnk", "Song Ngữ.lnk" };

        /// Bảo các bản tên cũ (nếu đang chạy) thoát, để không có hai bộ gõ cùng chạy.
        public static void StopOldVersion()
        {
            foreach (string id in OldIds)
            {
                try
                {
                    EventWaitHandle quit;
                    if (EventWaitHandle.TryOpenExisting(@"Local\" + id + ".Quit", out quit))
                    {
                        quit.Set();
                        for (int i = 0; i < 30 && Process.GetProcessesByName(id).Length > 0; i++) Thread.Sleep(100);
                    }
                }
                catch { }
            }
        }

        /// Gỡ các bản tên cũ: mục tự khởi động, mục trong Settings > Apps, lối tắt, thư mục chương trình.
        /// Cấu hình cũ đã được chép sang khi khởi động (Settings.Load).
        static void RemoveOldVersion()
        {
            StopOldVersion();
            foreach (string id in OldIds)
            {
                try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (k.GetValue(id) != null) k.DeleteValue(id); } } catch { }
                try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + id, false); } catch { }
                try
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", id);
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                }
                catch { }
            }
            foreach (string name in OldLinks)
                foreach (Environment.SpecialFolder sf in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.DesktopDirectory })
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        try { string l = Path.Combine(Environment.GetFolderPath(sf), name); if (File.Exists(l)) File.Delete(l); break; }
                        catch { Thread.Sleep(300); }
                    }
        }

        public static void SetStartup(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue("HaKey", "\"" + (IsInstalled ? InstalledExe : CurrentExe) + "\" --tray");
                    else if (k.GetValue("HaKey") != null) k.DeleteValue("HaKey");
                }
            }
            catch { }
        }

        /// Gỡ đăng ký; thư mục cài đặt được xoá sau khi chương trình thoát.
        public static void Uninstall()
        {
            try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (k.GetValue("HaKey") != null) k.DeleteValue("HaKey"); } } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
            try { if (File.Exists(StartMenuLink)) File.Delete(StartMenuLink); } catch { }
            try { if (File.Exists(DesktopLink)) File.Delete(DesktopLink); } catch { }
            try
            {
                var psi = new ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + InstallDir + "\"");
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }

        // IShellLinkW: tạo lối tắt có tên tiếng Việt (WScript.Shell không lưu được tên có dấu).
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch, IntPtr fd, int flags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short k);
            void SetHotkey(short k);
            void GetShowCmd(out int c);
            void SetShowCmd(int c);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch, out int i);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int r);
            void Resolve(IntPtr hwnd, int flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }

        static void CreateShortcut(string lnk, string target)
        {
            try
            {
                var link = (IShellLinkW)new ShellLink();
                link.SetPath(target);
                link.SetWorkingDirectory(Path.GetDirectoryName(target));
                link.SetIconLocation(target, 0);
                link.SetDescription("Bộ gõ tiếng Việt tự nhận tiếng Anh");
                ((IPersistFile)link).Save(lnk, true);
            }
            catch { }
        }
    }
}
