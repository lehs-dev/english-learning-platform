# Chạy EStudy V6.2 Academic Demo

Dùng Bash và Docker Compose trên máy local. Cách chạy trên host cần thêm .NET SDK 10, Node 22 trở lên và npm. Chỉ chạy một stack tại một thời điểm. [Giới hạn RAM 16 GB](RESOURCE-LIMITS-16GB.md)

## Chạy ba container

Từ thư mục repo, tạo `.env` từ mẫu nếu chưa có. Điền `MSSQL_SA_PASSWORD` và ba mật khẩu Learner, Teacher, Admin trong `.env`. Mật khẩu SQL dài 8–128 ký tự và có ít nhất ba trong bốn nhóm gồm chữ hoa, chữ thường, số và ký tự đặc biệt. Mật khẩu ứng dụng dài 8–128 ký tự và cần đủ bốn nhóm. Có thể đổi email mẫu sang địa chỉ giả khác thuộc `@estudy.test`. Với volume SQL đã có dữ liệu, dùng mật khẩu SA đã lưu trong volume.

```bash
free -m
docker ps
test -f .env || (umask 077; cp .env.example .env)
# Mở .env và điền các mật khẩu trước khi tiếp tục
bash scripts/academic-demo.sh up
```

Lệnh này build API và Nginx tuần tự. SQL Server chạy với giới hạn 3 GiB, 2 CPU và SQL memory 2048 MB. API chờ SQL sẵn sàng rồi migrate và seed. Ba container dùng chung network namespace để API và các lệnh seed/reset kết nối qua loopback. Nginx phục vụ frontend và proxy `/api/` cùng origin. Các cổng publish chỉ bind `127.0.0.1`.

