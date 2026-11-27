// Bảng mã: Unicode dựng sẵn, Unicode tổ hợp, TCVN3 (ABC), VNI Windows, không dấu.
using System;
using System.Collections.Generic;
using System.Text;

namespace HaKey
{
    public enum Charset { Unicode = 0, UnicodeCompound = 1, TCVN3 = 2, VNIWin = 3, NoMarks = 4 }

    public static class Conv
    {
        // Thứ tự: chữ gốc, huyền, hỏi, ngã, sắc, nặng (theo bảng TCVN3)
        const string Uni = "aàảãáạăằẳẵắặâầẩẫấậđeèẻẽéẹêềểễếệiìỉĩíịoòỏõóọôồổỗốộơờởỡớợuùủũúụưừửữứựyỳỷỹýỵ";

        static readonly int[] Tcvn = {
            0x61,0xB5,0xB6,0xB7,0xB8,0xB9, 0xA8,0xBB,0xBC,0xBD,0xBE,0xC6, 0xA9,0xC7,0xC8,0xC9,0xCA,0xCB, 0xAE,
            0x65,0xCC,0xCE,0xCF,0xD0,0xD1, 0xAA,0xD2,0xD3,0xD4,0xD5,0xD6, 0x69,0xD7,0xD8,0xDC,0xDD,0xDE,
            0x6F,0xDF,0xE1,0xE2,0xE3,0xE4, 0xAB,0xE5,0xE6,0xE7,0xE8,0xE9, 0xAC,0xEA,0xEB,0xEC,0xED,0xEE,
            0x75,0xEF,0xF1,0xF2,0xF3,0xF4, 0xAD,0xF5,0xF6,0xF7,0xF8,0xF9, 0x79,0xFA,0xFB,0xFC,0xFD,0xFE };

        static readonly string[] Vni = {
            "a","aø","aû","aõ","aù","aï", "aê","aè","aú","aü","aé","aë", "aâ","aà","aå","aã","aá","aä", "ñ",
            "e","eø","eû","eõ","eù","eï", "eâ","eà","eå","eã","eá","eä", "i","ì","æ","ó","í","ò",
            "o","oø","oû","oõ","où","oï", "oâ","oà","oå","oã","oá","oä", "ô","ôø","ôû","ôõ","ôù","ôï",
            "u","uø","uû","uõ","uù","uï", "ö","öø","öû","öõ","öù","öï", "y","yø","yû","yõ","yù","î" };

        static readonly Dictionary<char, string> ToTcvn = new Dictionary<char, string>();
        static readonly Dictionary<char, char> FromTcvn = new Dictionary<char, char>();
        static readonly Dictionary<char, string> ToVni = new Dictionary<char, string>();
        static readonly Dictionary<string, char> FromVni = new Dictionary<string, char>();
        static readonly char[] Combining = { '\0', '́', '̀', '̉', '̃', '̣' };

        static Conv()
        {
            for (int i = 0; i < Uni.Length; i++)
            {
                char u = Uni[i];
                char t = (char)Tcvn[i];
                ToTcvn[u] = t.ToString();
                if (t >= 0x80) FromTcvn[t] = u;
                ToVni[u] = Vni[i];
                if (Vni[i] != u.ToString()) FromVni[Vni[i]] = u;
                char U = char.ToUpper(u);
                string vu = Vni[i].ToUpperInvariant();
                ToVni[U] = vu;
                if (vu != U.ToString()) FromVni[vu] = U;
                // TCVN3 không có chữ hoa có dấu thanh: dùng mã chữ thường (font .VnTimeH hiện thành chữ hoa)
                ToTcvn[U] = (U >= 'A' && U <= 'Z') ? U.ToString() : t.ToString();
            }
            string upU = "ĂÂĐÊÔƠƯ";
            int[] upT = { 0xA1, 0xA2, 0xA7, 0xA3, 0xA4, 0xA5, 0xA6 };
            for (int i = 0; i < upU.Length; i++) { ToTcvn[upU[i]] = ((char)upT[i]).ToString(); FromTcvn[(char)upT[i]] = upU[i]; }
        }

