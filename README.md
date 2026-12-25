# PTPMQL

Project Phát triển phần mềm quản lý.

## Công nghệ

- ASP.NET Core MVC
- .NET 8
- C#
- Entity Framework Core

## Project

DemoMVC

## Định tuyến

- Mặc định: `{controller=Home}/{action=Index}/{id?}` (khai báo trong `Program.cs`).
- Attribute routing với `[Route]` trong `ProductController`:
  - `/san-pham`: danh sách sản phẩm (URL cũ `/Product/List` vẫn dùng được).
  - `/san-pham/{id:int}`: chi tiết sản phẩm. Nếu `id` không phải số nguyên thì trả về 404.

## CI/CD

File `.github/workflows/dotnet.yml`:

- **CI**: build tự động với mỗi Pull Request và mỗi lần push vào `main`.
- **CD**: khi code vào `main`, tự động publish và chép lên hosting qua FTPS.

Bật CD tại Settings > Secrets and variables > Actions:

| Loại | Tên | Giá trị |
|---|---|---|
| Variable | `DEPLOY_ENABLED` | `true` |
| Variable | `FTP_DIR` | Thư mục web trên hosting, mặc định `/wwwroot` |
| Secret | `FTP_HOST`, `FTP_USER`, `FTP_PASSWORD` | Thông tin FTP của hosting |
| Secret | `DB_CONNECTION` | Chuỗi kết nối SQL Server trên hosting |
| Secret | `ADMIN_EMAIL`, `ADMIN_PASSWORD` | Tài khoản admin mặc định |

Hosting cần hỗ trợ ASP.NET Core 8 và SQL Server. Trước khi mở web, chạy file `migrate.sql`
(tải ở mục Artifacts của lần chạy workflow) trên database của hosting để tạo bảng.

## Tiến độ theo yêu cầu

Ngày hoàn thành lấy theo ngày commit (năm 2026).

| Mục | Nội dung | Hạn | Hoàn thành | Commit |
|---|---|---|---|---|
| 1 | Môi trường lập trình | 13/08 | – | Không có commit riêng |
| 2 | CI/CD | 15/08 | Chưa xong | 18/08 `25a53b6` (build tự động); 25/12 `583d94d` (workflow triển khai, chưa chạy trên hosting) |
| 3 | Kiến trúc .NET MVC | 20/08 | 18/08 | `25a53b6` |
| 4 | Định tuyến | 27/08 | 04/09 | `32ca8ca`; 25/12 `26de6f3` (bổ sung `[Route]`) |
| 5 | Gửi nhận dữ liệu M-V-C | 03/09 | 04/09 | `32ca8ca` |
| 6 | ViewBag, ViewData, TempData | 10/09 | 19/09 | `fddf120` |
| 7 | Layout, Bootstrap | 10/09 | 19/09 | `f1e9b5f` |
| 8 | CSDL, Migrations, CRUD | 17/09 | 19/09 | `b963187` |
| 9 | Ôn tập CRUD | 26/09 | 26/09 | `73b32c7` |
| 10 | Khóa ngoại, sinh mã sinh viên | 22/10 | 12/11 | `78b0b8a`, `d947040`, `d0e0c79`; 25/12 `81c715d`, `6da2ca4` (năm nhập học, danh sách khoa) |
| 11 | Ajax, Modal | 12/11 | 26/11 | `01c0d3c` |
| 12 | Phân trang, tìm kiếm | 12/11 | 26/11 | `01c0d3c`; 28/11 `656cede` (role, người dùng); 25/12 bổ sung trang phân quyền |
| 13 | Identity, email | 19/11 | 28/11 | `656cede` |
| 14 | Role, phân quyền động | 26/11 | 28/11 | `656cede` |
| 15 | Nhập dữ liệu từ Excel | 03/12 | 28/11 | `656cede` |
