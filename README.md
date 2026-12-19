# HaKey

Bộ gõ tiếng Việt cho Windows. Gõ lẫn tiếng Anh trong câu tiếng Việt mà không phải tắt bộ gõ: gõ "meeting" vẫn ra meeting, gõ "tieengs" ra tiếng.

**[Tải HaKey.exe bản mới nhất](https://github.com/Hodo1310/HaKey/releases/latest/download/HaKey.exe)**, bấm đúp là tự cài. Miễn phí, không quảng cáo, không cần quyền Admin.

| Bộ gõ | Anh ↔ Việt | Gõ tắt | Cài đặt |
|---|---|---|---|
| ![Tab Bộ gõ](docs/bo-go.png) | ![Tab Anh ↔ Việt](docs/anh-viet.png) | ![Tab Gõ tắt](docs/go-tat.png) | ![Tab Cài đặt](docs/cai-dat.png) |

## Tính năng

**Gõ tiếng Việt**
- Kiểu gõ Telex và VNI. Bảng mã Unicode, TCVN3 (ABC), VNI Windows và Unicode tổ hợp.
- Quy tắc chính tả đã đối chiếu với UniKey. Gõ d sau nguyên âm cũng ra đ như UniKey: `dodofng` ra đồng.
- Đặt dấu kiểu cũ (hóa, thủy) hoặc kiểu mới (hoá, thuỷ).
- Hai chữ gõ dính nhau vẫn tách đúng: `chuwxk` ra chữk, `luoonhieenr` ra luônhiển.
- Chữ viết tắt có đ được giữ: `hdd` ra hđ, `cddt` ra cđt.
- Số gõ dính sau chữ không làm mất dấu.
- Gõ đúp phím dấu để bỏ dấu như UniKey: `lipss` ra lips, `lissp` ra lisp.

**Tự nhận tiếng Anh**
- Gõ từ tiếng Anh thì bộ gõ trả lại đúng phím đã gõ, không chèn dấu: meeting, file, test, user, desk, task, lisp.
- Từ gõ kiểu nào cũng có nghĩa (max và mã, car và cả) thì bộ gõ xem từ đứng trước là Anh hay Việt.
- Bộ gõ chọn sai thì bấm vào từ đó trong tab Anh ↔ Việt, lần sau nó nhớ.

**Học theo bàn phím iPhone**
- Tự viết hoa chữ đầu câu, sau dấu chấm, chấm than, chấm hỏi và sau Enter.
- Backspace lùi đúng phím vừa gõ: Đăng lùi một lần thành Đang.

**Việt hay Anh theo từng phần mềm**
- Phần mềm có trong danh sách thì bộ gõ tự đổi theo danh sách. Phần mềm khác gõ theo chế độ bạn tự chọn bằng phím tắt, không bị mang theo chế độ của phần mềm trước (rời AutoCAD hay game đang ở tiếng Anh thì sang Word vẫn gõ tiếng Việt).
- Bấm phím tắt trong một phần mềm có trong danh sách chỉ đổi tạm lần đó, không ghi đè danh sách.
- cmd, PowerShell và Windows Terminal mặc định gõ tiếng Anh, gõ lệnh không bị dính dấu.
- AutoCAD mặc định dùng kiểu CAD: gõ lệnh bằng tiếng Anh, sửa chữ MTEXT, TEXT thì gõ tiếng Việt.
- Muốn đặt trước thì mở phần mềm lên, vào tab Cài đặt, bấm "Chọn phần mềm đang mở" rồi chọn English, Việt, Game hoặc CAD.
- Sửa tay `%APPDATA%\HaKey\phan-mem.txt` hay `go-tat.txt` bằng Notepad cũng được, lưu file là HaKey tự đọc lại, không phải khởi động lại.

**Gõ tắt**
- `ko` ra không, `hdd` ra hợp đồng. Tự thêm cụm của mình trong tab Gõ tắt.
- Viết hoa chữ đầu thì cụm thay cũng viết hoa: Ko ra Không, KO ra KHÔNG.

**Chuyển mã clipboard như UniKey**
- Ctrl+Shift+F9 chuyển ngay chữ đang có trong clipboard, Ctrl+Shift+F6 mở công cụ chuyển mã.
- Đổi được chữ HOA, chữ thường, hoa đầu câu, hoa mỗi từ và bỏ dấu. Chữ viết tắt (UBND, TCVN) và tên riêng trong danh sách (Hà Nội, Sông Đà) được giữ nguyên.

**Khác**
- Ctrl+Shift hoặc Alt+Z để đổi giữa tiếng Việt và tiếng Anh. Giữ Ctrl+Shift mà bấm chuột hay phím khác thì không đổi.
- Tự báo khi có bản mới, bấm một nút là tải và cài.
- Windows có lúc âm thầm gỡ phần bắt phím của bộ gõ (máy bận, ngủ dậy, khoá màn hình). HaKey tự kiểm tra mỗi 2 giây và gắn lại, không phải tắt bật lại.

## Dùng khi chơi game

Trong game, các phím kĩ năng như W, Q, E, R dễ bị bộ gõ đổi thành chữ Việt, ví dụ bấm WW ra ư. Đặt game sang kiểu Game thì HaKey xử lý như sau:

- Trong trận, HaKey gõ tiếng Anh nên phím kĩ năng đi thẳng vào game.
- Bấm Enter mở khung chat thì tự chuyển sang tiếng Việt, chữ đầu tin nhắn tự viết hoa.
- Bấm Enter gửi tin hoặc Esc đóng khung chat thì tự về tiếng Anh.
- Trong game không hiện bảng báo đổi chế độ, để game toàn màn hình không bị thu nhỏ.

Cách đặt, lấy League of Legends làm ví dụ:

1. Vào một trận, kể cả trận tập luyện, rồi bấm Alt+Tab ra ngoài.
2. Mở HaKey, vào tab Cài đặt, bấm "Chọn phần mềm đang mở".
3. Chọn dòng `league of legends` rồi bấm nút Game.

Màn hình sảnh chờ của LoL là một phần mềm khác (`leagueclientux`), phần đó để gõ tiếng Việt bình thường. Nếu bạn đóng khung chat bằng chuột thì HaKey không biết, lúc đó bấm Esc một lần là về tiếng Anh.

## Dùng với AutoCAD

Gõ lệnh trong AutoCAD phải gõ tiếng Anh, `exx` mà bị đổi thành chữ có dấu thì lệnh sai. Nhưng viết chữ trên bản vẽ lại cần tiếng Việt. Ở kiểu CAD, HaKey nhớ tên lệnh bạn vừa gõ và hỏi AutoCAD xem lệnh đã xong chưa:

- Gõ tên lệnh ở dòng lệnh thì HaKey gõ tiếng Anh.
- Lệnh viết hoặc sửa chữ thì HaKey gõ tiếng Việt: MT, MTEXT, T, TEXT, DT, DTEXT, ED, DDEDIT, TEXTEDIT, MTEDIT, ATTEDIT, EATTEDIT, TABLEDIT, MLEADER, QLEADER. Bấm đúp vào chữ để sửa cũng vậy. Xong lệnh là về tiếng Anh.
- Các lệnh khác như LINE, INSERT, LAYER vẫn gõ tiếng Anh, tên block, tên layer không bị dính dấu.
- Đang sửa chữ mà Alt+Tab ra xem tài liệu rồi quay lại thì vẫn gõ tiếng Việt.
- Đang trong lệnh mà bấm phím tắt đổi Việt/Anh thì HaKey giữ lựa chọn đó tới khi lệnh xong.
- Không hiện bảng báo đổi chế độ, vì trong AutoCAD chế độ đổi liên tục.

Lệnh chữ chạy bằng nút trên thanh công cụ (không gõ tên) thì HaKey không biết là lệnh chữ, lúc đó bấm phím tắt để gõ tiếng Việt. Tên tắt tự đặt trong acad.pgp cũng vậy.

Máy đã cài bản cũ thì dòng `acad` trong danh sách phần mềm vẫn là Anh. Mở AutoCAD, vào tab Cài đặt, bấm "Chọn phần mềm đang mở", chọn dòng `acad` rồi bấm nút CAD. Kiểu này mới thử trên AutoCAD 2021.

## Cài đặt

Tải `HaKey.exe` ở mục [Releases](https://github.com/Hodo1310/HaKey/releases/latest), bấm đúp là tự cài rồi chạy, file tải về xoá được. Windows 10 và 11 đã có sẵn .NET Framework 4.8 nên không phải cài thêm gì.

HaKey được chép vào `%LOCALAPPDATA%\Programs\HaKey`, có lối tắt ở màn hình và menu Start (cập nhật cũng tự tạo lại), tự chạy khi bật máy và có mục gỡ trong Settings > Apps. Cấu hình lưu ở `%APPDATA%\HaKey`.

Cài không hỏi gì, dùng cho script cài nhiều máy:

```
HaKey.exe --install
```

## Hỏi đáp

**Windows báo "Windows protected your PC" khi mở HaKey.exe?**
File chưa ký số nên SmartScreen cảnh báo ở lần mở đầu trên máy lạ. Bấm "More info" rồi "Run anyway".

**Có cần gỡ UniKey hay EVKey không?**
Không cần gỡ, chỉ cần thoát bộ gõ đó khi dùng HaKey. Chạy hai bộ gõ cùng lúc thì chữ bị xử lý hai lần và ra sai dấu.

**Không gõ được tiếng Việt trong một phần mềm?**
Phần mềm chạy bằng quyền Admin thì HaKey cũng phải chạy bằng quyền Admin mới gõ vào được. Nếu phần mềm đó nằm trong danh sách gõ tiếng Anh thì vào tab Cài đặt, bấm "Chọn phần mềm đang mở" để đổi lại.

**Ctrl+Shift+F9 không chuyển mã?**
Phím này có thể đang bị UniKey hay phần mềm khác chiếm. Tab Chuyển mã sẽ báo khi bị chiếm, lúc đó dùng nút Chuyển mã clipboard ngay trong tab.

## Build từ mã nguồn

Chạy `build.cmd`. Script dùng trình biên dịch C# có sẵn trong Windows (`csc.exe` của .NET Framework 4), chạy hết các bài kiểm thử rồi mới tạo `HaKey.exe`. Chạy `HaKey.exe --snap <thư mục>` để chụp các tab ra ảnh bằng cấu hình mặc định.

| Thư mục | Nội dung |
|---|---|
| `src\Engine.cs` | Ghép phím Telex, VNI, đặt dấu, kiểm tra âm tiết |
| `src\Lang.cs` | Quyết định từ vừa gõ là tiếng Anh hay tiếng Việt |
| `src\Charset.cs` | Các bảng mã và chuyển mã |
| `src\TextCase.cs` | Đổi chữ hoa, thường, giữ tên riêng |
| `src\Input.cs` | Bắt phím toàn hệ thống trên luồng riêng, gõ tắt, nhớ theo phần mềm, kiểu Game, kiểu CAD |
| `src\Updater.cs` | Kiểm tra và tải bản mới từ GitHub Releases |
| `src\MainForm.cs`, `src\Controls.cs` | Giao diện |
| `src\Installer.cs` | Cài, gỡ, lối tắt, tự khởi động |
| `tests\` | Kiểm thử lõi và giả lập bàn phím |
| `src\app.ico`, `src\app.svg` | Biểu tượng chương trình và bản vẽ gốc |
| `docs\` | Ảnh chụp giao diện cho trang này |

## Giấy phép

HaKey phát hành theo giấy phép [MIT](LICENSE). Bạn được dùng, sửa và chia sẻ lại mã nguồn, kể cả cho việc thương mại, miễn là giữ lại dòng ghi tên tác giả và nội dung giấy phép.
