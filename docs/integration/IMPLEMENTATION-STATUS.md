# Tiến độ tích hợp V6.2

## Baseline và tiếp nhận giao diện — 07/12/2026

- Nhánh `integration/v62-demo-implementation` từ `c087796`. Working tree sạch trước khi bắt đầu.
- Đã đọc chính sách demo, giới hạn RAM, hợp đồng tích hợp và đặc tả V6.2 liên quan. SDK 10.0.114, Node 26.13.1, Compose có sẵn. RAM khoảng 11 GB available. Docker không có container đang chạy lúc kiểm tra, image SQL Server 2022 đã cache.
- PASS build Vite 5.4.21 của reference ra thư mục tạm. Chưa xác minh browser ở checkpoint này. Source reference giữ nguyên.
- Đã đưa source JSX/CSS và media vào `client/`, dùng React 18/Vite 5 theo lockfile reference. Giữ proxy same-origin và helper cookie/CSRF V3.
- Đã chọn module tự học SQL riêng với catalog authored từ V6.2. Phần khóa học có giáo viên dùng lại Studio, review, publication và enrollment V3.
- Tiếp theo triển khai phiên tự học, auth và hồ sơ demo rồi nối các màn hình.

## Lõi tự học, hồ sơ và dữ liệu — 07/12/2026

- 251 tổ hợp bài/chế độ và 49 từ từ học liệu V6.2 được xuất thành catalog C# bằng `node scripts/export-v62-catalog.mjs`. SQL lưu phiên và snapshot, kết quả, kho từ, SRS P-05/v1 và học liệu khóa của V3.
- Migration `AddAcademicDemoV62` thêm các bảng academic và ghi XP tự học vào ledger V3. Đã áp dụng migration trên SQL Server Docker riêng giới hạn 3 GiB. PASS `--reset-demo` tạo mới, migrate và seed người dùng, khóa học, giáo trình, bài giao, từ đến hạn và một kết quả có XP.
- App chính đã nối đăng nhập/đăng ký, onboarding, sáu module, Cú, lớp học, giáo trình, Teacher và Admin. PASS build riêng API và client. Kiểm chứng tích hợp từng vai trò và restart đang chờ.
- Password demo Identity dùng hash. Đăng ký xác nhận email mô phỏng chỉ cho `@estudy.test`; cổng demo chỉ map trong Development với tên DB và host loopback xác minh. API V3 dùng tiếp cookie/CSRF hiện có.

- Reference đã chụp bằng một Chromium/page, lần lượt 1280 và 390. Đã dừng server reference. App chính bỏ các bản sao UI V6.2 còn phụ thuộc store mock khỏi đường build.

## Smoke giao diện và hoàn thiện luồng staff — 07/12/2026

- Commit tích hợp đầu `9e27cd7`. So ảnh landing reference/app ở 1280 và 390; đã xem bố cục Learner 1280. Một Chromium/page cho từng lượt, không chạy reference và app đồng thời.
- PASS Chromium qua proxy thật: Guest thử gõ và xem danh mục, đăng ký/onboarding 6 bước, Learner Home và 390 không tràn ngang, Typing gợi ý/chấm/tải lại/hoàn thành/XP/ôn câu sai, Grammar chấm và hoàn thành, Cú tra/lưu từ, SRS Quên và điểm rỗng, IPA hiển thị ghi âm cục bộ, Reading bài thật, MP4 greetings phát cùng 2 track VTT, chọn giáo trình.
- PASS Chromium: Teacher dashboard, roster, bài giao seed, tạo khóa/bài/bài tập/gửi duyệt; Admin đăng nhập, người dùng, hồ sơ ứng tuyển và duyệt/xuất bản; Guest thấy phiên bản mới. Lượt hoàn chỉnh không có exception browser hoặc HTTP 5xx.
- Hoàn thiện sửa/xóa nháp/lesson/exercise, giới hạn thời gian assignment, quản trị thông báo/ẩn khóa, form ứng tuyển từ Learner. Kiểm tiếp qua smoke HTTP tập trung và kiểm lại restart.

