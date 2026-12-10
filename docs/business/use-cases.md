# Use Cases

Hợp đồng target. [Tiến độ trên main](../delivery/uc-status.md) ghi phạm vi runtime. Teacher phụ trách authoring và có workspace riêng. Creator là vai trò M0 cần đối soát khi chuyển tiếp. Admin thực hiện review theo quyền. [ADR 0002](../architecture/decisions/0002-teacher-guided-learning.md) theo dõi các use case Teacher-guided mới.

## UC-01 — Đăng ký
**Actor:** Guest. **Trigger:** actor chọn đăng ký. **Preconditions:** Email/password/confirm password hợp lệ; display name tùy chọn.

**Main flow / success outcome:** Tạo Identity account + Learner Role + AccountState atomically; tên hiển thị tùy chọn. SMTP gửi link xác thực 24h sau commit; xác thực thành công trước khi đăng nhập UC-02.

**Exceptions / alternate:** Email trùng trả phản hồi chung không tiết lộ account; invalid input trả 400. Lỗi DB rollback; lỗi SMTP giữ account chưa xác thực, cho gửi lại link. CSRF và rate limit bắt buộc. **Rules:** BR-001–004.

## UC-02 — Đăng nhập
**Actor:** Guest/User (email account). **Trigger:** đăng nhập hoặc quên mật khẩu. **Preconditions:** account có email đã xác thực, active, không suspend/lockout khi đăng nhập; Teacher username login/recovery thuộc Teacher Partnership.

**Main flow / success outcome:** Identity kiểm tra credentials; cookie HttpOnly/SameSite=Lax, 8 giờ hoặc 30 ngày nếu Remember Me (mặc định tắt), thời hạn cố định. Logout xóa cookie hiện tại. Kiểm tra SecurityStamp và account state ở request xác thực kế tiếp. Email chưa xác thực dùng resend của UC-01.

**Recovery:** email hợp lệ nhận 204 chung; account đủ điều kiện nhận reset link 30 phút. Reset token được bind user/purpose/stamp; nhập mật khẩu mới + xác nhận theo UC-01; một lần thành công, cập nhật hash/stamp atomically, tất cả phiên cũ mất hiệu lực ở request kế tiếp; gửi email thông báo sau commit, không auto login.

**Exceptions / alternate:** Sai credentials/lockout/unconfirmed/suspended → 401 chung; token sai/hết hạn/đã dùng → 400; IP throttled → 429; account throttled không tiết lộ existence (204). SMTP lỗi không rollback password đã đổi; có thể yêu cầu link mới. CSRF bắt buộc. **Rules:** BR-001–004, AUTH-009/012.

## UC-03 — Thiết lập profile
**Actor:** Learner. **Trigger:** actor chọn thiết lập profile. **Preconditions:** Đã đăng nhập.

**Main flow / success outcome:** Onboarding bắt buộc trước ghi danh/học. Learner tự chọn CEFR A1–C2, goal preset/custom, accent US/UK/null, default 15 phút (5–180), IANA timezone từ browser và ShowName/Anonymous. Chuẩn hóa timezone alias, yêu cầu tự chọn khi không ánh xạ được. Leaderboard dùng opaque alias theo kỳ khi chọn Anonymous. Lưu hồ sơ và sửa trong Settings. Placement Test là extension chưa triển khai. Guest/Learner vẫn mở catalog và preview trước onboarding. Bấm ghi danh chuyển đến wizard, hoàn tất rồi chủ động ghi danh lại. Legacy management vẫn khả dụng.

**Exceptions / alternate:** Input invalid → 400; incomplete profile → 403 khi ghi danh; revision/account conflict → 409, không partial commit. **Rules:** BR-005–007, BR-041/043.

## UC-04 — Khám phá khóa học
**Actor:** Guest/Learner. **Trigger:** actor chọn khám phá khóa học. **Preconditions:** Catalog khả dụng.

