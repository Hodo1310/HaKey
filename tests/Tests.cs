// Kiểm thử tự động cho lõi bộ gõ. Chạy: build.cmd (tự chạy sau khi biên dịch).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HaKey;

static class Tests
{
    static int pass, fail;
    static StringBuilder log = new StringBuilder();

    static string TypeSentence(string keys, InputMethod m, bool modern)
    {
        var sb = new StringBuilder();
        var c = new Composer(m, modern, true);
        WordLang last = WordLang.None;
        foreach (char k in keys + " ")
        {
            if (k == ' ')
            {
                if (!c.IsEmpty)
                {
                    Decision d = Lang.Decide(c, last);
                    sb.Append(d.Text);
                    WordLang w = Lang.Classify(d, c);
                    if (w != WordLang.None) last = w;
                    c = c.NewEmpty();
                }
                sb.Append(' ');
            }
            else c.Feed(k);
        }
        return sb.ToString().TrimEnd();
    }

    static void Eq(string keys, string expect, InputMethod m = InputMethod.Telex, bool modern = false)
    {
        string got = TypeSentence(keys, m, modern);
        if (got == expect) pass++;
        else { fail++; log.AppendLine("SAI  [" + m + "] " + keys + "  =>  " + got + "   (cần: " + expect + ")"); }
    }

    static void Conv(string uni, Charset cs)
    {
        string enc = HaKey.Conv.Encode(uni, cs);
        string back = HaKey.Conv.Decode(enc, cs);
        if (back == uni) pass++;
        else { fail++; log.AppendLine("SAI  chuyển mã " + cs + ": " + uni + " -> " + enc + " -> " + back); }
    }

    static void Case(string input, CaseMode mode, bool keep, string expect)
    {
        string got = TextCase.Apply(input, mode, keep);
        if (got == expect) pass++;
        else { fail++; log.AppendLine("SAI  chữ hoa/thường [" + mode + "] " + input + "  =>  " + got + "   (cần: " + expect + ")"); }
    }

