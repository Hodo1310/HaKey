// Lưu cấu hình ở %APPDATA%\HaKey
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HaKey
{
    public static class Settings
    {
        public static InputMethod Method = InputMethod.Telex;
        public static Charset Charset = Charset.Unicode;
        public static bool Enabled = true;
        public static bool AutoEnglish = true;
        public static bool ModernTone = false;
        public static bool Startup = true;
        public static bool ShowOsd = true;
        public static bool HotkeyAltZ = false;
        public static bool AutoCap = true;     // tự viết hoa đầu câu (như iPhone)
        public static bool UndoBackspace = true; // Backspace lùi phím vừa gõ khi đang gõ dở một chữ (như iPhone)
        // Chuyển mã clipboard
        public static int ConvFrom = 0;        // 0 tự đoán, 1 Unicode, 2 TCVN3, 3 VNI, 4 tổ hợp
        public static int ConvTo = 0;          // 0 Unicode, 1 TCVN3, 2 VNI, 3 tổ hợp
        public static int ConvCase = 0;        // 0 giữ nguyên, 1 HOA, 2 thường, 3 hoa đầu câu, 4 Hoa Mỗi Từ
        public static bool ConvKeepNames = true;
        public static bool ConvNoMarks = false;

        public static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HaKey"); }
        }
        static string ConfigFile { get { return Path.Combine(Dir, "config.ini"); } }
        static string EnFile { get { return Path.Combine(Dir, "luon-tieng-anh.txt"); } }
        static string ViFile { get { return Path.Combine(Dir, "luon-tieng-viet.txt"); } }
        static string NamesFile { get { return Path.Combine(Dir, "ten-rieng.txt"); } }

        /// Bản mang tên cũ lưu cấu hình ở %APPDATA%\<tên cũ>: chép sang thư mục mới một lần, rồi xoá thư mục cũ.
        static void MigrateFromOldName()
        {
            foreach (string id in Installer.OldIds)
            {
                try
                {
                    string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), id);
                    if (!Directory.Exists(old)) continue;
                    if (!Directory.Exists(Dir))
                    {
                        Directory.CreateDirectory(Dir);
                        foreach (string f in Directory.GetFiles(old)) File.Copy(f, Path.Combine(Dir, Path.GetFileName(f)), false);
                    }
                    Directory.Delete(old, true);
                }
                catch { }
            }
        }

        public static void Load()
        {
            MigrateFromOldName();
            try
            {
                if (File.Exists(ConfigFile))
                {
                    foreach (string line in File.ReadAllLines(ConfigFile, Encoding.UTF8))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                        bool b = v == "1";
                        int n; int.TryParse(v, out n);
                        switch (k)
                        {
                            case "method": Method = (InputMethod)n; break;
                            case "charset": Charset = (Charset)n; break;
                            case "enabled": Enabled = b; break;
                            case "auto_english": AutoEnglish = b; break;
                            case "modern_tone": ModernTone = b; break;
                            case "startup": Startup = b; break;
                            case "osd": ShowOsd = b; break;
                            case "hotkey_altz": HotkeyAltZ = b; break;
                            case "auto_cap": AutoCap = b; break;
                            case "undo_bs": UndoBackspace = b; break;
                            case "conv_from": ConvFrom = Math.Max(0, Math.Min(4, n)); break;
                            case "conv_to": ConvTo = Math.Max(0, Math.Min(3, n)); break;
                            case "conv_case": ConvCase = Math.Max(0, Math.Min(4, n)); break;
                            case "conv_keepnames": ConvKeepNames = b; break;
                            case "conv_nomarks": ConvNoMarks = b; break;
                        }
                    }
                }
                LoadList(EnFile, Lang.UserEn);
                LoadList(ViFile, Lang.UserVi);
                LoadNames();
            }
            catch { }
        }

        /// Danh sách tên riêng: lần đầu dùng danh sách mặc định.
        public static void LoadNames()
        {
            TextCase.Names.Clear();
            try
            {
                if (File.Exists(NamesFile))
                {
                    foreach (string line in File.ReadAllLines(NamesFile, Encoding.UTF8))
                    {
                        string w = line.Trim();
                        if (w.Length > 0 && !w.StartsWith("#")) TextCase.Names.Add(w);
                    }
                    return;
                }
            }
            catch { }
            TextCase.Names.AddRange(TextCase.DefaultNames);
        }

        public static void SaveNames()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(NamesFile, TextCase.Names.ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }

        static void LoadList(string path, HashSet<string> set)
        {
            set.Clear();
            if (!File.Exists(path)) return;
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                string w = line.Trim();
                if (w.Length > 0 && !w.StartsWith("#")) set.Add(w.ToLowerInvariant());
            }
        }

        static string B(bool b) { return b ? "1" : "0"; }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var sb = new StringBuilder();
                sb.AppendLine("method=" + (int)Method);
                sb.AppendLine("charset=" + (int)Charset);
                sb.AppendLine("enabled=" + B(Enabled));
                sb.AppendLine("auto_english=" + B(AutoEnglish));
                sb.AppendLine("modern_tone=" + B(ModernTone));
                sb.AppendLine("startup=" + B(Startup));
                sb.AppendLine("osd=" + B(ShowOsd));
                sb.AppendLine("hotkey_altz=" + B(HotkeyAltZ));
                sb.AppendLine("auto_cap=" + B(AutoCap));
                sb.AppendLine("undo_bs=" + B(UndoBackspace));
                sb.AppendLine("conv_from=" + ConvFrom);
                sb.AppendLine("conv_to=" + ConvTo);
                sb.AppendLine("conv_case=" + ConvCase);
                sb.AppendLine("conv_nomarks=" + B(ConvNoMarks));
                sb.AppendLine("conv_keepnames=" + B(ConvKeepNames));
                File.WriteAllText(ConfigFile, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        public static void SaveLists()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(EnFile, Sorted(Lang.UserEn), new UTF8Encoding(false));
                File.WriteAllLines(ViFile, Sorted(Lang.UserVi), new UTF8Encoding(false));
            }
            catch { }
        }

        public static List<string> Sorted(HashSet<string> set)
        {
            var l = new List<string>(set);
            l.Sort(StringComparer.Ordinal);
            return l;
        }
    }
}
