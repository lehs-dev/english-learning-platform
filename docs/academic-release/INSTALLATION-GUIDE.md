# Cài đặt và chạy bản demo local

Để chạy sẵn cả ba container hoặc mở phiên riêng cho bốn vai trò, dùng lệnh Docker trong runbook. Các bước bên dưới dùng khi phát triển API và frontend trên host. [Chạy ba container](../integration/ACADEMIC-DEMO-RUNBOOK.md#chạy-ba-container)

## Điều kiện

- .NET SDK 10. `global.json` lấy mốc `10.0.100`, cho phép roll forward `latestFeature` trong dòng phù hợp. Dùng Node.js 22 trở lên và npm. SQL Server 2022 Developer có thể chạy trong Docker Compose v2.
- Ví dụ dùng Bash từ thư mục repo. Kiểm RAM, `docker ps` và cổng trước khi khởi động. Duy trì khoảng 3 GB RAM khả dụng. Hoãn tải mới nếu còn dưới 2,5 GB hoặc mức sử dụng từ 85% trở lên.
- Nếu đã có một SQL Server Developer local dành riêng cho demo, dùng đích đó và bỏ qua lệnh `sql`. Dùng đúng `EStudyM0DemoV62`, host loopback. [Khóa SDK](../../global.json) · [Cấu hình client](../../client/package.json) · [Rào RAM](../integration/RESOURCE-LIMITS-16GB.md)

## Clone, restore và build

Nhánh `release/v62-academic` chứa bộ bàn giao. Sau khi PR tài liệu được tích hợp, có thể dùng nhánh `main` tương ứng.

```bash
git clone --branch release/v62-academic https://github.com/lehs-dev/EStudyV3.git
cd EStudyV3
free -m
docker ps
dotnet --version
node --version

dotnet restore src/EStudy.Api/EStudy.Api.csproj --disable-parallel
dotnet build src/EStudy.Api/EStudy.Api.csproj -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nr:false
npm --prefix client ci --no-audit --no-fund
npm --prefix client run build
```

Chạy từng lệnh xong mới chuyển bước. Xem log của lệnh bị lỗi trước khi tiếp tục. `dotnet tool restore` chỉ cần khi muốn dùng công cụ EF từ manifest. Script seed đã áp migration. [Manifest tool](../../.config/dotnet-tools.json) · [Script demo](../../scripts/academic-demo.sh)

## Khởi động SQL, seed và mở API

Tạo `.env` từ `.env.example` và điền mật khẩu SQL cùng mật khẩu của từng vai trò. Dùng cùng mật khẩu SA với volume đã khởi tạo. `MSSQL_PORT` mặc định là `1433`. Nạp biến từ file do bạn tạo theo mẫu vào Bash trước khi chạy.

```bash
set -a
source ./.env
set +a
bash scripts/academic-demo.sh sql
bash scripts/academic-demo.sh seed
bash scripts/academic-demo.sh api
```

`sql` chạy service `sqlserver` trong project `estudy-v62-academic` và chờ `SELECT 1` thành công. Nó bind SQL vào `127.0.0.1`, giới hạn container 3 GiB và SQL process 2048 MB. `seed` áp migration còn thiếu, bổ sung fixture theo ID ổn định và thoát. `api` chạy bản Release đã build với profile `http`. Mailpit chỉ liên quan luồng email V3 riêng. [Compose](../../compose.yaml) · [Override demo](../../compose.demo.yaml) · [Launch profile](../../src/EStudy.Api/Properties/launchSettings.json)

Nếu dùng shell hoặc thiết lập khác, đặt môi trường `Development` và cấu hình `ConnectionStrings__StudyDb` theo mẫu bên dưới. Điền mật khẩu SQL qua cơ chế cấu hình local. Giữ thư mục Data Protection dùng chung qua các lượt restart API nếu cần giữ cookie. `DataProtection__KeysPath` phải là đường dẫn tuyệt đối và thư mục Linux có quyền `0700`.

```text
Server=tcp:127.0.0.1,1433;Database=EStudyM0DemoV62;User Id=sa;Password=<mật khẩu SQL local>;Encrypt=True;TrustServerCertificate=True
```

Với API chạy tay, `dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http` khởi động web. Thêm `-- --seed-demo` để seed rồi thoát hoặc `-- --reset-demo` khi chủ động làm mới DB demo. [Cấu hình hạ tầng](../../src/EStudy.Infrastructure/DependencyInjection.cs) · [Kiểm tra đích demo](../../src/EStudy.Infrastructure/AcademicDemo/AcademicBootstrap.cs)

## Mở frontend

Trong terminal thứ hai tại root, chạy một Vite.

```bash
npm --prefix client run preview
```

| Địa chỉ | Công dụng |
| --- | --- |
| `http://localhost:5173/` | Guest, Learner và Teacher |
| `http://localhost:5173/admin` | Cổng Admin |
| `http://localhost:5173/health/live` | Kiểm API qua proxy. Mở danh mục hoặc `/api/v1/catalog` qua cùng origin để kiểm dữ liệu SQL |
| `http://localhost:5080/health/live` | Kiểm API trực tiếp. Vite chuyển `/api` và `/health` tới `127.0.0.1:5080` |

Vite dùng `strictPort`. Dùng `npm --prefix client run dev` thay preview khi cần sửa frontend. Khi diễn tập, dùng thứ tự và tài khoản trong kịch bản bảo vệ. [Proxy Vite](../../client/vite.config.ts) · [Kịch bản](DEMO-SCRIPT.md)

## Tài khoản fixture

Các email mặc định bên dưới và mật khẩu từng vai trò lấy từ `.env`. Guest mở trang chủ trực tiếp. [Biến thông tin đăng nhập](../integration/ACADEMIC-DEMO-RUNBOOK.md#tài-khoản-giả)

| Email | Vai trò và dữ liệu |
| --- | --- |
| `student@estudy.test` | Learner Minh Anh, có khóa ghi danh, lịch sử, bài giao và từ đến hạn |
| `ha@estudy.test` | Learner Ngọc Hà, có kết quả và hồ sơ ứng tuyển |
| `demo@estudy.test` | Learner của nút trải nghiệm, có tiến độ nhóm từ seed |
| `teacher@estudy.test` | Teacher Ms. Linh, có khóa công bố, khóa chờ duyệt và roster |
| `admin@estudy.test` | Admin, đăng nhập tại `/admin` |

## Seed lại, reset và dừng

1. Dừng API bằng Ctrl+C, giữ SQL demo sẵn sàng. Dùng `seed` để bổ sung fixture còn thiếu. Khi muốn xóa dữ liệu buổi diễn tập, xác minh server SQL loopback và DB `EStudyM0DemoV62`, rồi chọn `reset`. Reset xóa tài khoản tự đăng ký, khóa và kết quả tạo trong buổi chạy.
2. Chạy lại `api`. Tải lại frontend và đăng nhập seed nếu cookie cũ hết hiệu lực. Chỉ đăng ký lại tài khoản đã mất khi cần demo luồng đăng ký.
3. Khi kết thúc, dừng Vite và API bằng Ctrl+C. Nếu đã mở SQL bằng script và container thuộc dự án demo, dừng đúng service. Volume được giữ cho lần chạy sau.

```bash
bash scripts/academic-demo.sh seed
# Hoặc, khi chủ động xóa dữ liệu của DB demo local
bash scripts/academic-demo.sh reset
bash scripts/academic-demo.sh api
```

```bash
docker compose -p estudy-v62-academic -f compose.yaml -f compose.demo.yaml stop sqlserver
unset MSSQL_SA_PASSWORD
```

## Xử lý lỗi thường gặp

| Hiện tượng | Kiểm tra và xử lý |
| --- | --- |
| Script báo thiếu RAM | Dừng workload của phiên demo, đợi RAM khả dụng rồi chạy lại theo lượt |
| SQL chưa sẵn sàng hoặc từ chối đăng nhập | Kiểm đúng cổng, host, project Compose và mật khẩu SA của volume. Xem `docker compose -p estudy-v62-academic -f compose.yaml -f compose.demo.yaml logs sqlserver` |
| Vite báo cổng 5173 đang bận hoặc API không mở được 5080 | Kiểm tra tiến trình đang dùng cổng. Dừng phiên trùng do mình mở. Proxy hiện trỏ cố định tới API cổng 5080 |
| Trang trắng, lỗi tải hồ sơ hoặc danh mục | Kiểm `/health/live` và `/api/v1/catalog` qua Vite, API đang dùng `Development` và đúng DB đã seed. Dùng **Thử lại** khi dịch vụ đã sẵn sàng |
| `404` ở API `demo-*` | Kiểm tên database và host trong chuỗi kết nối. Endpoints Academic chỉ được đăng ký khi đạt kiểm tra đích demo |
| `400 Invalid CSRF token` hoặc cookie cũ sau reset | Mở lại app từ `localhost:5173`, tải lại và đăng nhập. UI lấy CSRF token mới trước mỗi POST |
| Đăng nhập từ chối hoặc `429` | Kiểm cổng `/admin` và email phù hợp. Chờ hết cửa sổ rate limit khi gửi nhiều yêu cầu, hoặc hết thời gian khóa nếu nhập sai mật khẩu nhiều lần |
| TTS im lặng hoặc ghi âm bị từ chối | Chọn giọng hệ điều hành có hỗ trợ, kiểm quyền micro trên `localhost`. Có thể tiếp tục bằng clip nội bộ và bài có đáp án |

Các lệnh trên được đối chiếu với source và runbook. Bằng chứng thực thi ứng dụng của các lượt tích hợp nằm trong báo cáo kiểm thử. [Runbook](../integration/ACADEMIC-DEMO-RUNBOOK.md) · [Báo cáo kiểm thử](TEST-REPORT.md)
