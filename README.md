# EStudy

Nền tảng học tiếng Anh với React, ASP.NET Core 10 và SQL Server. Host hiện phục vụ phát triển và trình diễn cục bộ; triển khai production chưa được bật.

## Bắt đầu đọc mã nguồn

Đọc [kiến trúc và quy ước](docs/architecture.md) để biết ranh giới các tầng, cách tìm một chức năng và cách thay đổi hợp đồng API. Bản demo v1 dùng EF Core và `InitialSchema`. Host HTTP v2 dùng `PlatformDbContext`. [Domain EStudy 1.2](docs/README-1.2.md) có dịch vụ C#, ánh xạ EF, lệnh khởi tạo và kiểm thử riêng trên SQL Server.

| Vị trí | Trách nhiệm |
| --- | --- |
| `src/EStudy.Domain` | Trạng thái, quy tắc và bất biến nghiệp vụ; không phụ thuộc framework |
| `src/EStudy.Application` | Điều phối thao tác, kiểm tra quyền theo ngữ cảnh, khai báo các cổng truy cập dữ liệu/dịch vụ |
| `src/EStudy.Infrastructure` | EF Core, Identity, media, email và các adapter; dữ liệu/công cụ demo riêng trong `Development/` |
| `src/EStudy.Api/Endpoints` | HTTP, request/response và gọi Application |
| `src/EStudy.Api/Hosting` | Cấu hình host, middleware và composition root |
| `client/src/app` | Ghép ứng dụng và chọn màn hình |
| `client/src/features` | Giao diện theo tính năng; tự học nằm trong `self-study/` |
| `client/src/shared` | Thành phần dùng chung, HTTP client và contract sinh từ OpenAPI |
| `client/src/styles` | CSS đặt tên theo mục đích |
| `contracts/EStudy.Api.json` | OpenAPI v1 sinh từ endpoint của backend |
| [contracts/EStudy.Api.v2.json](contracts/EStudy.Api.v2.json) | OpenAPI v2.0.0 đóng băng trước triển khai, kèm [quy tắc và ca nghiệm thu](contracts/EStudy.Api.v2.md) |

## Chạy cục bộ

Cài SDK được chỉ định trong `global.json` và Node.js 22. Docker dùng để chạy SQL Server.

Sao chép `.env.example` thành `.env` và điền mật khẩu SQL Server cùng mật khẩu các tài khoản demo. Mật khẩu SQL phải thỏa chính sách của SQL Server.

Nếu dùng `.env` từ phiên bản cũ, đổi tiền tố các biến tài khoản `AcademicDemo__` thành `LocalDemo__`.

Khởi động SQL Server từ thư mục gốc và chờ server sẵn sàng:

```bash
docker compose up -d
docker compose logs -f sqlserver
```

Trong terminal chạy API, nạp cấu hình và chọn database demo:

```bash
set -a
source .env
set +a
export Application__Mode=LocalDemo
export LocalDemo__SqlPassword="$MSSQL_SA_PASSWORD"
export ConnectionStrings__StudyDb="Server=tcp:127.0.0.1,${MSSQL_PORT:-1433};Database=EStudyDemo;User Id=sa;Encrypt=True;TrustServerCertificate=True"
export DevelopmentMedia__Enabled=true
export DevelopmentMedia__AllowTeacherUploads=true
```

Tạo database và dữ liệu demo lần đầu, rồi chạy API:

```bash
dotnet run --project src/EStudy.Api -- --seed-demo
dotnet run --project src/EStudy.Api
```

Trong terminal khác, chạy giao diện:

```bash
npm --prefix client ci
npm --prefix client run dev
```