        /// Đổi chữ Unicode dựng sẵn sang bảng mã đích (dùng khi gõ).
        public static string Encode(string s, Charset cs)
        {
            if (cs == Charset.Unicode || string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder(s.Length * 2);
            foreach (char c in s)
            {
                string r;
                switch (cs)
                {
                    case Charset.TCVN3:
                        sb.Append(ToTcvn.TryGetValue(c, out r) ? r : c.ToString()); break;
                    case Charset.VNIWin:
                        sb.Append(ToVni.TryGetValue(c, out r) ? r : c.ToString()); break;
                    case Charset.UnicodeCompound:
                        {
                            int tone = Viet.ToneOf(c);
                            if (tone == 0) sb.Append(c);
                            else { sb.Append(Viet.StripTone(c)); sb.Append(Combining[tone]); }
                            break;
                        }
                    case Charset.NoMarks:
                        sb.Append(Viet.StripAll(c)); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        /// Đổi văn bản ở bảng mã bất kỳ về Unicode dựng sẵn.
        public static string Decode(string s, Charset cs)
        {
            if (string.IsNullOrEmpty(s)) return s;
            switch (cs)
            {
                case Charset.Unicode:
                case Charset.UnicodeCompound:
                case Charset.NoMarks:
                    return s.Normalize(NormalizationForm.FormC);
                case Charset.TCVN3:
                    {
                        var sb = new StringBuilder(s.Length);
                        var ambiguous = new bool[s.Length];   // TCVN3 không có chữ hoa có dấu thanh: chữ này có thể là hoa
                        for (int k = 0; k < s.Length; k++)
                        {
                            char c = s[k], u;
                            if (FromTcvn.TryGetValue(c, out u)) { sb.Append(u); ambiguous[k] = Viet.ToneOf(u) != 0; }
                            else sb.Append(c);
                        }
                        FixTcvnUpper(sb, ambiguous);
                        return sb.ToString();
                    }
                case Charset.VNIWin:
                    {
                        var sb = new StringBuilder(s.Length);
                        int i = 0;
                        while (i < s.Length)
                        {
                            char u;
                            if (i + 1 < s.Length && FromVni.TryGetValue(s.Substring(i, 2), out u)) { sb.Append(u); i += 2; }
                            else if (FromVni.TryGetValue(s.Substring(i, 1), out u)) { sb.Append(u); i++; }
                            else { sb.Append(s[i]); i++; }
                        }
                        return sb.ToString();
                    }
            }
            return s;
        }

        /// TCVN3 dùng chung mã cho chữ có dấu thanh hoa và thường (font .VnTimeH hiện thành hoa).
        /// Từ nào các chữ còn lại đều in hoa thì viết hoa luôn chữ có dấu thanh: "C«NG TR×NH" → "CÔNG TRÌNH".
        static void FixTcvnUpper(StringBuilder sb, bool[] ambiguous)
        {
            // Tách từ, đánh dấu từ in hoa toàn bộ (tính trên các chữ chắc chắn)
            var words = new List<int[]>();   // {đầu, cuối, số chữ chắc chắn, số chữ chắc chắn in hoa}
            int i = 0;
            while (i < sb.Length)
            {
                if (!char.IsLetter(sb[i])) { i++; continue; }
                int j = i, sure = 0, sureUp = 0;
                while (j < sb.Length && char.IsLetter(sb[j]))
                {
                    if (!ambiguous[j]) { sure++; if (char.IsUpper(sb[j])) sureUp++; }
                    j++;
                }
                words.Add(new[] { i, j, sure, sureUp });
                i = j;
            }
            for (int w = 0; w < words.Count; w++)
            {
                int[] x = words[w];
                bool upper;
                if (x[2] >= 2) upper = x[3] == x[2];
                else
                {
                    // Từ quá ngắn (CÁ, Ở): xem từ đứng trước / sau
                    bool prev = w > 0 && words[w - 1][2] >= 2 && words[w - 1][3] == words[w - 1][2];
                    bool next = w + 1 < words.Count && words[w + 1][2] >= 2 && words[w + 1][3] == words[w + 1][2];
                    upper = (x[2] == 0 || x[3] == x[2]) && (prev || next);
                }
                if (!upper) continue;
                for (int k = x[0]; k < x[1]; k++) if (ambiguous[k]) sb[k] = char.ToUpperInvariant(sb[k]);
            }
        }

        public static string Convert(string s, Charset from, Charset to)
        {
            return Encode(Decode(s, from), to);
        }

        /// Thử đoán bảng mã của một đoạn văn bản.
        public static Charset Guess(string s)
        {
            if (string.IsNullOrEmpty(s)) return Charset.Unicode;
            int uni = 0, comb = 0, tcvn = 0, vni = 0;
            foreach (char c in s)
            {
                if (c >= '̀' && c <= '̣') comb++;
                if (c > 0x100 && Viet.IsVowelChar(c) || c == 'đ' || c == 'Đ') uni++;
            }
            for (int i = 0; i + 1 < s.Length; i++)
                if (FromVni.ContainsKey(s.Substring(i, 2))) vni++;
            foreach (char c in s)
                if ((c >= 0xA1 && c <= 0xAE) || "µ¶·¸¹»¼½¾ÆÇÈÉÊËÌÎÏÐÑÒÓÔÕÖ×ØÜÝÞß÷þ".IndexOf(c) >= 0) tcvn++;
            if (comb > 0 && comb >= uni) return Charset.UnicodeCompound;
            if (uni > 0) return Charset.Unicode;
            if (vni > tcvn) return Charset.VNIWin;
            if (tcvn > 0) return Charset.TCVN3;
            return Charset.Unicode;
        }
    }
}
