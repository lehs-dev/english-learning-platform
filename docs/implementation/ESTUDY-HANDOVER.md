# Bàn giao EStudy V6.2 Academic Demo

Nhánh triển khai `feat/estudy-completion` dựa trên `d150e70`. Một SPA React/Vite phục vụ đủ bốn vai trò. API ASP.NET Core Minimal API .NET 10 dùng `StudyDbContext` và SQL Server. File `client/index.html` khởi động `client/src/main.jsx`. [Kế hoạch](ESTUDY-COMPLETION-PLAN.md) · [Phạm vi](ESTUDY-FUNCTIONAL-SCOPE.md) · [Theo dõi từng issue](ESTUDY-ISSUE-TRACKER.md) · [Kiểm thử](ESTUDY-TEST-REPORT.md)

## Khởi động và seed

Khởi tạo `.env` bằng `.env.example` nếu máy chưa có cấu hình demo. Đặt mật khẩu giả cho SQL Server, Learner, Teacher và Admin. Script `up` build API và frontend lần lượt rồi khởi động một SQL Server, một API và một Nginx. Kiểm RAM khả dụng trước khi khởi động. [Runbook](../integration/ACADEMIC-DEMO-RUNBOOK.md) · [Ngân sách RAM](../integration/RESOURCE-LIMITS-16GB.md)

```bash
free -m
docker ps
bash scripts/academic-demo.sh up
```

| Vai trò | Địa chỉ mặc định | Tài khoản mẫu |
| --- | --- | --- |
| Guest | `http://guest.localhost:5173/` | Truy cập công khai |
| Learner | `http://learner.localhost:5174/` | `student@estudy.test`, `AcademicDemo__LearnerPassword` |
| Teacher | `http://teacher.localhost:5175/` | `teacher@estudy.test`, `AcademicDemo__TeacherPassword` |
| Admin | `http://admin.localhost:5176/admin` | `admin@estudy.test`, `AcademicDemo__AdminPassword` |

