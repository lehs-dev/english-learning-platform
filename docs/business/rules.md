> **Tài liệu V3 lịch sử: chính sách demo mới 07/12/2026 ưu tiên.** Xem [DEMO-FIRST](../integration/DEMO-FIRST.md) và [rào RAM 16 GB](../integration/RESOURCE-LIMITS-16GB.md). Production/upgrade/security/full-test gates không bắt buộc cho local demo. Không chạy cả solution/CI matrix trên máy chủ dự án; chỉ reset DB demo local đã xác minh. Nội dung lịch sử giữ làm evidence/reference.

# Business Rules — target

Các quy tắc dưới đây ghi nhận policy EStudy đã duyệt ngày 03/12/2026 và giữ nguyên ID truy vết. Ngoại lệ hoặc tham số còn mở được nêu tại mục tương ứng. Xem [trạng thái runtime theo UC](../delivery/uc-status.md) và [policy rollout](../architecture/database/policies-rollout.md).

## Account & identity

| ID | Quy tắc |
|---|---|
| BR-001 | Email normalized duy nhất, constraint DB; đăng nhập qua Identity. |
| BR-002 | Account bị khóa/vô hiệu không được thực hiện hành động xác thực. |
| BR-003 | Guest chỉ preview, không lưu tiến độ account. |
| BR-004 | Account có nhiều role. |
| BR-005 | Chỉ quyền phù hợp mới được xem dữ liệu riêng tư. |
| BR-006 | User cập nhật profile/preferences của mình. |
| BR-007 | Consent gửi nội dung cá nhân sang AI bên ngoài thuộc thiết kế tương lai của UC-16. |

## Content

| ID | Quy tắc |
|---|---|
| BR-008 | Target course phải có ≥1 section và ≥1 lesson; starter tối giản ≥1 lesson trước submit. Bài thêm không chỉ section vào section mặc định "Bài học" (tự tạo khi cần; migration tạo sẵn cho version đã có bài). |
| BR-009 | Lesson thuộc đúng một section của cùng course version; position liên tục 1..n trong mỗi section; section có position liên tục 1..n trong version. Không xóa section/lesson trong UC-19. |
| BR-010 | Course có title và level bắt buộc; Summary (≤2000 ký tự) và Objective (≤1000 ký tự) tùy chọn; Topics tối đa 3, khác nhau, chỉ từ danh sách có sẵn. Lesson có trình độ, mục tiêu và loại nội dung. |
| BR-011 | Exercise phải hợp lệ theo schema và có evaluator/đáp án nếu bắt buộc. Ba loại UC-20: mcq (≥2 lựa chọn, ≥1 đáp án đúng thuộc options), fill-blank (prompt có ≥1 blank `___`, đáp án cho đủ blank), typing (có đáp án mẫu). Points 1–100 (mặc định 1); required mặc định có; feedback tùy chọn ≤2000. Bài là danh sách block theo thứ tự; instruction block chứa text, exercise block chứa prompt và gắn một exercise (evaluator version ghim lúc tạo). Đáp án đúng không lộ trong API học. |
| BR-012 | Catalog, preview công khai và enrollment mới dùng active published version có approval hợp lệ. |
| BR-013 | Teacher chỉ sửa nội dung thuộc quyền sở hữu/phạm vi được cấp; chỉ Admin phân công Teacher vào course khác. |
| BR-014 | Sửa nội dung Published phải tạo version mới; snapshot cũ bất biến. |
| BR-015 | Version mới phải qua review trước khi thay thế publication. |
| BR-016 | Supersession giữ quyền học trên version cũ. Emergency takedown chặn quyền tiếp tục học, giữ lịch sử và áp dụng workflow xử lý riêng. Cả hai bảo toàn content có lịch sử học. |
| BR-017 | Teacher xác nhận quyền dùng nội dung và media. Chỉ dùng nội dung tự biên soạn hoặc nguồn đã xác minh quyền. |
| BR-018 | Chặn author, historical contributor và linked identities liên quan approve, return hoặc publish version đó. |

### Logical identity, publication và review

