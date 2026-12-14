// Lõi bộ gõ: ghép phím Telex/VNI thành chữ Việt, đặt dấu, kiểm tra âm tiết.
using System;
using System.Collections.Generic;
using System.Text;

namespace HaKey
{
    public enum InputMethod { Telex = 0, VNI = 1 }

    public class Letter
    {
        public char Base;     // chữ gốc viết thường: a..z
        public bool Upper;
        public int Mark;      // 0 không, 1 mũ (â ê ô), 2 trăng (ă), 3 móc (ơ ư), 4 gạch (đ)
        public bool FromW;    // chữ ư sinh ra từ phím w đứng riêng
        public Letter(char b, bool upper, int mark) { Base = b; Upper = upper; Mark = mark; }
    }

    public static class Viet
    {
        // Thứ tự dấu: 0 không, 1 sắc, 2 huyền, 3 hỏi, 4 ngã, 5 nặng
        static readonly string[] Forms = {
            "aáàảãạ", "ăắằẳẵặ", "âấầẩẫậ", "eéèẻẽẹ", "êếềểễệ", "iíìỉĩị",
            "oóòỏõọ", "ôốồổỗộ", "ơớờởỡợ", "uúùủũụ", "ưứừửữự", "yýỳỷỹỵ" };
        static readonly char[] FormBase = { 'a', 'a', 'a', 'e', 'e', 'i', 'o', 'o', 'o', 'u', 'u', 'y' };
        static readonly int[] FormMark = { 0, 2, 1, 0, 1, 0, 0, 1, 3, 0, 3, 0 };
        static readonly Dictionary<char, int> FormOf = new Dictionary<char, int>();

        static readonly string[] Initials = { "", "b", "c", "ch", "d", "đ", "g", "gh", "gi", "h", "k", "kh", "l", "m", "n",
            "ng", "ngh", "nh", "p", "ph", "qu", "r", "s", "t", "th", "tr", "v", "x" };
        static readonly string[] Finals = { "c", "ch", "m", "n", "ng", "nh", "p", "t" };
        // Vần không có phụ âm cuối
        static readonly string[] OpenNuclei = { "a", "e", "ê", "i", "o", "ô", "ơ", "u", "ư", "y",
            "ai", "ao", "au", "âu", "ay", "ây", "eo", "êu", "ia", "iu", "oi", "ôi", "ơi", "ui", "ưi", "ưu",
            "ua", "ưa", "uơ", "oa", "oe", "uê", "uy", "iêu", "yêu", "oai", "oay", "oao", "oeo", "uây",
            "uôi", "ươi", "ươu", "uya", "uyu" };
        // Vần có phụ âm cuối
        static readonly string[] ClosedNuclei = { "a", "ă", "â", "e", "ê", "i", "o", "ô", "ơ", "u", "ư", "y",
            "oa", "oă", "oe", "uâ", "uê", "uy", "iê", "yê", "uô", "ươ", "uyê", "oo" };

        // Vần nào ghép được với âm cuối nào (đối chiếu với bảng của UniKey). "ing", "ơc", "ưp" không có trong tiếng Việt.
        static readonly Dictionary<string, string> VCPairs = new Dictionary<string, string>
        {
            { "a", "c ch m n ng nh p t" }, { "â", "c m n ng p t" }, { "ă", "c m n ng p t" },
            { "e", "c ch m n ng nh p t" }, { "ê", "c ch m n nh p t" }, { "i", "c ch m n nh p t" },
            { "o", "c m n ng p t" }, { "ô", "c m n ng p t" }, { "ơ", "m n p t" },
            { "u", "c m n ng p t" }, { "ư", "c m n ng t" }, { "y", "t" },
            { "iê", "c m n ng p t" }, { "yê", "m n ng t" }, { "oa", "c ch m n ng nh p t" },
            { "oă", "c m n ng t" }, { "oe", "n t" }, { "uâ", "n ng t" }, { "uê", "c ch n nh" },
            { "uô", "c m n ng t" }, { "ươ", "c m n ng p t" }, { "uy", "c ch n nh p t" },
            { "uyê", "n t" }, { "oo", "c ng" } };
        static readonly Dictionary<string, HashSet<string>> VCExact = new Dictionary<string, HashSet<string>>();
        static readonly Dictionary<string, HashSet<string>> VCBase = new Dictionary<string, HashSet<string>>();

