# HaKey

Bộ gõ tiếng Việt cho Windows. Gõ lẫn tiếng Anh trong câu tiếng Việt mà không phải tắt bộ gõ: gõ "meeting" vẫn ra meeting, gõ "tieengs" ra tiếng.

**[Tải HaKey.exe bản mới nhất](https://github.com/Hodo1310/HaKey/releases/latest/download/HaKey.exe)**, mở lên rồi bấm Cài đặt.

## Tính năng

- Kiểu gõ Telex và VNI. Bảng mã Unicode, TCVN3 (ABC), VNI Windows, Unicode tổ hợp.
- Tự nhận từ tiếng Anh và trả lại đúng phím đã gõ. Từ gõ kiểu nào cũng có nghĩa (max và mã, car và cả) thì bộ gõ xem từ đứng trước là Anh hay Việt. Chọn sai thì bấm vào từ đó trong tab Anh ↔ Việt, lần sau bộ gõ nhớ.
- Nhớ Việt/Anh theo phần mềm: đổi chế độ bằng phím tắt trong phần mềm nào thì lần sau vào lại phần mềm đó bộ gõ tự chuyển. Muốn đặt trước cho game hay phần mềm nào thì mở nó lên, vào tab Cài đặt, bấm "Chọn phần mềm đang mở" rồi chọn Anh, Việt hoặc Game. Kiểu Game gõ tiếng Anh để bấm phím kĩ năng (WW không thành ư), bấm Enter mở khung chat thì gõ tiếng Việt, Enter gửi hoặc Esc thì về tiếng Anh. AutoCAD và cửa sổ lệnh mặc định gõ tiếng Anh, gõ lệnh không bị dính dấu.
- Gõ tắt: `ko` ra "không", `hdd` (hđ) ra "hợp đồng". Tự thêm cụm của mình trong tab Gõ tắt.
- Học theo bàn phím iPhone: tự viết hoa đầu câu, Backspace lùi phím vừa gõ (Đăng lùi thành Đang).
- Chuyển mã clipboard giống UniKey: Ctrl+Shift+F9 chuyển ngay, Ctrl+Shift+F6 mở công cụ chuyển mã. Có đổi chữ HOA, thường, hoa đầu câu, hoa mỗi từ, bỏ dấu. Chữ viết tắt (UBND, TCVN) và tên riêng trong danh sách (Hà Nội, Sông Đà) được giữ nguyên.
- Ctrl+Shift (hoặc Alt+Z) để đổi Việt và Anh.
- Tự báo khi có bản mới, bấm một nút là tải và cài.

## Cài đặt

Tải `HaKey.exe` ở mục [Releases](https://github.com/Hodo1310/HaKey/releases/latest), mở lên rồi bấm Cài đặt. Không cần quyền Admin, Windows 10 và 11 đã có sẵn .NET Framework 4.8 nên không phải cài thêm gì.

Chương trình được chép vào `%LOCALAPPDATA%\Programs\HaKey`, tự chạy khi bật máy và có mục gỡ trong Settings > Apps. Cấu hình lưu ở `%APPDATA%\HaKey`.

Cài không hỏi gì (cho script cài nhiều máy):

```
HaKey.exe --install
```

Lần đầu mở trên máy lạ, Windows SmartScreen có thể cảnh báo vì file chưa ký số. Bấm "More info" rồi "Run anyway". Nên tắt UniKey, EVKey hay bộ gõ khác khi dùng HaKey để chữ không bị xử lý hai lần. Muốn gõ vào phần mềm chạy bằng quyền Admin thì mở HaKey bằng quyền Admin.

## Build từ mã nguồn

Chạy `build.cmd`. Script dùng trình biên dịch C# có sẵn trong Windows (`csc.exe` của .NET Framework 4), chạy hết các bài kiểm thử rồi mới tạo `HaKey.exe`.

| Thư mục | Nội dung |
|---|---|
| `src\Engine.cs` | Ghép phím Telex, VNI, đặt dấu, kiểm tra âm tiết |
| `src\Lang.cs` | Quyết định từ vừa gõ là tiếng Anh hay tiếng Việt |
| `src\Charset.cs` | Các bảng mã và chuyển mã |
| `src\TextCase.cs` | Đổi chữ hoa, thường, giữ tên riêng |
| `src\Input.cs` | Bắt phím toàn hệ thống trên luồng riêng, gõ tắt, nhớ theo phần mềm |
| `src\Updater.cs` | Kiểm tra và tải bản mới từ GitHub Releases |
| `src\MainForm.cs`, `src\Controls.cs` | Giao diện |
| `src\Installer.cs` | Cài, gỡ, lối tắt, tự khởi động |
| `tests\` | Kiểm thử lõi và giả lập bàn phím |
| `tools\MakeIcon.cs` | Vẽ biểu tượng chương trình |
