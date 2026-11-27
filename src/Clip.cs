// Chuyển mã chữ trong clipboard theo nguồn / đích đã chọn (giống công cụ chuyển mã của UniKey).
using System;
using System.Windows.Forms;

namespace HaKey
{
    static class ClipConv
    {
        public static readonly string[] FromNames = { "Tự đoán", "Unicode", "TCVN3", "VNI", "Tổ hợp" };
        public static readonly string[] ToNames = { "Unicode", "TCVN3", "VNI", "Tổ hợp" };
        public static readonly string[] CaseNames = { "Như cũ", "HOA", "thường", "Đầu câu", "Mỗi Từ" };
        static readonly Charset[] FromMap = { Charset.Unicode, Charset.Unicode, Charset.TCVN3, Charset.VNIWin, Charset.UnicodeCompound };
        static readonly Charset[] ToMap = { Charset.Unicode, Charset.TCVN3, Charset.VNIWin, Charset.UnicodeCompound };

        public static Charset Source(string s) { return Settings.ConvFrom == 0 ? Conv.Guess(s) : FromMap[Settings.ConvFrom]; }
        public static Charset Target { get { return ToMap[Settings.ConvTo]; } }

        public static string Apply(string s, out Charset src)
        {
            src = Source(s);
            string u = Conv.Decode(s, src);
            u = TextCase.Apply(u, (CaseMode)Settings.ConvCase, Settings.ConvKeepNames);
            return Conv.Encode(u, Settings.ConvNoMarks ? Charset.NoMarks : Target);
        }

        public static string Name(Charset c)
        {
            switch (c)
            {
                case Charset.TCVN3: return "TCVN3";
                case Charset.VNIWin: return "VNI";
                case Charset.UnicodeCompound: return "Unicode tổ hợp";
                case Charset.NoMarks: return "không dấu";
                default: return "Unicode";
            }
        }

        public static string Summary()
        {
            string s = FromNames[Settings.ConvFrom] + "  →  " + (Settings.ConvNoMarks ? "Không dấu" : ToNames[Settings.ConvTo]);
            if (Settings.ConvCase > 0) s += ", " + CaseNames[Settings.ConvCase];
            return s;
        }

        /// Đổi clipboard tại chỗ. Trả về câu báo kết quả; ok = false nếu không làm được.
        public static string ConvertClipboard(out bool ok)
        {
            ok = false;
            try
            {
                if (!Clipboard.ContainsText()) return "Clipboard chưa có chữ. Bôi đen rồi Ctrl+C trước.";
                string s = Clipboard.GetText();
                Charset src;
                string r = Apply(s, out src);
                Clipboard.SetText(r.Length == 0 ? " " : r);
                ok = true;
                return "Đã chuyển " + s.Length + " ký tự: " + Name(src) + " → " +
                       (Settings.ConvNoMarks ? "không dấu" : Name(Target)) + ". Giờ Ctrl+V để dán.";
            }
            catch (Exception ex) { return "Không chuyển được: " + ex.Message; }
        }
    }
}