**Main flow / success outcome:** Lọc title/level/topic kết hợp AND, slug theo danh mục và phân trang ổn định. Khám phá và preview title-only khả dụng trước onboarding trên active publication hợp lệ. Learning candidate đọc các bản Published. [UC-04 implementation](../delivery/uc04-catalog.md)

**Exceptions / alternate:** Empty/error state. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-012.

## UC-05 — Enroll
**Actor:** Learner. **Trigger:** actor chọn enroll. **Preconditions:** Đã onboarding, active publication hợp lệ và có quyền truy cập.

**Main flow / success outcome:** Tạo một enrollment cho mỗi Learner và version. Supersession giữ quyền học và version của enrollment cũ. Emergency block chặn ghi danh mới và học tiếp trên version bị chặn. Teacher-guided bổ sung ngữ cảnh và quyền theo ADR 0002.

**Exceptions / alternate:** Retry trả enrollment hiện tại. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-019.

## UC-06 — Bắt đầu bài
**Actor:** Learner. **Trigger:** actor chọn bắt đầu bài. **Preconditions:** Enrollment và lesson hợp lệ.

**Main flow / success outcome:** Chọn mode, pin version, activity, rubric và effective threshold, rồi hiển thị activity đầu qua DTO theo mode. Dùng shared idle guard. Target yêu cầu kiểm tra emergency block trước khi cấp quyền truy cập snapshot. [UC-06 activity snapshot](../delivery/uc06-activity-snapshot.md) · [Learning candidate](../delivery/phase3-learning-candidate.md)

**Exceptions / alternate:** Tối đa một Active/Paused session trên cùng EnrollmentId + LessonId. Restart yêu cầu hành động abandon/restart tường minh; giữ lịch sử. Request replay giữ nguyên kết quả. **Rules:** BR-019–020.

## UC-07 — Trả lời câu hỏi
**Actor:** Learner. **Trigger:** actor chọn trả lời câu hỏi. **Preconditions:** Session active, exercise thuộc snapshot.

**Main flow / success outcome:** Validate schema và chấm deterministic. Ghi attempt hợp lệ và trả đúng/sai, điểm, authored feedback cho Study/Practice. Có thể hint nếu cấu hình và reveal làm activity 0 điểm cho phần còn lại của session. Test chỉ trả ACK trước Complete. Instruction bắt buộc cần acknowledge tường minh và có 0 điểm.

**Exceptions / alternate:** Key trùng payload trả kết quả persisted; khác payload trả conflict. Test từ chối attempt mới khi exercise đã final. Schema sai trả 400, không tạo attempt. Emergency block, stale state và session không Active chặn mutation. **Rules:** BR-020–022,059.

## UC-08 — Hoàn thành bài
**Actor:** Learner. **Trigger:** actor chọn hoàn thành bài. **Preconditions:** Session có mọi required activity.

**Main flow / success outcome:** Kiểm required results và acknowledgements; chấm theo latest valid final attempt và threshold đã pin, so sánh trước khi làm tròn. MaxPoints bằng 0 cho score/Passed nullable. Commit result, version-scoped progress và một completion fact atomically. Test chỉ mở kết quả theo hợp đồng sau Complete.

**Exceptions / alternate:** Thiếu activity → conflict; replay trả kết quả cũ, không sinh completion fact thứ hai. Emergency block chặn Complete mới. **Rules:** BR-022–029.

## UC-09 — Tiếp tục bài
**Actor:** Learner. **Trigger:** actor chọn tiếp tục bài. **Preconditions:** Session paused/in progress.

**Main flow / success outcome:** Shared idle guard dùng server clock, cap 120 giây. Explicit resume khôi phục cursor, attempts, snapshot, mode/settings và đặt mốc hoạt động mới. Poll, heartbeat nền và replay không kéo dài hoạt động.

**Exceptions / alternate:** Snapshot bị gỡ khẩn cấp → thông báo. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-020,025.

