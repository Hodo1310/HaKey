// Quyết định một từ vừa gõ xong là tiếng Anh (trả lại đúng phím đã gõ) hay tiếng Việt.
using System;
using System.Collections.Generic;

namespace HaKey
{
    public enum WordLang { None = 0, Vi = 1, En = 2 }

    public class Decision
    {
        public string Raw, Viet, Text;
        public bool English;
        public bool Ambiguous;   // gõ kiểu nào cũng ra được chữ có nghĩa: đáng hiện cho người dùng sửa
        public DateTime Time = DateTime.Now;
    }

    public static class Lang
    {
        static HashSet<string> Make(string s)
        {
            var h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string w in s.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)) h.Add(w);
            return h;
        }

        // Từ tiếng Anh gõ Telex ra chữ Việt hợp lệ nhưng hiếm gặp: luôn trả về tiếng Anh.
        public static readonly HashSet<string> StrongEn = Make(@"
            is as us or if of has his this was war how now row chow did dad deed
            see seen tee keen seem deem teem tree door poor moor room boom doom loom soon boon
            pair per her bar dir pos dos sos ux ox ax ex os
            test tests box boxes taxi visa away
            more core bore sore tore lore pore chore here mere those nose rose hose pose dose chose
            goes does toes hoes days pays says guys buys
            gets pets kits sits pits puts dots gaps maps tips chips pics pins bins sins tens tons cons moms
            deer peer cheer goo gas pens
            lisp exe dist rar post posts most dust gist norm term terms hex busy horse major town turn virus burn");

        // Từ tiếng Anh trùng với chữ Việt hay dùng: xét từ đứng trước, mặc định giữ tiếng Việt.
        public static readonly HashSet<string> WeakEn = Make(@"
            its bus car tar air hair chair sir nor tax max mix six sex too moon noon been teen queen beer bee lee loo boo
            bow cow low vow tow mow sow lose there these bits chef
            cats hats bats mats rats chats hits nuts cuts huts lots bots sets nets bets lets
            bans cans tins lens caps tops cups docs macs songs hangs bangs rays lays
            list best last past cast vast must bust rust trust host cost lost mist cars bars arm rest sense");

        // Từ tiếng Anh không dấu, gặp là biết đang viết tiếng Anh.
        static readonly HashSet<string> StopEn = Make(@"
            the and with for from that what which when where who why will would could should shall
            you your yours we our they their them she he him it its my me be are is was were been being
            do does did done have has had not no yes ok okay please thanks thank hello hi bye
            set get put let can just only also very much many some any all each every one two three
            new old big small good bad high low top best last next first more most less
            on in at by up down out off into over under about after before again
            file files data email mail link code bug fix test team meeting online offline
            app web page site user admin login logout password account report update upgrade
            sale sales price order ship shop store brand target plan project task deadline");

        public static readonly HashSet<string> UserEn = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static readonly HashSet<string> UserVi = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static Decision Decide(Composer c, WordLang previous)
        {
            var d = new Decision();
            d.Raw = c.RawText;
            d.Viet = c.Render();
            string lr = d.Raw.ToLowerInvariant();
            string lv = d.Viet.ToLowerInvariant();

            if (!c.Transformed || d.Raw == d.Viet)
            {
                d.Text = c.Display;
                d.English = false;
                return d;
            }

            bool en;
            bool invalid = c.RawMode || !c.IsValidVietnamese();
            // Hai chữ Việt gõ dính nhau (luoonhieenr, chuwxk): giữ tiếng Việt, tách thành từng chữ
            string split = (c.AutoEnglish && invalid && c.HasVowel() && !StrongEn.Contains(lr)) ? c.TrySplit() : null;
            if (split != null) { d.Viet = split; lv = split.ToLowerInvariant(); }

            if (!c.AutoEnglish) en = false;
            else if (UserVi.Contains(lr) || UserVi.Contains(lv)) en = false;
            else if (UserEn.Contains(lr)) en = true;
            else if (!c.HasVowel()) en = !c.HasStroke();   // chữ viết tắt: hđ, đc, cđt giữ đ; www, ww trả lại phím
            else if (split != null) en = false;
            else if (invalid) en = true;
            else if (StrongEn.Contains(lr)) en = true;
            else if (WeakEn.Contains(lr)) en = previous == WordLang.En;
            else en = false;

            d.English = en;
            d.Text = en ? EnglishText(c, lr) : d.Viet;
            d.Ambiguous = c.AutoEnglish && (en || split != null || StrongEn.Contains(lr) || WeakEn.Contains(lr) || UserVi.Contains(lr) || UserVi.Contains(lv));
            return d;
        }

        static bool KnownEn(string w) { return StrongEn.Contains(w) || WeakEn.Contains(w) || StopEn.Contains(w) || UserEn.Contains(w); }

        /// Chữ trả lại khi từ là tiếng Anh. Gõ đúp phím dấu để huỷ dấu như UniKey thì bỏ một phím:
        /// lipss → lips, lissp → lisp, exex → exe. Chữ đúp thật của tiếng Anh (boss, miss, passport, error) giữ nguyên.
        static string EnglishText(Composer c, string lr)
        {
            bool cons;
            string one = c.WithoutCancel(out cons);
            if (one == null) return c.RawText;
            if (cons) return one;
            // Cặp phím ở cuối từ (boss, ass, staff) là chữ đúp thật; ở giữa từ thì chỉ bỏ khi ra từ tiếng Anh quen (lissp → lisp)
            if (!(c.CancelAtEnd && c.CancelAdjacent) && KnownEn(one.ToLowerInvariant()) && !KnownEn(lr)) return one;
            return c.RawText;
        }

        /// Ngôn ngữ của từ vừa gõ, để xét ngữ cảnh cho từ tiếp theo.
        public static WordLang Classify(Decision d, Composer c)
        {
            if (d.English) return WordLang.En;
            foreach (char ch in d.Text) if (ch > 0x7F) return WordLang.Vi;
            string lr = d.Text.ToLowerInvariant();
            if (StopEn.Contains(lr) || StrongEn.Contains(lr)) return WordLang.En;
            if (lr.Length > 1 && !c.IsValidVietnamese()) return WordLang.En;
            return WordLang.None;
        }
    }
}
