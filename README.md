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
