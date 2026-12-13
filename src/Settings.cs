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
        /// Chế độ người dùng tự chọn (phím tắt hoặc biểu tượng khay ở phần mềm không có trong danh sách).
        /// Phần mềm không có trong danh sách dùng chế độ này.
        public static bool UserVi = true;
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
        // Nhớ Việt/Anh theo phần mềm, gõ tắt, tự báo bản mới
        public static bool PerApp = true;
        public static bool MacroEnabled = true;
        public static bool AutoUpdate = true;
        /// Tên tiến trình (viết thường) → true: gõ tiếng Việt, false: tiếng Anh. Thay cả bảng khi sửa (an toàn với luồng bắt phím).
        public static volatile Dictionary<string, bool> AppModes = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        /// Phần mềm đặt kiểu Game: mặc định tiếng Anh, Enter mở khung chat thì gõ tiếng Việt, Enter gửi hoặc Esc thì về tiếng Anh.
        public static volatile HashSet<string> GameApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// Phần mềm đặt kiểu CAD: gõ tên lệnh bằng tiếng Anh, đang trong một lệnh (MTEXT, TEXT...) thì gõ tiếng Việt.
        public static volatile HashSet<string> CadApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// Gõ tắt: cụm gõ (viết thường) → cụm thay.
        public static volatile Dictionary<string, string> Macros = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static readonly string DefaultAppModes =
            "# Mỗi dòng: tên phần mềm = English, Việt, Game hoặc CAD. Tên phần mềm là tên file chạy, không cần .exe\n" +
            "# Game: gõ tiếng Anh, bấm Enter mở chat thì gõ tiếng Việt, Enter gửi hoặc Esc thì về tiếng Anh\n" +
            "# CAD (AutoCAD): gõ lệnh bằng tiếng Anh, đang trong lệnh như MTEXT, TEXT thì gõ tiếng Việt\n" +
            "acad = CAD\ncmd = Anh\npowershell = Anh\npwsh = Anh\nwindowsterminal = Anh";
        public static readonly string DefaultMacros =
            "# Mỗi dòng: cụm gõ tắt = cụm thay. Gõ cụm bên trái rồi bấm cách hoặc dấu câu.\n" +
            "ko = không\nhđ = hợp đồng\ncđt = chủ đầu tư";

        public static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HaKey"); }
        }
        static string ConfigFile { get { return Path.Combine(Dir, "config.ini"); } }
        static string EnFile { get { return Path.Combine(Dir, "luon-tieng-anh.txt"); } }
        static string ViFile { get { return Path.Combine(Dir, "luon-tieng-viet.txt"); } }
        static string NamesFile { get { return Path.Combine(Dir, "ten-rieng.txt"); } }
        static string AppsFile { get { return Path.Combine(Dir, "phan-mem.txt"); } }
        static string MacrosFile { get { return Path.Combine(Dir, "go-tat.txt"); } }

        /// Đọc các dòng "trái = phải" (bỏ dòng trống và dòng bắt đầu bằng #).
        public static List<KeyValuePair<string, string>> ParsePairs(string text)
        {
            var list = new List<KeyValuePair<string, string>>();
            foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                if (k.Length > 0 && v.Length > 0) list.Add(new KeyValuePair<string, string>(k, v));
            }
            return list;
        }

        public static string AppsText = DefaultAppModes, MacrosText = DefaultMacros;

        public static void SetAppsText(string text)
        {
            AppsText = text.Replace("\r", "");
            var d = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var g = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var c = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in ParsePairs(text))
            {
                string name = kv.Key.ToLowerInvariant();
                if (name.EndsWith(".exe")) name = name.Substring(0, name.Length - 4);
                string v = kv.Value.ToLowerInvariant();
                bool game = v.StartsWith("g");
                bool cad = v.StartsWith("c");
                if (game) g.Add(name); else g.Remove(name);
                if (cad) c.Add(name); else c.Remove(name);
                d[name] = !(game || cad || v.StartsWith("a") || v.StartsWith("e"));   // "English"/"Anh"/"Game"/"CAD" bắt đầu ở tiếng Anh, còn lại là Việt
            }
            GameApps = g;
            CadApps = c;
            AppModes = d;
        }

        public static void SetMacrosText(string text)
        {
            MacrosText = text.Replace("\r", "");
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in ParsePairs(text)) d[kv.Key.ToLowerInvariant()] = kv.Value;
            Macros = d;
        }

        /// Ghi nhớ chế độ của một phần mềm (khi người dùng đổi Việt/Anh bằng phím tắt trong phần mềm đó).
        public static void RememberApp(string app, bool vi)
        {
            if (GameApps.Contains(app) || CadApps.Contains(app)) return;   // kiểu Game và CAD tự đổi, không ghi đè
            SetAppMode(app, vi ? ModeVi : ModeEn);
        }

        public const string ModeEn = "English", ModeVi = "Việt", ModeGame = "Game", ModeCad = "CAD";

        /// Kiểu đặt hiện tại của một phần mềm: "English", "Việt", "Game", "CAD" hoặc "" nếu chưa đặt.
        public static string AppModeName(string app)
        {
            bool vi;
            if (!AppModes.TryGetValue(app, out vi)) return "";
            return GameApps.Contains(app) ? ModeGame : CadApps.Contains(app) ? ModeCad : vi ? ModeVi : ModeEn;
        }

        /// Đặt kiểu cho một phần mềm (mode = null: bỏ khỏi danh sách) rồi ghi file.
        public static void SetAppMode(string app, string mode)
        {
            SetAppsText(WithAppLine(AppsText, app, mode));
            SaveApps();
        }

        /// Sửa dòng của một phần mềm trong danh sách dạng văn bản, giữ nguyên các dòng khác và ghi chú.
        /// mode = null thì xoá dòng đó. Tên so không phân biệt hoa thường, có hay không .exe đều được.
        public static string WithAppLine(string text, string app, string mode)
        {
            app = app.Trim().ToLowerInvariant();
            if (app.EndsWith(".exe")) app = app.Substring(0, app.Length - 4);
            var lines = new List<string>(text.Replace("\r", "").Split('\n'));
            string val = mode == null ? null : app + " = " + mode;
            bool found = false;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                string l = lines[i].Trim();
                int eq = l.IndexOf('=');
                if (l.StartsWith("#") || eq <= 0) continue;
                string k = l.Substring(0, eq).Trim().ToLowerInvariant();
                if (k.EndsWith(".exe")) k = k.Substring(0, k.Length - 4);
                if (k != app) continue;
                if (val == null || found) lines.RemoveAt(i);
                else { lines[i] = val; found = true; }
            }
            if (val != null && !found) lines.Add(val);
            return string.Join("\n", lines.ToArray()).Trim();
        }

        static string LoadTextFile(string path, string def)
        {
            try { if (File.Exists(path)) return File.ReadAllText(path, Encoding.UTF8).Replace("\r", ""); } catch { }
            return def;
        }

        static void SaveTextFile(string path, string text)
        {
            try { Directory.CreateDirectory(Dir); File.WriteAllText(path, text.Replace("\r", "").Replace("\n", "\r\n"), new UTF8Encoding(false)); } catch { }
        }

        public static void SaveApps() { SaveTextFile(AppsFile, AppsText); }
        public static void SaveMacros() { SaveTextFile(MacrosFile, MacrosText); }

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
            bool userViRead = false;   // bản cũ chưa có user_vi: lấy theo enabled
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
                            case "enabled": Enabled = b; if (!userViRead) UserVi = b; break;
                            case "user_vi": UserVi = b; userViRead = true; break;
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
                            case "per_app": PerApp = b; break;
                            case "macro": MacroEnabled = b; break;
                            case "auto_update": AutoUpdate = b; break;
                        }
                    }
                }
                LoadList(EnFile, Lang.UserEn);
                LoadList(ViFile, Lang.UserVi);
                LoadNames();
                SetAppsText(LoadTextFile(AppsFile, DefaultAppModes));
                SetMacrosText(LoadTextFile(MacrosFile, DefaultMacros));
            }
            catch { }
        }

        /// Đọc lại danh sách phần mềm và gõ tắt khi người dùng sửa tay file (Notepad) lúc HaKey đang chạy.
        /// Trả về true nếu có thay đổi.
        public static bool ReloadUserFiles()
        {
            bool changed = false;
            try
            {
                string a = LoadTextFile(AppsFile, null);
                if (a != null && a.Trim() != AppsText.Trim()) { SetAppsText(a); changed = true; }
                string m = LoadTextFile(MacrosFile, null);
                if (m != null && m.Trim() != MacrosText.Trim()) { SetMacrosText(m); changed = true; }
            }
            catch { }
            return changed;
        }

        public static string UserDir { get { return Dir; } }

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
                sb.AppendLine("user_vi=" + B(UserVi));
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
                sb.AppendLine("per_app=" + B(PerApp));
                sb.AppendLine("macro=" + B(MacroEnabled));
                sb.AppendLine("auto_update=" + B(AutoUpdate));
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