- Clone giữ logical course ID và cấp physical section/lesson/block/exercise IDs mới. Giữ logical lesson ID khi learning objective giữ nguyên, ví dụ sửa typo, đổi ví dụ tương đương hoặc reorder. Khi đổi learning objective đáng kể, cấp logical lesson ID mới với reason và review. First section XP cần stable logical section ID. Teacher không tùy ý thay logical IDs để tạo thêm XP.
- Backfill logical identity và ownership từ provenance đáng tin cậy. Ambiguous owner, orphan hoặc conflicting author phải dừng phần backfill liên quan và có báo cáo remediation. Title không đủ làm căn cứ. Enrollment cũ luôn pin version đã chọn.
- Ordinary supersession chuyển active publication atomically, duy trì đúng một version active mỗi logical course có publication. Learner đã enroll version cũ được bắt đầu session mới, resume, submit và complete trên snapshot đã pin.
- Emergency takedown cần grant riêng, reason, audit và access-block state/classification rõ ràng. Khi bị block, từ chối new enrollment, new session, resume, submit, complete và truy cập nội dung/asset bị block. Giữ results và learning history, giới hạn nội dung hiển thị theo privacy/legal constraints. Xử lý khôi phục hoặc kết thúc qua resolution workflow được audit.
- Submit khóa chỉnh sửa và mở review round. Return cần reason, cho phép sửa và tạo round mới khi resubmit. Closed round và contributor provenance được lưu bất biến hoặc có lịch sử xác minh được. Current assignment và contributor history là hai kiểm tra độc lập. Approval áp dụng đúng round/revision. Publish cần Admin grant và độc lập với author/contributors, kể cả khi đã có approval độc lập. Reviewer assignment là tùy chọn ở MVP, có kiểm tra scope khi bật. Chặn clone API cho tới khi publication invariant đạt nghiệm thu.

### Quyền nội dung và media

- Kiểm quyền tái sử dụng riêng cho nghĩa, IPA, ví dụ và audio. Provider/dataset phải được duyệt và xác minh quyền trước khi ingest hoặc gọi provider. Synthetic fixtures dùng cho test. Giữ license evidence nội bộ và công khai attribution theo yêu cầu nguồn. Khi thiếu audio, hiển thị fallback.
- Lưu media ở private object storage với immutable key/hash. Validate bytes, type và size thực trên server. Mức khởi điểm cần kiểm hạ tầng, resource và codec là JPEG/PNG/WebP 10 MB, MP3 hoặc audio được duyệt 20 MB và MP4/WebM 100 MB nếu triển khai video. Chốt provider, region, quota, retention và scanner bằng ADR trước khi bật dịch vụ.
- Media đi qua PendingScan, Ready hoặc Quarantine. Scanner lỗi/timeout không tạo Ready. Attach chỉ dùng Ready asset đúng quyền. Quarantine sau publish chặn bytes, giữ snapshot metadata và dùng fallback. Entitlement kiểm theo owner/reviewer/Learner, version và preview contract dành cho Guest. Video có lời cần captions/transcript và ảnh thông tin cần alt text. Retry, compensation, cleanup và reconciliation bảo toàn referenced assets.

## Learning

| ID | Quy tắc |
|---|---|
| BR-019 | Enroll version trước khi lưu session/progress; preview không tạo progress. |
| BR-020 | Session gắn learner, enrollment, lesson version, exercise snapshot. |
| BR-021 | Submission gắn session/exercise và idempotency key. |
| BR-022 | Complete khi mọi required activity đã hoàn tất. |
| BR-023 | Completed độc lập Passed. |
| BR-024 | Threshold mặc định 80%. Thứ tự là lesson > CourseVersion > versioned global policy. Teacher có quyền chỉ chỉnh override ở Draft thuộc scope. Session pin effective threshold, source và policy version. So earned/max × 100 trước làm tròn. Khi max = 0, score và Passed là null. |
| BR-025 | Tối đa một Active/Paused session mỗi enrollment + lesson. Học lại tạo session mới qua explicit abandon/restart hoặc sau terminal state. Chọn final attempt hợp lệ mới nhất theo mode và AttemptNumber server cấp. |
| BR-026 | Không hồi tố điểm khi sửa version/đáp án. |
| BR-027 | Chỉ tính active study interval; sau 120 giây không có tương tác học hợp lệ, tự Pause và ngừng tính thời gian; giữ câu trả lời, resume có chủ ý; không tin thời lượng client. |
| BR-028 | Commit result, version-scoped progress và một completion fact mỗi session trong cùng transaction trước success. |
| BR-029 | Retry cùng key không tạo thêm kết quả/XP; khác payload cùng key → 409. |

