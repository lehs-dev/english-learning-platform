# Cập nhật V6.1

V6.1 thay đổi theo yêu cầu chủ dự án: 10 mục sidebar Student (bỏ mục Từ điển riêng, giữ đầy đủ năng lực tra từ qua Cú EStudy); onboarding mới 6 bước bắt buộc với đăng ký Guest mới; thiết kế chung và bộ lọc cả ba vai trò; sidebar Teacher/Admin gắn tài khoản sát đáy. Không thay đổi phạm vi backend đề xuất của V6.0 ngoài thuộc tính hồ sơ tùy chọn được ghi trong `docs/V6.1-RELEASE.md`. Phần dưới là đối chiếu lịch sử V6.0/V5.1, không phải yêu cầu giao diện hiện tại.

---

# V6.0 — đối chiếu phạm vi dựa trên SCOPE-MAPPING V5.1

Nguồn duy nhất về hồ sơ đã nộp là nội dung SCOPE-MAPPING trong ZIP V5.1. Không có tài liệu gốc Nhóm 7 hoặc repo EStudyV3 để kiểm chứng. Phần V5.1 bên dưới giữ nguyên nguyên văn lịch sử, không coi các nhận định cũ là kết quả kiểm chứng mới.

| Nhóm đăng ký theo V5.1 | V6.0 mapping | Phạm vi / giới hạn |
|---|---|---|
| I.1–I.3 | A02/A03/A11: account, dynamic RBAC, status/type/profile | Modify/Add; test service; chưa đủ password reset và mọi trường UI |
| I.4 | A06–A08: review version, oversight, enrollment/schedule, transfer | Modify/Add; chưa full filter/branch UI |
| I.5–I.6 | A09/A11: Order/Transaction, refund/revenue | Modify; giữ mô phỏng, không gateway/payout; báo cáo chưa full |
| I.7 | AuditLog | Modify; append action thật, before/after chưa toàn bộ |
| II.1–II.4 | T01–T06: studio, versioned course/section/lesson/block, resource pin | Modify; reuse TypingStudio, viewer gọn một số loại |
| II.5–II.6 | T07 QuestionBank + inline stimulus | Modify; chưa standalone reusable stimulus/version table |
| II.7–II.10 | T08: engine chung 5 purpose, snapshot, allowance, Final | Modify; Practice finite; no AI grading; không separate final engine |
| II.11 | T10/T13: học viên/progress, assignment results, reports | Modify; chưa đầy đủ thống kê từng skill |
| III.1–III.2 | Auth/profile V6 + onboarding/profile legacy | Keep/Modify; không migrate business users cũ; chưa browser regression |
| III.3–III.5 | L01/L02: catalogue, entitlement, free/paid mock | Modify; Guest không lộ nội dung riêng qua projection |
| III.6–III.10 | L03: course learning, progress, completion, practice/assessment history | Modify; giữ tự học, context độc lập; chưa E2E |
| III.11–III.12 | Home/Activity legacy + hub schedule group | Keep/Modify; lịch theo khóa, no 1:1 |
| Module bổ sung V5.1 | 11 sidebar tự học/XP/SRS/social/landing/tour giữ source; T09/T11/T12 và ticket/notification | Keep/Modify/Add; không tự cắt chức năng cũ; UI regression chưa xác minh |

Các đề xuất V6 thêm version review, dynamic RBAC, private Q&A, assignment recipients, refund/transfer/ticket và audit. Không khẳng định đã được giảng viên duyệt. Xem `docs/GAPS.md` và traceability để phân biệt triển khai một phần với đủ yêu cầu.

---

## Phụ lục lịch sử — nội dung SCOPE-MAPPING của V5.1

# V5 — đối chiếu chức năng đã nộp và ánh xạ EStudyV3

Căn cứ: tài liệu Nhóm 7 `BB_DoAn_ChucNangtheoDSDK_Nhom7.docx` ngày 14/11/2026; V4 ZIP; EStudyV3 README, use-cases, api-contract và roadmap đã đọc. Tài liệu này là đề xuất phạm vi, không phải xác nhận giảng viên đã duyệt hay kết quả nghiệm thu browser. Giữ React làm frontend và .NET/SQL Server làm backend. Đề xuất **không** xây lại EStudy từ đầu.

