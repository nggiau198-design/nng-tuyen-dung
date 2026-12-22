# Công ty NNG — Website tuyển dụng

Website tuyển dụng song ngữ (Việt / Anh), kèm trang quản trị cho quản lý và nhân viên.
Viết bằng ASP.NET Core 8 MVC, Entity Framework Core và SQL Server.

## Tính năng

- **Trang công khai:**
  - việc làm, tin tức, nộp hồ sơ kèm CV
  - chatbox hỏi đáp
  - giao diện sáng/tối, 4 bảng màu, chuyển đổi Việt/Anh
- **Quản trị:**
  - quản lý việc làm, tin tức, nội dung và slider trang chủ, câu hỏi chatbox
  - hồ sơ ứng tuyển: chấm sao, ghi chú, xuất Excel
- **Lịch phỏng vấn:** xem theo tháng/tuần/ngày, kéo thả để dời lịch, ghi kết quả từng vòng.
- **Đội ngũ:** giao việc dạng Kanban, KPI theo tháng, tài khoản quản trị và nhân viên.

## Chạy trên máy

Cần có .NET 8 SDK và SQL Server.

1. Sửa chuỗi kết nối `ConnectionStrings:Default` trong `appsettings.json` nếu SQL Server của bạn không phải `Server=.`.
2. Tạo file mật khẩu `appsettings.Secrets.json` từ file mẫu. File này không được đưa lên Git:
   ```powershell
   copy appsettings.Secrets.example.json appsettings.Secrets.json
   ```
   Sau đó đặt mật khẩu cho tài khoản `admin` đầu tiên trong file vừa tạo.
3. Chạy web:
   ```powershell
   dotnet run
   ```
   Lần chạy đầu, web tự tạo database `RecruitDB`, dữ liệu mẫu và tài khoản `admin`.
4. Mở `/Admin` để đăng nhập trang quản trị.

**Cho máy khác trong mạng LAN truy cập:** chạy `MoFirewall.bat` một lần (để mở cổng 5073), sau đó dùng `ChayWebLAN.bat` mỗi khi bật web.

**Chatbox trả lời bằng AI (không bắt buộc):** điền `Anthropic:ApiKey` vào `appsettings.Secrets.json`. Không có key thì chatbox vẫn trả lời theo bộ câu hỏi thường gặp.