- PASS smoke HTTP trên SQL local qua Vite proxy. Đã thử CSRF/role/ownership, chế độ Kiểm tra giấu phản hồi sau câu, kết quả không cộng XP lặp, SRS đến hạn, chấm và lưu IPA/Reading/Video, ghi danh và chấm bài thuộc khóa V3, Teacher tạo/sửa/xóa course/lesson/exercise và giao bài có kết quả đúng hạn, Admin xét đơn/CMS/approve/publish.
- Smoke HTTP lần đầu phát hiện lỗi xóa draft còn tham chiếu contributor. Đã xóa các dependent của draft trong cùng lần lưu và chạy lại ca CRUD thành công.
- PASS Chromium cuối với 390 cho cả bốn vai trò, tất cả ba MP4 và sáu VTT phát/đọc cue, thu và tạo audio playback qua micro giả lập Chromium. Sau cùng không có exception hoặc HTTP 5xx.
- PASS `ReviewScheduleTests` 21/21 và unit reference JS 80/80. EF báo model khớp migration. API build còn cảnh báo CS9107 có từ baseline.

## Bàn giao — 07/12/2026

- PASS script `academic-demo.sh sql`, `seed`, `api`, `reset`. Sau seed lặp và restart API, `academic_demo_smoke.py --verify` đọc đúng hồ sơ, XP, phiên, kho từ, bài giao, trạng thái ứng tuyển và catalog.
- PASS reset cuối trên đúng DB loopback. Fixture sạch có 6 tài khoản, 2 khóa công bố, 1 khóa chờ duyệt, 2 lượt ghi danh lớp seed, 1 bài giao, 3 từ đến hạn của Minh Anh và 20 XP từ bài mẫu của Ngọc Hà. Đọc lại qua role thật Guest, Learner, Teacher và Admin thành công.
- Đo SQL sau smoke khoảng 1,30 GiB/3 GiB. RAM available trước các lượt chạy ghi nhận khoảng 8,1–11,1 GB. Chỉ chạy một workload nặng và một SQL/API/Vite/Chromium page theo lượt. Full suite/matrix local được bỏ qua theo ngân sách. Đã dừng các process do tác vụ mở, giữ volume SQL demo.
- Đã chuyển các workflow browser cũ dùng route V3 sang manual và thêm workflow build nhẹ Academic Demo. Các test lịch sử còn trong repo. CI cloud chưa chạy trong lần bàn giao.
- Giới hạn đã ghi trong runbook. Xác nhận email demo là mô phỏng, IPA dùng micro giả lập khi smoke. Kích hoạt Teacher mới, thanh toán, live classes và các tiện ích phụ vẫn nằm ngoài kịch bản chấm. Nút ẩn khóa/cấp quyền đã nối API, chưa diễn tập riêng. Build API còn cảnh báo nền CS9107 và seed có cảnh báo truy vấn include nhiều collection.
- Lệnh mở app, thông tin fixture và bài trình diễn trong [runbook](ACADEMIC-DEMO-RUNBOOK.md).

## Demo Polish · PR #58 — 08/12/2026

