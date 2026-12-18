# EStudy · Demo vòng đời tự học

Chạy bằng **PlatformV2, SQL Server và giao diện Vite**. Giao diện mock chỉ dùng để thử phần V2. Hai hợp đồng HTTP dùng chung phiên và dữ liệu. Có thể dùng ngay kịch bản tự động bên dưới mà không cần đặt mật khẩu demo, bật Google hoặc cấu hình email ngoài.

## Diễn tập trên database tạm

Cần Docker, .NET theo global.json, Node.js, FFmpeg và Chromium. Từ thư mục gốc chạy các lệnh sau.

```sh
dotnet build EStudy.slnx -c Release
npm --prefix client ci
client/node_modules/.bin/playwright install chromium
ESTUDY_SHOTS=1 python3 -B tests/sql/check_schema.py --upgrade --platform --http
```

Kịch bản tự cấp tài khoản, nhận mail qua SMTP loopback, mở Chromium, gọi API và đối chiếu SQL. Vite dùng cổng 5198. Sau khi xong, máy chủ và container tạm dừng. Ảnh nằm trong thư mục tạm của máy chạy.

| Ảnh | Cần thấy |
|---|---|
| `/tmp/estudy-real-95xp.png` | Tổng kết tài khoản đầu |
| `/tmp/estudy-knowledge-1280.png` | Lịch chính đủ 30 phút, xem trước ngày mai |
| `/tmp/estudy-routines-390.png` | Bài ôn cho lỗi ngôi thứ ba số ít, nút bỏ qua |
| `/tmp/estudy-history-390.png` | Sau khi bỏ qua vẫn mở được bài liên quan từ lịch sử |

Bộ ảnh kiến thức và gợi ý có các chiều rộng 390, 1280, 1892. Ảnh chụp toàn trang có thể cao hơn khung nhìn.

## Trình diễn bằng tay