        static readonly HashSet<string> InitialSet = new HashSet<string>(Initials);
        static readonly HashSet<string> FinalSet = new HashSet<string>(Finals);
        static readonly HashSet<string> OpenSet = new HashSet<string>(OpenNuclei);
        static readonly HashSet<string> ClosedSet = new HashSet<string>(ClosedNuclei);
        static readonly HashSet<string> ClosedBase = new HashSet<string>();
        static readonly List<string> AllBase = new List<string>();

        static Viet()
        {
            for (int i = 0; i < Forms.Length; i++)
                for (int t = 0; t < 6; t++) FormOf[Forms[i][t]] = i * 8 + t;
            foreach (string n in OpenNuclei) { string b = BaseOf(n); if (!AllBase.Contains(b)) AllBase.Add(b); }
            foreach (string n in ClosedNuclei) { string b = BaseOf(n); ClosedBase.Add(b); if (!AllBase.Contains(b)) AllBase.Add(b); }
            foreach (var kv in VCPairs)
            {
                var finals = new HashSet<string>(kv.Value.Split(' '));
                VCExact[kv.Key] = finals;
                string b = BaseOf(kv.Key);
                HashSet<string> set;
                if (!VCBase.TryGetValue(b, out set)) VCBase[b] = set = new HashSet<string>();
                set.UnionWith(finals);
            }
        }

        /// Cụm nguyên âm (có dấu phụ) có thể là phần đầu của một vần tiếng Việt không: "uô" có (uôn), "ôe" không.
        public static bool IsNucleusPrefix(string vow)
        {
            foreach (string n in OpenNuclei) if (n.StartsWith(vow, StringComparison.Ordinal)) return true;
            foreach (string n in ClosedNuclei) if (n.StartsWith(vow, StringComparison.Ordinal)) return true;
            return false;
        }

        /// Quy tắc chính tả phụ âm đầu: k, gh, ngh đứng trước e ê i y; c, g, ng thì không.
        static bool OkInitialBeforeVowel(string cons, string vow)
        {
            if (vow.Length == 0) return true;
            char f;
            int m, t; bool up;
            Decompose(vow[0], out f, out m, out t, out up);
            bool front = f == 'e' || f == 'i' || f == 'y';   // e, ê, i, y
            switch (cons)
            {
                case "k": return front;
                case "gh": case "ngh": return f == 'e' || f == 'i';
                case "c": return !front;
                case "ng": return !(f == 'e' || f == 'i');
                case "g": return f != 'e';
            }
            return true;
        }

        /// Vần + âm cuối có ghép được không. exact = so cả dấu phụ (ê, ơ...), không thì so theo chữ gốc (khi đang gõ dở).
        static bool OkVowelFinal(string cons, string vow, string fin, bool exact)
        {
            // Ngoại lệ UniKey: quynh, quỳnh (qu + y + n/nh); giêng, giếng (gi + ê + ng)
            if (cons == "qu" && BaseOf(vow) == "y" && (fin == "n" || fin == "nh")) return true;
            if (cons == "gi" && BaseOf(vow) == "e" && (fin == "n" || fin == "ng")) return true;
            HashSet<string> set;
            if (exact) return VCExact.TryGetValue(vow, out set) && set.Contains(fin);
            if (!VCBase.TryGetValue(BaseOf(vow), out set)) return false;
            foreach (string f in set) if (f.StartsWith(fin, StringComparison.Ordinal)) return true;   // "n" còn có thể thành "ng", "nh"
            return false;
        }

        public static bool IsVowelBase(char b) { return "aeiouy".IndexOf(b) >= 0; }

        public static bool IsVowelChar(char c)
        {
            return FormOf.ContainsKey(char.ToLowerInvariant(c));
        }

        public static char Compose(char b, int mark, int tone)
        {
            if (b == 'd') return mark == 4 ? 'đ' : 'd';
            for (int i = 0; i < Forms.Length; i++)
                if (FormBase[i] == b && FormMark[i] == mark) return Forms[i][tone];
            for (int i = 0; i < Forms.Length; i++)
                if (FormBase[i] == b && FormMark[i] == 0) return Forms[i][tone];
            return b;
        }

