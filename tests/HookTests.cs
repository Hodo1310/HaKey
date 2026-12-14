// Giả lập bàn phím + màn hình để kiểm thử đường đi của phím (xoá lùi, bảng mã, dấu cách).
using System;
using System.Text;
using HaKey;

static class HookTests
{
    static StringBuilder screen = new StringBuilder();
    static bool shift, ctrl;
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

    static void AppLine(string text, string app, string mode, string expect)
    {
        string got = Settings.WithAppLine(text, app, mode);
        if (got == expect) pass++;
        else { fail++; Console.WriteLine("SAI  danh sách phần mềm " + app + ": [" + got.Replace("\n", " | ") + "]"); }
    }

    /// Gõ trong phần mềm kiểu Game: bắt đầu ở tiếng Anh như khi vừa chuyển vào game. '~' là phím Esc.
    static void Game(string keys, string expect)
    {
        Settings.Method = InputMethod.Telex; Settings.Charset = Charset.Unicode; Settings.AutoEnglish = true; Settings.ModernTone = false;
        Settings.AutoCap = true; Settings.UndoBackspace = true; Settings.MacroEnabled = false; Settings.PerApp = true;
        Settings.Enabled = true;
        var t = new Typer();
        t.EnterApp("league of legends");
        screen.Length = 0;
        foreach (char c in keys)
        {
            if (c == '~') { t.TestKeyDown(0x1B); continue; }
            if (c == '\n') { Press(t, 0x0D); continue; }
            shift = char.IsUpper(c);
            Press(t, c == ' ' ? 0x20 : char.ToUpperInvariant(c));
            shift = false;
        }
        string got = screen.ToString();
        bool english = !Settings.Enabled;
        if (got == expect && english) pass++;
        else { fail++; Console.WriteLine("SAI  [Game] " + keys.Replace("\n", "⏎") + "  =>  " + got.Replace("\n", "⏎") + (english ? "" : " (chưa về tiếng Anh)") + "   (cần: " + expect.Replace("\n", "⏎") + ")"); }
    }

    /// Gõ trong AutoCAD kiểu CAD: '[' = AutoCAD vào một lệnh, ']' = AutoCAD rảnh lại, '#' = bấm phím tắt đổi Việt/Anh,
    /// '*' = bấm đúp chuột, '~' = Esc, '<' = Backspace.
    static void Cad(string keys, string expect, bool endVi = false)
    {
        Settings.Method = InputMethod.Telex; Settings.Charset = Charset.Unicode; Settings.AutoEnglish = true; Settings.ModernTone = false;
        Settings.AutoCap = true; Settings.UndoBackspace = true; Settings.MacroEnabled = false; Settings.PerApp = true;
        Settings.Enabled = true;
        var t = new Typer();
        t.EnterApp("acad");
        screen.Length = 0;
        foreach (char c in keys)
        {
            if (c == '[') { t.CadState(true); continue; }
            if (c == ']') { t.CadState(false); continue; }
            if (c == '#') { t.Toggle(true); continue; }
            if (c == '*') { t.TestDoubleClick(); continue; }
            if (c == '@') { t.EnterApp("acad"); continue; }   // Alt+Tab ra rồi quay lại AutoCAD
            if (c == '~') { t.TestKeyDown(0x1B); continue; }
            if (c == '<') { Press(t, 8); continue; }
            if (c == '\n') { Press(t, 0x0D); continue; }
            shift = char.IsUpper(c);
            Press(t, c == ' ' ? 0x20 : char.ToUpperInvariant(c));
            shift = false;
        }
        string got = screen.ToString();
        if (got == expect && Settings.Enabled == endVi) pass++;
        else { fail++; Console.WriteLine("SAI  [CAD] " + keys.Replace("\n", "⏎") + "  =>  " + got.Replace("\n", "⏎") + (Settings.Enabled == endVi ? "" : " (sai chế độ cuối)") + "   (cần: " + expect.Replace("\n", "⏎") + ")"); }
    }