## UC-10 — Học từ vựng
**Actor:** Learner. **Trigger:** actor chọn học từ vựng. **Preconditions:** Có word entry hợp lệ.

**Main flow / success outcome:** Xem nghĩa/IPA/audio, recall, thêm kho.

**Exceptions / alternate:** Entry đã có → không trùng. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-030–036.

## UC-11 — Ôn từ đến hạn
**Actor:** Learner. **Trigger:** actor chọn ôn từ đến hạn. **Preconditions:** Kho cá nhân.

**Main flow / success outcome:** Lấy due, đánh giá, rate, reschedule, log.

**Exceptions / alternate:** Empty; duplicate không cập nhật hai lần. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-030–035.

## UC-12 — Tra từ điển
**Actor:** Learner. **Trigger:** actor chọn tra từ điển. **Preconditions:** Query hợp lệ.

**Main flow / success outcome:** Search entry/sense có quyền sử dụng; audio tùy chọn. Save qua bank và command UC-10. Replay không đặt lại SRS stage/due của UC-11.

**Exceptions / alternate:** Không tìm thấy; nguồn/license. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-017,030.

## UC-13 — Xem tiến độ
**Actor:** Learner. **Trigger:** actor chọn xem tiến độ. **Preconditions:** Đã đăng nhập.

**Main flow / success outcome:** Đọc progress snapshot, score, activity.

**Exceptions / alternate:** Không có dữ liệu → empty. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-005,026.

## UC-14 — Đặt mục tiêu
**Actor:** Learner. **Trigger:** actor chọn đặt mục tiêu. **Preconditions:** Profile tồn tại.

**Main flow / success outcome:** Đặt daily minutes; timezone.

**Exceptions / alternate:** Invalid range → 400. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-006,041. [Triển khai và kiểm chứng](../delivery/uc14-study-day.md)

## UC-15 — Check-in/thành tích
**Actor:** Learner. **Trigger:** actor chọn check-in/thành tích. **Preconditions:** Đã đăng nhập.

**Main flow / success outcome:** Hiện XP/streak; check-in không thưởng XP.

**Exceptions / alternate:** Duplicate day không tăng. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-037–044. [XP E01](../delivery/uc15-xp-ledger.md) · [Study day E02](../delivery/uc14-study-day.md) · [Bảng xếp hạng E03](../delivery/uc15-leaderboard.md)