| Vai trò | Địa chỉ mặc định | Biến cổng |
|---|---|---|
| Guest | [guest.localhost:5173](http://guest.localhost:5173/) | `GUEST_PORT` |
| Learner | [learner.localhost:5174](http://learner.localhost:5174/) | `LEARNER_PORT` |
| Teacher | [teacher.localhost:5175](http://teacher.localhost:5175/) | `TEACHER_PORT` |
| Admin | [admin.localhost:5176/admin](http://admin.localhost:5176/admin) | `ADMIN_PORT` |

Mở các địa chỉ theo đúng hostname để giữ cookie và trạng thái giao diện riêng cho từng tab. Cả bốn địa chỉ dùng chung dữ liệu SQL. Sau khi chỉnh cổng hoặc thông tin tài khoản trong `.env`, chạy lại `bash scripts/academic-demo.sh up`. Seed cập nhật thông tin đăng nhập của tài khoản fixture theo ID ổn định. Khóa Data Protection và khóa bí danh bảng xếp hạng do API sinh và giữ trong volume riêng `estudy-api-data`. Dừng stack bằng `bash scripts/academic-demo.sh down` để giữ cả hai volume.

Để trình diễn **Quên mật khẩu?** trên Docker, chạy Mailpit với cùng project rồi mở [hộp thư demo](http://mailpit.localhost:5173/). Nếu đã đổi `GUEST_PORT`, dùng cổng mới trong địa chỉ này. SMTP dùng loopback chung với API và chỉ nhận email giả `@estudy.test`.

```bash
docker compose -f compose.yaml -f compose.demo.yaml -f compose.app.yaml --profile mail up -d --no-deps mailpit
```

Kiểm tra hoặc seed lại bằng Compose từ repo. Dùng reset khi chủ động muốn xóa dữ liệu của đúng DB demo `EStudyM0DemoV62`.

```bash
stack=(docker compose -f compose.yaml -f compose.demo.yaml -f compose.app.yaml)
"${stack[@]}" ps
"${stack[@]}" logs --tail 80 backend
"${stack[@]}" stop frontend backend
"${stack[@]}" run --rm --no-deps backend --seed-demo
# Đổi --seed-demo thành --reset-demo nếu chủ động muốn xóa và tạo lại DB demo.
"${stack[@]}" up -d --no-build --wait
```

### Xử lý lỗi đăng nhập SQL

Nếu SQL Server báo `Login failed for user 'sa'` hoặc `18456, State 8`, kiểm tra `MSSQL_SA_PASSWORD` trong `.env`. SQL Server dùng mật khẩu `sa` đã lưu trong volume hiện tại. Để dùng lại dữ liệu, điền mật khẩu cũ rồi chạy lại lệnh `up`. Nếu từng export biến này trong shell, dùng `unset MSSQL_SA_PASSWORD` để Compose đọc giá trị từ `.env`.

Để tiếp tục demo khi thiếu mật khẩu cũ, dừng project mặc định để giải phóng cổng rồi chạy một project Compose mới với cấu hình hiện tại. Project mới tự tạo volume và seed dữ liệu mẫu. Volume cũ vẫn giữ được để mở lại khi có mật khẩu.

```bash
bash scripts/academic-demo.sh down
COMPOSE_PROJECT_NAME=estudy-v62-academic-fresh bash scripts/academic-demo.sh up
# Sau khi trình diễn
COMPOSE_PROJECT_NAME=estudy-v62-academic-fresh bash scripts/academic-demo.sh down
```

Đặt `COMPOSE_PROJECT_NAME=estudy-v62-academic-fresh` trong `.env` nếu muốn `up` và `down` mặc định dùng project mới.

## Chạy API và Vite trên host

API cần runtime .NET và ASP.NET Core từ `10.0.16`. Kiểm bằng `dotnet --list-runtimes` trước khi build. SDK `10.0.405` đi kèm hai runtime đã vá. Compose dùng cùng bản vá cho runtime của container. [Bản phát hành .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0)

Kiểm RAM và `docker ps` trước. Nếu đã có SQL Server local phục vụ demo, dùng cổng của nó và bỏ qua lệnh `sql`. Nếu dùng container riêng của đồ án, script tạo project Compose `estudy-v62-academic`, dùng 2 CPU, container 3 GiB, SQL memory limit 2048 MB và bind cổng SQL vào loopback. Giữ nguyên volume giữa các lần chạy.

```bash
free -m
docker ps
# Với .env do bạn tạo theo mẫu, nạp biến vào shell Bash
set -a
source ./.env
set +a
bash scripts/academic-demo.sh sql

dotnet restore src/EStudy.Api/EStudy.Api.csproj --disable-parallel
dotnet build src/EStudy.Api/EStudy.Api.csproj -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nr:false
bash scripts/academic-demo.sh seed
bash scripts/academic-demo.sh api
```

Khi tạo container lần đầu, chọn mật khẩu SA mạnh và dùng lại mật khẩu đó để kết nối volume cũ. Có thể đặt `MSSQL_PORT` cho SQL local ở cổng khác. SQL Server, API và SPA chỉ cần chạy local.

Terminal thứ hai, sau khi hoàn thành build API:

```bash
cd client
npm ci --no-audit --no-fund
npm run build
npm run preview
```

Mở [EStudy](http://localhost:5173/) và [cổng quản trị](http://localhost:5173/admin). Dùng `npm run dev` thay cho preview khi sửa frontend. `/health/live` báo API đang chạy. Trang danh mục hoặc `/api/v1/catalog` kiểm kết nối SQL qua proxy.

### Khôi phục mật khẩu bằng Mailpit

Chạy API trên host và mở Mailpit cục bộ khi trình diễn luồng **Quên mật khẩu?**. Cấu hình mặc định chuyển thư tới `localhost:1025`. Mở hộp thư tại `http://localhost:8025/`. Dùng đúng origin Vite trong `Email__PublicOrigin` nếu đổi hostname hoặc cổng. Hộp thư chỉ tiếp nhận email giả của đồ án.

```bash
docker compose -f compose.yaml --profile mail up -d --no-deps mailpit
# Ví dụ khi Vite preview chạy qua cổng 5183
Email__PublicOrigin=http://localhost:5183 bash scripts/academic-demo.sh api
# Dừng Mailpit của cùng project sau khi dùng
docker compose -f compose.yaml --profile mail stop mailpit
```

### Video và audio riêng trong khóa học

Trong bản nháp, chọn **Tải video lên** hoặc **Tải audio lên** ngay tại bài học. Teacher chọn tệp, xác nhận quyền sử dụng và ghi nguồn. API tự tính SHA, giữ tệp ở `PendingScan` và dùng FFmpeg để kiểm tra giải mã. Chỉ tệp `Ready` được gắn vào bài, phát trong preview và gửi duyệt. Compose cài sẵn FFmpeg. Khi chạy API trên host, cài FFmpeg trong `PATH`. Lệnh demo mặc định bật `DevelopmentMedia__Enabled` và `DevelopmentMedia__AllowTeacherUploads`. Có thể đặt biến thứ hai thành `false` để chỉ cho phép fixture đã khai báo.

Video nhận MP4 (H.264) và WebM. Audio nhận MP3, WAV và WebM. Mỗi tệp video/audio tối đa 16 MiB. Phụ đề VTT và bản chép lời TXT là tùy chọn, mỗi tệp tối đa 64 KiB. Media đã có phụ đề hoặc bản chép lời vẫn phát cùng phần nội dung đính kèm. Tệp lỗi giải mã chuyển sang `Quarantined`.

Để chạy lại bộ smoke fixture cũ, giữ cấu hình `DevelopmentMedia__Approved__N__` cho từng tệp đã được phê duyệt trước.

| Trường | Giá trị |
| --- | --- |
| `Sha256` | Digest từ `sha256sum` của đúng tệp |
| `MimeType` | `video/webm`, `audio/webm`, `text/vtt` hoặc `text/plain` |
| `RightsKind` | `EStudyOwned` hoặc `SyntheticFixture` |
| `LanguageCode` | `en` |
| `Evidence` và `Attribution` | Mô tả quyền và nguồn của tệp |

Media có sẵn của module tự học được phục vụ từ tài nguyên Vite.

### Học liệu tự học

Đăng nhập cổng Admin bằng tài khoản demo và mở **Học liệu tự học**. Chọn phân hệ, mở một bài hiện có hoặc bấm **Thêm học liệu**. Lưu bản nháp, sau đó chọn **Công bố bản nháp** để học viên thấy nội dung trong phân hệ tương ứng. **Lưu trữ** ẩn học liệu khỏi danh mục. Admin có thể mở lại học liệu đã lưu trữ để công bố lại. Trình soạn video chọn từ các tệp nội bộ có sẵn và cho sửa lời thoại từng đoạn.

Compose tự áp dụng migration khi API khởi động. Khi chạy trên host, dùng lệnh `bash scripts/academic-demo.sh seed` trước khi chạy API đã build để thêm bảng học liệu vào DB demo hiện có. Các bản nháp, bản công bố và nhật ký của Admin được lưu trong SQL Server.

Sau khi nạp biến tài khoản demo, chạy `python3 tests/academic_demo_study_materials.py` để đối chiếu quyền, danh mục các phân hệ, bản nháp, công bố, phiên học theo phiên bản và lịch ôn từ vựng. Smoke tạo tài khoản Learner giả riêng và lưu trữ các học liệu thử sau khi chạy.

Nếu chạy từ Windows hoặc dùng setup khác, API nhận `ConnectionStrings__StudyDb` theo mẫu `Server=tcp:127.0.0.1,1433;Database=EStudyM0DemoV62;User Id=sa;Password=<mật khẩu SQL local>;Encrypt=True;TrustServerCertificate=True`. Chạy với `ASPNETCORE_ENVIRONMENT=Development` và launch profile `http`. Có thể đặt `DataProtection__KeysPath` đến một thư mục riêng tuyệt đối. Trên Linux thư mục phải có quyền `0700`, giữ cùng thư mục qua restart để dùng lại cookie.

## Seed lại và reset

Dừng API trước khi chạy seed hoặc reset. `seed` áp dụng migration còn thiếu và bổ sung các bản ghi fixture khi chưa có. Dùng `reset` để xóa và tạo lại đúng DB `EStudyM0DemoV62` trên SQL loopback, sau đó seed từ đầu. Hai lệnh tương ứng `--seed-demo` và `--reset-demo` của API.

Kho từ Oxford được đóng gói cùng bản build API. Sau khi pull, chạy lại `bash scripts/academic-demo.sh up` nếu dùng Compose. Nếu chạy API trên host, build lại API rồi chạy `seed` trước khi mở phiên mới. Seed bổ sung kho từ vào SQL Server và giữ tiến độ đã lưu. File Excel gốc không cần cho các bước này.

Tại mốc Hotfix DOT1, `seed` trên DB demo hiện có công bố bản mới của hai khóa mẫu khi nhận đúng fixture đang hoạt động. Ghi danh và kết quả đã có tiếp tục trỏ tới phiên bản cũ. [Báo cáo DOT1](../implementation/ESTUDY-MANUAL-QA-ROUND1.md)

```bash
bash scripts/academic-demo.sh seed    # giữ dữ liệu hiện có
bash scripts/academic-demo.sh reset   # chủ động đưa DB demo về fixture gốc
bash scripts/academic-demo.sh api
```

Reset xóa các tài khoản vừa đăng ký và kết quả trình diễn. Nếu phiên cũ báo hết hiệu lực sau reset, tải lại rồi đăng nhập. Khi dừng stack, dùng Ctrl+C cho API/Vite và `docker compose -p estudy-v62-academic -f compose.yaml -f compose.demo.yaml stop sqlserver` nếu container thuộc phiên demo.

## Tài khoản giả

Email mặc định lấy từ `.env.example`, mật khẩu lấy theo vai trò từ `.env`. Bài học thử mở trực tiếp trên landing.

| Email mặc định | Biến mật khẩu | Luồng |
|---|---|---|
| `student@estudy.test` | `AcademicDemo__LearnerPassword` | Minh Anh, có lịch sử, lượt ghi danh và từ đến hạn |
| `ha@estudy.test` | `AcademicDemo__LearnerPassword` | Ngọc Hà, có kết quả tự học và hồ sơ ứng tuyển |
| `demo@estudy.test` | `AcademicDemo__LearnerPassword` | Tài khoản Learner mẫu có thể đăng nhập bằng email |
| `teacher@estudy.test` | `AcademicDemo__TeacherPassword` | Ms. Linh, có khóa đã công bố, khóa chờ duyệt và học viên |
| `admin@estudy.test` | `AcademicDemo__AdminPassword` | Quản trị tại `/admin` |

## Kịch bản chấm

Các bước dưới đây mô tả hành vi cần xác minh trước buổi chấm. [Yêu cầu nghiệp vụ hiện hành](../PRODUCT.md)

1. Guest mở Landing và học thử trong trình duyệt. Mở **Xem danh mục**, xem giáo trình một khóa Teacher đã công bố, rồi dùng **Đăng nhập để ghi danh**. Đăng ký bằng email giả đúng định dạng và đăng nhập. Dùng địa chỉ `@estudy.test` nếu cần trình diễn khôi phục qua Mailpit.
2. Learner mở **Gõ câu → Lộ trình A2 → Bài 1 → Dịch sang Anh**. Thử nộp một câu khớp đáp án khi bỏ dấu chấm cuối. Với câu khác, dùng bóng đèn để mở rồi đóng đáp án và nộp câu đúng. Giao diện báo đúng và ghi 0 điểm cho câu đã xem đáp án. Tải lại để xem lịch sử. Lần hoàn thành đầu nhận XP, lượt ôn lại giữ nguyên XP.
3. Mở **Ngữ pháp → Động từ to be** và làm một lượt trắc nghiệm hoặc điền từ. Tra `hello` qua Cú EStudy, lưu từ, mở **Từ vựng của tôi → Ôn từ đến hạn**. Chọn **Quên** để kiểm thời hạn mới sau 10 phút.
4. Chọn giáo trình **Tiếng Anh hằng ngày** ở **Lộ trình**, mở một bài thuộc khóa đã ghi danh. Chọn **Tiếng Anh trong lớp học**, mở nhóm **Trong lớp học**, học hết hai thẻ rồi quay lại xem trạng thái **Đã học**. Kiểm tra **Phát âm → /iː/**, một bài **Đọc & Dịch** và **Video → English greetings**, bật phụ đề và phát một đoạn.
5. Teacher tạo bản nháp rồi thêm bài học. Mở bài để tải video hoặc audio và chọn **Tạo bài tập**. Chọn từng câu từ ngân hàng hoặc chọn tự động theo số lượng và dải trình độ A1–C1. Mỗi câu có bốn lựa chọn và một đáp án đúng. Gửi khóa đi duyệt.
6. Admin mở **Kiểm duyệt khóa** và xem bài giảng, media, câu hỏi và đáp án trong hồ sơ. Với khóa QA, bấm **Yêu cầu sửa**, nhập góp ý và chọn **Gửi yêu cầu sửa**. Teacher mở lại khóa để đọc góp ý rồi chỉnh sửa và gửi duyệt lại. Sau khi Admin duyệt và xuất bản, Learner tìm khóa trong **Học cùng giáo viên**, ghi danh và vào bài học.
7. Learner xem tổng bài học, trắc nghiệm, video và audio của khóa và số lượng nội dung của từng bài. Sau khi ghi danh, nộp trắc nghiệm trong bài, xem điểm và đáp án, rồi làm lại. Có thể hoàn thành bài ngay cả khi được 0 điểm. Tải lại trang và đối chiếu kết quả đã lưu trong SQL.

Để trình diễn lời giải, vào **Học cùng giáo viên**, tìm khóa **Ôn động từ to be** của Ms. Linh và mở bài **Dùng am, is, are**. Chọn sai một câu trong bộ năm câu, nộp và xem **Giải thích đáp án** ở kết quả. Tải lại để đọc lời giải của lượt đã lưu. Trong ngân hàng Teacher, trường **Giải thích đáp án (tùy chọn)** lưu vào câu hỏi. Nếu câu hỏi đã có trong một bộ Quiz nháp, dùng **Cập nhật từ ngân hàng** để lấy nội dung sửa mới vào bản nháp.

Seed cập nhật năm khóa Teacher mẫu còn dùng bài dịch chấm điểm. Khóa mẫu đã gửi duyệt được mở vòng duyệt mới cho nội dung cập nhật, cùng lịch sử các quyết định trước đó. Đối chiếu cục bộ trên SQL Server cho thấy 17 khóa mẫu với 53 bài, mỗi bài có một bộ trắc nghiệm. Kiểm thử trình duyệt đã gửi góp ý cho khóa QA, tải lại để xem trạng thái **Yêu cầu sửa** và đối chiếu góp ý với dữ liệu Teacher cùng nhật ký SQL.

Cụm seed diễn tập bổ sung **Hỏi giờ và hẹn gặp bằng tiếng Anh**, **Báo hành lý thất lạc tại sân bay** và **Cập nhật tiến độ dự án bằng tiếng Anh** đã công bố. Admin có **Góp ý lịch sự trong nhóm** ở hàng chờ. Ms. Linh có **Thảo luận cách giảm rác nhựa** ở trạng thái **Yêu cầu sửa** kèm góp ý. Minh Anh đã ghi danh hai khóa đầu, Ngọc Hà đã ghi danh khóa tiến độ dự án. Sáu học liệu tự học mới nằm trong Gõ câu, Ngữ pháp, Đọc & dịch. Cụm seed dùng ID ổn định và giữ các phiên bản đã có qua các lần khởi động API. [Bằng chứng chạy lại seed](../implementation/ESTUDY-DEMO-REHEARSAL-20261212.md#kiểm-tra-seed-sql-server-và-độ-ổn-định-demo)

### Trình diễn vai trò Teacher và Admin

- **Teacher soạn khóa.** Đăng nhập Ms. Linh và mở **Khóa học → Bước đầu giao tiếp tiếng Anh**. Bản v3 đang công bố có bốn bài, mỗi bài có trắc nghiệm. Bản v1 và v2 xuất hiện trong lịch sử phiên bản để tra cứu các lượt học cũ. Mở **Nói chuyện hằng ngày** để thử soạn và xem trước từ bản nháp.
- **Learner làm bài tập trong khóa.** Mở khóa đã công bố qua **Học cùng giáo viên**, xem số bài học, video, audio và trắc nghiệm, sau đó ghi danh và mở bài để làm Quiz. Teacher xem lượt nộp và điểm trong **Báo cáo**. Cơ sở dữ liệu giữ các bản ghi giao bài cũ để bảo toàn lịch sử.
- **Admin duyệt khóa của Teacher.** Mở **Kiểm duyệt khóa** và tìm hồ sơ **Tiếng Anh tại quán cà phê** của Ms. Linh nếu hồ sơ còn trong hàng chờ. Xem bài giảng, media và đáp án. Nếu yêu cầu sửa, Teacher nhận góp ý và gửi lại. Sau khi duyệt, Admin thực hiện bước **Xuất bản** riêng.
- **Admin quản lý học liệu tự học.** Từ **Học liệu tự học**, Admin soạn và công bố nội dung vào các mục Gõ câu, Ngữ pháp, Phát âm và các phân hệ tự học khác. Learner mở bài đã công bố từ mục tương ứng trên sidebar.

## Phạm vi demo

- V3 tiếp tục xử lý Identity, cookie/CSRF, ghi danh, phiên thuộc khóa, tiến độ và kiểm duyệt phiên bản. Phiên tự học có snapshot riêng trong SQL và ghi vào cùng ledger XP với V3. Kho từ V6.2 và V3 dùng chung ID SQL của từng mục từ và cùng lịch SRS P-05/v1. Học liệu cố định và đáp án tham chiếu build từ catalog V6.2.
- Xác nhận email đăng ký được mô phỏng. Mailpit phục vụ luồng khôi phục cho tài khoản giả `@estudy.test`. Admin demo dùng tài khoản seed và quyền server trong cấu hình Development đã xác minh. Learner có hồ sơ ứng tuyển được duyệt có thể đặt mật khẩu Teacher từ hồ sơ Learner rồi đăng nhập bằng tên riêng tại cổng Teacher. Các endpoint governance/MFA gốc vẫn phục vụ thiết lập V3 riêng. Trắc nghiệm, thảo luận và báo cáo gắn với bài học. Gửi email thật và live classes chưa triển khai. [Yêu cầu nghiệp vụ hiện hành](../PRODUCT.md)
- IPA và shadowing dùng ghi âm tại trình duyệt để học viên tự nghe lại. Các mục tự xác nhận và đánh giá nhớ từ có điểm rỗng. Khi thiếu giọng tiếng Anh trên thiết bị, app dùng tệp mẫu hoặc giọng tổng hợp Anh–Anh và Anh–Mỹ từ API cục bộ. Docker đã cài `espeak-ng`. Khi chạy API trên host, cài `espeak-ng` và đặt lệnh trong PATH. Ba MP4 và sáu phụ đề VTT dùng clip tổng hợp do nhóm EStudy tạo. [eSpeak NG](https://manpages.debian.org/trixie/espeak-ng/espeak-ng.1.en.html) [Nguồn học liệu](../estudy-demo-v6.2/docs/AGENT-INTEGRATION-V6.2.md)
- Theme, hướng dẫn, nháp onboarding và nháp câu chưa gửi là trạng thái giao diện. Danh sách URL video cá nhân được đánh dấu cục bộ. Core data lưu qua API, và lỗi API được hiển thị trên màn hình.
- Kết quả chạy và phạm vi đã kiểm chứng được ghi trong checkpoint. [Tiến độ tích hợp](IMPLEMENTATION-STATUS.md)

## Kiểm tra nhanh

Sau khi app sẵn sàng, nạp `.env` đã tạo theo mẫu vào Bash. `academic_demo_readiness.py` kiểm tra tuần tự các API đọc của Guest, Learner, Teacher và Admin. Dùng `academic_demo_smoke.py` trên DB demo khi cần kịch bản tạo dữ liệu kiểm thử. Chế độ `--verify` của script thứ hai đọc lại snapshot sau restart API.

```bash
set -a
source ./.env
set +a
python3 tests/academic_demo_readiness.py --base "http://127.0.0.1:${GUEST_PORT:-5173}"

# Kịch bản có ghi dữ liệu kiểm thử
python3 tests/academic_demo_smoke.py --base "http://127.0.0.1:${GUEST_PORT:-5173}" --snapshot /tmp/estudy-v62-state.json
# Sau khi dừng và khởi động lại API
python3 tests/academic_demo_smoke.py --base "http://127.0.0.1:${GUEST_PORT:-5173}" --snapshot /tmp/estudy-v62-state.json --verify
```

Các workflow browser V3 cũ đã chuyển sang chạy tay vì chúng dùng route và UI trước tích hợp. Workflow Academic Demo build API và client rồi chạy unit reference tuần tự. Kết quả SQL và browser local được ghi riêng trong checkpoint.
