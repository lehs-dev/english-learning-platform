# EStudy

Nền tảng học tiếng Anh với React, ASP.NET Core 10 và SQL Server. Host hiện phục vụ phát triển và trình diễn cục bộ; triển khai production chưa được bật.

## Bắt đầu đọc mã nguồn

Đọc [kiến trúc và quy ước](docs/architecture.md) để biết ranh giới các tầng, cách tìm một chức năng và cách thay đổi hợp đồng API. Đọc [database](docs/database.md) trước khi tạo hoặc thay đổi schema.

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
| `contracts/EStudy.Api.json` | OpenAPI sinh từ chính endpoint của backend |

## Chạy cục bộ

Cài SDK được chỉ định trong `global.json` và Node.js 22. Docker dùng cho SQL Server; API và Vite có thể chạy trực tiếp để debug.

Sao chép `.env.example` thành `.env`, cấu hình thông tin đăng nhập demo cục bộ, rồi nạp biến môi trường trong mỗi terminal chạy script:

```bash
set -a
source .env
set +a
```

Terminal thứ nhất: khởi động SQL Server.

```bash
bash scripts/demo.sh sql
```

Terminal thứ hai: khôi phục công cụ, build, tạo dữ liệu demo rồi chạy API.

```bash
dotnet tool restore
dotnet build EStudy.slnx --configuration Release
bash scripts/demo.sh seed
bash scripts/demo.sh api
```

Terminal thứ ba: chạy giao diện.

```bash
npm --prefix client ci
npm --prefix client run dev
```

Mở [localhost:5173](http://localhost:5173/). Vite chuyển tiếp API đến [localhost:5080](http://localhost:5080/). Có thể chạy cả ứng dụng bằng `bash scripts/demo.sh up` và dừng bằng `bash scripts/demo.sh down`.

### Cấu hình demo và database mới

Script chọn rõ `Application__Mode=LocalDemo`, môi trường `Development`, database `EStudyDemo` và Compose project `estudy-demo`. Các biến tài khoản có tiền tố `LocalDemo__`, ví dụ `LocalDemo__StudentEmail`. Khi chuyển từ cấu hình cũ, cập nhật `.env` theo `.env.example`.

Migration `InitialSchema` dành cho database mới. Database/volume cũ không được tự động chuyển đổi hay xóa; không chạy `reset` nếu cần giữ dữ liệu. Chi tiết và cách kiểm tra SQL nằm trong [hướng dẫn database](docs/database.md). Build, kiểm tra model và sinh OpenAPI không yêu cầu SQL Server đang chạy.

## Kiểm tra thay đổi

Các lệnh sau tương ứng với các cổng kiểm tra trong CI:

```bash
dotnet tool restore
python3 scripts/check-architecture.py
python3 -m unittest discover -s tests/architecture -v
dotnet csharpier check src tests/EStudy.Core.Tests
dotnet build EStudy.slnx -c Release -p:OpenApiGenerateDocumentsOnBuild=true
dotnet run --project tests/EStudy.Core.Tests -c Release --no-build
dotnet ef migrations has-pending-model-changes --project src/EStudy.Infrastructure --startup-project src/EStudy.Api -c Release --no-build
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

Sau khi thay đổi request/response/endpoint:

```bash
dotnet build src/EStudy.Api -c Release -p:OpenApiGenerateDocumentsOnBuild=true
npm --prefix client run contracts:generate
npm --prefix client run typecheck
```

Commit cùng lúc schema và TypeScript được sinh. Không sửa tay `client/src/shared/api/generated/schema.d.ts`. Một số màn hình vẫn dùng JSX: `typecheck` kiểm tra TypeScript được giữ lại, không có nghĩa toàn bộ JavaScript đã được kiểm tra tĩnh.

## Định dạng

CSharpier và Prettier là nguồn quy tắc định dạng. Migration do EF sinh được loại khỏi CSharpier.

```bash
dotnet csharpier format src tests/EStudy.Core.Tests
npm --prefix client run format
```

Tên file C# trùng type cấp cao nhất; mỗi file một type. Frontend dùng PascalCase cho component, camelCase cho hook/helper; alias contract có thể gom trong một module theo ngữ cảnh. Quy tắc chi tiết và các ngoại lệ được ghi trong [tài liệu kiến trúc](docs/architecture.md).