Mở [localhost:5173](http://localhost:5173/). Vite chuyển tiếp API đến [localhost:5080](http://localhost:5080/). Dừng SQL Server bằng `docker compose down`. Dữ liệu được giữ trong volume `estudy-demo_estudy-sql`.

### Chạy HTTP v2 trên PlatformDbContext

Để trình diễn với 101 tài khoản, 20 lớp và lịch sử học tập, xem [bộ dữ liệu EStudy trong 28 ngày](scripts/DemoMonth/README.md). Công cụ tự tạo database demo riêng và có thể nhập thêm tệp Oxford.

Xem [hướng dẫn demo vòng đời học tập](docs/DEMO-VONG-DOI-HOC-TAP.md) để nạp bài mẫu, đối soát XP và kiểm tra trước khi nâng cấp. Host này cũng phục vụ [29 thao tác V3](contracts/EStudy.Api.v3.json).

Tạo một database SQL Server trống riêng. Cấu hình `ConnectionStrings__PlatformDb`, `PlatformAdmin__Email` và `PlatformAdmin__Password` bằng biến môi trường bảo mật. Chạy một lần trong môi trường Development.

```bash
dotnet run --project src/EStudy.Api --launch-profile http -- --init-platform
dotnet run --project src/EStudy.Api --launch-profile http -- --bootstrap-platform-admin
unset PlatformAdmin__Password
```

Lệnh khởi tạo cài cả [schema nền](docs/EStudy-1.2.sql) và [các bảng cho HTTP](src/EStudy.Infrastructure/Persistence/Platform/Http.sql). Cài mới tự áp dụng các script Platform/Upgrades. Với database HTTP PlatformV2 có app.CommandReceipts, sao lưu và dừng API trước khi chạy `dotnet run --project src/EStudy.Api --launch-profile http -- --upgrade-platform`. Các script đã chạy được kiểm tra checksum. Database 1.2 thuần và demo v1 cần giữ riêng. Cài FFmpeg để kiểm tra tệp âm thanh và video. Ví dụ chạy API dưới đây dùng SMTP thử nghiệm ở cổng 1025.

```bash
export Application__Mode=PlatformV2
export Email__PublicOrigin=http://127.0.0.1:5173
export Email__Host=127.0.0.1 Email__Port=1025 Email__EnableSsl=false
export Email__From=estudy@example.test
dotnet run --project src/EStudy.Api --launch-profile http
```

Ở terminal khác, chạy `npm --prefix client run dev -- --host 127.0.0.1` sau khi cài dependency và mở [trang đăng ký](http://127.0.0.1:5173/#/register). Mở liên kết xác nhận trong hộp thư SMTP thử nghiệm. Khi đổi cổng của Vite, đổi cả `Email__PublicOrigin`.

`PlatformV2` không đăng ký `StudyDbContext` và không map các route v1. Cookie phiên là `EStudy.Session`. Các yêu cầu thay đổi dữ liệu cần `X-CSRF-TOKEN`. Xem [phạm vi HTTP đã nối](client/API-V2.md#phạm-vi-http-platformv2).

### Ghi chú về LocalDemo

Cấu hình demo v1 chọn `Application__Mode=LocalDemo` và database `EStudyDemo`. Profile `http` của API chọn môi trường `Development`. Các biến tài khoản có tiền tố `LocalDemo__`, ví dụ `LocalDemo__StudentEmail`.

Migration `InitialSchema` dành cho database mới. Lệnh `--reset-demo` xóa và tạo lại database demo. Tệp `docs/EStudy-1.2.sql` chỉ dùng với database trống riêng. Không chạy script này trên `EStudyDemo`. Build, kiểm tra model và sinh OpenAPI không yêu cầu SQL Server đang chạy.

Kiểm tra Domain 1.2 bằng Docker sau khi build solution ở cấu hình Release. Hai lệnh dưới tạo và dọn SQL Server tạm, không đụng tới dữ liệu demo.

```bash
dotnet build EStudy.slnx -c Release
python3 -B tests/sql/check_schema.py
python3 -B tests/sql/check_schema.py --platform
```

Để kiểm tra thêm từ Chromium qua Vite đến API thật, sau khi build Release và chạy `npm --prefix client ci`, dùng các lệnh dưới. Bài kiểm tra tự tạo SQL Server tạm, nhận email trong bộ nhớ trên loopback và dùng cổng 5198 cho Vite. Cần có Chromium và FFmpeg. Có thể kết hợp `--platform --http` trong cùng lần chạy. Đặt `ESTUDY_SHOTS=1` khi chạy để ghi ảnh tổng kết bài đầu ở `/tmp/estudy-real-95xp.png`.

```bash
client/node_modules/.bin/playwright install chromium
python3 -B tests/sql/check_schema.py --http
python3 -B tests/sql/check_schema.py --upgrade
```

## Kiểm tra thay đổi

Các lệnh sau tương ứng với các cổng kiểm tra trong CI:

```bash
dotnet tool restore
python3 scripts/check-architecture.py
python3 -m unittest discover -s tests/architecture -v
dotnet csharpier check src tests/EStudy.Core.Tests tests/EStudy.Platform.Tests
dotnet build EStudy.slnx -c Release -p:OpenApiGenerateDocumentsOnBuild=true
dotnet run --project tests/EStudy.Core.Tests -c Release --no-build
dotnet ef migrations has-pending-model-changes --context StudyDbContext --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --configuration Release --no-build
npm --prefix client ci
npm --prefix client run architecture:check
npm --prefix client run contracts:check
npm --prefix client run format:check
npm --prefix client run typecheck
npm --prefix client test
node scripts/export-study-catalog.mjs --check
npm --prefix client run build
```

`Core.Tests` là chương trình kiểm tra hành vi Domain/Application có mã thoát khác 0 khi thất bại. Nó không cần SQL Server. Bộ kiểm tra này chưa thay thế kiểm thử tích hợp SQL Server hoặc kiểm thử trình duyệt.

## Cập nhật hợp đồng API

V2 dùng chung đặc tả đã đóng băng. Chạy `npm --prefix client run contracts:check` để kiểm tra cả hai phiên bản. Kiểu v2 sinh ở `client/src/shared/api/generated/schema-v2.d.ts`. Đặc tả v2 không xác nhận các endpoint đã chạy.

Sau khi thay đổi request/response/endpoint v1, chạy các lệnh sau.

```bash
dotnet build src/EStudy.Api -c Release -p:OpenApiGenerateDocumentsOnBuild=true
npm --prefix client run contracts:generate
npm --prefix client run typecheck
```

Commit cùng lúc schema và TypeScript được sinh. Không sửa tay `client/src/shared/api/generated/schema.d.ts`. Một số màn hình vẫn dùng JSX: `typecheck` kiểm tra TypeScript được giữ lại, không có nghĩa toàn bộ JavaScript đã được kiểm tra tĩnh.

## Định dạng

CSharpier và Prettier là nguồn quy tắc định dạng. Migration do EF sinh được loại khỏi CSharpier.

```bash
dotnet csharpier format src tests/EStudy.Core.Tests tests/EStudy.Platform.Tests
npm --prefix client run format
```

Tên file C# trùng type cấp cao nhất; mỗi file một type. Frontend dùng PascalCase cho component, camelCase cho hook/helper; alias contract có thể gom trong một module theo ngữ cảnh. Quy tắc chi tiết và các ngoại lệ được ghi trong [tài liệu kiến trúc](docs/architecture.md).