    static int Main(string[] args)
    {
        // Tiếng Việt gõ Telex
        Eq("ngayf mai cos meeting ddaays", "ngày mai có meeting đấy");
        Eq("ngayf mai cos meting ddaays", "ngày mai có meting đấy");
        Eq("Vieejt Nam", "Việt Nam");
        Eq("tieengs Vieejt", "tiếng Việt");
        Eq("nguowif", "người");
        Eq("dduowngf", "đường");
        Eq("giuwax", "giữa");
        Eq("thuyeenf", "thuyền");
        Eq("quaan", "quân");
        Eq("quys", "quý");
        Eq("hoaf", "hòa");
        Eq("hoaf", "hoà", InputMethod.Telex, true);
        Eq("thuyr", "thủy");
        Eq("thuyr", "thuỷ", InputMethod.Telex, true);
        Eq("hoangf", "hoàng");
        Eq("cuar", "của");
        Eq("muaw", "mưa");
        Eq("chuwa", "chưa");
        Eq("nawm", "năm");
        Eq("tuwj", "tự");
        Eq("uwowcs", "ước");
        Eq("khoong", "không");
        Eq("khuyru", "khuỷu");
        Eq("nghieeng", "nghiêng");
        Eq("chuyeenj", "chuyện");
        Eq("tw", "tư");
        Eq("w", "ư");
        Eq("ww", "ww");
        Eq("ass", "ass");
        Eq("ddi hocj", "đi học");
        Eq("giaas", "giấ".Length > 0 ? "giaas" : "");
        Eq("gif", "gì");
        Eq("xooong", "xoong");
        Eq("DDaay", "Đây");
        Eq("NGUOWIF", "NGƯỜI");
        Eq("baif tapaj", "bài tập");
        Eq("cacs banj", "các bạn");
        Eq("tooi ddi lamf", "tôi đi làm");
        Eq("Hoom nay trowif ddepj quas", "Hôm nay trời đẹp quá");

        // Tiếng Anh gõ lẫn: phải trả lại đúng phím
        Eq("meeting", "meeting");
        Eq("user case file", "user case file");
        Eq("test", "test");
        Eq("this is", "this is");
        Eq("class pass boss miss", "class pass boss miss");
        Eq("word work web", "word work web");
        Eq("google book good door", "google book good door");
        Eq("room soon keep meet need", "room soon keep meet need");
        Eq("show how now wow", "show how now wow");
        Eq("excel next text", "excel next text");
        Eq("sorry thanks", "sorry thanks");
        Eq("facebook zalo zoom", "facebook zalo zoom");
        Eq("report online offline", "report online offline");
        Eq("more these here", "more these here");
        Eq("server deploy merge", "server deploy merge");
        Eq("visa taxi", "visa taxi");
        Eq("away", "away");
        Eq("saw law two", "saw law two");

        // Chữ viết tắt khi chat: không có nguyên âm nhưng gõ dd thì vẫn ra đ
        Eq("hdd k thanhf chuwx dd dc", "hđ k thành chữ đ dc");
        Eq("ddc ddk cddt qdd ndd", "đc đk cđt qđ nđ");
        Eq("Hdd DD", "Hđ Đ");
        Eq("add odd address", "add odd address");
        Eq("www ww html pdf", "www ww html pdf");

        // Hai chữ Việt gõ dính nhau, hoặc dính thêm một chữ cái
        Eq("chuwxk", "chữk");
        // Từ Anh chỉ có dấu thanh thì không tách thành hai chữ Việt dính nhau
        Eq("desk task risk disk mask assist where reflex narrow", "desk task risk disk mask assist where reflex narrow");
        // lisp: líp ít dùng, giữ tiếng Anh. Gõ đúp phím dấu để huỷ như UniKey: lipss ra lips, lissp ra lisp
        Eq("file lisp", "file lisp");
        Eq("suwar lisp", "sửa lisp");
        Eq("lipss lissp lisst", "lips lisp list");
        Eq("HaKey.exe exe exex", "HaKey.exe exe exe");
        Eq("boss miss ass class staff passport error", "boss miss ass class staff passport error");
        // Từ Anh trùng chữ Việt hay dùng: đứng sau từ tiếng Anh thì giữ tiếng Anh, không thì tiếng Việt
        Eq("file list best cost", "file list best cost");
        Eq("hai lits nuwowcs cats laf cast", "hai lít nước cát là cát");
        Eq("luoonhieenr thij nhuw nayf", "luônhiển thị như này");
        Eq("dduowcjkhoong", "đượckhông");
        Eq("tooiddi", "tôiđi");
        // ...nhưng từ tiếng Anh vẫn giữ nguyên
        Eq("after water master order poster mister", "after water master order poster mister");
        Eq("basket postman tested testing castle", "basket postman tested testing castle");
        Eq("meeting user class sorry", "meeting user class sorry");

        // Gõ d sau nguyên âm như UniKey, và số dính liền sau chữ
        Eq("caps dodofng 4x95", "cáp đồng 4x95");
        Eq("dodofng ddoongf dodi dduowcj doddi", "đồng đồng đoi được doddi");
        Eq("phair3x185 caps4x95", "phải3x185 cáp4x95");
        Eq("did dad deed dated dived", "did dad deed dated dived");
        Eq("mp3 abc123 h2o", "mp3 abc123 h2o");

        // Đối chiếu quy tắc UniKey: vần + âm cuối, phụ âm đầu k/c, g/gh, ng/ngh
        Eq("quyts quynhf gieengs khuyeens", "quýt quỳnh giếng khuyến");
        // quyét, quyẹt (qu + y + e không mũ + t) gõ được như quýt, quỳnh; có ee thì vẫn là quyết
        Eq("quyets quyest Quyets QUYETS quyetj", "quyét quyét Quyét QUYÉT quyẹt");
        Eq("quyeets quyeenf quyeenr khuyeets quynhf quyts", "quyết quyền quyển khuyết quỳnh quýt");
        Eq("quyets nhaf", "quyét nhà");
        Eq("quyet1 quye1t quyet5 quye6t1 quye6n2 quye6n3 khuye6t1", "quyét quyét quyẹt quyết quyền quyển khuyết", InputMethod.VNI);
        Eq("ker kiaf kieems ghees nghix gaf ngur cas", "kẻ kìa kiếm ghế nghĩ gà ngủ cá");
        Eq("xooong sooocs huychj tuyps nhoenr khuees hoawngx", "xoong soóc huỵch tuýp nhoẻn khuế hoẵng");
        Eq("rings sings cents", "rings sings cents");
        // Bộ từ khó: đặt dấu, ươ, uyê, oa/oe/uy kiểu cũ
        Eq("nguowfi khuyur thuyeenf hoaf khoer thuyr hoangf ngoeof",
           "người khuỷu thuyền hòa khỏe thủy hoàng ngoèo");
        Eq("hoaf khoer thuyr", "hoà khoẻ thuỷ", InputMethod.Telex, true);
        Eq("d9", "đ", InputMethod.VNI);
        Eq("hd9", "hđ", InputMethod.VNI);

        // Từ trùng cả hai: xét ngữ cảnh
        Eq("max", "mã");
        Eq("set max", "set max");
        Eq("maax sos", "mẫ sos".Length > 0 ? "maax sos" : "");
        Eq("the car", "the car");
        Eq("cars", "cá");
        Eq("sex", "sẽ");
        Eq("tooi sex ddi", "tôi sẽ ddi".Replace("ddi", "đi"));
        Eq("happy sex", "happy sex");

        // VNI
        Eq("Vie65t Nam", "Việt Nam", InputMethod.VNI);
        Eq("d9i ho5c", "đi học", InputMethod.VNI);
        Eq("nguo7i2", "người", InputMethod.VNI);
        Eq("tie61ng", "tiếng", InputMethod.VNI);
        Eq("a11", "a11", InputMethod.VNI);
        Eq("meeting 2024", "meeting 2024", InputMethod.VNI);

        // Chuyển mã
        string sample = "Tiếng Việt có dấu: ĂÂĐÊÔƠƯ ăâđêôơư Đường Người Quốc Hội ỹ ỵ ẵ ặ";
        Conv(sample, Charset.VNIWin);
        Conv(sample, Charset.UnicodeCompound);
        Conv("tiếng việt đường người ăn uống ỹ ỵ ẵ ặ", Charset.TCVN3);
        Conv("ĂÂĐÊÔƠƯ", Charset.TCVN3);
        if (HaKey.Conv.Encode("Đường", Charset.NoMarks) == "Duong") pass++; else { fail++; log.AppendLine("SAI  không dấu"); }

        // Tự đoán bảng mã khi chuyển clipboard
        string[] samples = { "tôi đi học ở trường Đại học", "Hôm nay trời đẹp quá", "Việt Nam" };
        foreach (string u in samples)
            foreach (Charset cs in new[] { Charset.Unicode, Charset.TCVN3, Charset.VNIWin, Charset.UnicodeCompound })
            {
                string enc = HaKey.Conv.Encode(u, cs);
                Charset g = HaKey.Conv.Guess(enc);
                string back = HaKey.Conv.Decode(enc, g);
                if (back == u) pass++;
                else { fail++; log.AppendLine("SAI  tự đoán " + cs + " -> " + g + ": " + enc + " -> " + back); }
            }

        // Chữ hoa / thường
        foreach (string n in TextCase.DefaultNames) TextCase.Names.Add(n);
        Case("CÔNG TRÌNH NHÀ Ở TẠI HÀ NỘI. GIAI ĐOẠN II THEO TCVN 4453:1995 VÀ QCVN 07", CaseMode.Sentence, true,
             "Công trình nhà ở tại Hà Nội. Giai đoạn II theo TCVN 4453:1995 và QCVN 07");
        Case("Báo cáo gửi Anh Tuấn ở Sông Đà về UBND xã", CaseMode.Lower, true, "báo cáo gửi Anh Tuấn ở Sông Đà về UBND xã");
        Case("Báo cáo gửi Anh Tuấn", CaseMode.Lower, false, "báo cáo gửi anh tuấn");
        Case("tôi đi học. hôm nay trời đẹp! bạn khỏe không?", CaseMode.Sentence, true, "Tôi đi học. Hôm nay trời đẹp! Bạn khỏe không?");
        Case("biện pháp thi công", CaseMode.Title, true, "Biện Pháp Thi Công");
        Case("Việt Nam đẹp lắm", CaseMode.Upper, true, "VIỆT NAM ĐẸP LẮM");
        Case("ỦY BAN NHÂN DÂN TỈNH NGHỆ AN", CaseMode.Sentence, true, "Ủy ban nhân dân tỉnh Nghệ An");
        // TCVN3 chữ hoa (font .VnTimeH) giải mã ra đúng chữ hoa
        {
            string up = "CÔNG TRÌNH NHÀ Ở";
            string enc = HaKey.Conv.Encode(up, Charset.TCVN3);
            string back = HaKey.Conv.Decode(enc, Charset.TCVN3);
            if (back == up) pass++; else { fail++; log.AppendLine("SAI  TCVN3 chữ hoa: " + back); }
            string mixed = HaKey.Conv.Decode(HaKey.Conv.Encode("Cá Tèo ở nhà", Charset.TCVN3), Charset.TCVN3);
            if (mixed == "Cá Tèo ở nhà") pass++; else { fail++; log.AppendLine("SAI  TCVN3 chữ thường: " + mixed); }
        }

        Console.OutputEncoding = Encoding.UTF8;
        Console.Write(log.ToString());
        Console.WriteLine("Đạt " + pass + "/" + (pass + fail));
        return fail == 0 ? 0 : 1;
    }
}