## UC-16 — AI hỗ trợ
**Trạng thái:** Hoãn runtime M0–M7. BR-053–058 lưu yêu cầu kiến trúc tương lai. Bài có đáp án cố định dùng evaluator deterministic (BR-059). [P-12](../architecture/database/policies-rollout.md#54-ai--deferred-architecture-only-approved)

## UC-17 — Review/report
**Actor:** Learner. **Trigger:** actor chọn review/report. **Preconditions:** Active/Completed enrollment để review; course đang hiển thị để report.

**Main flow / success outcome:** Một review trên mỗi Learner + logical course, rating 1–5, body tùy chọn. Public rating aggregate/count. Report có typed logical course target và reason.

**Exceptions / alternate:** Withdrawn-only giữ review cũ và không được cập nhật. Report sai hoặc target ẩn/ngoài scope trả 404. Intake kiểm tra rate limit, request key và fingerprint. **Rules:** BR-048–052.

## UC-18 — Tạo course
**Actor:** Creator. **Trigger:** actor chọn tạo course. **Preconditions:** content.create.

**Main flow / success outcome:** Tạo course identity + draft version với title và level bắt buộc; Summary (≤2000 ký tự) và Objective (≤1000 ký tự) tùy chọn, để trống thì lưu null; Topics tối đa 3, khác nhau, chỉ chọn từ danh sách có sẵn (grammar, vocabulary, speaking, listening, reading, writing, pronunciation, travel).

**Exceptions / alternate:** Invalid title/level → 400; topic không có trong danh sách, trùng topic hoặc quá 3 topic → 400 (`content.invalid_topic`). Khi lỗi không commit trạng thái dở dang. **Rules:** BR-010,013.

## UC-19 — Tổ chức section/lesson
**Actor:** Creator. **Trigger:** actor chọn tổ chức section/lesson. **Preconditions:** Owner + draft (Draft/ChangesRequested).

**Main flow / success outcome:** Thêm section (title bắt buộc ≤160 ký tự, objective tùy chọn ≤1000 ký tự); đổi tên/mục tiêu section; thêm bài vào một section; sửa title/instruction của bài; reorder section trong version và reorder bài trong section bằng danh sách id đã xếp (server gán lại position 1..n); chuyển bài sang section khác (kèm vị trí mới, bỏ trống = cuối section đích). Bài thêm không chỉ section vào section mặc định "Bài học" (tự tạo khi cần; migration tạo sẵn cho version đã có bài). Position liên tục 1..n trong mỗi version (section) và trong mỗi section (bài).

**Exceptions / alternate:** Version InReview/Approved/Published → 409 `content.not_editable`; section/bài không tồn tại → 404 `content.not_found`; danh sách reorder thiếu/thừa/trùng id → 400 `content.invalid_order`; vị trí chuyển ngoài khoảng → 400 `content.invalid_position`; revision cũ → 409 `content.stale_revision`. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-008–009,047.

## UC-20 — Tạo exercise
**Actor:** Creator. **Trigger:** actor chọn tạo exercise hoặc đoạn text trong một bài. **Preconditions:** Owner + draft (ChangesRequested cũng sửa được).

**Main flow / success outcome:** Bài gồm các block theo thứ tự: instruction block chứa text, exercise block chứa prompt và gắn một exercise. Tạo instruction block: nhập text (≤4000) → thêm vào cuối bài. Tạo exercise: chọn type (mcq, fill-blank, typing), nhập prompt theo schema của type, đáp án, feedback (tùy chọn, ≤2000), points (1–100, mặc định 1), required (mặc định có); hệ thống validate schema → tạo exercise block cuối bài + exercise (evaluator version ghim theo type, vd `mcq/1`) → trả về course kèm blocks để Studio preview (xem như learner: ẩn đáp án; creator vẫn xem được đáp án trong Studio). Lesson mới tạo luôn có instruction block đầu tiên từ instruction; instruction cũ (cột đơn) đã chuyển thành block đầu tiên bằng migration, cột cũ bỏ.

**Exceptions / alternate:** Invalid schema (MCQ <2 lựa chọn, đáp án đúng không thuộc options, fill-blank thiếu blank hoặc đáp án không đủ số blank, typing thiếu đáp án mẫu; type lạ; points ngoài 1–100) → 400 `content.invalid_exercise`, không lưu. Lesson không tồn tại → 404 `content.not_found`. Version khóa (InReview trở đi) → conflict. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-011.

## UC-21 — Quản lý media
**Actor:** Creator. **Trigger:** actor chọn quản lý media. **Preconditions:** Owner/rights.

**Main flow / success outcome:** Upload, validate type/size/license, attach.

**Exceptions / alternate:** Quarantine hoặc lỗi upload. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-017.

## UC-22 — Preview
**Actor:** Creator. **Trigger:** actor chọn preview. **Preconditions:** Owner/authorized.

**Main flow / success outcome:** Render draft bằng engine thật, không progress/XP.

**Exceptions / alternate:** Invalid block cảnh báo. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-011,037. Xem [ghi chú triển khai UC-22](../delivery/uc22-draft-preview.md) (Draft, chưa hoàn thành tích hợp UC-07).

## UC-23 — Gửi xét duyệt
**Actor:** Creator. **Trigger:** actor chọn gửi xét duyệt. **Preconditions:** Owner, hợp lệ.

**Main flow / success outcome:** Chuyển InReview, tạo review request.

**Exceptions / alternate:** Thiếu content/đáp án → conflict. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-008,045,047.

## UC-24 — Cập nhật version
**Actor:** Creator. **Trigger:** actor chọn cập nhật version. **Preconditions:** Owner, Published exists.

**Main flow / success outcome:** Clone Draft cùng logical course ID và physical IDs mới. Giữ logical lesson/section identity theo learning objective và provenance. Duyệt lại rồi atomically chuyển active publication. Giữ version đã pin cho Learner cũ.

**Exceptions / alternate:** Owner/provenance mơ hồ vào remediation. Emergency takedown có quyền, reason, audit và resolution riêng. **Rules:** BR-014–016. [Triển khai và kiểm chứng](../delivery/uc24-versioning.md#emergency-takedown)

## UC-25 — Analytics
**Actor:** Teacher. **Trigger:** actor chọn analytics. **Preconditions:** Account active, grant hiện hành và thuộc ownership/assignment scope.

**Main flow / success outcome:** Completion rate trên started sessions và error rate trên final graded outcomes, phân theo version pin, tối đa 12 tháng UTC đã đóng. Dùng sealed aggregate release với ít nhất 5 Learner khác nhau trên mỗi denominator.

**Exceptions / alternate:** Suppress cohort dưới ngưỡng; chỉ trả aggregate DTO. Tutoring progress dùng hợp đồng riêng theo ADR 0002. **Rules:** BR-052.

## UC-26 — Kiểm tra nội dung
**Actor:** Admin. **Trigger:** actor chọn kiểm tra nội dung. **Preconditions:** admin.access + content.review.

**Main flow / success outcome:** Xem hàng chờ, nội dung/version; assignment nếu có.

**Exceptions / alternate:** Không được sửa trực tiếp. Khi lỗi không commit trạng thái dở dang. **Rules:** AUTH-010–011.

## UC-27 — Duyệt/trả lại/xuất bản
**Actor:** Admin. **Trigger:** actor chọn duyệt/trả lại/xuất bản. **Preconditions:** Permission hiện hành; actor và linked identities liên quan không nằm trong author hoặc contributor history của version.

**Main flow / success outcome:** Approve hoặc return với reason trên đúng revision và review round. Publisher độc lập có grant riêng và cần approval còn hiệu lực. Commit audit và chuyển active publication atomically.

**Exceptions / alternate:** Stale/self-review/invalid state → conflict. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-012,018,046.

## UC-28 — Quản lý role/user
**Actor:** Admin. **Trigger:** actor chọn quản lý role/user. **Preconditions:** Effective capabilities từ DB, scope và grant theo action. Role management/delegation giai đoạn đầu dành cho Super Admin hợp lệ.

**Main flow / success outcome:** Create/edit role từ catalogue application, assign/revoke trong giao của effective grants và grantable scope, suspend/reinstate có lý do. Serialize mutation, đọc lại actor/target và bảo vệ Super Admin hợp lệ cuối cùng; audit atomically.

**Exceptions / alternate:** Escalation hoặc last super admin → deny. Khi lỗi không commit trạng thái dở dang. **Rules:** AUTH-005–009.

## UC-29 — Xử lý report
**Actor:** Admin. **Trigger:** actor chọn xử lý report. **Preconditions:** Quyền hiện hành theo action và report scope. Assignee active và đủ authority.

**Main flow / success outcome:** Scope queue trước count/filter/page; assign hoặc reassign có audit; investigate dưới Assigned; assignee đủ quyền resolve hoặc dismiss, chốt terminal state. Unpublish là thao tác có grant và audit riêng.

**Exceptions / alternate:** Reason required; concurrent update. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-050–051.

## UC-30 — Cấu hình/thống kê
**Actor:** Admin. **Trigger:** actor chọn cấu hình/thống kê. **Preconditions:** system.configure/analytics.read.

**Main flow / success outcome:** Đọc aggregate Enrollment/Session theo committed facts và scope, UTC [from,to), mặc định 7/30 ngày và custom tối đa 90 ngày. Lát cắt cấu hình bắt đầu với global pass threshold 80%, version Draft/Approved/Active/Retired. Kích hoạt atomically cùng audit; consumer giữ policy đã pin.

**Exceptions / alternate:** Không quyền → deny. Khi lỗi không commit trạng thái dở dang. **Rules:** AUTH-004,008.

## Extension Use Cases Phase 2

Các UC-X là hợp đồng target. Chỉ mở runtime sau khi dependencies và decisions trong bảng đạt. Các UC-01–30 giữ numbering và acceptance. [Feature parity](../product/feature-parity.csv) · [API](../architecture/api-contract.md#phase-2-api-gap-inventory)

| UC | Actor / precondition | Luồng và outcome | Lỗi và acceptance |
|---|---|---|---|
| UC-X01 Curriculum | Learner chọn published path, chapter hợp lệ. D03. | Chọn path → chapter → start eligible item qua UC-05/06 → ghi tiến độ từ pinned committed learning facts. | Invalid/foreign item denied, same lesson via module không thêm fact/XP, giữ historical pin. E2E-17. |
| UC-X02 Daily Plan | Learner own profile và study day, D04. | Load hoặc explicit generate → ordered task → route thật → hoàn thành qua engine → plan reload từ facts và optional regenerate authority. | Concurrent generate cùng day một plan, stale item availability, partial/empty, estimate không đổi active-time. E2E-16. |
| UC-X03 Learning settings | Learner own Enrollment và supported resource, D05. | Setup → chọn eligible interaction/difficulty → start/commit snapshot → restore same settings khi resume. | Unsupported combo fail trước mutation, query thay đổi không nới rubric. E2E-18. |
| UC-X04 Vocabulary collection | Learner có quyền đọc collection/source P-14. | List → group → học bằng flashcard/exercise → explicit Add → common bank → due review. | Foreign combination denied, repeated sense across groups dedup. E2E-19. |
| UC-X05 Assessments | Learner own published AssessmentVersion, D08. | Chọn placement hoặc level-up → explicit start → common evaluator → result/history → optional separately authorized CEFR transition. | Lesson Test không thay level, invalid versions/attempts denied, retake/threshold policy and no early answer. |
| UC-X06 Teacher-guided join/read/end | Active Teacher, available offering and published version, active Learner with completed profile. T01–T08/D01 và A04 prerequisite. | Approved public profile → choose offering → Learner confirms scope/version → reuse/enroll plus active relation atomically → common learning → Teacher scoped progress → withdraw/end, keep history. | Scope/current permission/MFA for relevant Admin actions, hidden/stale/capacity/concurrency/no raw history, suspend/order of revocation. E2E-13/22/25. |
| UC-X07 Assignment | Active exact relationship and authority, D02, eligible published pinned lesson. | Teacher creates assignment → Learner opens lesson → engine commits result → task progress derived → optional cancel/reassign per policy. | Before-assignment and before-activation history private, revoke denies Teacher, no extra XP. E2E-21. |
| UC-X08 Module practice extensions | Eligible content and approved rights. | Browse approved IPA/Reading/Video resources → detail → sample playback/self-practice or authorized shared deterministic exercise. | No semantic automatic grades, no asset access after takedown, unsupported microphone/caption fallback. E2E-08/23/24. |
| UC-X09 Social/feedback | D12/D13 approved visibility and moderation, logged-in for writes. | Search/share approved profile or scoped friend request. Product feedback has separate contract from reports. | No raw account IDs, no rank linking, view hidden immediately, rate limits/dedup. E2E-25. |
| UC-X10 Legal/privacy requests | Approved locale/version and owner-authorized privacy operations D16. | Legal index → effective version, optional verified privacy request → scoped action/audit. | Hidden account data and records preserved according to legal hold/approved retention, no automatic purge. M7 readiness. |
