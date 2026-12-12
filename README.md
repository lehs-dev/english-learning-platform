# EStudy

Ứng dụng học tiếng Anh chạy cục bộ với React, ASP.NET Core 10 và SQL Server.

## Phát triển local

Docker chỉ chạy SQL Server; API và Vite chạy trực tiếp trên máy để dễ debug và kiểm thử. Nếu chưa có `.env`, sao chép `.env.example` thành `.env` rồi đặt mật khẩu SQL local.

Trong terminal thứ nhất, khởi động database:

```sh
set -a
source .env
set +a
bash scripts/academic-demo.sh sql
```

Trong terminal thứ hai, build backend, nạp dữ liệu demo lần đầu rồi chạy API local:

```sh
set -a
source .env
set +a
dotnet build EStudy.slnx --configuration Release
bash scripts/academic-demo.sh seed
bash scripts/academic-demo.sh api
```

Trong terminal thứ ba, chạy frontend local:

```sh
npm --prefix client ci
npm --prefix client run dev
```

Mở [localhost:5173](http://localhost:5173/). Vite proxy các request API đến API local tại `localhost:5080`. Dừng API và frontend bằng `Ctrl+C`; database giữ dữ liệu trong Docker volume.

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
