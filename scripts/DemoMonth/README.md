# Dữ liệu trình diễn EStudy trong 28 ngày

Bộ này chạy với PlatformV2 trên SQL Server Developer cục bộ. Lịch sử kết thúc vào ngày chạy theo giờ Việt Nam. Tên, quan hệ, lớp và hội thoại đều là dữ liệu giả lập. Các địa chỉ `example.test` đã được xác nhận trong database demo.

## Mở lại khi đã có dữ liệu

Từ thư mục gốc, sau khi SQL Server sẵn sàng, chạy hai lệnh sau. Không cần nhập lại Excel.

```sh
docker compose up -d sqlserver
node --env-file=.env scripts/DemoMonth/run.mjs start
```

Mở [EStudy trên localhost](https://localhost:5187). Lệnh này dùng cấu hình `dev:google` sẵn có của dự án, file `.env.google.local`, chứng chỉ HTTPS .NET, bản Release của API và các dependency trong `client`. Nếu chỉ trình diễn bằng mật khẩu, có thể chạy API và Vite riêng [theo cách HTTP v2](../../README.md#chạy-http-v2-trên-platformdbcontext) với database `EStudyMonth`, bỏ qua bước khởi tạo và cấp Admin. Lệnh `start` khởi động Mailpit trên máy. Mở [hộp thư demo](http://127.0.0.1:8025/) để xác nhận đăng ký và đặt lại mật khẩu. SMTP chạy ở cổng 1025 và thư chỉ nằm trong Mailpit. Nếu đăng ký trước lúc bật Mailpit, yêu cầu gửi lại từ màn hình xác thực. Đăng nhập bằng các tài khoản trong bảng không cần SMTP.

| Tài khoản | Dùng để trình diễn | Khóa mật khẩu trong `.env` |
| --- | --- | --- |
| `learner@example.test` | Lịch học còn bài trong ngày tạo dữ liệu, tiến độ, thẻ, lớp và hội thoại | `LocalDemo__LearnerPassword` |
| `learner02@example.test` đến `learner84@example.test` | Nhịp học, điểm, mức độ tham gia lớp và quyền xuất hiện trên bảng xếp hạng khác nhau | `LocalDemo__LearnerPassword` |
| `fresh1@example.test` đến `fresh4@example.test` | Tài khoản chưa lập kế hoạch. Chọn mới bắt đầu → A1 để thử bài đầu | `LocalDemo__LearnerPassword` |
| `teacher@example.test` và `teacher02@example.test` đến `teacher10@example.test` | Lớp, ghi danh, nội dung, tiến độ, câu hỏi chưa trả lời | `LocalDemo__TeacherPassword` |
| `admin@example.test` | Toàn quyền, hồ sơ giảng viên, duyệt lớp, phân quyền | `LocalDemo__AdminPassword` |
| `editor@example.test` | Ban học liệu | `LocalDemo__AdminPassword` |
| `reviewer@example.test` | Điều phối lớp và duyệt giảng viên | `LocalDemo__AdminPassword` |

Thử mở lớp **Tiếng Anh quanh sân trường** ở cả tài khoản học viên và giảng viên trong hai hồ sơ trình duyệt. Học viên đặt thêm câu hỏi dưới bài, giảng viên trả lời rồi học viên mở lại bài. Với Admin, có sẵn cả hồ sơ chờ duyệt, lớp đang chờ duyệt và lớp đã trả về. Những thao tác trong buổi demo sẽ được lưu thật.

## Kiểm tra trước khi demo

- Với bản sao cũ chưa có cấp nâng cao, chạy `dotnet build scripts/DemoMonth -c Release` rồi `node --env-file=.env scripts/DemoMonth/run.mjs extend` trên database demo đã chọn. Chạy lại không tạo thêm bản sao lộ trình. Lệnh bổ sung 36 bài B2–C2, tạo các lộ trình liên cấp và đổi tên bài A2 trùng tên nếu còn nguyên bản mẫu. Lệnh không thay bài A1 đã biên tập, lịch học hay XP cũ.
- Dùng tài khoản chưa lập lịch, chọn B1 → C1. Lịch mẫu gồm 12 bài B2 và 12 bài C1. Trình độ hiện tại chỉ hiện khi còn bài khả dụng dẫn đến mục tiêu cao hơn. C2 là mục tiêu cao nhất.
- Trong **Nhập Oxford**, chọn đợt nhập gần đây để xem lại thay vì tải lại tệp đã nhập. Dùng **Tải tệp Excel mẫu** để thử 5 dòng, trong đó 1 dòng cố ý thiếu nghĩa và có ghi chú.
- Trong **Học liệu**, bấm **Lưu bản nháp**, sau đó **Xuất bản**. Mở đường dẫn học viên của đúng bài trong hồ sơ trình duyệt khác. Lượt đang học giữ phiên bản trước để tránh thay đổi đáp án giữa chừng. Bắt đầu lại sẽ kết thúc lượt dở.
- Khi tạo lớp, chọn tên chủ đề trong danh sách. Nếu danh sách trống, Admin tạo chủ đề trong **Chủ đề và lịch**.

## Tạo lần đầu hoặc tạo một bộ mới

Cần .NET theo `global.json`, Node 22, Docker Compose, FFmpeg và `.env` theo [hướng dẫn gốc](../../README.md#chạy-cục-bộ). Chạy ở thư mục gốc, chờ SQL Server nhận kết nối trước khi chạy seed.

```sh
docker compose up -d sqlserver
dotnet build scripts/DemoMonth -c Release
dotnet build src/EStudy.Api -c Release
npm --prefix client ci
node --env-file=.env scripts/DemoMonth/run.mjs seed "$HOME/Desktop/Oxford-5000-A1-C1.DRAFT.xlsx"
node --env-file=.env scripts/DemoMonth/run.mjs verify
node --env-file=.env scripts/DemoMonth/run.mjs start
```

- Bỏ đối số Excel nếu không có bản Oxford. Khi có file, bộ nhập của ứng dụng duyệt hàng loạt những dòng đủ điều kiện. Các dòng còn lại ở hàng chờ. Một mẫu tối đa 80 từ mỗi cấp được xếp thành bài thẻ. File Excel và bản sao SQL giữ ngoài Git.
- Lệnh chỉ kết nối `127.0.0.1` và tên database `EStudyMonth` với tối đa 8 chữ số phía sau. Mặc định là `EStudyMonth`. Để giữ lịch sử cũ và bắt đầu lại, chạy `export ESTUDY_MONTH_DB=EStudyMonth02` trước các lệnh `seed`, `extend`, `verify`, `start` trong cùng terminal.
- Dữ liệu tồn tại trong volume Docker sau khi dừng container. Tránh xóa volume nếu cần giữ dữ liệu. Thời gian tiếp tục trôi bình thường sau khi tạo. Tạo bộ mới nếu muốn mốc kết thúc lại rơi vào hôm nay.
- Cài schema và nâng cấp dùng thủ tục hiện có của dự án. Toàn bộ dữ liệu mẫu được ghi trong một giao dịch riêng sau bước cài schema. Lệnh từ chối nạp chồng khi đã có hồ sơ, tài khoản hoặc chủ đề. Mất vài phút vì lịch học, nộp bài, chấm điểm, ôn thẻ, quyền lớp và tin nhắn đi qua dịch vụ nghiệp vụ.
- Đồng hồ mô phỏng chỉ được đăng ký trong công cụ ngoại tuyến. Mốc lên cấp tài khoản demo là 0, 250, 600, 1.000, 1.500, 2.200 và 3.000 XP. Điểm được dịch vụ của hệ thống ghi nhận. Cấp tài khoản và trình độ CEFR là hai thông tin độc lập.
- `verify` đọc số lượng và kiểm tra dữ liệu trên SQL Server, gồm XP liên quan đến lượt học, bài đã hoàn thành trong kế hoạch, mốc thời gian, lịch sử học, lớp và trao đổi. Có thể chạy lại sau khi trình diễn.

## Khôi phục nhanh từ bản sao

Nếu đã lưu bản sao SQL của `EStudyMonth`, có thể bỏ qua lệnh `seed`. Ví dụ dưới đây khôi phục thành **database mới** `EStudyMonth02` trên container SQL Server của dự án. Thay đường dẫn đầu tiên bằng đường dẫn thực tế. Không dùng `WITH REPLACE`. Bản sao có chứa học liệu và dữ liệu xác thực của tài khoản demo, cần giữ riêng trên máy.

```sh
backup="$HOME/Desktop/EStudyMonth-20261219.bak"
docker compose up -d sqlserver
docker compose exec -T sqlserver bash -c 'set -C; cat > /var/opt/mssql/data/incoming-month02.bak' < "$backup"
docker compose exec -T sqlserver bash -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -d master -b' <<'SQL'
IF DB_ID(N'EStudyMonth02') IS NOT NULL THROW 52000, 'Choose another database name', 1;
RESTORE DATABASE EStudyMonth02 FROM DISK=N'/var/opt/mssql/data/incoming-month02.bak'
  WITH CHECKSUM, MOVE 'EStudyMonth' TO '/var/opt/mssql/data/EStudyMonth02.mdf',
  MOVE 'EStudyMonth_log' TO '/var/opt/mssql/data/EStudyMonth02_log.ldf';
GO
SQL
export ESTUDY_MONTH_DB=EStudyMonth02
node --env-file=.env scripts/DemoMonth/run.mjs verify
node --env-file=.env scripts/DemoMonth/run.mjs start
```