| Mục đã nộp | V5 prototype | Việc cần ánh xạ / quyết định |
|---|---|---|
| I.1 Tài khoản quản trị | Portal, hồ sơ/ảnh local | Identity, avatar storage, role gate |
| I.2 Quản lý người dùng | Tạo Student/Teacher, tìm/lọc/phân trang | Admin CRUD, tạo Admin nếu vẫn yêu cầu, thời gian tạo |
| I.3 Vai trò/trạng thái | Khóa, vô hiệu, đổi Student/Teacher, logout phiên bị đổi | EStudy governance; bảo vệ admin cuối, khóa đăng nhập lỗi |
| I.4 Tra cứu khóa/ghi danh | CMS/course review và báo cáo ghi danh | API search/filter/pagination, completed facts |
| I.5 Tra cứu thanh toán | Danh sách đơn local và bộ lọc | Commerce mới hoặc tái sử dụng nghiệp vụ ELP; nếu thầy duyệt bỏ thì loại |
| I.6 Thống kê/doanh thu | Tổng hợp số tiền mô phỏng và ngày UTC+7 | Analytics + payment ledger nếu giữ, weekly/monthly presets/validity |
| I.7 Audit | Nhật ký thao tác | EStudy audit + filter/page, trước/sau và bảo mật |
| II.1 Khu làm việc Teacher | Teacher workspace, lọc khóa sở hữu | EStudy studio/teacher scope |
| II.2 Khóa học | CRUD, giá, chủ đề, gửi duyệt, preview | EStudy Studio/review/publish; thống nhất free/paid |
| II.3 Chương/bài | Nhóm chương, soạn và sắp xếp lesson | Versioned section/lesson, visibility/reorder |
| II.4 Học liệu | Cặp câu, văn bản, URL | EStudy content block & media; audio/video nội bộ |
| II.5 Ngân hàng câu hỏi | MCQ CRUD, copy khi đã dùng, archive | Bổ sung QuestionBank/ExerciseBank hoặc ánh xạ Studio blocks |
| II.6 Ngữ liệu | Văn bản/TTS | Stimulus reusable + upload được kiểm tra nếu giữ yêu cầu gốc |
| II.7 Practice | Studio, câu hỏi, snapshot lượt, xuất bản | Map session practice; bổ sung ngữ cảnh chương/bài và version pin |
| II.8 Assessment | Loại đề, số lượt, deadline, trọng số, ngưỡng | Assessment D08 cần mở rộng; server timer; skill-specific blueprint |
| II.9 Vòng đời Assessment | Độc lập/gắn khóa, copy, retire, giữ snapshot | API concurrency, scope và lifecycle |
| II.10 Final | Loại Final gắn khóa, kiểm tra bài đã xong | Chọn đề hiện hữu, pin final/version, historical completion |
| II.11 Báo cáo học viên | Ghi danh, kết quả đề, đơn theo khóa | UC25 teacher analytics + dữ liệu payment nếu giữ |
| III.1 Đăng ký/phiên | Login/register, confirmation, role check local | UC01/02 Identity + cookies, rate limits, revoke |
| III.2 Hồ sơ | Avatar, tên, level/goal | UC03; profile/avatar endpoint và quyền |
| III.3 Khám phá khóa | Guest catalogue, learner search/filter | UC04 catalogue, server filter/pagination |
| III.4 Ghi danh miễn phí | Idempotent local enrollment | UC06 enrollment/snapshot |
| III.5 Mua khóa | Đơn local thành công/thất bại/hủy | Chốt với thầy: mô phỏng/VNPay sandbox, hoặc bỏ |
| III.6 Học | Typing Studio, học liệu, ghi danh gate | UC07/08/13 session, entitlement, resume |
| III.7 Tiến độ/hoàn thành | Done list, Final, bỏ dấu hoàn thành | Progress projection + historical completion rule |
| III.8 Practice | Bài luyện, đáp án/lời giải, retry | Shared evaluator/practice attempt |
| III.9 Assessment | Autosave, deadline local, giới hạn lượt, submit | Backend Assessment attempts, immutable grading, timeout |
| III.10 Lịch sử điểm | Tổng điểm và skill, không hiện lời giải Assessment | Result/history API, best attempt/retention |
| III.11 Dashboard | Home, điểm đại diện/gợi ý kỹ năng mẫu | Home/read models, gợi ý có đủ chứng cứ và nội dung |
| III.12 Lịch tuần | Ngày UTC+7 và hoạt động từ local results | Engagement/study activity API |

