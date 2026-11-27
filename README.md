# HaKey

Bộ gõ tiếng Việt cho Windows. Gõ lẫn tiếng Anh trong câu tiếng Việt mà không phải tắt bộ gõ: gõ "meeting" vẫn ra meeting, gõ "tieengs" ra tiếng.

## Tính năng

- Kiểu gõ Telex và VNI.
- Bảng mã Unicode, TCVN3 (ABC), VNI Windows, Unicode tổ hợp.
- Tự nhận từ tiếng Anh và trả lại đúng phím đã gõ. Từ gõ kiểu nào cũng có nghĩa (max và mã, car và cả) thì bộ gõ xem từ đứng trước là Anh hay Việt. Chọn sai thì bấm vào từ đó trong tab Anh ↔ Việt, lần sau bộ gõ nhớ.
- Chuyển mã clipboard giống UniKey: Ctrl+Shift+F9 chuyển ngay, Ctrl+Shift+F6 mở công cụ chuyển mã. Có đổi chữ HOA, thường, hoa đầu câu, hoa mỗi từ, bỏ dấu.
- Khi đổi sang chữ thường hoặc hoa đầu câu, chữ viết tắt (UBND, TCVN, QCVN) và tên riêng trong danh sách (Hà Nội, Sông Đà...) được giữ nguyên.
- Ctrl+Shift (hoặc Alt+Z) để đổi Việt và Anh.

## Cài đặt

Tải `HaKey.exe` ở mục Releases, mở lên rồi bấm Cài đặt. Không cần quyền Admin, Windows 10 và 11 đã có sẵn .NET Framework 4.8 nên không phải cài thêm gì.

Chương trình được chép vào `%LOCALAPPDATA%\Programs\HaKey`, tự chạy khi bật máy và có mục gỡ trong Settings > Apps. Cấu hình lưu ở `%APPDATA%\HaKey`.

Cài không hỏi gì (cho script cài nhiều máy):

```
HaKey.exe --install
```

Lần đầu mở trên máy lạ, Windows SmartScreen có thể cảnh báo vì file chưa ký số. Bấm "More info" rồi "Run anyway". Nên tắt UniKey, EVKey hay bộ gõ khác khi dùng HaKey để chữ không bị xử lý hai lần.

## Build từ mã nguồn

Chạy `build.cmd`. Script dùng trình biên dịch C# có sẵn trong Windows (`csc.exe` của .NET Framework 4), chạy hết các bài kiểm thử rồi mới tạo `HaKey.exe`.

| Thư mục | Nội dung |
|---|---|
| `src\Engine.cs` | Ghép phím Telex, VNI, đặt dấu, kiểm tra âm tiết |
| `src\Lang.cs` | Quyết định từ vừa gõ là tiếng Anh hay tiếng Việt |
| `src\Charset.cs` | Các bảng mã và chuyển mã |
| `src\TextCase.cs` | Đổi chữ hoa, thường, giữ tên riêng |
| `src\Input.cs` | Bắt phím toàn hệ thống trên luồng riêng và gửi chữ |
| `src\MainForm.cs`, `src\Controls.cs` | Giao diện |
| `src\Installer.cs` | Cài, gỡ, lối tắt, tự khởi động |
| `tests\` | Kiểm thử lõi và giả lập bàn phím |
| `tools\MakeIcon.cs` | Vẽ biểu tượng chương trình |
