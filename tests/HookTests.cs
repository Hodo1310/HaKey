// Giả lập bàn phím + màn hình để kiểm thử đường đi của phím (xoá lùi, bảng mã, dấu cách).
using System;
using System.Text;
using HaKey;

static class HookTests
{
    static StringBuilder screen = new StringBuilder();
    static bool shift;
    static int pass, fail;

    static char VkChar(int vk)
    {
        if (vk == 0x20) return ' ';
        if (vk == 0x0D) return '\n';
        if (vk == 0xBE) return '.';
        if (vk == 0xBC) return ',';
        if (vk == '1' && shift) return '!';
        if (vk >= 'A' && vk <= 'Z') return shift ? (char)vk : char.ToLowerInvariant((char)vk);
        return (char)vk;
    }

    static void Press(Typer t, int vk)
    {
        bool handled = t.TestKeyDown(vk);
        if (!handled)
        {
            if (vk == 8) { if (screen.Length > 0) screen.Length--; }
            else screen.Append(VkChar(vk));
        }
    }

    static bool undo = true, macros = false;

    static string Run(string keys, InputMethod m, Charset cs)
    {
        Settings.Method = m; Settings.Charset = cs; Settings.Enabled = true; Settings.AutoEnglish = true; Settings.ModernTone = false; Settings.AutoCap = true; Settings.UndoBackspace = undo; Settings.MacroEnabled = macros;
        var t = new Typer();
        screen.Length = 0;
        for (int i = 0; i < keys.Length; i++)
        {
            char c = keys[i];
            if (c == '<') { Press(t, 8); continue; }          // '<' = Backspace
            if (c == '.') { Press(t, 0xBE); continue; }
            if (c == ',') { Press(t, 0xBC); continue; }
            if (c == '\n') { Press(t, 0x0D); continue; }                     // Enter
            if (c == '!') { shift = true; Press(t, '1'); shift = false; continue; }
            shift = char.IsUpper(c);
            int vk = c == ' ' ? 0x20 : char.ToUpperInvariant(c);
            Press(t, vk);
            shift = false;
        }
        return screen.ToString();
    }

    static void AppLine(string text, string app, bool? vi, string expect)
    {
        string got = Settings.WithAppLine(text, app, vi);
        if (got == expect) pass++;
        else { fail++; Console.WriteLine("SAI  danh sách phần mềm " + app + ": [" + got.Replace("\n", " | ") + "]"); }
    }

    static void Eq(string keys, string expect, InputMethod m = InputMethod.Telex, Charset cs = Charset.Unicode)
    {
        string got = Run(keys, m, cs);
        string exp = Conv.Encode(expect, cs);
        if (got == exp) pass++;
        else { fail++; Console.WriteLine("SAI  [" + m + "/" + cs + "] " + keys + "  =>  " + got + "   (cần: " + exp + ")"); }
    }

    static int Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Typer.Down = vk => vk == 0x10 && shift;
        Typer.Sender = (bs, text, vk) =>
        {
            screen.Length = Math.Max(0, screen.Length - bs);
            screen.Append(text);
            if (vk != 0) screen.Append(VkChar(vk));
        };

        Eq("ngayf mai cos meeting ddaays ", "ngày mai có meeting đấy ");
        Eq("Vieejt Nam.", "Việt Nam.");
        // Xoá lùi như iPhone: bỏ phím vừa gõ
        Eq("DDangw<", "Đang");
        Eq("DDangw< ", "Đang ");
        Eq("tieengs<", "tiêng");
        Eq("tieengs<<g ", "tiêng ");
        Eq("meeting<", "meetin");
        Eq("anh<", "an");
        Eq("nguowif<<", "ngươ");
        Eq("nguowif< ", "ngươi ");
        Eq("tieengs<<gs ", "tiếng ", InputMethod.Telex, Charset.VNIWin);
        // Tắt tính năng: xoá từng ký tự như cũ
        undo = false;
        Eq("tieengs<<ng ", "tiếng ");
        Eq("DDangw<", "Đăn");
        undo = true;
        Eq("hdd k thanhf chuwx dd dc ", "hđ k thành chữ đ dc ");
        Eq("cddt hdd ", "cđt hđ ", InputMethod.Telex, Charset.TCVN3);
        Eq("chuwxk luoonhieenr ", "chữk luônhiển ");
        // Tự viết hoa đầu câu
        Eq("xin chaof. hom nay dduowcj! tooi ddi\nok nhes ", "xin chào. Hom nay được! Tôi đi\nOk nhé ");
        Eq("gias 3.5 trieeuj. xong ", "giá 3.5 triệu. Xong ");
        Eq("vaof www.google.com nhes ", "vào www.google.com nhé ");
        Eq("xong. meeting nhes ", "xong. Meeting nhé ");
        Eq("tieengs<<<ng ", "tiêng ");
        Eq("hoaf<<<<", "");
        Eq("mees<ting ", "meeting ");
        Eq("meeting<<<<<<<", "");
        Eq("test, file, user ", "test, file, user ");
        Eq("set max, tooi sex ddi ", "set max, tôi sẽ đi ");
        Eq("nguowif Vieejt ", "người Việt ", InputMethod.Telex, Charset.TCVN3);
        Eq("nguowif Vieejt ", "người Việt ", InputMethod.Telex, Charset.VNIWin);
        Eq("nguowif Vieejt ", "người Việt ", InputMethod.Telex, Charset.UnicodeCompound);
        Eq("Vie65t Nam d9i ho5c ", "Việt Nam đi học ", InputMethod.VNI);
        // Gõ tắt
        Settings.SetMacrosText(Settings.DefaultMacros);
        macros = true;
        Eq("ko bieets ", "không biết ");
        Eq("xong. ko sao ", "xong. Không sao ");
        Eq("KO ", "KHÔNG ");
        Eq("kys hdd vowis cddt. ", "ký hợp đồng với chủ đầu tư. ");
        Eq("ko<o ", "không ");
        macros = false;
        Eq("ko bieets ", "ko biết ");
        // Danh sách phần mềm
        Settings.SetAppsText("# ghi chú\nacad = Anh\nZalo.exe = Việt\nexcel=English");
        bool v1, v2, v3;
        if (Settings.AppModes.TryGetValue("acad", out v1) && !v1 && Settings.AppModes.TryGetValue("zalo", out v2) && v2
            && Settings.AppModes.TryGetValue("EXCEL", out v3) && !v3 && Settings.AppModes.Count == 3) pass++;
        else { fail++; Console.WriteLine("SAI  đọc danh sách phần mềm"); }
        // Đặt, đổi, bỏ một phần mềm trong danh sách (nút chọn phần mềm đang mở)
        string apps = "# ghi chú\nacad = Anh\nZalo.exe = Việt";
        AppLine(apps, "LoL.exe", false, "# ghi chú\nacad = Anh\nZalo.exe = Việt\nlol = Anh");
        AppLine(apps, "zalo", false, "# ghi chú\nacad = Anh\nzalo = Anh");
        AppLine(apps, "ACAD", null, "# ghi chú\nZalo.exe = Việt");
        AppLine(apps, "game", null, apps);
        AppLine("a = Anh\nb = Anh\na = Việt", "a", true, "b = Anh\na = Việt");
        Console.WriteLine("Giả lập phím: đạt " + pass + "/" + (pass + fail));
        return fail == 0 ? 0 : 1;
    }
}
