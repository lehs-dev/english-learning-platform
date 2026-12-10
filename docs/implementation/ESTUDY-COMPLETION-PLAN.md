# Kế hoạch hoàn thiện EStudy sau PR #78

Baseline ngày 10/12/2026 là `d150e70bd35d9ff25556b4b222bd37aaf1fa892c`, HEAD của `lehs-dev/english-learning-platform/main` được kiểm tra qua GitHub và Git. Nhánh triển khai `feat/estudy-completion` xuất phát từ commit này. Hai bản export trong `local-issues/` thuộc workspace của người dùng. Đã đọc trực tiếp 22 issue và 12 bình luận trên GitHub. Export `english-learning-platform.json` có 12 issue. Chưa tìm thấy `PR78-REVIEW-REPORT.md` hay biên bản Word trong workspace. PR #78 có một review tự động báo thiếu quota và không có inline review thread. Các phát hiện P1/P2 được đối chiếu theo issue. [PR #78](https://github.com/lehs-dev/english-learning-platform/pull/78) · [Backlog](https://github.com/lehs-dev/english-learning-platform/issues)

`client/index.html` tải `client/src/main.jsx`. `academic-courses.jsx`, `academic-staff.jsx` và `study/StudyPages.jsx` nằm trên đường render chính. `main.tsx`, `app/App.tsx` và các trang V3 cần kiểm tra import trước khi coi là tính năng runtime. `EStudy.Api/Program.cs` khai báo Minimal API và nối `AcademicEndpoints.cs` trong Development được xác minh. Một `StudyDbContext` chứa Identity, governance, course version, enrollment, learning session, engagement và dữ liệu academic. `AcademicBootstrap.RunAsync` migrate và seed. `compose.app.yaml` ghim ba container vào cùng network namespace, Nginx có bốn cổng loopback. Academic CI build API, client và chạy unit reference. [Kiến trúc](../academic-release/SYSTEM-ARCHITECTURE.md) · [Giới hạn RAM](../integration/RESOURCE-LIMITS-16GB.md)