### Learning modes, evaluator và scoring

Xem [ADR-0003](../architecture/decisions/0003-learning-attempt-modes.md) về contract theo mode và tương thích với quy tắc latest attempt trước đó.

| Hành vi | Study và Practice | Test |
|---|---|---|
| Feedback khi submit | Trả correctness, điểm và authored feedback | Chỉ ACK, ẩn correctness, điểm và rubric trong lúc làm. Trả result/feedback theo Completion contract. |
| Hint/reveal | Hint khi exercise có cấu hình và giữ nguyên điểm. Reveal ghim state, đưa earned của activity về 0 và loại perfect dù retry. | Không hint hoặc reveal. |
| Final attempt | Cho retry trước Complete. Chọn final attempt hợp lệ có AttemptNumber cao nhất do server cấp. | Lát đầu chỉ có một final attempt mỗi exercise. Replay idempotent trả persisted response theo lifecycle và access policy. |

- Required instruction cần explicit acknowledge. Instruction không tính điểm. Required scored activities cần final result. Completed session bất biến. Preview và Guest demo dùng cùng renderer/evaluator nhưng không tạo enrollment, progress, XP hoặc learning attempts.
- P-13 dùng evaluator deterministic theo version. Chuẩn hóa Unicode NFC, trim và collapse whitespace, giữ case, punctuation và diacritics mặc định. Chỉ cho case/punctuation override theo config đã duyệt. MCQ dùng stable option IDs. MCQ, fill-blank và typing v1 chấm all-or-nothing. Partial credit được hoãn. Invalid schema/input trả 400 và không tạo attempt, phiên bản schema/evaluator lạ fail closed. Đáp án hợp lệ nhưng sai tạo final attempt 0 điểm. Bảo vệ answer key và rubric theo mode, gồm cả trước submit. Learner và Studio Preview dùng chung evaluator và renderer.
- Hoàn thành độc lập với đạt ngưỡng. Giữ precision nhất quán, làm tròn ở bước hiển thị. Progress giữ `HasPassed` theo ever-passed và `BestScore` theo điểm tốt nhất của version. Activity history lấy Completed sessions. Learner chưa onboarding vẫn xem được Progress rỗng. Completion replay trả persisted result và lịch sử cũ giữ nguyên.

### Session lifecycle và active time

Accepted answer, acknowledge và tương tác học hợp lệ làm mới `LastActivityAt`. Background heartbeat, read, poll và replay không làm mới mốc. Shared idle guard theo server clock áp dụng cho read/start/replay/resume/submit/complete. Đến 120 giây idle, auto-pause và dừng cộng thời gian. Explicit resume đặt lại mốc hoạt động và khôi phục cursor, mode/settings, snapshot và attempts. Session bỏ dở giữ history và chỉ abandon theo hành động có chủ ý.

Active interval lấy từ server-observed events, cap delta và loại phần trùng giữa lesson/thiết bị cùng Learner. Chốt validated activity signal cho instruction/video dài dựa trên event, không nhận duration do client khai. Test boundary dùng fake clock.

## Retention

| ID | Quy tắc |
|---|---|
| BR-030 | Kho từ thuộc learner. |
| BR-031 | Unique learner + entry/sense. |
| BR-032 | Lịch ôn riêng mỗi learner entry. |
| BR-033 | Rating quyết định lịch tiếp theo theo policy version. |
| BR-034 | Từ thuộc vẫn ôn tiếp. |
| BR-035 | Cho phép ôn trước hạn; không thưởng XP due cho early review. |
| BR-036 | Complete bài có thể thêm entry đã cấu hình, không trùng. |

UC-10 sở hữu canonical entry/sense identity, vocabulary bank schema và idempotent save. Add/replay giữ nguyên stage/due của entry đã tồn tại. UC-11 sở hữu review log và scheduling integration. UC-12 dùng chung read/save contract và quyền nguồn theo BR-017.

P-05 giữ stage 0–6 với intervals 1/3/7/14/30/60/90 ngày. Entry mới stage 0, due now. Again về stage 0 và due sau 10 phút. Hard −1, Good +1, Easy +2, clamp trong 0–6. Due khi `DueAt <=` server UTC now. Early review vẫn reschedule. Commit schedule và review log atomically, pin policy version và lưu rating, old/new stage/due. Giữ contract P-05/v1 khi nối versioned storage. FSRS thuộc quyết định riêng.

