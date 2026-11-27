// Đổi chữ hoa / thường cho văn bản tiếng Việt, có giữ tên riêng và chữ viết tắt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HaKey
{
    public enum CaseMode { Keep = 0, Upper = 1, Lower = 2, Sentence = 3, Title = 4 }

    public static class TextCase
    {
        /// Danh sách tên riêng / cụm từ luôn viết đúng như trong danh sách (Việt Nam, Hà Nội, UBND...).
        public static readonly List<string> Names = new List<string>();

        public static readonly string[] DefaultNames = {
            "Việt Nam", "Hà Nội", "Thành phố Hồ Chí Minh", "TP. Hồ Chí Minh", "Hồ Chí Minh", "Đà Nẵng", "Hải Phòng", "Cần Thơ", "Huế",
            "An Giang", "Bắc Ninh", "Cà Mau", "Cao Bằng", "Đắk Lắk", "Điện Biên", "Đồng Nai", "Đồng Tháp", "Gia Lai", "Hà Tĩnh",
            "Hưng Yên", "Khánh Hòa", "Khánh Hoà", "Lai Châu", "Lâm Đồng", "Lạng Sơn", "Lào Cai", "Nghệ An", "Ninh Bình", "Phú Thọ",
            "Quảng Ngãi", "Quảng Ninh", "Quảng Trị", "Sơn La", "Tây Ninh", "Thái Nguyên", "Thanh Hóa", "Thanh Hoá", "Tuyên Quang", "Vĩnh Long",
            "Bắc Giang", "Bắc Kạn", "Bạc Liêu", "Bến Tre", "Bình Dương", "Bình Định", "Bình Phước", "Bình Thuận", "Đắk Nông", "Hà Giang",
            "Hà Nam", "Hải Dương", "Hậu Giang", "Hòa Bình", "Hoà Bình", "Kiên Giang", "Kon Tum", "Long An", "Nam Định", "Ninh Thuận",
            "Phú Yên", "Quảng Bình", "Quảng Nam", "Sóc Trăng", "Thái Bình", "Thừa Thiên Huế", "Tiền Giang", "Trà Vinh", "Vĩnh Phúc",
            "Yên Bái", "Bà Rịa - Vũng Tàu", "Vũng Tàu", "Sông Đà",
            "Nhà nước", "Chính phủ", "Quốc hội", "Thủ tướng", "Ủy ban nhân dân", "Uỷ ban nhân dân", "Hội đồng nhân dân",
            "Bộ Xây dựng", "Bộ Tài chính", "Bộ Giao thông vận tải", "Bộ Kế hoạch và Đầu tư", "Bộ Nông nghiệp và Môi trường",
            "Cộng hòa xã hội chủ nghĩa Việt Nam", "Cộng hoà xã hội chủ nghĩa Việt Nam", "Độc lập - Tự do - Hạnh phúc" };

        static bool IsLetter(char c) { return char.IsLetter(c); }
        static bool IsWordChar(char c) { return char.IsLetterOrDigit(c); }

        /// Từ có phải một âm tiết tiếng Việt viết đúng không (để nhận ra chữ viết tắt như UBND, TCVN).
        public static bool IsVietSyllable(string w)
        {
            var sb = new StringBuilder(w.Length);
            int tone = 0;
            foreach (char ch in w)
            {
                char b; int m, t; bool up;
                if (!Viet.Decompose(ch, out b, out m, out t, out up)) return false;
                if (t != 0) tone = t;
                sb.Append(char.ToLowerInvariant(Viet.StripTone(ch)));
            }
            return Viet.ValidComplete(sb.ToString(), tone);
        }

        static bool IsRoman(string w)
        {
            return Regex.IsMatch(w, "^[IVXLCDM]+$") && w.Length <= 6;
        }

        /// Từ viết tắt / ký hiệu nên giữ nguyên: UBND, TCVN, BTCT, M200, II, IV...
        static bool KeepAsAcronym(string w)
        {
            int letters = 0, upper = 0, digits = 0;
            foreach (char c in w)
            {
                if (char.IsDigit(c)) digits++;
                else if (IsLetter(c)) { letters++; if (char.IsUpper(c)) upper++; }
            }
            if (letters == 0) return true;
            if (upper != letters) return false;          // không viết hoa toàn bộ
            if (digits > 0) return true;                  // M200, D10, QCVN07
            if (IsRoman(w)) return true;
            if (letters >= 2 && !IsVietSyllable(w)) return true;
            return false;
        }

        static string Cap(string w)
        {
            if (w.Length == 0) return w;
            return char.ToUpper(w[0]) + w.Substring(1);
        }

        public static string Apply(string s, CaseMode mode, bool keepNames)
        {
            if (string.IsNullOrEmpty(s) || mode == CaseMode.Keep) return s;
            if (mode == CaseMode.Upper) return s.ToUpper(CultureInfo.InvariantCulture);

            // Văn bản gốc chủ yếu là chữ in hoa thì không đoán tên riêng theo chữ hoa được
            int lettersAll = 0, upperAll = 0;
            foreach (char c in s) if (IsLetter(c)) { lettersAll++; if (char.IsUpper(c)) upperAll++; }
            bool mostlyUpper = lettersAll > 0 && upperAll * 10 >= lettersAll * 7;

            var sb = new StringBuilder(s.Length);
            bool sentenceStart = true;
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (!IsWordChar(c))
                {
                    sb.Append(c);
                    if (c == '.' || c == '!' || c == '?' || c == '…' || c == '\n' || c == '\r') sentenceStart = true;
                    i++;
                    continue;
                }
                int j = i;
                while (j < s.Length && (IsWordChar(s[j]) || ((s[j] == '\'' || s[j] == '’') && j + 1 < s.Length && IsWordChar(s[j + 1])))) j++;
                string w = s.Substring(i, j - i);
                string lower = w.ToLower(CultureInfo.InvariantCulture);
                string r;

                bool hasLetter = false;
                foreach (char ch in w) if (IsLetter(ch)) { hasLetter = true; break; }

                if (keepNames && KeepAsAcronym(w) && (w.Length > 1 || !sentenceStart)) r = w;
                else if (mode == CaseMode.Title) r = Cap(lower);
                else
                {
                    bool properNoun = keepNames && !mostlyUpper && !sentenceStart && char.IsUpper(w[0]);
                    r = properNoun ? Cap(lower) : lower;
                    if (mode == CaseMode.Sentence && sentenceStart) r = Cap(r);
                }
                sb.Append(r);
                if (hasLetter) sentenceStart = false;
                i = j;
            }
            string result = sb.ToString();
            if (keepNames) result = ApplyNames(result);
            return result;
        }

        /// Thay các cụm trong danh sách tên riêng về đúng cách viết hoa của danh sách.
        static string ApplyNames(string text)
        {
            if (Names.Count == 0) return text;
            var list = new List<string>(Names);
            list.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
            foreach (string name in list)
            {
                string n = name.Trim();
                if (n.Length == 0) continue;
                string pattern = @"(?<![\p{L}\p{N}])" + Regex.Escape(n) + @"(?![\p{L}\p{N}])";
                try
                {
                    text = Regex.Replace(text, pattern, delegate(Match m)
                    {
                        // Đầu câu đã viết hoa sẵn thì vẫn dùng cách viết của danh sách (chữ đầu tên riêng luôn hoa)
                        return n;
                    }, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                }
                catch { }
            }
            return text;
        }
    }
}