        /// Tách một ký tự thành chữ gốc + dấu phụ + dấu thanh.
        public static bool Decompose(char ch, out char b, out int mark, out int tone, out bool upper)
        {
            upper = char.IsUpper(ch);
            char c = char.ToLowerInvariant(ch);
            int v;
            if (FormOf.TryGetValue(c, out v)) { int f = v / 8; b = FormBase[f]; mark = FormMark[f]; tone = v % 8; return true; }
            tone = 0;
            if (c == 'đ') { b = 'd'; mark = 4; return true; }
            b = c; mark = 0;
            return c >= 'a' && c <= 'z';
        }

        /// Bỏ dấu thanh, giữ dấu phụ (ế -> ê).
        public static char StripTone(char ch)
        {
            char b; int m, t; bool up;
            if (!Decompose(ch, out b, out m, out t, out up)) return ch;
            char r = Compose(b, m, 0);
            return up ? char.ToUpper(r) : r;
        }

        /// Bỏ hết dấu (ế -> e, đ -> d).
        public static char StripAll(char ch)
        {
            char b; int m, t; bool up;
            if (!Decompose(ch, out b, out m, out t, out up)) return ch;
            if (b < 'a' || b > 'z') return ch;
            return up ? char.ToUpper(b) : b;
        }

        public static int ToneOf(char ch)
        {
            char b; int m, t; bool up;
            Decompose(ch, out b, out m, out t, out up);
            return t;
        }

        static string BaseOf(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                int v;
                if (FormOf.TryGetValue(c, out v)) sb.Append(FormBase[v / 8]);
                else if (c == 'đ') sb.Append('d');
                else sb.Append(c);
            }
            return sb.ToString();
        }

        static bool Parse(string w, out string cons, out string vow, out string fin)
        {
            int i = 0;
            if (w.StartsWith("qu", StringComparison.Ordinal)) i = 2;
            else if (w.StartsWith("gi", StringComparison.Ordinal) && w.Length > 2 && IsVowelChar(w[2])) i = 2;
            else while (i < w.Length && !IsVowelChar(w[i])) i++;
            int j = i;
            while (j < w.Length && IsVowelChar(w[j])) j++;
            cons = w.Substring(0, i);
            vow = w.Substring(i, j - i);
            fin = w.Substring(j);
            foreach (char c in fin) if (IsVowelChar(c)) return false;
            foreach (char c in w) if (!IsVowelChar(c) && c != 'đ' && (c < 'a' || c > 'z')) return false;
            return true;
        }

        /// Chuỗi (chưa có dấu thanh) có thể là phần đầu của một âm tiết tiếng Việt không.
        public static bool ValidPrefix(string skel)
        {
            if (skel.Length == 0) return true;
            string cons, vow, fin;
            if (!Parse(skel, out cons, out vow, out fin)) return false;
            if (vow.Length == 0)
            {
                foreach (string ini in Initials) if (ini.StartsWith(cons, StringComparison.Ordinal)) return true;
                return false;
            }
            if (!InitialSet.Contains(cons)) return false;
            if (!OkInitialBeforeVowel(cons, vow)) return false;
            string vb = BaseOf(vow);
            if (fin.Length == 0)
            {
                foreach (string n in AllBase) if (n.StartsWith(vb, StringComparison.Ordinal)) return true;
                return false;
            }
            return ClosedBase.Contains(vb) && FinalSet.Contains(fin) && OkVowelFinal(cons, vow, fin, false);
        }