## Engagement

| ID | Quy tắc |
|---|---|
| BR-037 | Chỉ activity học hợp lệ có XP. |
| BR-038 | First completion XP chỉ một lần theo logical lesson + learner, không farm version mới. |
| BR-039 | Backend tính XP; ledger unique source. |
| BR-040 | Streak tăng tối đa một lần mỗi ngày học. |
| BR-041 | Study day theo timezone IANA profile; không hồi tố khi đổi timezone. |
| BR-042 | Bỏ lỡ một ngày reset; check-in đơn thuần không phải study day. |
| BR-043 | Learner đủ điều kiện tham gia leaderboard ngày/tuần/tháng/all-time với ShowName mặc định hoặc Anonymous. MVP chỉ Learner đã xác thực được xem. |
| BR-044 | Fraud exclusion cần permission riêng, reason và audit. |

### XP, daily goal và streak

| Nguồn XP | XP | Điều kiện |
|---|---:|---|
| First lesson completion | +20 | Completed lần đầu theo Learner + logical lesson, kể cả fail. |
| First perfect | +10 | Earned bằng max chính xác, max > 0, không reveal. Có thể nhận từ retake nếu chưa nhận. |
| Due successful SRS | +2 | Hard/Good/Easy ở thời điểm due. Early review, Again và check-in không thưởng. |
| First daily goal | +15 | Lần đầu đạt goal đã pin của study day. |
| First section completion | +50 | Có stable logical section ID. Completed mọi required lesson, Passed không phải điều kiện. |

Award chỉ từ committed server facts. Unique source keys và transaction bảo đảm một business effect. Retake hoặc clone cùng logical identity không cấp lại. Backfill lịch sử cần policy riêng. Reversal dùng negative ledger entry liên kết original grant và giữ bản ghi grant bất biến.

Qualified day có lesson Completed hoặc due successful SRS. Streak độc lập daily goal. Check-in và mở app không đủ điều kiện. Gap reset streak, chưa có streak freeze. Study day dùng IANA timezone của Learner, pin timezone và goal cho ngày hiện tại, thay đổi áp dụng ngày kế tiếp. Split intervals theo local midnight bằng timezone library, xử lý DST và ambiguous/skipped midnight. Dùng server clock, committed facts và interval đã deduplicate.

### Leaderboard

Kỳ half-open theo `Asia/Ho_Chi_Minh`, tuần bắt đầu Thứ Hai. Dùng committed ledger, reversal sau kỳ điều chỉnh kỳ của original grant. Competition ranking 1,2,2,4, tie-break ổn định chỉ dùng cho pagination. Có thể bỏ Learner 0 XP. Suspended Learner tạm loại khỏi projection và top rank không nhận thêm XP.

ShowName dùng display name đã chọn và fallback ẩn danh nếu thiếu. Anonymous dùng opaque random alias ổn định trong kỳ. Không expose internal user ID, email, legal name hoặc nickname tùy chỉnh ở Anonymous MVP. Privacy change có hiệu lực ở query tiếp theo, giữ XP và rank.

## Governance

| ID | Quy tắc |
|---|---|
| BR-045 | Teacher permission phải được cấp trước submit; Learner xin làm đối tác Teacher qua form trong Settings, đăng ký không tự cấp quyền. |
| BR-046 | Admin trả lại nội dung phải có lý do. |
| BR-047 | Không sửa version InReview. |
| BR-048 | Active hoặc Completed enrollment đủ điều kiện tạo/sửa review. Withdrawn-only giữ review cũ, từ chối tạo/sửa. |
| BR-049 | Một review mỗi Learner + logical course, kể cả khi có version mới. |
| BR-050 | Report có trạng thái, assignee và outcome. |
| BR-051 | Unpublish/moderation ghi audit. |
| BR-052 | Teacher chỉ xem analytics tổng hợp nội dung thuộc phạm vi được cấp; không lộ dữ liệu riêng tư. |

### Course reviews và reports