| Issue | Hiện trạng baseline | Nguyên nhân | Phương án | File ảnh hưởng dự kiến | Dependency | Test | Trạng thái baseline |
| --- | --- | --- | --- | --- | --- | --- | --- |
| #79 | Gõ câu có chấm server, phần đối chiếu thiếu dữ liệu | So sánh vị trí từ và kết quả server khác chuẩn | Dùng kết quả server, hiện câu đã nhập, giữ kết quả đã chốt | `LearningActivities`, evaluator, `Runner` | #86, #94 | Unicode, dấu câu, Reveal, retry và reload | IN PROGRESS |
| #80 | Academic và V3 có hai đường tra từ | Catalog nhúng và `VocabularyEntries` lệch nhau | Tra cứu và kho cá nhân dùng chung sense và lịch ôn | `AcademicCatalog`, `Dictionary`, `VocabularyBank` | #83, #98 | `hello`, cụm từ, biến thể và hai lần lưu | IN PROGRESS |
| #81 | Test ẩn feedback nhưng phải ghi nhận rồi chuyển câu | Runner dùng lại thao tác Study | Ghi nhận và tiến câu bằng một thao tác | `Runner`, `AcademicStudy` | #97 | Tiếp tục, nộp, mất mạng và reload | IN PROGRESS |
| #82 | Lịch sử hiện trong nhiều bài cùng module | Lọc theo module | Lọc theo activity ở chi tiết và giữ lịch sử tổng hợp ở danh sách | `StudyPages`, `Runner` | #79 | Chuyển chủ đề, xem đáp án đã nhập | IN PROGRESS |
| #83 | Có catalog từ và nhóm SQL | Danh mục, tiến độ nhóm và kho học chưa thống nhất | Mở rộng theo CEFR bằng dữ liệu có nguồn, giữ khóa hoàn thành ổn định | `catalog`, `AcademicStudy.Curriculum`, vocabulary seed | #80, #98 | Hoàn thành nhóm, ôn lại và kiểm XP | IN PROGRESS |
| #84 | Danh mục, giảng viên và khóa của tôi đã có một phần | Projection và bộ lọc thiếu metadata | Mở danh mục mặc định, bổ sung chi tiết và bộ lọc | `academic-courses`, catalog queries | #87, #90, #94 | Guest, bộ lọc, ghi danh miễn phí, khóa có phí | IN PROGRESS |
| #85 | Đăng ký demo trả lỗi Identity, validation khi submit | Đường đăng ký demo tách khỏi contract V3 | Validation tiếng Việt, phản hồi trùng email thống nhất và role Learner | `AcademicAccounts`, `main.jsx` | #91 | Blur, mật khẩu sai, trùng email, role | IN PROGRESS |
| #86 | Domain có MCQ trong Exercise | Thiếu ngân hàng, snapshot Quiz nhiều câu và UI | Mở rộng authoring và lưu snapshot đã publish | `ContentBlock`, `Exercise`, studio UI | #87, #94 | Ownership, sửa ngân hàng, Quiz cũ | NOT STARTED |
| #87 | Studio có nháp, bài và bài gõ | Shell demo dùng một phần API soạn thảo | Metadata giá, CEFR, sắp thứ tự, Text/Video/Audio/Quiz và preview | `CourseVersion`, `AcademicStaff`, `academic-staff`, media | #86, #92 | Soạn 3 bài, reorder, preview, gửi duyệt | IN PROGRESS |
| #88 | Roster theo lượt ghi danh | Projection nhóm theo khóa | Nhóm LearnerId, xem chi tiết theo khóa, lọc riêng | `AcademicStaff`, `Roster` | #87, #94 | Một Learner học hai khóa, Teacher khác bị chặn | IN PROGRESS |
| #89 | Mỗi assignment có một Learner và một self-study activity | Contract và tính kết quả dựa phiên tự học | Lệnh nhiều Learner/nội dung, dùng tiến độ và hạn nộp | `AcademicAssignment`, `AcademicStaff`, assignment UI | #88, #94 | Idempotency, 0%, đúng/muộn, thu quyền | IN PROGRESS |
| #90 | Danh bạ tên và khóa, có store profile V3 | Shell chưa dùng dữ liệu nghề nghiệp | Nối hồ sơ công khai và dữ liệu ứng tuyển có quyền | `TeacherPublicProfileStore`, danh bạ và hồ sơ | #91 | Guest xem hồ sơ, quyền sửa và dữ liệu riêng tư | IN PROGRESS |
| #91 | Admin demo duyệt hồ sơ, có provisioning V3 riêng | Đường Academic chỉ đổi status | Dùng provisioning V3, nối activation và củng cố quản trị | `AcademicAccounts`, `TeacherPartnershipStore`, shell | #85 | Duyệt → kích hoạt → đăng nhập, lockout, tài khoản cuối | IN PROGRESS |
| #92 | Review V3 đã nối queue và publish | Chi tiết review và phân trang quản trị thiếu | Reviewer xem đủ nội dung và kiểm media/version, tra cứu độc lập | `academic-staff`, review/takedown queries | #87, #93 | Trả sửa, duyệt, publish, ẩn, revision cũ | IN PROGRESS |
| #93 | Có governance audit/report V3 và thống kê Academic | Đường demo chưa nối hết và phạm vi số liệu hạn chế | Audit lệnh Academic và nối audit/report/analytics vào Staff Portal | `AcademicStaff`, governance, `academic-staff` | #91, #92, #95 | Đối chiếu SQL, UTC+7, audit/quyền | IN PROGRESS |
| #94 | Enrollment và session đã ghim phiên bản | UI và contract hiện chủ yếu bài gõ | Mở block theo thứ tự, Quiz, tiến độ điều kiện, chặn ghi danh có phí | `EnrollmentUseCases`, `SessionUseCases`, `academic-courses` | #84, #86, #87 | Paid guard, Quiz 0%, x/y bài và reload | IN PROGRESS |
| #95 | Có report V3 | Thiếu thảo luận bài học trong shell | Lưu thread theo lesson version, kiểm quyền và moderation | DB, endpoints, màn hình học và Staff Portal | #93, #94 | Hỏi, trả lời, xóa, report và quyền chéo khóa | NOT STARTED |
| #96 | Có dashboard Teacher theo khóa sở hữu | Thiếu báo cáo theo bài, Quiz, thảo luận và nhiệm vụ | Báo cáo truy vấn theo scope, tách lọc khỏi thống kê | `AcademicStaff`, `academic-staff` | #88, #89, #94, #95 | Đối chiếu roster và hai Teacher | IN PROGRESS |
| #97 | Media và Runner đã có đường hoạt động | Thiếu active duration, xử lý bất đồng bộ và hồi phục | Củng cố TTS/caption, session, rule ngữ pháp và route | `AcademicStudy`, `Runner`, `StudyPages` | #79, #81, #82 | Mỗi module, pause, browser và reload | IN PROGRESS |
| #98 | Ledger XP chung, profile và kho ôn có hai contract | Quy tắc ngày học và dữ liệu học giữa module chưa đồng bộ | Đồng bộ chính sách/tz, giữ lịch ôn và tính Daily Plan | `AcademicStudy`, retention, profile, `DailyPlan` | #80, #83, #94 | XP tuyệt đối, concurrency, Again +10 phút, tuần UTC+7 | IN PROGRESS |
| #99 | Build API và client baseline chạy được | Kiểm chứng tại baseline và sau mỗi nhóm còn thiếu | Dùng test tuần tự, SQL riêng, browser shell thật, cập nhật tài liệu | CI, `tests`, runbook, `docs/implementation` | Tất cả | Build, migrations, smoke A–E và restart | IN PROGRESS |
| #100 | Bản trước PR có VNPay Sandbox | Chờ quyết định sản phẩm | Nghiên cứu và giữ guard cho khóa có phí | `PAYMENT-OPTIONS.md` | #84, #87 | Review code cũ và test guard ghi danh | DEFERRED — PRODUCT DECISION |

```mermaid
flowchart LR
  Baseline[Baseline] --> Identity[Identity và Teacher activation]
  Identity --> Studio[Course Studio, media và Quiz]
  Studio --> Review[Admin review và publication]
  Review --> Learning[Catalog, enrollment và tiến độ]
  Learning --> Discussion[Thảo luận]
  Learning --> Assignment[Roster, nhiệm vụ và báo cáo]
  Baseline --> Self[Runner, học liệu và từ điển]
  Self --> Engagement[XP, SRS, streak và kế hoạch]
  Learning --> Engagement
  Discussion --> Verification[Kiểm chứng tích hợp]
  Assignment --> Verification
  Engagement --> Verification
  Baseline --> Research[Nghiên cứu thanh toán]
```