    static void Check(string name, Func<bool> test)
    {
        bool ok;
        try { ok = test(); } catch (Exception e) { ok = false; name += " (" + e.Message + ")"; }
        if (ok) pass++; else { fail++; Console.WriteLine("SAI  " + name); }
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
        Typer.Down = vk => (vk == 0x10 && shift) || (vk == 0x11 && ctrl);
        Typer.Sender = (bs, text, vk) =>
        {
            screen.Length = Math.Max(0, screen.Length - bs);
            screen.Append(text);
            if (vk != 0) screen.Append(VkChar(vk));
        };

        Eq("ngayf mai cos meeting ddaays ", "ngày mai có meeting đấy ");
        Eq("Vieejt Nam.", "Việt Nam.");
        Eq("quyets quyeets quyeenf quyeenr ", "quyét quyết quyền quyển ");
        Eq("quyets ", "quyét ", InputMethod.Telex, Charset.TCVN3);
        Eq("quyets ", "quyét ", InputMethod.Telex, Charset.VNIWin);
        Eq("quyet1 quye6t1 quye6n2 ", "quyét quyết quyền ", InputMethod.VNI);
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
        // Gõ đúp phím dấu để huỷ như UniKey, từ Anh không bị tách thành chữ Việt
        Eq("lisp lipss lissp desk ", "lisp lips lisp desk ");
        Eq("lipss<s ", "lips ");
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
        AppLine(apps, "LoL.exe", "Anh", "# ghi chú\nacad = Anh\nZalo.exe = Việt\nlol = Anh");
        AppLine(apps, "zalo", "Anh", "# ghi chú\nacad = Anh\nzalo = Anh");
        AppLine(apps, "ACAD", null, "# ghi chú\nZalo.exe = Việt");
        AppLine(apps, "game", null, apps);
        AppLine("a = Anh\nb = Anh\na = Việt", "a", "Việt", "b = Anh\na = Việt");
        AppLine(apps, "acad", "Game", "# ghi chú\nacad = Game\nZalo.exe = Việt");
        // Kiểu Game: WW dùng kĩ năng không thành ư; Enter mở chat gõ tiếng Việt; Enter gửi hoặc Esc về tiếng Anh
        Settings.SetAppsText("league of legends = Game\nzalo = Việt");
        if (Settings.GameApps.Contains("League of Legends") && Settings.AppModeName("league of legends") == "Game"
            && Settings.AppModeName("zalo") == "Việt" && Settings.AppModeName("x") == "") pass++;
        else { fail++; Console.WriteLine("SAI  đọc kiểu Game"); }
        Game("wwqer", "wwqer");
        Game("ww\nchaof banj\nww", "ww\nChào bạn\nww");
        Game("ww\nhello\nqwe", "ww\nHello\nqwe");
        Game("ww\nddi ~ww", "ww\nĐi ww");          // ~ = Esc: đóng chat, về tiếng Anh
        Game("\nchaof\n\nvieejt\nw", "\nChào\n\nViệt\nw");
        // Kiểu CAD: gõ lệnh tiếng Anh (exx không thành ẽ), đang trong lệnh MTEXT/TEXT thì gõ tiếng Việt
        Settings.SetAppsText("acad = CAD\nzalo = Việt");
        if (Settings.CadApps.Contains("ACAD") && Settings.AppModeName("acad") == "CAD" && !Settings.GameApps.Contains("acad")
            && Settings.AppModeName("zalo") == "Việt") pass++;
        else { fail++; Console.WriteLine("SAI  đọc kiểu CAD"); }
        Settings.RememberApp("acad", true);
        if (Settings.AppModeName("acad") == "CAD") pass++; else { fail++; Console.WriteLine("SAI  phím tắt ghi đè kiểu CAD"); }
        AppLine(apps, "acad", "CAD", "# ghi chú\nacad = CAD\nZalo.exe = Việt");
        // Kiểu tiếng Anh hiện là "English"; file cũ ghi "Anh" vẫn đọc được
        Settings.SetAppsText("cmd = Anh\npwsh = English");
        if (Settings.AppModeName("cmd") == "English" && Settings.AppModeName("pwsh") == "English") pass++;
        else { fail++; Console.WriteLine("SAI  đọc kiểu English"); }
        Settings.SetAppsText("acad = CAD\nzalo = Việt");
        Cad("exx\nmt\n[ddaay laf chuwx ]exx\n", "exx\nmt\nđây là chữ exx\n");
        Cad("l\n[ddd c\n]dd ", "l\nddd c\ndd ");                // LINE không phải lệnh chữ: giữ tiếng Anh
        Cad("dt [vieejt\n]", "dt việt\n");                      // gõ cách thay Enter để chạy lệnh
        Cad("mt\n[chuwx ]\n[nuwax ]", "mt\nchữ \nnữa ");     // Enter trống là lặp MTEXT
        Cad("l\n[]\n[ddd", "l\n\nddd");                          // lặp LINE
        Cad("*[ddaay ]", "đây ");                               // bấm đúp vào chữ để sửa
        Cad("[*ddaay ]", "đây ");                               // cú bấm thứ nhất đã làm AutoCAD báo bận
        Cad("l\n[*ddd", "l\nddd");                              // bấm đúp trong lệnh LINE gõ tên: giữ tiếng Anh
        Cad("[ddaay ]", "ddaay ");                              // bấm nút lệnh trên thanh công cụ
        Cad("mt~l\n[ddd", "mtl\nddd");                          // Esc bỏ chữ đang gõ dở
        Cad("mtx<\n[vieejt", "mt\nviệt", true);                 // Backspace sửa tên lệnh
        Cad("mt\n[#chuwx ]ex ", "mt\nchuwx ex ");              // trong lệnh tự đổi sang tiếng Anh thì giữ đến khi AutoCAD rảnh
        Cad("#vieejt ", "việt ", true);                         // lúc rảnh tự bật tiếng Việt cũng được giữ
        Cad("m[t\nvieejt", "mt\nviệt", true);                  // AutoCAD báo bận ngay từ chữ đầu của tên lệnh
        Cad("l[\nddd", "l\nddd");
        Cad("mt\n[@[vieejt", "mt\nviệt", true);                  // Alt+Tab quay lại khung MTEXT đang mở
        Cad("l\n[@[ddd", "l\nddd");                              // quay lại giữa lệnh LINE
        Cad("mt\n[@][ddd", "mt\nddd");                           // MTEXT xong lúc đi vắng, sau đó bấm nút lệnh khác
        Cad("mt\n[]@[ddd", "mt\nddd");
        // Việt/Anh theo phần mềm: phần mềm không có trong danh sách dùng chế độ người dùng tự chọn,
        // không mang theo chế độ của phần mềm trước; bấm phím tắt không tự thêm phần mềm vào danh sách
        Settings.SetAppsText("cmd = English\nacad = CAD\nzalo = Việt\nlol = Game");
        Settings.PerApp = true; Settings.Enabled = true; Settings.UserVi = true;
        var p = new Typer();
        Check("vào cmd thì gõ tiếng Anh", () => { p.EnterApp("cmd"); return !Settings.Enabled; });
        Check("từ cmd sang Word thì về tiếng Việt", () => { p.EnterApp("winword"); return Settings.Enabled; });
        Check("AutoCAD rảnh thì tiếng Anh", () => { p.EnterApp("acad"); p.CadState(true); p.CadState(false); return !Settings.Enabled; });
        Check("từ AutoCAD sang Excel thì về tiếng Việt", () => { p.EnterApp("excel"); return Settings.Enabled; });
        Check("rời game lúc đang tiếng Anh, sang Zalo vẫn tiếng Việt", () => { p.EnterApp("lol"); bool en = !Settings.Enabled; p.EnterApp("winword"); return en && Settings.Enabled; });
        Check("tự đổi sang tiếng Anh ở Excel thì đó là chế độ chung", () => { p.EnterApp("excel"); p.Toggle(true); p.EnterApp("winword"); return !Settings.Enabled && !Settings.UserVi; });
        Check("phím tắt không thêm Excel vào danh sách", () => Settings.AppModeName("excel") == "" && Settings.AppModeName("winword") == "");
        Check("phần mềm trong danh sách vẫn đổi theo danh sách", () => { p.EnterApp("zalo"); return Settings.Enabled; });
        Check("đổi tạm trong Zalo không đổi chế độ chung", () => { p.Toggle(true); bool en = !Settings.Enabled; p.EnterApp("winword"); return en && !Settings.Enabled && Settings.AppModeName("zalo") == "Việt"; });
        Check("tắt Việt/Anh theo phần mềm thì không tự đổi", () => { Settings.PerApp = false; Settings.Enabled = true; p.EnterApp("cmd"); bool ok = Settings.Enabled; Settings.PerApp = true; return ok; });
        // Ctrl+Shift: không đổi nhầm
        Settings.HotkeyAltZ = false; Settings.Enabled = true; Settings.UserVi = true;
        var q = new Typer();
        q.EnterApp("winword");
        Check("Ctrl+Shift đổi Việt/Anh", () => { ctrl = true; q.TestKeyDown(0xA2); shift = true; q.TestKeyDown(0xA0); q.TestKeyUp(0xA0); shift = false; q.TestKeyUp(0xA2); ctrl = false; return !Settings.Enabled; });
        Check("giữ Ctrl+Shift bấm chuột thì không đổi", () => { ctrl = true; q.TestKeyDown(0xA2); shift = true; q.TestKeyDown(0xA0); q.TestMouseDown(); q.TestKeyUp(0xA0); shift = false; q.TestKeyUp(0xA2); ctrl = false; return !Settings.Enabled; });
        Check("Ctrl bị kẹt sau Ctrl+Alt+Del: bấm Shift một mình không đổi", () =>
        {
            ctrl = true; q.TestKeyDown(0xA2); ctrl = false;   // không thấy lúc nhả Ctrl
            shift = true; q.TestKeyDown(0xA0); q.TestKeyUp(0xA0); shift = false;
            return !Settings.Enabled;
        });
        Check("Ctrl+Shift+mũi tên (chọn chữ) không đổi", () => { ctrl = true; q.TestKeyDown(0xA2); shift = true; q.TestKeyDown(0xA0); q.TestKeyDown(0x27); q.TestKeyUp(0xA0); shift = false; q.TestKeyUp(0xA2); ctrl = false; return !Settings.Enabled; });
        Console.WriteLine("Giả lập phím: đạt " + pass + "/" + (pass + fail));
        return fail == 0 ? 0 : 1;
    }
}