- Review rating 1–5, body tùy chọn tối đa 2.000 ký tự. MVP công khai aggregate/count và giữ Learner identity/raw body riêng tư. SQL uniqueness, revision và idempotency áp dụng cho tạo/cập nhật. Rate limit khởi điểm 10 thao tác/10 phút/tài khoản cần xác minh.
- Learner report logical course đang visible kể cả chưa enroll. Target có type và FK hợp lệ. Wrong/hidden/out-of-scope trả 404. Reason bắt buộc, tối đa 2.000 ký tự. Rate limit khởi điểm 5 report/10 phút/tài khoản cần xác minh. Report user được hoãn tới khi có discoverability/abuse policy.
- Moderation dùng Open, Assigned, Resolved và Dismissed. Investigate là action/audit dưới Assigned. Assignee phải active, có current grants và scope. Moderator có grant tương ứng assign/reassign và audit. Assignee đủ quyền kết thúc case, ghi reason/outcome/resolvedAt theo transition. Terminal states bất biến. Intake và moderation có request keys/fingerprint riêng. Queue áp scope trước count/filter/page, ẩn reporter PII/raw reason. Detail redaction theo moderator scope. Audit loại raw reason/outcome. Unpublish là action và grant riêng. UC-17 sở hữu shared aggregate/migration, UC-29 sở hữu moderation transitions.

### Teacher analytics

Completion rate = completed sessions / started sessions. Error rate = final incorrect graded outcomes / final graded outcomes theo latest final attempt. Resume/replay không tăng denominator. Explicit retake tính là session mới. Aggregate theo pinned CourseVersion, tối đa 12 tháng UTC đã đóng gần nhất. Suppress từng denominator dưới 5 distinct Learners. Chỉ phát hành sealed aggregates có differencing safeguards. Không trả exact small counts, raw answers, email, Learner IDs hoặc session IDs, không mở arbitrary filters/drilldown/cohort unions.

Teacher active cần current grant và ownership hoặc assignment scope. Creator legacy không tự nhận analytics permission. Quyền xem từng Learner chỉ dựa trên learning relationship còn hiệu lực, course scope và policy dữ liệu được duyệt riêng. Xem [authorization](authorization.md).

### Admin analytics, versioned policy và privacy

- UC-30 read-only dùng committed enrollment/session facts cho new enrollment, started/completed sessions và active Learners khi có nguồn phù hợp. Cửa sổ UTC `[from,to)`, mặc định 7/30 ngày, custom tối đa 90 ngày. Yêu cầu `admin.access` + `analytics.read` với explicit scope. MVP chỉ aggregate, không PII/drilldown. XP/SRS/Progress metrics nối sau.
- UC-30 versioned policy allowlist global pass threshold mặc định 80%. Validate schema/bounds. Lifecycle Draft/Approved/Active/Retired, payload/history bất biến sau approval. Một active version mỗi policy type, activation ngay và atomic cùng audit, giữ policy đã pin cho consumers hiện hữu. Lát đầu giữ XP amounts, SRS intervals, idle 120s cố định. Scheduler, arbitrary policy editor, tùy chỉnh bảo mật RBAC/MFA và AI runtime ngoài lát cắt.
- Giảm dữ liệu thu thập. Export/delete request cần xác minh identity. Approved workflow xóa credentials và PII không cần thiết, chỉ giữ pseudonymous facts có căn cứ. Audit append-only theo retention phù hợp. Teacher không mặc nhiên xem PII Learner. Log loại secrets/raw credentials. Trước public cần chốt thị trường triển khai, độ tuổi, nghĩa vụ privacy, retention, backup deletion và legal hold. Automatic purge chờ policy đã duyệt.

## AI — future architecture only, chưa triển khai M0–M7

Các BR-053–059 cho AI là hợp đồng dự kiến khi tích hợp được duyệt sau này; không yêu cầu provider, runtime hay migration AI hiện tại. BR-059 deterministic grading vẫn áp dụng ngay cho đáp án xác định.

| ID | Quy tắc |
|---|---|
| BR-053 | AI-generated content qua kiểm tra con người trước publish. |
| BR-054 | AI feedback ghi rõ tự động, rubric và model/policy version. |
| BR-055 | AI không đổi đáp án published. |
| BR-056 | Quota/rate limit cấu hình server. |
| BR-057 | Lỗi AI không tự chấm sai; pending/retry hoặc alternative. |
| BR-058 | Minimize PII, không ghi prompt chứa secret vào log. |
| BR-059 | Đáp án xác định chấm deterministic, không LLM. |

