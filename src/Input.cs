// Bắt phím toàn hệ thống (low-level hook) và gửi chữ đã ghép vào ứng dụng đang gõ.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace HaKey
{
    static class Native
    {
        public const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
        public const int WM_KEYDOWN = 0x100, WM_KEYUP = 0x101, WM_SYSKEYDOWN = 0x104, WM_SYSKEYUP = 0x105;
        public const int WM_LBUTTONDOWN = 0x201, WM_RBUTTONDOWN = 0x204, WM_MBUTTONDOWN = 0x207;
        public const uint LLKHF_EXTENDED = 0x01, LLKHF_INJECTED = 0x10;
        public const uint INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_EXTENDEDKEY = 0x1, KEYEVENTF_KEYUP = 0x2, KEYEVENTF_UNICODE = 0x4;

        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT { public uint type; public InputUnion u; }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll")] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetDoubleClickTime();
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        public delegate void WinEventProc(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr hmod, WinEventProc proc, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [StructLayout(LayoutKind.Sequential)]
        public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }
        [DllImport("user32.dll")] public static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);
        [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint tid, uint msg, IntPtr w, IntPtr l);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern UIntPtr SetTimer(IntPtr h, UIntPtr id, uint ms, IntPtr proc);
        [StructLayout(LayoutKind.Sequential)]
        public struct LASTINPUTINFO { public uint cbSize, dwTime; }
        [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO li);
        [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern bool QueryFullProcessImageName(IntPtr h, int flags, System.Text.StringBuilder name, ref int size);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
        public delegate bool EnumWindowsProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc f, IntPtr l);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int val, int size);
    }

    /// Xử lý phím: giữ từ đang gõ, quyết định chữ hiện ra.
    public class Typer
    {
        public static readonly IntPtr Magic = new IntPtr(0x534E4755);
        const int VK_ESCAPE = 0x1B, VK_BACK = 0x08, VK_TAB = 0x09, VK_RETURN = 0x0D, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12,
            VK_CAPITAL = 0x14, VK_SPACE = 0x20, VK_LWIN = 0x5B, VK_RWIN = 0x5C,
            VK_LSHIFT = 0xA0, VK_RSHIFT = 0xA1, VK_LCONTROL = 0xA2, VK_RCONTROL = 0xA3, VK_LMENU = 0xA4, VK_RMENU = 0xA5;

        Composer comp;
        string shown = "";
        WordLang last = WordLang.None;
        IntPtr lastWindow = IntPtr.Zero;
        bool caps;
        bool ctrlHeld, shiftHeld, comboArmed, comboSpoiled;

        IntPtr kbHook = IntPtr.Zero, msHook = IntPtr.Zero;
        Native.HookProc kbProc, msProc;

        public readonly List<Decision> Recent = new List<Decision>();
        public event Action Toggled;
        public event Action<Decision> Decided;

        public bool Enabled
        {
            get { return Settings.Enabled; }
            set { Settings.Enabled = value; Reset(); }
        }

        public Typer() { DoReset(); caps = (Native.GetKeyState(VK_CAPITAL) & 1) != 0; }

        // Giao diện gọi Reset() từ luồng khác: chỉ đặt cờ, luồng bắt phím tự làm ở phím kế tiếp.
        volatile bool pendingReset;
        public void Reset() { if (hookThreadId != 0 && Native.GetCurrentThreadId() != hookThreadId) pendingReset = true; else DoReset(); }

        void DoReset()
        {
            pendingReset = false;
            comp = new Composer(Settings.Method, Settings.ModernTone, Settings.AutoEnglish);
            shown = "";
        }

        public void ResetContext() { DoReset(); last = WordLang.None; capPending = false; afterPunct = false; }

        // Tự viết hoa đầu câu (như iPhone): sau ". ", "! ", "? " hoặc sau Enter, chữ cái đầu tiên được viết hoa.
        // Bấm chuột hay đổi cửa sổ thì không biết đang ở đâu trong câu nên không viết hoa.
        bool capPending, afterPunct;

        void TrackSentence(int vk, bool shift)
        {
            bool end = (vk == 0xBE && !shift) || (vk == '1' && shift) || (vk == 0xBF && shift);   // . ! ?
            bool opener = vk == 0xDE || (vk == '9' && shift) || vk == 0xDB;                       // " ' ( [
            if (vk == VK_RETURN) { capPending = true; afterPunct = false; }
            else if (vk == VK_SPACE) { if (afterPunct) capPending = true; }
            else if (end) { afterPunct = true; capPending = false; }
            else if (!(opener && capPending)) { capPending = false; afterPunct = false; }
        }

        /// Đổi Việt/Anh. Việc ghi file và vẽ lại giao diện do người nghe sự kiện Toggled làm (ở luồng giao diện).
        public void Toggle() { Toggle(false); }

        /// fromHotkey: đổi bằng phím tắt khi đang ở trong một phần mềm → ghi nhớ chế độ cho phần mềm đó.
        /// (Bấm biểu tượng khay thì cửa sổ đang chọn là thanh tác vụ, không ghi nhớ.)
        public void Toggle(bool fromHotkey)
        {
            // Bấm phím tắt ngay sau khi chuyển cửa sổ: lấy đúng phần mềm đang dùng trước khi ghi nhớ
            if (fromHotkey && Sender == null && hookThreadId != 0 && Native.GetCurrentThreadId() == hookThreadId)
                SyncForeground(Native.GetForegroundWindow());
            Enabled = !Enabled;
            if (cadApp) { cadManual = true; cadAutoVi = false; }   // tự đổi trong AutoCAD: giữ đến khi xong lệnh
            // Đổi ở phần mềm không có trong danh sách (hoặc bấm biểu tượng khay): đó là chế độ của người dùng, các phần mềm
            // khác không có trong danh sách dùng theo. Đổi trong phần mềm có trong danh sách thì chỉ tạm cho lần dùng đó.
            if (!AppListed(currentApp)) Settings.UserVi = Enabled;
            if (Toggled != null) Toggled();
        }

        // ---------- Việt/Anh theo phần mềm ----------
        // Phần mềm có trong danh sách (phan-mem.txt) thì tự đổi theo danh sách. Phần mềm khác dùng chế độ người dùng tự chọn
        // gần nhất (Settings.UserVi), không bị mang theo chế độ của phần mềm trước (AutoCAD, game, cmd đang ở tiếng Anh).
        // Bấm phím tắt không tự thêm phần mềm vào danh sách: muốn đặt thì dùng nút "Chọn phần mềm đang mở".
        public event Action AppSwitched;                // đã tự đổi chế độ vì chuyển sang phần mềm khác
        volatile string currentApp;
        Native.WinEventProc winEventProc;
        IntPtr winEventHook = IntPtr.Zero;
        readonly Dictionary<uint, string> procNames = new Dictionary<uint, string>();
        static readonly string OwnProcess = Process.GetCurrentProcess().ProcessName.ToLowerInvariant();

        /// Tên file chạy (không .exe, viết thường) của tiến trình, đọc thẳng bằng QueryFullProcessImageName.
        public static string FastProcessName(uint pid)
        {
            IntPtr h = Native.OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new System.Text.StringBuilder(1024); int n = sb.Capacity;
                if (!Native.QueryFullProcessImageName(h, 0, sb, ref n)) return null;
                return System.IO.Path.GetFileNameWithoutExtension(sb.ToString()).ToLowerInvariant();
            }
            finally { Native.CloseHandle(h); }
        }

        string ProcessNameOf(IntPtr hwnd)
        {
            uint pid;
            Native.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return null;
            string name;
            if (procNames.TryGetValue(pid, out name)) return name;
            name = FastProcessName(pid);   // chạy trong hook nên phải nhanh: không quét cả danh sách tiến trình
            if (name == null) { try { name = Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant(); } catch { name = null; } }
            if (procNames.Count > 200) procNames.Clear();
            procNames[pid] = name;
            return name;
        }

        void OnForeground(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            SyncForeground(hwnd);
        }

        /// Đổi cửa sổ: xoá từ đang gõ dở, đổi Việt/Anh theo phần mềm. Gọi ở mỗi phím (đồng bộ, trước khi xử lý phím)
        /// và khi Windows báo đổi cửa sổ. Tín hiệu của Windows đến chậm hơn phím đầu tiên nếu gõ ngay sau khi chuyển
        /// cửa sổ, nên cửa sổ đã xử lý rồi thì bỏ qua, không xoá mất chữ đang gõ.
        IntPtr fgWindow = IntPtr.Zero;
        void SyncForeground(IntPtr hwnd)
        {
            if (hwnd == fgWindow) return;
            fgWindow = hwnd;
            ResetContext();
            if (hwnd == IntPtr.Zero) return;
            string app = ProcessNameOf(hwnd);
            if (app == null || app == OwnProcess || app == "explorer" || app == "shellexperiencehost" || app == "searchhost") { currentApp = null; gameApp = false; cadApp = false; return; }
            if (app == currentApp) return;   // cửa sổ khác của cùng phần mềm (hộp thoại, khung sửa chữ AutoCAD): giữ nguyên chế độ
            EnterApp(app);
        }

        /// Đã chuyển sang phần mềm app: đổi Việt/Anh theo danh sách. Tách riêng để kiểm thử gọi được.
        public void EnterApp(string app)
        {
            currentApp = app;
            gameApp = Settings.GameApps.Contains(app);
            cadApp = Settings.CadApps.Contains(app);
            // Quay lại AutoCAD giữa lúc đang sửa chữ (Alt+Tab ra xem tài liệu): lệnh cũ vẫn chạy, dùng lại kết luận lúc lệnh bắt đầu
            cadInCommand = false; cadResume = true; cadDblClick = false; cadTyped.Length = 0;
            cadTypingCmd = false; cadDecided = false; cadAutoVi = false; cadManual = false;
            if (!Settings.PerApp) return;
            bool vi;
            if (!Settings.AppModes.TryGetValue(app, out vi)) vi = Settings.UserVi;
            if (vi != Settings.Enabled)
            {
                Settings.Enabled = vi;
                DoReset();
                if (AppSwitched != null) AppSwitched();
            }
        }

        /// Phần mềm có dòng riêng trong danh sách (English, Việt, Game, CAD).
        static bool AppListed(string app)
        {
            return app != null && Settings.PerApp && Settings.AppModes.ContainsKey(app);
        }
        public string CurrentApp { get { return currentApp; } }

        // ---------- Kiểu Game: Enter mở khung chat → tiếng Việt; Enter gửi hoặc Esc → tiếng Anh ----------
        volatile bool gameApp;
        public bool InGame { get { return gameApp && Settings.PerApp; } }

        void GameChat(bool open)
        {
            Settings.Enabled = open;
            ResetContext();
            if (open) capPending = true;   // như sau Enter: chữ đầu câu chat được viết hoa
            if (AppSwitched != null) AppSwitched();
        }

        // ---------- Kiểu CAD: AutoCAD rảnh (đang chờ gõ lệnh) → tiếng Anh; đang trong lệnh viết chữ (MTEXT, TEXT...) → tiếng Việt ----------
        // Phím gõ lệnh và phím gõ chữ MTEXT đều vào cùng cửa sổ vùng vẽ, nên không nhìn cửa sổ được mà phải hỏi AutoCAD qua COM.
        // Khi đang trong lệnh, AutoCAD từ chối mọi lời gọi COM (RPC_E_CALL_REJECTED), lúc rảnh thì CMDNAMES rỗng.
        // AutoCAD cũng báo bận ngay từ chữ đầu tiên gõ ở dòng lệnh (lúc gợi ý tên lệnh), nên HaKey tự theo dõi tên lệnh
        // đang gõ và quyết định Việt/Anh ngay lúc bấm Enter hoặc cách. Lệnh bắt đầu mà không gõ tên (bấm nút trên thanh
        // công cụ) thì chỉ tính là sửa chữ khi vừa bấm đúp chuột.
        volatile bool cadApp, cadInCommand;
        public bool InCad { get { return cadApp && Settings.PerApp; } }
        /// Đang ở phần mềm tự đổi Việt/Anh (Game hoặc CAD): không hiện bảng báo mỗi lần đổi.
        public bool AutoSwitching { get { return InGame || InCad; } }

        /// Lệnh viết hoặc sửa chữ (tên đầy đủ và tên tắt mặc định của AutoCAD).
        public static readonly HashSet<string> CadTextCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MT", "MTEXT", "T", "TEXT", "DT", "DTEXT", "ED", "DDEDIT", "TEXTEDIT", "MTEDIT",
            "ATE", "ATTEDIT", "EATTEDIT", "TABLEDIT", "MLD", "MLEADER", "LE", "QLEADER", "MLEADEREDIT",
        };
        readonly System.Text.StringBuilder cadTyped = new System.Text.StringBuilder();
        string cadCmd = "";
        volatile bool cadTypingCmd;   // đang gõ tên lệnh ở dòng lệnh
        volatile bool cadDecided;     // vừa chốt tên lệnh bằng Enter: lần AutoCAD báo bận kế tiếp là lệnh đó, đã quyết rồi
        volatile bool cadAutoVi;      // tiếng Việt do kiểu CAD tự bật (AutoCAD rảnh thì tắt)
        volatile bool cadDblClick, cadResume, cadLastText;
        volatile bool cadManual;      // người dùng tự bấm phím tắt đổi Việt/Anh: không tự đổi nữa cho đến khi xong lệnh
        bool cadNoCap;                // Enter ở dòng lệnh không phải xuống dòng câu văn: không tự viết hoa chữ sau đó
        int cadDblClickAt, cadDecidedAt, cadBusyAt, lastDownAt, lastDownX, lastDownY;
        volatile bool cadBusyByCmd;   // lần bận hiện tại là do gõ tên lệnh

        /// Phím gõ ở dòng lệnh: ghép tên lệnh, Enter hoặc cách thì chốt (Enter trống là lặp lệnh trước).
        void CadKey(int vk, bool shift)
        {
            if (cadInCommand && !cadTypingCmd) return;   // đang trong lệnh (gõ chữ MTEXT, chọn C, U của LINE...): không phải tên lệnh
            if ((vk >= 'A' && vk <= 'Z') || (vk >= '0' && vk <= '9' && !shift)) { cadTyped.Append((char)vk); cadTypingCmd = true; }
            else if (vk == VK_BACK) { if (cadTyped.Length > 0) cadTyped.Length--; }
            else if (vk == VK_RETURN || vk == VK_SPACE)
            {
                if (cadTyped.Length > 0) cadCmd = cadTyped.ToString();
                cadTyped.Length = 0; cadTypingCmd = false;
                bool text = CadTextCommands.Contains(cadCmd.TrimStart('_', '-', '.', '\''));
                cadDecided = true; cadDecidedAt = Environment.TickCount; cadLastText = text;
                cadNoCap = true;
                if (!cadManual) CadApply(text);
            }
            else if (vk == VK_ESCAPE) { cadTyped.Length = 0; cadTypingCmd = false; }
            else if (vk == 0xBD || vk == 0xBE || vk == 0xDE) { }   // - . ' đứng trước tên lệnh: bỏ qua
            else { cadTyped.Length = 0; cadTypingCmd = false; }
        }

        void CadApply(bool vi)
        {
            cadAutoVi = vi;
            capPending = false;
            if (Settings.Enabled == vi) return;
            Enabled = vi;
            if (AppSwitched != null) AppSwitched();
        }

        /// Bấm đúp chuột (vào chữ để sửa). Gọi từ móc chuột.
        void CadMouseDown(int x, int y, int time)
        {
            bool dbl = unchecked(time - lastDownAt) <= DoubleClickMs && Math.Abs(x - lastDownX) <= 4 && Math.Abs(y - lastDownY) <= 4;
            lastDownAt = time; lastDownX = x; lastDownY = y;
            if (dbl) CadDoubleClick();
        }
        static readonly int DoubleClickMs = (int)Native.GetDoubleClickTime();
        public void TestDoubleClick() { CadDoubleClick(); }

        void CadDoubleClick()
        {
            cadDblClickAt = Environment.TickCount; cadDblClick = true;
            // Cú bấm thứ nhất có thể đã làm AutoCAD báo bận (chọn đối tượng) trước khi thấy bấm đúp: xét lại ngay
            if (cadInCommand && !cadBusyByCmd && !cadManual && unchecked(Environment.TickCount - cadBusyAt) < 1500)
            { cadDblClick = false; cadLastText = true; CadApply(true); }
        }

        /// Báo trạng thái AutoCAD (luồng hỏi AutoCAD gọi): inCommand = AutoCAD đang bận (trong lệnh hoặc đang gõ tên lệnh).
        /// Trong lệnh mà người dùng tự bấm phím tắt đổi Việt/Anh thì giữ đến khi AutoCAD rảnh.
        public void CadState(bool inCommand)
        {
            if (!InCad) return;
            if (!inCommand)
            {
                cadResume = false;
                bool was = cadInCommand;
                cadInCommand = false;
                // Lệnh xong thì về tiếng Anh. Enter trống mà không có lệnh để lặp thì AutoCAD vẫn rảnh: chờ một chút rồi tắt tiếng Việt.
                if (was) { cadDecided = false; cadLastText = false; cadTypingCmd = false; cadManual = false; CadApply(false); }
                else if (cadAutoVi && !cadManual && unchecked(Environment.TickCount - cadDecidedAt) > 800) { cadDecided = false; CadApply(false); }
                return;
            }
            if (cadInCommand) return;
            cadInCommand = true;
            cadBusyAt = Environment.TickCount;
            cadBusyByCmd = cadTypingCmd || cadDecided;
            if (cadTypingCmd) return;                        // bận vì đang gõ tên lệnh, chờ Enter
            if (cadDecided) { cadDecided = false; return; }  // lệnh vừa gõ tên, đã quyết lúc bấm Enter
            bool dbl = cadDblClick && unchecked(Environment.TickCount - cadDblClickAt) < 2000;
            bool text = dbl || (cadResume && cadLastText);   // bấm đúp vào chữ, hoặc quay lại giữa lệnh viết chữ
            cadDblClick = false; cadResume = false; cadLastText = text;
            if (!cadManual) CadApply(text);
        }

        static readonly Dictionary<string, string> CadProgIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "acad", "AutoCAD.Application" }, { "zwcad", "ZWCAD.Application" }, { "gcad", "GstarCAD.Application" },
        };
        object cadObj;
        string cadObjApp;

        /// Hỏi AutoCAD: 1 = đang trong lệnh, 0 = rảnh, -1 = không hỏi được (giữ nguyên chế độ).
        int QueryCad(string app)
        {
            string progId;
            if (!CadProgIds.TryGetValue(app, out progId)) return -1;
            try
            {
                if (cadObj == null || cadObjApp != app) { cadObj = Marshal.GetActiveObject(progId); cadObjApp = app; }
                object doc = cadObj.GetType().InvokeMember("ActiveDocument", System.Reflection.BindingFlags.GetProperty, null, cadObj, null);
                object v = doc.GetType().InvokeMember("GetVariable", System.Reflection.BindingFlags.InvokeMethod, null, doc, new object[] { "CMDNAMES" });
                Marshal.ReleaseComObject(doc);
                return string.IsNullOrEmpty(v as string) ? 0 : 1;
            }
            catch (Exception e)
            {
                if (e is System.Reflection.TargetInvocationException && e.InnerException != null) e = e.InnerException;
                var ce = e as COMException;
                uint hr = ce == null ? 0 : (uint)ce.ErrorCode;
                if (hr == 0x80010001 || hr == 0x8001010A) return 1;   // RPC_E_CALL_REJECTED, RPC_E_SERVERCALL_RETRYLATER: đang bận trong lệnh
                cadObj = null;   // AutoCAD đã tắt hoặc chưa mở bản vẽ: lần sau lấy lại
                return -1;
            }
        }

        Thread cadThread;

        void StartCadWatch()
        {
            cadThread = new Thread(delegate()
            {
                while (true)
                {
                    try
                    {
                        string app = currentApp;
                        if (InCad && app != null)
                        {
                            int s = QueryCad(app);
                            if (s >= 0) CadState(s == 1);
                            Thread.Sleep(120);
                        }
                        else { cadObj = null; Thread.Sleep(300); }
                    }
                    catch { Thread.Sleep(1000); }
                }
            });
            cadThread.IsBackground = true;
            cadThread.Name = "HaKey.Cad";
            cadThread.Start();
        }

        // ---------- Hook: chạy trên luồng riêng, ưu tiên cao, để không bị Windows bỏ qua khi giao diện bận ----------
        volatile uint hookThreadId;
        Thread hookThread;

        public void Install()
        {
            WarmUp();
            var ready = new ManualResetEvent(false);
            hookThread = new Thread(delegate()
            {
                hookThreadId = Native.GetCurrentThreadId();
                kbProc = KeyboardProc;
                msProc = MouseProc;
                Hook();
                winEventProc = OnForeground;
                winEventHook = Native.SetWinEventHook(3 /* EVENT_SYSTEM_FOREGROUND */, 3, IntPtr.Zero, winEventProc, 0, 0, 0 /* OUTOFCONTEXT */);
                Native.SetTimer(IntPtr.Zero, UIntPtr.Zero, 2000, IntPtr.Zero);   // canh hook mỗi 2 giây (WM_TIMER về luồng này)
                ready.Set();
                Native.MSG m;
                while (Native.GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
                {
                    if (m.message == 0x0113 /* WM_TIMER */ && m.hwnd == IntPtr.Zero) { WatchHooks(); continue; }
                    Native.TranslateMessage(ref m);
                    Native.DispatchMessage(ref m);
                }
                if (kbHook != IntPtr.Zero) Native.UnhookWindowsHookEx(kbHook);
                if (msHook != IntPtr.Zero) Native.UnhookWindowsHookEx(msHook);
                if (winEventHook != IntPtr.Zero) Native.UnhookWinEvent(winEventHook);
                kbHook = msHook = winEventHook = IntPtr.Zero;
            });
            hookThread.IsBackground = true;
            hookThread.Priority = ThreadPriority.Highest;
            hookThread.Name = "HaKey.Hook";
            hookThread.Start();
            ready.WaitOne(3000);
            StartCadWatch();
        }

        // ---------- Canh hook: Windows âm thầm gỡ hook nếu có lúc hook trả lời chậm (máy bận, ngủ dậy, khoá màn hình) ----------
        // Mỗi lần hook chạy thì ghi giờ. Có phím hay chuột (GetLastInputInfo) sau lần hook chạy cuối mà hook không thấy
        // thì hook đã bị gỡ: gắn lại. Gắn lại khi hook vẫn sống cũng không hại gì.
        volatile int lastHookTick = Environment.TickCount;
        int lastRehook;
        public int Rehooks;

        void Hook()
        {
            IntPtr mod = Native.GetModuleHandle(null);
            kbHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, kbProc, mod, 0);
            msHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, msProc, mod, 0);
            lastHookTick = Environment.TickCount;
        }

        void WatchHooks()
        {
            var li = new Native.LASTINPUTINFO(); li.cbSize = (uint)Marshal.SizeOf(typeof(Native.LASTINPUTINFO));
            if (!Native.GetLastInputInfo(ref li)) return;
            int input = (int)li.dwTime, now = Environment.TickCount;
            bool missed = input - lastHookTick > 1000 && now - input < 60000;
            if (!missed && kbHook != IntPtr.Zero && msHook != IntPtr.Zero) return;
            if (now - lastRehook < 5000) return;
            lastRehook = now;
            if (kbHook != IntPtr.Zero) Native.UnhookWindowsHookEx(kbHook);
            if (msHook != IntPtr.Zero) Native.UnhookWindowsHookEx(msHook);
            Hook();
            Rehooks++;
            ResetContext();
        }

        public void Uninstall()
        {
            if (hookThreadId != 0) Native.PostThreadMessage(hookThreadId, 0x0012 /* WM_QUIT */, IntPtr.Zero, IntPtr.Zero);
            if (hookThread != null) hookThread.Join(1500);
        }

        /// Chạy thử toàn bộ đường xử lý một lần cho .NET biên dịch sẵn, tránh trễ ở phím đầu tiên.
        static void WarmUp()
        {
            try
            {
                foreach (InputMethod m in new[] { InputMethod.Telex, InputMethod.VNI })
                {
                    var c = new Composer(m, false, true);
                    c.FeedAll(m == InputMethod.Telex ? "nguowif" : "nguo7i2");
                    Lang.Classify(Lang.Decide(c, WordLang.None), c);
                    c.LoadText(c.Display, false);
                    foreach (Charset cs in new[] { Charset.Unicode, Charset.TCVN3, Charset.VNIWin, Charset.UnicodeCompound })
                        Conv.Encode(c.Render(), cs);
                }
                Marshal.SizeOf(typeof(Native.INPUT));
                Marshal.SizeOf(typeof(Native.KBDLLHOOKSTRUCT));
            }
            catch { }
        }

        IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            lastHookTick = Environment.TickCount;
            if (nCode >= 0)
            {
                int m = wParam.ToInt32();
                if (m == Native.WM_LBUTTONDOWN || m == Native.WM_RBUTTONDOWN || m == Native.WM_MBUTTONDOWN) { OnMouseButton(); ResetContext(); }
                else if (m == 0x020A || m == 0x020E) OnMouseButton();   // lăn chuột (Ctrl+Shift+lăn để phóng to, cuộn ngang)
                if (m == Native.WM_LBUTTONDOWN && InCad)   // MSLLHOOKSTRUCT: pt.x, pt.y, mouseData, flags, time
                    CadMouseDown(Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4), Marshal.ReadInt32(lParam, 16));
            }
            return Native.CallNextHookEx(msHook, nCode, wParam, lParam);
        }

        IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            lastHookTick = Environment.TickCount;
            if (nCode >= 0)
            {
                if (pendingReset) DoReset();
                var k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                if (k.dwExtraInfo != Magic)
                {
                    int msg = wParam.ToInt32();
                    bool handled = false;
                    try
                    {
                        if (msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN) handled = OnKeyDown((int)k.vkCode, k.scanCode, k.flags);
                        else if (msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP) handled = OnKeyUp((int)k.vkCode);
                    }
                    catch { Reset(); }
                    if (handled) return new IntPtr(1);
                }
            }
            return Native.CallNextHookEx(kbHook, nCode, wParam, lParam);
        }

        static bool RealDown(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }
        // Thay được khi kiểm thử (giả lập bàn phím, không gửi phím thật)
        public static Func<int, bool> Down = RealDown;
        public static Action<int, string, int> Sender;
        public bool TestKeyDown(int vk) { return OnKeyDown(vk, 0, 0); }
        static bool IsCtrl(int vk) { return vk == VK_CONTROL || vk == VK_LCONTROL || vk == VK_RCONTROL; }
        static bool IsShift(int vk) { return vk == VK_SHIFT || vk == VK_LSHIFT || vk == VK_RSHIFT; }
        static bool IsAlt(int vk) { return vk == VK_MENU || vk == VK_LMENU || vk == VK_RMENU; }

        public bool TestKeyUp(int vk) { return OnKeyUp(vk); }
        public void TestMouseDown() { OnMouseButton(); }

        /// Bấm chuột lúc đang giữ Ctrl hay Shift (chọn nhiều đối tượng, Ctrl+Shift+bấm) thì nhả phím không đổi Việt/Anh.
        void OnMouseButton()
        {
            if (ctrlHeld || shiftHeld) comboSpoiled = true;
        }

        bool OnKeyUp(int vk)
        {
            if (IsCtrl(vk) || IsShift(vk))
            {
                if (comboArmed && !comboSpoiled && !Settings.HotkeyAltZ) Toggle(true);
                comboArmed = false;
                if (IsCtrl(vk)) ctrlHeld = false; else shiftHeld = false;
                if (!ctrlHeld && !shiftHeld) comboSpoiled = false;
            }
            return false;
        }

        bool OnKeyDown(int vk, uint scan, uint flags)
        {
            if (IsCtrl(vk) || IsShift(vk))
            {
                // Phím kia lấy theo trạng thái thật của bàn phím: sau Ctrl+Alt+Del, khoá máy hay cửa sổ quyền Admin,
                // HaKey không thấy lúc nhả Ctrl, nếu tin cờ cũ thì bấm Shift một mình cũng đổi Việt/Anh.
                if (IsCtrl(vk)) shiftHeld = Down(VK_SHIFT); else ctrlHeld = Down(VK_CONTROL);
                if (!ctrlHeld && !shiftHeld) comboSpoiled = false;
                if (IsCtrl(vk)) ctrlHeld = true; else shiftHeld = true;
                if (ctrlHeld && shiftHeld) comboArmed = true;
                return false;
            }
            comboSpoiled = true;
            if (IsAlt(vk) || vk == VK_LWIN || vk == VK_RWIN) return false;
            if (vk == VK_CAPITAL) { caps = !caps; return false; }

            bool ctrl = Down(VK_CONTROL), alt = Down(VK_MENU), win = Down(VK_LWIN) || Down(VK_RWIN);
            if (Settings.HotkeyAltZ && alt && !ctrl && vk == 'Z') { Toggle(true); return true; }
            if (ctrl || alt || win) { ResetContext(); return false; }

            IntPtr fg = Sender != null ? IntPtr.Zero : Native.GetForegroundWindow();
            if (Sender == null) SyncForeground(fg);
            if (fg != lastWindow) { ResetContext(); lastWindow = fg; }
            bool chatEnd = false;
            if (InGame && vk == VK_ESCAPE && Enabled) { GameChat(false); return false; }
            if (InGame && vk == VK_RETURN)
            {
                if (!Enabled) { GameChat(true); return false; }   // Enter mở khung chat
                chatEnd = true;                                  // Enter gửi tin: xong chữ cuối rồi về tiếng Anh
            }
            bool shift = Down(VK_SHIFT);
            cadNoCap = false;
            if (InCad) CadKey(vk, shift);
            if (!Enabled) return false;

            if (vk == VK_BACK) { capPending = false; afterPunct = false; return OnBackspace(); }

            char ch = '\0';
            if (vk >= 'A' && vk <= 'Z')
            {
                ch = (char)('a' + vk - 'A');
                if (shift ^ caps) ch = char.ToUpperInvariant(ch);
            }
            else if (vk >= '0' && vk <= '9' && !shift) ch = (char)vk;

            if (ch != '\0')
            {
                char typed = ch;   // chữ mà phím gốc sẽ tạo ra nếu để nó đi qua
                if (capPending && Settings.AutoCap && comp.IsEmpty && char.IsLower(ch)) ch = char.ToUpperInvariant(ch);
                capPending = false; afterPunct = false;
                return OnWordChar(ch, typed);
            }

            bool boundary = vk == VK_SPACE || vk == VK_RETURN || vk == VK_TAB ||
                            (vk >= 0xBA && vk <= 0xC0) || (vk >= 0xDB && vk <= 0xDF) || vk == 0xE2 ||
                            (vk >= '0' && vk <= '9') || (vk >= 0x60 && vk <= 0x6F);
            if (boundary)
            {
                TrackSentence(vk, shift);
                if (cadNoCap) capPending = false;
                bool h = OnBoundary(vk, scan, flags);
                if (chatEnd) GameChat(false);
                return h;
            }
            ResetContext();
            return false;
        }

        bool OnWordChar(char ch, char typed)
        {
            string before = shown;
            comp.Feed(ch);
            string after = comp.Display;
            return Apply(before, after, typed);
        }

        bool Apply(string before, string after, char typed)
        {
            string eb = Conv.Encode(before, Settings.Charset), ea = Conv.Encode(after, Settings.Charset);
            int p = 0;
            while (p < eb.Length && p < ea.Length && eb[p] == ea[p]) p++;
            int bs = eb.Length - p;
            string add = ea.Substring(p);
            shown = after;
            if (bs == 0 && add.Length == 1 && add[0] == typed) return false;   // để phím gốc đi qua
            Send(bs, add, 0, 0, 0);
            return true;
        }

        bool OnBackspace()
        {
            if (comp.IsEmpty || shown.Length == 0) { Reset(); return false; }
            if (Settings.UndoBackspace && IsAscii(comp.RawText)) return UndoLastKey();
            string before = shown;
            string target = before.Substring(0, before.Length - 1);
            if (target.Length == 0) { Reset(); return SendBackspaces(before); }
            comp = Rebuild(target);
            shown = target;
            int bs = Conv.Encode(before, Settings.Charset).Length - Conv.Encode(target, Settings.Charset).Length;
            if (bs == 1) return false;
            Send(bs, "", 0, 0, 0);
            return true;
        }

        static bool IsAscii(string s)
        {
            foreach (char c in s) if (c > 0x7F) return false;
            return true;
        }

        /// Xoá lùi như iPhone: bỏ phím vừa gõ chứ không bỏ chữ cuối. "Đăng" (DDangw) → "Đang", "tiếng" → "tiêng".
        bool UndoLastKey()
        {
            string before = shown;
            string raw = comp.RawText;
            Composer c = comp.NewEmpty();
            c.FeedAll(raw.Substring(0, raw.Length - 1));
            string target = c.IsEmpty ? "" : c.Display;
            comp = c;
            shown = target;
            string eb = Conv.Encode(before, Settings.Charset), ea = Conv.Encode(target, Settings.Charset);
            int p = 0;
            while (p < eb.Length && p < ea.Length && eb[p] == ea[p]) p++;
            int bs = eb.Length - p;
            string add = ea.Substring(p);
            if (bs == 1 && add.Length == 0) return false;   // chỉ bớt một ký tự: để phím Backspace gốc đi qua
            Send(bs, add, 0, 0, 0);
            return true;
        }

        bool SendBackspaces(string removed)
        {
            int n = Conv.Encode(removed, Settings.Charset).Length;
            if (n == 1) return false;
            Send(n, "", 0, 0, 0);
            return true;
        }

        Composer Rebuild(string target)
        {
            string raw = comp.RawText;
            for (int k = raw.Length - 1; k >= 0; k--)
            {
                Composer c = comp.NewEmpty();
                c.FeedAll(raw.Substring(0, k));
                if (c.Display == target) return c;
            }
            Composer t = comp.NewEmpty();
            t.LoadText(target, comp.RawMode);
            return t;
        }

        /// Gõ tắt: "ko" → "không". Viết hoa chữ đầu thì cụm thay cũng viết hoa chữ đầu, viết hoa cả thì viết hoa cả.
        static string ExpandMacro(string text, string raw)
        {
            if (!Settings.MacroEnabled || text.Length == 0) return null;
            var macros = Settings.Macros;
            string exp;
            if (!macros.TryGetValue(text.ToLowerInvariant(), out exp) && !macros.TryGetValue(raw.ToLowerInvariant(), out exp)) return null;
            bool allUpper = text.Length > 1, firstUpper = char.IsUpper(text[0]);
            foreach (char c in text) if (char.IsLetter(c) && !char.IsUpper(c)) { allUpper = false; break; }
            if (allUpper) return exp.ToUpperInvariant();
            if (firstUpper && exp.Length > 0) return char.ToUpperInvariant(exp[0]) + exp.Substring(1);
            return exp;
        }

        bool OnBoundary(int vk, uint scan, uint flags)
        {
            if (comp.IsEmpty) { if (vk == VK_RETURN) last = WordLang.None; return false; }
            Decision d = Lang.Decide(comp, last);
            WordLang w = Lang.Classify(d, comp);
            if (w != WordLang.None) last = w;
            if (vk == VK_RETURN) last = WordLang.None;
            string before = shown;
            Reset();
            if (d.Ambiguous)
            {
                if (Decided != null) Decided(d);   // người nghe (luồng giao diện) tự thêm vào Recent
            }
            string macro = ExpandMacro(d.Text, d.Raw);
            if (macro != null) { d.Text = macro; last = WordLang.Vi; }
            if (d.Text == before) return false;
            string eb = Conv.Encode(before, Settings.Charset), ea = Conv.Encode(d.Text, Settings.Charset);
            int p = 0;
            while (p < eb.Length && p < ea.Length && eb[p] == ea[p]) p++;
            Send(eb.Length - p, ea.Substring(p), vk, scan, flags);
            return true;
        }

        // ---------- Gửi phím ----------
        static Native.INPUT Key(ushort vk, ushort scan, uint flags)
        {
            var i = new Native.INPUT();
            i.type = Native.INPUT_KEYBOARD;
            i.u.ki.wVk = vk; i.u.ki.wScan = scan; i.u.ki.dwFlags = flags; i.u.ki.dwExtraInfo = Magic;
            return i;
        }

        static void Send(int backspaces, string text, int vk, uint scan, uint flags)
        {
            if (Sender != null) { Sender(backspaces, text, vk); return; }
            var list = new List<Native.INPUT>();
            for (int i = 0; i < backspaces; i++)
            {
                list.Add(Key(VK_BACK, 0x0E, 0));
                list.Add(Key(VK_BACK, 0x0E, Native.KEYEVENTF_KEYUP));
            }
            foreach (char c in text)
            {
                list.Add(Key(0, c, Native.KEYEVENTF_UNICODE));
                list.Add(Key(0, c, Native.KEYEVENTF_UNICODE | Native.KEYEVENTF_KEYUP));
            }
            if (vk != 0)
            {
                uint ext = (flags & Native.LLKHF_EXTENDED) != 0 ? Native.KEYEVENTF_EXTENDEDKEY : 0;
                list.Add(Key((ushort)vk, (ushort)scan, ext));
                list.Add(Key((ushort)vk, (ushort)scan, ext | Native.KEYEVENTF_KEYUP));
            }
            if (list.Count == 0) return;
            Native.INPUT[] arr = list.ToArray();
            Native.SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(Native.INPUT)));
        }
    }
}