- Head được review trước vòng này là `2b6c434`. Review độc lập ghi nhận 8/8 checks và 6/6 workflow runs.
- Lịch sử tự học trả `durationSeconds` từ lúc bắt đầu đến hoàn thành. Lịch sử chung thêm bản tóm tắt khóa V3 theo quyền sở hữu ghi danh. Streak dùng ngày UTC+7 từ các lượt hoàn thành của cả hai engine và các ngày điểm danh. XP tiếp tục đọc ledger chung.
- Daily Plan chọn học liệu theo CEFR, giữ bài đã hoàn thành trong ngày và dùng thời lượng ước tính còn lại để đề xuất bài chưa xong. Danh sách bài giao của Teacher vẫn dùng fixture hiện có.
- Nối lựa chọn giọng với API profile, thay hai liên kết đánh giá chưa triển khai bằng một ghi chú và chỉnh FAQ theo SQL Server. Sửa phản hồi khi lưu từ, tra từ lúc tải kho, lỗi ôn lại từ màn kết quả, và favicon.
- Admin ẩn phiên bản từ hộp thoại có lý do. Teacher thấy trạng thái quyền soạn khóa sau đăng nhập lại và vẫn truy cập được roster khi quyền soạn bị thu.
- PASS build API Release `-m:1` và client production tuần tự. API còn cảnh báo CS9107 của baseline. PASS smoke HTTP cho B1 5→15 phút, kết quả khóa V3 cập nhật streak ngay cả trước phiên tự học, lịch sử sắp theo thời điểm hoàn thành và XP khớp leaderboard.
- PASS một Chromium/page cho FAQ, nút kế hoạch, lịch sử có thời lượng, lịch sử hai nguồn, đổi UK/US và tải lại, đường dẫn lộ trình, Admin hủy/xác nhận ẩn khóa thử, thu rồi cấp lại quyền Teacher. Lượt cuối không có lỗi console ngoài phản hồi 401 dự kiến khi chưa đăng nhập và không có HTTP 5xx. Lượt trước ghi nhận favicon 404 đã sửa và một 429 khi lặp đăng nhập trong cùng cửa sổ rate limit. Lượt cuối qua sau khi cửa sổ hết hạn, giữ nguyên giới hạn.
- PASS kiểm HTTP sau ẩn khóa. Guest không thấy khóa thử và không mở được trang chi tiết. Phiên đang học bị chặn, kết quả đã hoàn thành còn đọc được với chủ sở hữu và không xuất hiện với Learner khác. Quyền Teacher đã về trạng thái ban đầu.
- Giữ DB và hai khóa seed. Chỉ dùng SQL/API/Vite local và một Chromium/page, RAM available trước lệnh nặng còn khoảng 7,3–8,5 GiB. Không chạy full suite, full CI local, browser matrix hay load test trong vòng này.

## Final Visual & Data Polish — 09/12/2026

- Nhánh `integration/v62-final-polish` từ baseline `7dfb1bc`. Rà các nhóm màn hình với source và ảnh V6.2. Bổ sung trạng thái tải và thử lại, chỉnh cụm điều hướng mobile, bảng người dùng, trạng thái hộp thoại và phản hồi form.
- Giáo trình mở đúng nhóm từ SQL và phản ánh kết quả trên lộ trình và trang chủ. XP dùng ledger chung và cấp một lần cho mỗi nhóm. Bổ sung thư mục giảng viên từ khóa công bố và trang quản trị khóa, ghi danh, kết quả học tập.
- Dashboard của ba vai trò hiển thị dữ liệu tổng hợp từ kết quả, ghi danh và hồ sơ. Seed sạch có 38 tài khoản, 15 khóa, 51 bài học, 54 lượt ghi danh, 50 bài giao và lịch sử hai nguồn trong khoảng 30 ngày. Seed lần hai giữ nguyên số lượng và checksum kiểm thử.
- PASS build riêng API và client, `CurriculumTests` 4/4, unit reference 80/80, smoke HTTP và Chromium đủ bốn vai trò ở 1280 và 390 px. Kiểm tra lại trạng thái sau refresh và restart API. Lượt browser chính không có lỗi console hoặc HTTP 5xx.
- Kết quả build, smoke, phạm vi đối chiếu và giới hạn nằm trong báo cáo bàn giao. [Final Polish Report](FINAL-POLISH-REPORT.md)

## Academic Release · Feature Freeze — 09/12/2026

- Nhánh `release/v62-academic` lấy baseline `67b730a4a1e1f6222ec1c324495d5102518a53cd`, merge PR #59. Bộ bàn giao gồm 15 tài liệu Markdown và 22 ảnh chọn từ lượt Chromium Final Polish. [Mục lục Academic Release](../academic-release/README.md)
- Đối chiếu nghiệp vụ, contract API và schema SQL với source. Báo cáo kiểm thử phân tách checkpoint, head PR #58, head PR #59 và ba workflow cloud chạy trực tiếp trên baseline merge. [Báo cáo kiểm thử](../academic-release/TEST-REPORT.md)
- Artefact bàn giao là tài liệu và ảnh. Kiểm 28 sơ đồ Mermaid bằng trình render cục bộ, đối chiếu mã FR/NFR, route, mapping, link và ảnh. Kết quả chạy sản phẩm lấy từ các mốc nêu trong Test Report.