## Authorization rules
| ID | Quy tắc |
|---|---|
| AUTH-001 | Account nhiều role |
| AUTH-002 | Role chứa nhiều permission |
| AUTH-003 | Effective grants là union của role active; không explicit deny trong MVP |
| AUTH-004 | Default deny |
| AUTH-005 | Giai đoạn đầu chỉ Super Admin có grant `roles.manage` hoặc `roles.assign` tương ứng quản lý/delegate role. Application sở hữu catalogue. |
| AUTH-006 | Chặn tự nâng quyền trực tiếp và gián tiếp. Grant trong explicit grantable scope và effective permissions của actor. Chưa hỗ trợ transitive delegation. |
| AUTH-007 | Security mutation serialize, re-read actor/target/hậu trạng thái trong transaction và giữ ít nhất một Super Admin hợp lệ. |
| AUTH-008 | Ghi audit các thay đổi quyền |
| AUTH-009 | Thu hồi quyền có hiệu lực từ request kế tiếp; kiểm tra DB/cached version có invalidation |
| AUTH-010 | Ownership và resource eligibility riêng biệt với permission |
| AUTH-011 | Chặn author, historical contributor và linked identities liên quan approve/return/publish. |
| AUTH-012 | Frontend hide chỉ UX; backend bắt buộc check |

### Teacher partnership — target bổ sung

Learner nộp form trong Settings. Xem [điều kiện nộp, xét duyệt, cấp tài khoản và activation](authorization.md#teacher-partnership). Teacher Partnership thiết lập account kind và partner provenance. Quyền đọc tiến độ Learner chỉ phát sinh qua learning relationship đã duyệt trong phạm vi khóa học được hướng dẫn.

### UC-01 — owner-approved registration policy (03/12/2026)

Guest đăng ký chỉ tạo Learner, email và password/confirmation bắt buộc, display name tùy chọn (không phải họ tên pháp lý). Password 8–128 ký tự, uppercase/lowercase/digit/special; confirm phải khớp. Email unique normalized, xác thực bằng link 24h trước login; resend generic để tránh enumeration. SMTP cấu hình linh động, Mailpit local. Không cấp Teacher/Admin từ đăng ký. Không tự tạo profile onboarding; không gửi credentials hoặc token vào log. Xem [UC-01 notes](../delivery/uc01-registration.md).

### UC-02 — chính sách đăng nhập/khôi phục đã duyệt (03/12/2026)

- Kế thừa xác thực email 24 giờ UC-01; chưa xác thực không login. Email account active, không suspend/lockout; lỗi credential chung 401. 5 lần sai khóa 15 phút (Identity baseline).
- Remember Me mặc định tắt; ticket cố định 8 giờ, cookie session; nếu bật ticket 30 ngày, cookie persistent. Không sliding renewal. SecurityStamp kiểm tra tại mỗi request đã xác thực; quyền vẫn đọc DB như AUTH-009. Logout xóa cookie thiết bị hiện tại; reset thu hồi tất cả phiên cũ từ request tiếp theo, không auto-login.
- Forgot Password trả 204 chung cho email hợp lệ; chỉ account email đã xác thực, eligible (không Teacher, không suspended/pending activation) nhận link 30 phút; throttle 3/15 phút/IP và theo account, single-process baseline. Reset dùng Identity token purpose riêng, một lần thành công; mật khẩu UC-01; hash/stamp atomic, không đổi grants, suspension, learning data hay account liên kết. SMTP gửi thông báo đổi mật khẩu sau commit. Không raw password/token trong log hoặc storage ngoài hash.
- Teacher username login/recovery riêng ở Teacher Partnership; management account recovery/MFA và pre-account-takeover/distributed limits còn public gate. Auth Modal dùng chung đăng ký/đăng nhập/forgot/resend; link email có route riêng.

### UC-03 — owner-approved

Onboarding bắt buộc trước học, CEFR tự chọn A1–C2; một goal preset/custom ≤500, accent US/UK/null, 15 phút mặc định UI (5–180), IANA timezone browser + editable, ShowName mặc định hoặc Anonymous và alias ≤40. Legacy confirmed email eligible không đổi grants. Placement Test tổng quát chừa extension, chưa sinh score. Không auto backfill profile. Goal/timezone không hồi tố lịch sử. Privacy không đổi XP/rank. [UC-03 notes](../delivery/uc03-learning-profile.md).