1. Tạo **database demo riêng** và chạy API, SMTP thử nghiệm, Vite theo [README](../README.md#chạy-http-v2-trên-platformdbcontext). Tắt `VITE_API_VERSION=1` nếu đã dùng bản cũ.
2. Trong terminal riêng đặt `PlatformAdmin__Email` và `PlatformAdmin__Password` của Admin demo. Chạy `node client/scripts/daily-routines.mjs` rồi bỏ hai biến khỏi môi trường. Mặc định script chỉ nhận địa chỉ HTTP loopback tại `http://127.0.0.1:5173`. Đổi `ESTUDY_LOCAL_ORIGIN` nếu dùng cổng khác. Script phát hành **4 bài A1, 1 chủ đề, 1 quy tắc, 2 lộ trình** thông qua các quyền Studio và quản trị. Mỗi yêu cầu có giao dịch riêng. Nếu chủ đề đã tồn tại, script dừng để tránh bản sao. Kiểm tra Studio nếu lần trước bị ngắt.
3. Dùng một Learner mới đã xác nhận email. Chọn **Học tự do, lập lịch sau** để xem kho bài. Vào Cài đặt → Trình độ & mục tiêu → **Bắt đầu từ đầu** → A1 → 30 phút. Chỉ bài đầu được xếp lịch. Các bài còn lại ở lộ trình chủ đề và dùng được cho ôn tập.
4. Từ **Trang chủ**, ở bài *Buổi sáng của Mai*, bấm **Tự kiểm tra**. Gõ `She go to work by bus.`, chọn **Nộp câu** rồi **Hoàn thành**. Hệ thống chỉ công bố lời giải khi kết thúc bài kiểm tra. Lỗi khớp mẫu đã biên tập. Lỗi chính tả khác như `buus` không đủ căn cứ quy lỗi ngữ pháp.
5. Mở **Kiến thức của tôi**. Lịch chính chiếm 10 phút, còn 20 phút cho ôn thêm. Thử **Để hôm khác** rồi mở **Xem căn cứ và luyện thêm**. Chọn *Chọn đúng dạng động từ* để làm trắc nghiệm, sau đó *Kể về một ngày của bạn* để dịch. Hai bài luyện tùy chọn này không cộng XP. Có thể mở từ kho bài nếu muốn học chính thức.
6. Vào **Lịch học** và xác nhận kết thúc. Tổng kết chỉ hiện kết quả kiểm tra của chặng gần nhất. Nếu còn thiếu mẫu, làm thêm bài kiểm tra ở ngữ cảnh khác hoặc ôn duy trì. Trình độ CEFR chỉ đổi khi người học chọn.

### Thêm học liệu cho các màn tự học

Dùng trên database demo riêng có Admin mặc định `admin` và từ điển trống. Từ thư mục gốc, đặt `SQL_CONTAINER`, `DEMO_DB`, `SQLCMDPASSWORD` của SQL Server demo và hai biến Admin ở bước 2. Chạy một lần sau khi API và Vite đã sẵn sàng.

```sh
node client/scripts/demo-reference.mjs | docker exec -i -e SQLCMDPASSWORD "$SQL_CONTAINER" /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -d "$DEMO_DB" -b -f 65001
node client/scripts/daily-routines.mjs --library
unset PlatformAdmin__Password SQLCMDPASSWORD
```

- SQL thêm từ điển mẫu, họ từ *write*, dạng bất quy tắc, tiền tố, hậu tố và hai âm /ɪ/, /iː/ ở mỗi bảng IPA. Có bản thu từ mẫu giọng Mỹ. Bảng Anh–Anh chỉ có hướng dẫn chữ.
- Lệnh `--library` dùng Studio qua API để tạo chủ đề *Một ngày ở trường* và 7 bài A1. Có gõ từ, cụm, câu và nghe chép, thẻ *ship/sheep*, ngữ pháp *is/are*, phân biệt âm, thư, báo song ngữ và video *Chào bạn mới* kèm câu hỏi. Video EStudy dùng ba đoạn âm thanh có sẵn của dự án.
- Kiểm tra Studio nếu quá trình bị ngắt. Lệnh này độc lập với 4 bài và 2 lộ trình ở bước 2. Các lệnh chuẩn bị học liệu không tạo lượt học hoặc cấp XP. File Excel được Admin nhập riêng theo hướng dẫn bên dưới.

### Đối chiếu điểm

| Tình huống độc lập, tài khoản mới | XP |
|---|---|
| Chưa điểm danh, vừa hoàn thành bài đầu có lỗi | 20 |
| Điểm danh và học xong mọi việc trong ngày, bài đầu có lỗi | 15 + 20 + 50 = 85 |
| Điểm danh, ngày có một bài, hoàn thành đúng hoàn hảo ngay lần đầu | 15 + 20 + 10 + 50 = **95, cấp 1** |
| Ôn thẻ đến hạn rồi Admin đảo khoản 2 XP | +2 và −2, trở lại tổng trước đó |
| Luyện bổ trợ, làm lại câu sai, học trong lớp hoặc bỏ qua gợi ý | 0 XP tự học thêm |

Đừng dùng cùng một tài khoản đã nhận thưởng bài để trình diễn lại lần đầu. Gửi lại biên nhận hoặc hoàn thành lại cùng bài không nhân đôi điểm.

## Kiểm tra theo vai trò

- **Learner** mở cùng bài từ kho và lịch, thử tiếp tục lượt cũ hoặc bắt đầu lại. Mỗi bộ từ có lịch độc lập, kể cả khi lưu cùng mục từ. Tra từ và nghe IPA không tạo điểm thành thạo.
- **Teacher** mở lại danh sách đã loại sau tải trang, khôi phục ghi danh. Giảng viên đã duyệt chọn chuyển không gian ở Cài đặt. Phiên cũ và quyền thiết bị cũ hết hiệu lực. Người đã chủ động chuyển được giữ trong danh sách học và xếp hạng theo tùy chọn. Lớp do họ dạy vẫn mở cho người khác. Chủ lớp không tự ghi danh.
- **Admin** xem hồ sơ lớp trước duyệt, tìm nháp, biên tập mục tiêu cho từng phần bài và chế độ. Khi lưu lại nội dung nháp phải gắn lại các mục tiêu trước khi phát hành. Lời mời Admin yêu cầu quyền quản lý tài khoản, nhóm và các quyền được cấp. Link dùng một lần, hết hạn sau 30 phút. Không thể chuyển giữa Admin và hai vai trò kia.
- **Bài bị gỡ** được thay bằng bài khả dụng cùng module, cấp và chủ đề, có thể ngoài lộ trình. Nếu hết lựa chọn thì miễn và loại khỏi mẫu số. Lịch không còn bài bắt buộc vẫn có thể kết thúc.

## Dữ liệu và giới hạn

- **Nâng cấp** áp dụng riêng cho database HTTP PlatformV2 có `app.CommandReceipts`. Sao lưu, dừng ứng dụng, chạy [báo cáo tiền kiểm chỉ đọc](platform-preflight.sql) trên bản sao. Kiểm tra thẻ có chủ bị khóa, nhiều nghĩa trùng một từ trong cùng bộ và nhiệm vụ đã mất bài từ trước. Tạm dừng nâng cấp nếu gặp các ca này để xử lý dữ liệu trước. Chạy `dotnet run --project src/EStudy.Api --launch-profile http -- --upgrade-platform` rồi so lại báo cáo. Script đánh số có checksum và cùng giao dịch. Nếu cần quay lui, phục hồi bản sao trước khi mở ghi trở lại. Không tự gộp hai lịch ôn đã tách.
- **Nội dung** mới có chủ đề mẫu. Bài chưa gắn mục tiêu vẫn học và tính điểm theo quy tắc cũ. Hồ sơ chỉ dùng dữ liệu đủ điều kiện kể từ khi được gắn mục tiêu. Tự đánh giá thẻ có nghĩa duy nhất là một tín hiệu riêng. Với từ nhiều nghĩa, theo dõi lịch từng thẻ, không suy ra kết quả của từng nghĩa.
- **Mức độ** theo từng kỹ năng. Thành thạo cần ba lần đúng độc lập liên tiếp trên ít nhất hai ngày và hai bài. Khoảng ôn thử nghiệm là 1, 3, 7, 14 ngày. Tối đa ba gợi ý mỗi ngày dựa trên phần thời lượng ngoài lịch chính. Đây là thời lượng ước tính của bài. Lịch ngày mai có thể đổi theo kết quả mới.
- **Đánh giá** dùng bài Test đã xuất bản và phiên bản được ghim trong từng lượt. Mỗi câu lấy kết quả mới nhất của chặng. Cần kiểm tra hết mục tiêu, tối thiểu ba câu chấm được trong hai bài để đưa ra tổng hợp. Chưa có đề tổng hợp trộn câu từ nhiều bài hoặc tự động nối nhiều chặng.
- **Phạm vi kiểm thử** dùng Chromium, SMTP cục bộ, một tiến trình API và SQL Server tạm. Google tắt, không yêu cầu khóa API ngoài. Không có kiểm chứng trên điện thoại vật lý, dữ liệu sản xuất hoặc nhiều máy chủ.

## Nhập Excel từ màn hình quản trị

Sau khi nâng cấp SQL đến 015, vào **Nhập Oxford**, chọn đúng bộ và tệp XLSX. Trang tính thứ nhất có các cột A–I theo [hợp đồng](../contracts/EStudy.Api.v2.md). Lưu đường dẫn `#/imports/<mã đợt>` hoặc mở lại bằng mã đợt nhập. Tải lại trang vẫn giữ đúng đợt đang duyệt. M27 giữ dữ liệu nguồn, chuẩn hóa từ loại để ghép từ điển, không tự duyệt. Đợt cũ không có nghĩa và ví dụ nguồn cần nhập lại nếu muốn xem các cột này.

### Duyệt hàng loạt

1. Tạo chủ đề ở **Chủ đề và lịch** nếu chưa có. Mở đợt nhập, lọc theo từ khóa hoặc cấp độ rồi chọn **Sẵn sàng**. Để trống cả hai bộ lọc nếu muốn xét toàn bộ đợt. Số dòng trên nút bao gồm tất cả các trang.
2. Chọn chủ đề dùng chung cho nhóm này. Bấm **Duyệt hàng loạt**, kiểm tra số dòng, số từ mới và chủ đề rồi bấm **Xác nhận duyệt và xuất bản**. Hủy ở bước này không ghi dữ liệu. Chỉ xác nhận nếu đã kiểm tra chất lượng nội dung. Dữ liệu đủ trường vẫn có thể sai nghĩa.
3. Hệ thống công khai các mục từ mới, giữ nguyên các mục đã ghép hợp lệ và duyệt liên kết chủ đề trong cùng một giao dịch. Dòng đã duyệt hoặc từ chối không bị ghi đè. Lộ trình và bài học vẫn cần biên soạn, phát hành riêng. Nhật ký có hành động `vocabulary.approve_batch`.
4. **Cần xử lý** giữ các dòng thiếu IPA Mỹ, nghĩa tiếng Việt, ví dụ tiếng Anh hoặc bản dịch, có ghi chú biên tập, vượt độ dài, trùng cặp từ và từ loại hoặc cần đối chiếu từ điển. Mỗi dòng có thể có nhiều lý do nhưng chỉ được đếm một lần. Các dòng này vẫn chờ Admin duyệt riêng.

### Duyệt từng mục và đưa vào lộ trình

1. Tạo chủ đề ở **Chủ đề và lịch**. Mở lại đợt nhập, lọc theo từ, cấp và trạng thái. V3 `reviewVocabularySource` cho phép người biên tập xem IPA Mỹ, nghĩa, ví dụ, bản dịch và ghi chú.
2. Kiểm tra nội dung. Nếu chưa có từ, người có cả quyền biên tập và xuất bản bấm **Xuất bản mục từ vào từ điển** (V3 `publishVocabularyEntry`). Thao tác này công khai nghĩa và ví dụ nhưng chưa duyệt dòng vào lộ trình. Nếu thiếu nghĩa, ghép mã từ phù hợp đã có hoặc từ chối. Không dùng số thứ tự Excel thay cho mã từ.
3. Chọn chủ đề, kiểm tra mã từ và bấm **Duyệt mục**. Trong **Học liệu**, tạo bài Từ vựng, thêm thẻ rồi chọn nghĩa từ từ điển. Lưu, xuất bản và ghi mã bài.
4. Tại **Lộ trình**, chọn Từ vựng. Thêm bài vào nhóm và điền từng dòng theo mẫu `mã từ|cấp|mã chủ đề|mã bài`. Tạo phiên bản, xem lại rồi xác nhận xuất bản. Học viên xem bộ từ qua Kho bài học → Oxford 3000 / 5000. Số từ của lộ trình chỉ phản ánh những mục đã duyệt và gắn với bài.