## Docker local và bốn phiên trình duyệt — 09/12/2026

- Compose chạy Nginx, .NET API và SQL Server. Cả ba dùng chung network namespace để giữ API và các lệnh seed/reset trên loopback. Nginx publish bốn cổng loopback từ `.env`. Các hostname `*.localhost` giữ cookie riêng theo vai trò. SQL chạy giới hạn 3 GiB, 2 CPU và SQL memory 2048 MB.
- Email fixture và mật khẩu Learner, Teacher, Admin lấy từ `.env`, được đồng bộ theo ID fixture khi seed. Nút trải nghiệm dùng API có CSRF để vào tài khoản Learner mẫu. SQL và khóa ứng dụng được giữ ở hai volume riêng. [Cách chạy, cấu hình và reset](ACADEMIC-DEMO-RUNBOOK.md#chạy-ba-container)
- PASS build hai image tuần tự, Compose config, khởi động và seed trên SQL mới của project `estudy-v62-container-smoke`. SQL dùng khoảng 1,18 GiB sau seed. PASS smoke HTTP Guest/Learner/Teacher/Admin và đọc lại kết quả sau khi đổi cổng Guest và tạo lại ba container.
- PASS một trang Chromium trong cùng hồ sơ cho bốn hostname, phiên Learner/Teacher/Admin sau tạo lại container, Guest vẫn chưa đăng nhập, nút trải nghiệm Learner, MP4 byte range và MIME phụ đề VTT. Kiểm bundle frontend với các mật khẩu thử.
- Lượt đổi email và mật khẩu Teacher phát hiện Compose có thể báo sẵn sàng trong lúc riêng API đang seed lại. Đã thêm healthcheck HTTP cho API. PASS đăng nhập Teacher với thông tin mới và đọc lại bài giao cũ. PASS lệnh Compose `--reset-demo` và catalog sau reset trên DB thử nghiệm riêng. Build còn cảnh báo CS9107 và seed còn cảnh báo include nhiều collection từ baseline.
- PASS `bash scripts/academic-demo.sh up` và `down` trên project kiểm thử. Đã dừng các container kiểm thử. Không chạy full suite hoặc browser matrix.

## Xử lý SQL unhealthy trên volume đã có — 09/12/2026

- SQL Server báo `18456, State 8` trên volume `estudy-v62-academic_estudy-sql` vì mật khẩu `sa` trong cấu hình Compose khác mật khẩu lưu trong SQL. Giá trị ban đầu cũng chưa đạt chính sách mật khẩu khi khởi tạo volume mới.
- Giữ volume cũ. Khởi tạo project `estudy-v62-academic-fresh` với mật khẩu SQL ngẫu nhiên và ghi tên project vào `.env` local. PASS thông báo sai mật khẩu trong script, ba healthcheck Docker, catalog Guest và đăng nhập HTTP Learner, Teacher, Admin trên bốn cổng mặc định. Stack mới đang chạy.

## Làm mới dữ liệu demo theo yêu cầu — 09/12/2026

- Lỗi `18456, State 8` lặp lại trên volume trước đó của project `estudy-v62-academic-fresh`. Đã xác minh Docker socket local, nhãn project và mount trước khi dừng hai project `estudy-v62-academic` và `estudy-v62-academic-fresh`, rồi xóa bốn volume dữ liệu và khóa của hai project này theo yêu cầu.
- Chạy lại `bash scripts/academic-demo.sh up` với `.env` hiện tại. PASS SQL, API và frontend healthy trên project `estudy-v62-academic-fresh` mới seed. PASS catalog Guest và đăng nhập Learner, Teacher, Admin trên các cổng 5173–5176.
- PASS tạo lại cả ba container bằng Compose. Hai volume mới, catalog và các phiên đăng nhập được đọc lại thành công. Để stack chạy cho người dùng.
