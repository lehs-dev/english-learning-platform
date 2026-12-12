# EStudy

Ứng dụng học tiếng Anh chạy cục bộ với React, ASP.NET Core 10 và SQL Server.

## Chạy bản demo

Nếu chưa có `.env`, sao chép `.env.example` thành `.env` và đặt mật khẩu riêng cho môi trường demo. Khởi động bằng `bash scripts/academic-demo.sh up` và dừng bằng `bash scripts/academic-demo.sh down`.

| Vai trò | Địa chỉ mặc định |
| --- | --- |
| Khách | [localhost:5173](http://localhost:5173/) |
| Học viên | [localhost:5174](http://localhost:5174/) |
| Giảng viên | [localhost:5175](http://localhost:5175/) |
| Quản trị viên | [localhost:5176/admin](http://localhost:5176/admin) |

## Cấu trúc mã nguồn

- `src/EStudy.Domain` định nghĩa thực thể và quy tắc nghiệp vụ.
- `src/EStudy.Application` điều phối các ca sử dụng và khai báo các giao diện truy cập dữ liệu.
- `src/EStudy.Infrastructure` triển khai lưu trữ, Identity và các dịch vụ dành cho bản demo.
- `src/EStudy.Api` cấu hình máy chủ trong `Hosting/` và đăng ký các nhóm HTTP trong `ApiEndpoints.cs`.
- `client/src/main.jsx` khởi động giao diện. Các màn hình theo vai trò nằm trong `features/`, các bài luyện nằm trong `study/`.
- Mỗi khai báo class, record, struct, enum, interface hoặc type của C# và TypeScript nằm trong một file riêng, đặt tên theo type.

## Build và kiểm tra

Từ thư mục gốc, dùng .NET SDK 10 và Node.js 22 hoặc mới hơn. API yêu cầu runtime .NET 10.0.16 hoặc bản vá mới hơn của .NET 10.

```sh
dotnet build EStudy.slnx -c Release
npm --prefix client ci
npm --prefix client run build
npm --prefix client test
node scripts/export-v62-catalog.mjs --check
```

## Định dạng mã nguồn

CSharpier và Prettier dùng độ rộng mục tiêu 80 ký tự. Các danh sách tham số dài được trình bày theo chiều dọc. Để một dòng trống giữa các endpoint. CSharpier bỏ qua các migration do EF Core sinh.

Chạy `dotnet tool restore` khi thiết lập dự án. Dùng các lệnh sau để kiểm tra định dạng.

```sh
dotnet csharpier check src
npm --prefix client run format:check
```

Để áp dụng định dạng, chạy `dotnet csharpier format src` và `npm --prefix client run format`.