## Module EStudy bổ sung so với văn bản cũ

| Màn hình | Route / UI | EStudy định hướng ánh xạ |
|---|---|---|
| Học qua gõ câu | /go-cau, TypingStudio | Catalog + Session + submit answer |
| Từ vựng, bộ từ, SRS | /tu-vung | Vocabulary entries, bank, collections, due/review |
| Ngữ pháp | /ngu-phap | Grammar projection + shared practice |
| Từ điển | /tu-dien | Internal dictionary search |
| IPA | /phat-am | Phoneme catalogue + approved audio; recording local |
| Đọc/dịch | /luyen-dich-thuat | Reading projection + shared practice |
| Video | /video | Private media playback + captions + exercise |
| Lộ trình, kế hoạch | /lo-trinh | Curriculum + daily plan |
| XP/Streak/tiến độ | Home, /hoat-dong, /ban-be | Engagement ledger; real leaderboard, không dùng seed ranking |
| Kết bạn, bảng tin | /ban-be | D12 social nếu duyệt; mutual request/consent |
| Học cùng giáo viên, lịch chung | /giao-vien?tab=teachers hoặc schedule | Teacher profiles + CourseSchedule theo khóa + Enrollment; không booking 1:1 |
| Giao bài | /bai-duoc-giao | Teacher relationship + assignments |
| CMS | /admin, Nội dung website | Approved public content configuration / Studio; không sửa trực tiếp DB |

## Kế hoạch chuyển API (đề xuất, không phải các endpoint đã xác minh tồn tại)

- Các store `aio-enroll-v5`, `aio-orders-v5`, `aio-bank-v5`, `aio-exams-v5`, `aio-attempts-v5` trong `V5.jsx` thể hiện dữ liệu demo, không phải schema SQL bắt buộc. Tận dụng entities, versioned content, permissions, APIs đã có trước khi thêm bảng.
- Đọc hợp đồng hiện có `docs/architecture/api-contract.md`, `docs/design/route-map.md`, `docs/business/use-cases.md` trên EStudy; khớp DTO và trạng thái. Không tin role, XP, giá, điểm hoặc timestamp từ client.
- Ưu tiên chạy vertical slice Guest → Learner → enrollment → study/assessment → progress; Teacher → course/question/assessment authoring → approve → Learner; Admin → accounts/reports. Thanh toán chỉ thêm nếu được thống nhất.
- Thầy duyệt thay đổi React/API thay Razor/MVC, thống nhất các mục bỏ/thêm/thay thế, số lượng học liệu mẫu, phạm vi mô phỏng VNPay. Không cam kết chức năng production hay số lượng kho từ/video minh họa.

## Điều chỉnh V5.1

- Landing: `Landing51.jsx` và `landing51.css`; dùng CMS `site`/học liệu đã công bố. Guest typing không ghi vào DB khi ánh xạ.
- Learner hub `/giao-vien?tab=teachers|courses|mine|practice|tasks|schedule`, bộ lọc `teacher` là email demo (backend dùng teacherId). Các URL cũ `/khoa-hoc`, `/danh-gia`, `/bai-duoc-giao`, `/hoat-dong`, `/thanh-toan` vẫn hoạt động. Settings `/cai-dat?tab=profile|activity|payments`.
- `CourseSchedule.jsx`, `scheduleModel.js`: store `estudy-course-schedules-v51`; ánh xạ CourseSchedule (Id, CourseId, DaysOfWeek, StartLocalTime, EndLocalTime, TimeZone, Note, MeetingUrl). Teacher ghi trên khóa sở hữu; learner chỉ lấy meeting URL theo enrollment; Admin đọc. Cần server kiểm tra quyền và không trả URL trong projection công khai.
- Assignment: kiểm tra course owner, published lesson, enrollment của từng người nhận. Không cấp enrollment khi mở bài giao.
- V5.1 chỉ là frontend prototype; chưa cập nhật repo EStudyV3.

## V6.2 delta — tự học

7 nhóm chức năng tự học được nâng cấp theo `docs/V6.2-SELF-STUDY.md` (SS01–SS12); mapping service, DTO và bảng logic backend ở `docs/AGENT-INTEGRATION-V6.2.md`. Kết quả QA riêng trong `docs/QA-V6.2.md`. Không thay đổi quyền hoặc phạm vi nghiệp vụ Teacher/Admin của V6.1; không giả định toàn bộ các gap trước đã hoàn tất.