        /// Âm tiết hoàn chỉnh, đúng chính tả tiếng Việt.
        public static bool ValidComplete(string skel, int tone)
        {
            string cons, vow, fin;
            if (!Parse(skel, out cons, out vow, out fin)) return false;
            if (vow.Length == 0 || !InitialSet.Contains(cons)) return false;
            if (!OkInitialBeforeVowel(cons, vow)) return false;
            if (fin.Length == 0) return OpenSet.Contains(vow);
            // Ngoại lệ: quyét, quyẹt (qu + y + e không mũ + t), cách viết người dùng vẫn gõ, như UniKey cho quýt, quỳnh
            if (cons == "qu" && vow == "ye" && fin == "t") return tone == 1 || tone == 5;
            if (!FinalSet.Contains(fin) || !ClosedSet.Contains(vow)) return false;
            if (!OkVowelFinal(cons, vow, fin, true)) return false;
            if (fin == "c" || fin == "ch" || fin == "p" || fin == "t") return tone == 1 || tone == 5;
            return true;
        }
    }

    /// Một từ đang gõ dở.
    public class Composer
    {
        public readonly List<Letter> L = new List<Letter>();
        public int Tone;
        public readonly StringBuilder Raw = new StringBuilder();
        public bool RawMode;      // đã chuyển sang giữ nguyên phím (tiếng Anh)
        public bool Transformed;  // có phím nào đã biến thành dấu
        string literal = "";      // phím đã bị gõ đúp để huỷ, từ đó coi là chữ thường
        int cancelAt = -1;        // vị trí (trong Raw) của phím dấu thanh gõ lần hai để huỷ dấu
        public readonly InputMethod Method;
        public readonly bool Modern, AutoEnglish;

        public Composer(InputMethod method, bool modern, bool autoEnglish)
        {
            Method = method; Modern = modern; AutoEnglish = autoEnglish;
        }

        public Composer NewEmpty() { return new Composer(Method, Modern, AutoEnglish); }
        public bool IsEmpty { get { return Raw.Length == 0; } }
        public string RawText { get { return Raw.ToString(); } }
        public string Display
        {
            get
            {
                if (!RawMode) return Render();
                string split = TrySplit();
                if (split != null) return split;
                bool cons;
                string one = WithoutCancel(out cons);
                return one != null && cons ? one : Raw.ToString();
            }
        }

        public void Feed(char key)
        {
            Raw.Append(key);
            char c = char.ToLowerInvariant(key);
            bool up = c != key;
            int r = Process(c, up);
            if (r == 0 || r == 2) L.Add(new Letter(c, up, 0));
            if (r != 0) Transformed = true;
            // Chưa có nguyên âm thì chưa kết luận: chữ viết tắt như hđ, đc, cđt vẫn cần ghép dd thành đ.
            if (AutoEnglish && !RawMode && HasVowel() && !Viet.ValidPrefix(Skeleton())) RawMode = true;
        }

        public void FeedAll(string keys) { foreach (char k in keys) Feed(k); }

        /// Gõ đúp phím dấu thanh để huỷ dấu (lips + s, lis + s) như UniKey: phím đã gõ bỏ đi một phím.
        /// Trả về null nếu từ không có phím huỷ dấu. afterConsonant: trước cặp phím là phụ âm
        /// (lipss): tiếng Anh không có từ như vậy nên chắc chắn là huỷ dấu. Trước cặp phím là nguyên âm (boss, miss, passport)
        /// thì có thể là chữ đúp thật của tiếng Anh, Lang tự xét.
        public bool CancelAtEnd { get { return cancelAt == Raw.Length - 1; } }
        public bool CancelAdjacent
        {
            get { return cancelAt >= 1 && cancelAt < Raw.Length && char.ToLowerInvariant(Raw[cancelAt - 1]) == char.ToLowerInvariant(Raw[cancelAt]); }
        }

        public string WithoutCancel(out bool afterConsonant)
        {
            afterConsonant = false;
            if (Method != InputMethod.Telex || cancelAt < 1 || cancelAt >= Raw.Length) return null;
            if (!CancelAdjacent) return Raw.ToString().Remove(cancelAt, 1);   // exex: phím huỷ không liền phím dấu, Lang tự xét
            if (cancelAt >= 2)
            {
                char p = char.ToLowerInvariant(Raw[cancelAt - 2]);
                afterConsonant = p >= 'a' && p <= 'z' && !Viet.IsVowelBase(p);
            }
            return Raw.ToString().Remove(cancelAt, 1);
        }

        /// Nạp lại từ chữ đã hiện trên màn hình (dùng khi xoá lùi).
        public void LoadText(string text, bool rawMode)
        {
            L.Clear(); Raw.Length = 0; Raw.Append(text); Tone = 0; RawMode = rawMode; Transformed = false; literal = ""; cancelAt = -1;
            foreach (char ch in text)
            {
                char b; int m, t; bool up;
                Viet.Decompose(ch, out b, out m, out t, out up);
                L.Add(new Letter(b, up, m));
                if (t != 0) Tone = t;
            }
        }

        public bool HasVowel()
        {
            foreach (Letter x in L) if (Viet.IsVowelBase(x.Base)) return true;
            return false;
        }

        /// Có chữ đ (gõ dd hoặc d9): dấu hiệu rõ là đang gõ tiếng Việt.
        public bool HasStroke()
        {
            foreach (Letter x in L) if (x.Base == 'd' && x.Mark == 4) return true;
            return false;
        }

        /// Cụm nguyên âm cuối [s, e), bỏ u của "qu" và i của "gi".
        void Cluster(out int s, out int e)
        {
            e = -1; s = -1;
            for (int i = L.Count - 1; i >= 0; i--) if (Viet.IsVowelBase(L[i].Base)) { e = i + 1; break; }
            if (e < 0) return;
            s = e - 1;
            while (s - 1 >= 0 && Viet.IsVowelBase(L[s - 1].Base)) s--;
            if (s == 1 && e - s > 1)
            {
                char p = L[0].Base;
                if ((p == 'q' && L[1].Base == 'u') || (p == 'g' && L[1].Base == 'i')) s++;
            }
        }

        int Toggle(Letter x, int mark)
        {
            if (x.Mark == mark)
            {
                if (x.FromW && mark == 3) { L.Remove(x); return 2; }
                x.Mark = 0; return 2;
            }
            x.Mark = mark; return 1;
        }

        int SetTone(char key, int t)
        {
            if (literal.IndexOf(key) >= 0 || !HasVowel()) return 0;
            if (Tone == t) { Tone = 0; literal += key; if (cancelAt < 0) cancelAt = Raw.Length - 1; return 2; }
            Tone = t; return 1;
        }

        int Circumflex(char only)
        {
            int s, e; Cluster(out s, out e);
            if (s < 0) return 0;
            for (int i = e - 1; i >= s; i--)
            {
                char b = L[i].Base;
                if ((only == '\0' && (b == 'a' || b == 'e' || b == 'o')) || b == only)
                {
                    // Telex (aa, ee, oo): chỉ thêm mũ khi đó là nguyên âm cuối của vần, hoặc vần sau khi thêm mũ vẫn đúng.
                    // Gõ "ngoeo" thì chữ o cuối là chữ thường (ngoèo), không biến o đầu thành ô.
                    if (only != '\0' && i != e - 1 && !WouldBeValid(i, 1)) return 0;
                    return Toggle(L[i], 1);
                }
            }
            return 0;
        }

        bool WouldBeValid(int index, int mark)
        {
            int s, e; Cluster(out s, out e);
            var sb = new StringBuilder();
            for (int i = s; i < e; i++) sb.Append(Viet.Compose(L[i].Base, i == index ? mark : L[i].Mark, 0));
            return Viet.IsNucleusPrefix(sb.ToString());
        }

        int Horn(bool allowBreve, bool allowHorn)
        {
            int s, e; Cluster(out s, out e);
            if (s < 0) return 0;
            if (allowHorn)
            {
                for (int i = s; i < e - 1; i++)
                    if (L[i].Base == 'u' && L[i + 1].Base == 'o')
                    {
                        if (L[i].Mark == 3 && L[i + 1].Mark == 3) { L[i].Mark = 0; L[i + 1].Mark = 0; return 2; }
                        L[i].Mark = 3; L[i + 1].Mark = 3; return 1;
                    }
                for (int i = s; i < e - 1; i++)
                    if (L[i].Base == 'u' && L[i + 1].Base == 'a') return Toggle(L[i], 3);
            }
            if (allowBreve)
                for (int i = s; i < e; i++) if (L[i].Base == 'a') return Toggle(L[i], 2);
            if (allowHorn)
            {
                for (int i = s; i < e; i++) if (L[i].Base == 'o') return Toggle(L[i], 3);
                for (int i = s; i < e; i++) if (L[i].Base == 'u') return Toggle(L[i], 3);
            }
            return 0;
        }

        // 0: chữ thường, 1: đã thành dấu, 2: huỷ dấu (chữ được thêm như chữ thường)
        int Process(char c, bool up)
        {
            if (Method == InputMethod.Telex)
            {
                int t = "_sfrxj".IndexOf(c);
                if (t > 0) return SetTone(c, t);
                if (c == 'z')
                {
                    if (literal.IndexOf('z') < 0 && Tone != 0) { Tone = 0; return 1; }
                    return 0;
                }
                if ((c == 'a' || c == 'e' || c == 'o') && literal.IndexOf(c) < 0)
                {
                    int r = Circumflex(c);
                    if (r == 2) literal += c;
                    return r;
                }
                if (c == 'w' && literal.IndexOf('w') < 0)
                {
                    int r = Horn(true, true);
                    if (r == 2) { literal += 'w'; return 2; }
                    if (r == 1) return 1;
                    if (!HasVowel()) { var u = new Letter('u', up, 3); u.FromW = true; L.Add(u); return 1; }
                    return 0;
                }
                if (c == 'd' && literal.IndexOf('d') < 0 && L.Count > 0)
                {
                    Letter last = L[L.Count - 1];
                    if (last.Base == 'd')
                    {
                        if (last.Mark == 0) { last.Mark = 4; return 1; }
                        last.Mark = 0; literal += 'd'; return 2;
                    }
                    // Gõ d sau nguyên âm (dod → đo, dodofng → đồng) như UniKey: d không thể là âm cuối tiếng Việt,
                    // nên nếu chữ đầu là d thì biến nó thành đ, miễn chữ vẫn đúng chính tả.
                    if (L[0].Base == 'd' && L[0].Mark == 0 && HasVowel())
                    {
                        L[0].Mark = 4;
                        if (Viet.ValidPrefix(Skeleton())) return 1;
                        L[0].Mark = 0;
                    }
                }
                return 0;
            }
            else
            {
                if (c >= '1' && c <= '5') return SetTone(c, c - '0');
                if (literal.IndexOf(c) >= 0) return 0;
                int r = 0;
                if (c == '0') { if (Tone != 0) { Tone = 0; return 1; } return 0; }
                if (c == '6') r = Circumflex('\0');
                else if (c == '7') r = Horn(false, true);
                else if (c == '8') r = Horn(true, false);
                else if (c == '9')
                {
                    foreach (Letter x in L)
                        if (x.Base == 'd') { if (x.Mark == 4) { x.Mark = 0; r = 2; } else { x.Mark = 4; r = 1; } break; }
                }
                if (r == 2) literal += c;
                return r;
            }
        }

        int ToneIndex()
        {
            int s, e; Cluster(out s, out e);
            if (s < 0) return -1;
            for (int i = s; i < e; i++) if (L[i].Base == 'o' && L[i].Mark == 3) return i;
            for (int i = s; i < e; i++) if (L[i].Mark >= 1 && L[i].Mark <= 3) return i;
            int n = e - s;
            if (n == 1) return s;
            if (n >= 3) return s + 1;
            if (e < L.Count) return s + 1;
            string pair = new string(new[] { L[s].Base, L[s + 1].Base });
            if (Modern && (pair == "oa" || pair == "oe" || pair == "uy")) return s + 1;
            return s;
        }

        public string Render()
        {
            int ti = Tone != 0 ? ToneIndex() : -1;
            var sb = new StringBuilder(L.Count);
            for (int i = 0; i < L.Count; i++)
            {
                Letter x = L[i];
                char ch;
                if (Viet.IsVowelBase(x.Base)) ch = Viet.Compose(x.Base, x.Mark, i == ti ? Tone : 0);
                else if (x.Base == 'd' && x.Mark == 4) ch = 'đ';
                else ch = x.Base;
                sb.Append(x.Upper ? char.ToUpper(ch) : ch);
            }
            return sb.ToString();
        }

        /// Chữ thường, có dấu phụ, không dấu thanh — để kiểm tra chính tả.
        public string Skeleton()
        {
            var sb = new StringBuilder(L.Count);
            foreach (Letter x in L)
            {
                if (Viet.IsVowelBase(x.Base)) sb.Append(Viet.Compose(x.Base, x.Mark, 0));
                else if (x.Base == 'd' && x.Mark == 4) sb.Append('đ');
                else sb.Append(x.Base);
            }
            return sb.ToString();
        }

        public bool IsValidVietnamese() { return Viet.ValidComplete(Skeleton(), Tone); }

        // ---------- Hai chữ tiếng Việt gõ dính nhau ----------
        // "luoonhieenr" → "luônhiển", "chuwxk" → "chữk". Chỉ tách khi phần đầu là chữ Việt đúng có dấu,
        // và phần sau là chữ Việt đúng có dấu (hoặc một phụ âm không thể là âm cuối: b k l q v).
        // Các từ Anh kiểu after, water, master, order (đuôi er/or/ar bị r biến thành dấu hỏi) không tách.

        public string TrySplit()
        {
            if (!AutoEnglish) return null;
            splitStrong = HasStrongMark();
            return SplitRaw(Raw.ToString(), 0);
        }

        bool splitStrong;

        /// Có phím chỉ người gõ tiếng Việt mới bấm: aa, ee, oo, dd, w sau nguyên âm (Telex) hoặc số 6 7 8 9 (VNI).
        /// Chỉ có dấu thanh (s f r x j) thì có thể là từ tiếng Anh như desk, task, assist, where: không tách thành hai chữ Việt.
        public bool HasStrongMark()
        {
            string r = Raw.ToString().ToLowerInvariant();
            if (Method == InputMethod.VNI)
            {
                foreach (char c in r) if (c >= '6' && c <= '9') return true;
                return false;
            }
            for (int i = 1; i < r.Length; i++)
            {
                char a = r[i - 1], b = r[i];
                if (a == b && (b == 'a' || b == 'e' || b == 'o' || b == 'd')) return true;
                // w sau nguyên âm (ư ơ ă), trừ khi là phím cuối: từ Anh như narrow, below, show, law cũng kết thúc bằng ow, aw
                if (b == 'w' && i < r.Length - 1 && (a == 'a' || a == 'o' || a == 'u')) return true;
            }
            return false;
        }

        string SplitRaw(string raw, int depth)
        {
            if (depth > 3 || raw.Length < 2) return null;
            for (int k = 1; k < raw.Length; k++)
            {
                var p1 = new Composer(Method, Modern, false);
                p1.FeedAll(raw.Substring(0, k));
                if (!p1.Transformed || !p1.HasVowel() || !p1.IsValidVietnamese()) continue;
                string rest = raw.Substring(k);
                // Một chữ cái lẻ dính sau (chuwxk): chỉ tách khi chữ trước có dấu thanh,
                // để book, good, need (oo, ee thành ô, ê) vẫn là tiếng Anh
                if (rest.Length == 1 && p1.Tone == 0) continue;
                string tail = TailText(rest, depth);
                if (tail != null) return p1.Render() + tail;
            }
            return null;
        }

        string TailText(string tail, int depth)
        {
            char f = char.ToLowerInvariant(tail[0]);
            // Số dính liền sau chữ (phair3x185 → phải3x185): giữ chữ Việt, phần từ số trở đi để nguyên phím
            if (Method == InputMethod.Telex && f >= '0' && f <= '9') return tail;
            if (f < 'a' || f > 'z' || Viet.IsVowelBase(f) || f == 'w') return null;   // phần sau phải mở đầu bằng phụ âm
            if (!splitStrong) return null;   // chỉ có dấu thanh: có thể là tiếng Anh (desk, task, assist), không tách
            if (tail.Length == 1) return "bklqv".IndexOf(f) >= 0 ? tail : null;   // không lấy d: đuôi -ed (tested)
            string lt = tail.ToLowerInvariant();
            if (Method == InputMethod.Telex && System.Text.RegularExpressions.Regex.IsMatch(lt, "^[^aeiouy]+[aeo]rs?$")) return null;
            var p2 = new Composer(Method, Modern, false);
            p2.FeedAll(tail);
            if (p2.Transformed && p2.HasVowel() && p2.IsValidVietnamese()) return p2.Render();
            return SplitRaw(tail, depth + 1);
        }
    }
}