Mở đúng hostname để tách cookie. Đăng ký và xác nhận email `@estudy.test` dùng luồng demo cục bộ. Khi chạy API trên host có Mailpit, Learner có thể đặt lại mật khẩu từ email cục bộ. Teacher mới kích hoạt từ hồ sơ Learner sau khi Admin cấp tài khoản, sau đó đăng nhập bằng tên `t_…` riêng. Khóa có phí hiển thị giá và trạng thái đang chờ mở đăng ký. [Cấu hình Mailpit](../integration/ACADEMIC-DEMO-RUNBOOK.md#khôi-phục-mật-khẩu-bằng-mailpit)

Với Compose, dừng API và frontend trước lệnh seed/reset. `--seed-demo` giữ dữ liệu hiện tại. `--reset-demo` chỉ dùng khi đã kiểm tra server loopback, project và volume dành riêng cho DB `EStudyM0DemoV62` và đã chọn xóa dữ liệu demo đó.

```bash
stack=(docker compose -f compose.yaml -f compose.demo.yaml -f compose.app.yaml)
"${stack[@]}" stop frontend backend
"${stack[@]}" run --rm --no-deps backend --seed-demo
# Dùng --reset-demo khi chủ động tạo lại DB demo chuyên dụng.
"${stack[@]}" up -d --no-build --wait
```

## Luồng trình diễn đã có đường chạy

1. Guest lọc danh mục theo CEFR, kỹ năng, chủ đề, Teacher và học phí. Mở khóa có phí xem trạng thái. Đăng ký email giả và đăng nhập Learner.
2. Admin chọn **Hồ sơ ứng tuyển**, duyệt Learner. Learner mở hồ sơ, đặt mật khẩu Teacher và dùng tên đăng nhập đã cấp ở cổng Teacher.
3. Teacher vào **Khóa học**, tạo nháp, sửa CEFR và học phí, chuyển bài giữa các nhóm và sắp xếp Text, Video, Audio hoặc Quiz. Dùng **Ngân hàng câu hỏi** để tạo câu trắc nghiệm rồi thêm Quiz vào bài. Kiểm tra preview và gửi duyệt. Admin có thể yêu cầu sửa, xem đáp án, xuất bản, tạm ẩn hoặc khôi phục phiên bản hiện hành kèm lý do. Teacher chọn **Lưu trữ khóa** để ngừng nhận ghi danh mới. Học viên đã ghi danh giữ quyền học phiên bản của mình.
4. Learner ghi danh khóa miễn phí, học và nộp bài, mở **Thảo luận bài học**. Teacher mở **Thảo luận** để phản hồi. Admin mở **Báo cáo bình luận** để xử lý một mục được báo cáo.
5. Learner mở **Ngữ pháp → Động từ to be → Điền từ → Kiểm tra**. Trả lời để tiến câu, tạm dừng, reload, tiếp tục và nộp. Xem bài đã hoàn thành và câu trả lời đã nhập.
6. Teacher vào **Nhiệm vụ**, chọn một hoặc nhiều Learner đã ghi danh, thêm bài học, Quiz hoặc hoạt động tự học, đặt hạn và ngưỡng đạt. Learner xem tại **Bài được giao** hoặc **Kế hoạch hôm nay**. Daily Plan cũng gợi ý bài tiếp theo của khóa đã ghi danh và mở lại phiên đang học. Teacher đọc trạng thái, thêm nhận xét và thu hồi khi cần.

Lịch sử Quiz lưu điểm theo snapshot. Bài gõ authored mới trong bản Academic dùng `typing/2`. Bài đã xuất bản đang ghim `typing/1` giữ chính sách chấm lúc phát hành. Teacher có thể tạo bản sửa và gửi duyệt lại khi cần áp dụng rubric mới.

Trong bản nháp, mở bài và chọn **Sửa Quiz** để sửa tên, thêm/bỏ hoặc sắp xếp câu hỏi. Các câu đã dùng giữ snapshot. Chọn **Cập nhật từ ngân hàng** để lấy bản hiện tại của câu còn hoạt động. Chương trống có nút **Xóa chương**. Khi còn bài, chuyển bài sang chương khác trước.

Teacher có thể tự tải MP4, MP3, WAV hoặc WebM trong Studio bằng cách xác nhận quyền và ghi nguồn. Mỗi tệp video/audio tối đa 16 MiB. VTT và TXT là tùy chọn. Migration `AllowOptionalLessonMediaCompanions` giữ các liên kết đã có. Hướng dẫn cấu hình FFmpeg, chế độ chỉ dùng fixture và chạy API trên host nằm trong [Runbook Academic Demo](../integration/ACADEMIC-DEMO-RUNBOOK.md).

Ngân hàng nhận đoạn đọc và audio MP3, WAV hoặc WebM. Lời giải là trường bắt buộc khi tạo hoặc chỉnh sửa. Audio giữ ID tài nguyên trong snapshot khi lưu Quiz. `AddQuestionBankAudio` để cột mới trống cho các câu đã có. Các route nghe âm thanh của nháp, bản đang duyệt và phiên Learner dùng phạm vi riêng.

Ở **Hồ sơ nghề nghiệp**, Teacher có thể dùng giới thiệu, kinh nghiệm và bằng cấp gợi ý từ hồ sơ ứng tuyển đã duyệt. Lưu bản nháp rồi thêm hoặc gỡ ảnh JPG/PNG/WebP đến 2 MiB. Bằng cấp và ảnh công khai đổi khi Admin duyệt snapshot mới. Migration `AddTeacherProfileQualificationsAndAvatar` giữ nguyên hồ sơ cũ. Ảnh thu nhỏ được lưu riêng và tái sử dụng giữa các snapshot đã duyệt.

Ở **Người dùng**, Admin có thể lọc ngày tạo theo UTC+7, tìm tài khoản, khóa/vô hiệu hóa và mở lại khi có quyền. **Vai trò & quyền** thao tác quyền soạn khóa bằng revision hiện tại. Teacher đổi quyền phải đăng nhập lại. Tài khoản Admin được quản trị qua giao diện Academic khi thuộc vai trò demo mặc định và chưa chuyển sang governance có kiểm soát. Admin không thể tự vô hiệu hóa.

Các giao diện Academic và V3 đọc cùng `LearningProfile` cho trình độ, mục tiêu, giọng đọc và thời lượng. Hai giao diện dùng cùng từ điển SQL và lịch ôn trong `retention.LearnerVocabulary`. Cài đặt Academic giữ timezone và quyền riêng tư hiện hành của V3. Báo cáo demo lấy ngày theo UTC+7.

## Migration và kiểm thử

Seed áp dụng `AddCourseVersionPriceVnd`, `AddAcademicDiscussions`, `AddAcademicQuestionBank`, `AllowPartialQuizScores`, `AddAcademicAssignmentBatches`, `AddAcademicLearnerAvatars` và `TrackArchivedCourseVersions`. Giá của course version cũ mặc định bằng 0. Phần ghi danh, câu trả lời và lịch sử hiện hữu được giữ trong các migration đã chạy.

API yêu cầu .NET và ASP.NET Core `10.0.16` hoặc bản vá sau. Khi chạy trên host, dùng SDK có runtime đó trong `PATH`. Image API dùng SDK `10.0.405` và runtime `10.0.16`.

Smoke HTTP mặc định đi qua Vite/Nginx trên cổng 5173. Dùng `--base http://127.0.0.1:5080` khi chỉ chạy API local. Tệp snapshot có thể đặt trong `/tmp` để kiểm tra sau khi khởi động lại. Các lệnh đọc cấu hình tài khoản demo từ `.env` đang dùng.

```bash
set -a
source ./.env
set +a
python3 tests/academic_demo_smoke.py --base http://127.0.0.1:5080 --snapshot /tmp/estudy-smoke.json
# Sau khi khởi động lại API trên cùng SQL demo
python3 tests/academic_demo_smoke.py --base http://127.0.0.1:5080 --snapshot /tmp/estudy-smoke.json --verify
```

Sau khi chạy stack Compose, dùng `node tests/academic_demo_portals.cjs` với Playwright và Chromium có sẵn để kiểm tra bốn hostname. Dùng `ESTUDY_SMOKE_COURSE_ID` lấy từ khóa do smoke HTTP tạo khi chạy `tests/academic_demo_browser.cjs` có kiểm bước Quiz và thảo luận. [Kết quả kiểm thử](ESTUDY-TEST-REPORT.md)

Kiểm lịch sử dài bằng `python3 tests/academic_demo_history.py --sql-container estudy-completion-fresh-sqlserver-1 --snapshot /tmp/estudy-history.json`. Script dùng database demo `EStudyM0DemoV62` và một tài khoản thử tạo riêng. Truyền `ESTUDY_SMOKE_HISTORY_SNAPSHOT=/tmp/estudy-history.json` cho `tests/academic_demo_browser.cjs` để kiểm phân trang và khôi phục bản nháp. Trang lịch sử dùng `/demo/history`, với kết quả khóa học và tự học trên cùng trục thời gian. Thống kê module đếm toàn bộ phiên đã lưu trên SQL. Dashboard giữ danh sách tóm tắt gần đây.

Workflow **Academic demo SQL and Chromium** khởi động Compose trên database mới và chạy bằng chứng SQL/browser theo thứ tự. Có thể chạy lại cùng khóa qua bốn vai trò với `ESTUDY_SMOKE_STUDIO_E2E=1` và `ESTUDY_SMOKE_STUDIO_MEDIA_DIR` trỏ tới thư mục fixture MP4/MP3/WAV tổng hợp khi gọi `tests/academic_demo_studio.cjs`.

Workflow **M6 video contract** chạy trên Ubuntu 24.04 để dùng bộ phụ thuộc Chromium đã kiểm. Khi job dừng trước browser ở bước `install --with-deps`, xem phiên bản image runner và log cài gói.

Đặt `ESTUDY_SMOKE_SELF_STUDY=1` khi chạy `tests/academic_demo_browser.cjs` để kiểm bảy module và các nhánh giọng đọc, micro và phụ đề. Bộ chạy dùng giọng đọc giả lập và thiết bị hoặc luồng âm thanh tổng hợp. Thu âm tự đối chiếu tồn tại trong phiên trình duyệt.

Admin dùng **Kiểm duyệt khóa** để lọc hàng chờ và phân công reviewer theo vòng gửi duyệt. **Báo cáo bình luận** có phạm vi Chưa phân công hoặc Được giao cho tôi, phân công/chuyển, ghi điều tra và lưu kết quả. Bản ghi cũ vẫn đọc được sau migration `AddAcademicReviewAssignments`.

Admin dùng **Khóa học** và **Ghi danh** để tra cứu theo mã hoặc tên, trạng thái, ngày UTC+7 và thứ tự. Ghi danh phân loại nguồn tự ghi danh, dữ liệu mẫu mới và dữ liệu cũ chưa ghi nhận nguồn. Ngày hồ sơ khóa ưu tiên ngày tạo, tiếp theo là lần gửi duyệt đầu tiên và ngày xuất bản. UI ghi rõ loại mốc đang hiển thị. SQL lọc trước khi đếm và cắt trang.

Teacher mở **Học viên** để xem một dòng theo Learner, có thể mở các lượt ghi danh và lọc theo phiên bản khóa. **Báo cáo** lọc ngày, bài và trạng thái khóa. Bảng hoàn thành lấy mốc lần đầu học xong các bài. Mẫu số là lượt ghi danh đến cuối kỳ. Bảng nội dung được giao tính tỷ lệ nộp trên nhiệm vụ còn hiệu lực. Nộp đúng/muộn và kết quả đạt ngưỡng được hiển thị riêng.

Khi demo **Bài được giao**, chỉ phiên bắt đầu sau lúc giao được tính. Quiz 0% hiển thị chưa đạt. Mở thảo luận để xem cả luồng đã gỡ nội dung và phản hồi còn được giữ. Bộ smoke xác nhận hai trang và giới hạn 24 lượt ghi bình luận mỗi phút theo tài khoản. Chromium kiểm thảo luận hai Learner, Teacher và Admin, gồm hiển thị ký tự đánh dấu như văn bản.

Chi tiết khóa hiển thị thời lượng dự kiến theo số bài và mốc 5 phút mỗi bài đang dùng cho Daily Plan. Đặt `ESTUDY_SMOKE_CATALOG_PAGES=1` khi chạy browser smoke trên SQL demo có trên 30 khóa đã xuất bản để kiểm hai trang danh mục.

Ảnh Guest, mobile onboarding, các module Learner, Teacher và Admin đã có chú thích để trích vào báo cáo. [Ảnh demo](../demo-images/README.md)

## Quyết định sản phẩm vòng 3

`CourseId` nhận diện khóa xuyên suốt các lần xuất bản. `CourseVersionId` nhận diện giáo trình cụ thể và được ghim vào ghi danh, phiên học, tiến độ và kết quả. Sau lần xuất bản mới, Learner đã có ghi danh còn hiệu lực tiếp tục bản đã ghim, kể cả khi gửi lại yêu cầu trên bản mới. Learner mới ghi danh vào bản hiện hành. Các ghi danh từ trước khi áp dụng chính sách vẫn truy cập được theo phiên bản tương ứng.

Kịch bản hosted `tests/uc06_snapshot.py` dùng hai Learner để kiểm cả hai phiên bản, snapshot và truy cập chéo. Giáo trình lấy ngày hoàn thành khóa từ lần đầu hoàn thành từng bài thuộc ghi danh. Khi Admin đổi quyền truy cập, transaction ghi Quiz hoặc hoàn thành xác minh lại tài khoản, ghi danh và trạng thái khóa.

Vòng này giữ tiến độ trên phiên bản đã ghi danh. Chuyển tiến độ giữa các phiên bản, học thử, yêu thích, đánh giá khóa và ghim bình luận nằm ngoài phạm vi đã duyệt.

Streak giữ BR-16 Academic. Đếm các ngày UTC+7 liên tiếp có điểm danh hoặc hoàn thành phiên, bắt đầu hôm nay nếu có hoạt động, nếu không thì từ hôm qua. Điểm danh không cấp XP. Ngưỡng đạt nhiệm vụ do Teacher chọn khi giao. Thanh toán #100 tiếp tục DEFERRED. [Quy tắc Academic](../academic-release/BUSINESS-RULES.md#xp-và-streak) · [Phương án thanh toán](PAYMENT-OPTIONS.md)

Kiến trúc đang chạy là ASP.NET Core Minimal API và React/Vite. Việc đáp ứng yêu cầu MVC của môn học cần chủ dự án xác nhận trong biên bản. Checklist có các bước kiểm giọng và microphone thật. [Checklist nghiệm thu vòng 3](ESTUDY-ROUND3-ACCEPTANCE.md)

Checkpoint kiểm thử `604d955` xanh 9/9. PR giữ Draft với #97 và #99 đang mở. Video tự học có audio đóng gói, phụ đề và lời thoại. Mẫu từ và IPA riêng dùng giọng hệ điều hành và hiện thông báo khi không phát được. [CI SQL và Chromium](https://github.com/lehs-dev/english-learning-platform/actions/runs/48601454246)
