# UC-13 — Learner Progress: contract và fixture (Draft)

Base đã kiểm tra: `6830f277900c284c5d2427775622402dc45ba171` (main).
Branch: `feat/uc13-progress-projection-6830f27`. Khi bắt đầu không có PR mở.
Không thay schema/migration hoặc command UC-08; chưa expose HTTP và chưa mount UI cho tới khi adapter kết quả thật tồn tại.

## Phạm vi và acceptance

UC-13 / FR-07 / US-14 / BR-005, BR-026; liên quan BR-019–029.
Learner xem các enrollment của chính mình, các lesson thuộc version đã pin, và lịch sử hoàn thành của từng enrollment. Không tính lại điểm từ authored content/answer hiện tại. Không ghi dữ liệu, không tạo progress khi đọc, không tính XP, không suy diễn completion từ session Active/Paused/Abandoned. Không thay đổi policy completion/mode của UC-08.

## Contract đề xuất để phối hợp UC-08

HTTP dưới `/api/v1`, cookie Identity hiện có, cùng error shape Problem Details.
- `GET /progress?page=1&pageSize=20`: một dòng mỗi enrollment/version, kể cả chưa học. Trả enrollmentId, courseId, courseVersionId, versionNumber, courseTitle, totalLessons, completedLessons, passedLessons, completionPercent, enrolledAt.
- `GET /progress/{enrollmentId}/lessons?page=1&pageSize=20`: một dòng mỗi physical lesson của pinned version, kể cả chưa học. Trả lessonId, lessonTitle, sectionPosition, lessonPosition, isCompleted, hasPassed, bestScore, lastSessionId, firstCompletedAt.
- `GET /progress/{enrollmentId}/activity?page=1&pageSize=20`: một dòng mỗi session hoàn thành đã commit, bao gồm học lại. Trả sessionId, courseVersionId, lessonId, lessonTitle (snapshot), mode, earnedPoints, maxPoints, scorePercent, passed, effectivePassThreshold, completedAt. Activity ở đây là lịch sử completion, không phải click/heartbeat hoặc payload câu trả lời.

Mọi response: `{ accountId, page, pageSize, hasMore, items }`. AccountId lấy từ Actor đã xác thực, không nhận userId từ client. Không có total count cho history. Default page=1, pageSize=20; giới hạn page 1..1000, pageSize 1..50, invalid → 400 learning.invalid_progress_page; fetch tối đa pageSize+1 để biết hasMore. Page cuối cho phép không báo thêm sau page 1000. Vượt dữ liệu trong bounds trả 200 items=[].
Order bắt buộc:
- Enrollments: EnrolledAt DESC, EnrollmentId ASC.
- Lessons: Section.Position ASC, Lesson.Position ASC, LessonId ASC.
- Activity: CompletedAt DESC, SessionId ASC.
SQL Server quyết định GUID order; tie-breaker luôn unique. Offset pagination deterministic khi dữ liệu không đổi; completion/enrollment mới giữa các request có thể dịch trang, không cam kết snapshot xuyên request. Reload về trang 1 để đọc dữ liệu mới (UI hiện có nút reload trang đang xem; cần hoàn thiện hành vi này khi mount).

### Mapping và invariants

Theo [data dictionary](../architecture/database/dictionary.md) (target, không phải migration đã triển khai):
- Join Enrollment.UserId = Actor.Id, Enrollment.CourseVersionId = CourseVersion.Id; không theo publication hiện tại. Section/Lesson chỉ thuộc chính physical version đó; không gộp logical ID qua version. Không lọc theo trạng thái Published hiện tại vì lịch sử không biến mất khi supersede.
- Dùng LessonProgress PK EnrollmentId+LessonId, composite version/lesson FKs; left join để lesson chưa có progress trả false/false/null/null/null. HasPassed là ever passed (không phải Passed của lần mới nhất). BestScore là max điểm đã lưu; nullable nếu chưa có score. FirstCompletedAt không bị replay hay học lại ghi đè. LastSessionId theo contract cuối UC-08.
- TotalLessons là số lesson của pinned version, CompletedLessons đếm các lesson IsCompleted, PassedLessons đếm HasPassed; 0 <= Passed <= Completed <= Total. CompletionPercent = completed / total × 100, decimal, làm tròn 2 chữ số (MidpointRounding.AwayFromZero), total=0 trả 0. Không cộng số session để tính progress.
- Activity dùng chính Sessions Completed và result đã commit (hoặc bảng kết quả thực tế của UC-08), một dòng/sessionId; không join trực tiếp one-to-many submissions/activities làm nhân bản dòng. Điểm, Passed, threshold, timestamp lấy từ final result; không round lại để xét pass. MaxPoints=0 => ScorePercent/Passed null, không đổi thành 0/false. Completed nhưng fail vẫn tính vào completion. Không lấy đáp án/rubric/PII khác.
- Source là SQL Server, read-only AsNoTracking, query scope và order/Skip/Take tại DB; không nạp toàn bộ lịch sử. Không dùng NOLOCK/read-uncommitted. Adapter cần nhất quán trong từng query và không trả kết quả chưa commit; UC-08 sở hữu transaction, uniqueness và replay. Không tạo table progress thứ hai. Confirm property names và rounding contract với PR UC-08 trước khi binding.

### Authorization và UI

Guest → 401 (HTTP auth); account không đủ điều kiện Learner → 403 qua LearnerOnboarding.RequireEligibleAsync. Chọn RequireEligible thay vì RequireCompleted vì UC-13 chỉ yêu cầu đã đăng nhập, learner chưa onboarding thấy empty. Enrollment foreign hoặc không tồn tại → cùng 404 content.not_found. Adapter phải kiểm scope trước paging; null khác page empty. Không nhận ownerId làm authority; server gửi Cache-Control: no-store cho cả success/error. Không log payload riêng tư.
React ProgressPageView dùng account key, AbortController, active guard và request key gồm account/path/page/refresh; chỉ render response có accountId khớp. Loading, empty, error, retry, nullable score/pass, version và pagination riêng biệt. Mount trong Learner workspace bằng actor hiện hành; chưa mount để không tạo endpoint giả/404 trên main. Cần kiểm tra cookie change từ tab khác và auth refresh của App khi tích hợp; generation của parent phải invalidated ngay khi logout/login. Không persist dữ liệu qua localStorage.

## Verification và gate

Đã đọc AGENTS.md, UC-08/13, BR-005/026, FR-07/US-14, enrollment/session stores và mappings, dictionary, API contract, CI. Main lúc bắt đầu chưa có completion command, persisted score/result hoặc LessonProgress mapping; target dictionary không phải API đã chạy.

Unit fixture trong `tests/EStudy.Application.UnitTests/ProgressUseCaseTests.cs`: no-data, nhiều version/lesson, completed nhưng fail, max=0, pagination và bounds, foreign/unknown, ineligible. Fixture tổng hợp DTO, không chứng minh SQL/UC-08 idempotency. Chưa chạy local: container không có dotnet/docker, GitHub DNS không truy cập từ shell; chỉ thao tác qua GitHub connector.

Sau khi UC-08 land:
1. Sync main, xác nhận actual contract result, implement EF query adapter + DI + authenticated endpoints, no-store. Mount UI, sửa refresh page về 1 và xử lý auth invalidation theo App thực tế. Không đổi migration của UC-08.
2. CI SQL Server isolated DB: migrate fresh, enroll/start/submit/complete thật (không insert DTO giả); empty/no completion, 2 lessons, 2 versions, fail và max=0, successful completion + replay cùng/different keys theo UC-08, assert một result/activity mỗi session, progress count không đổi, replay history unchanged, học lại giữ session riêng, version mới không rewrite cũ, pagination/ties/bounds, foreign/guest, rollback/no uncommitted read, no-store.
3. Browser Chromium thật qua API: từ enrollment/submit/complete đến progress, reload, pagination, error/empty; delay response A, logout/login B rồi release response A, assert không render dữ liệu A; repeat A→B→A, response account mismatch. Không thay SQL/browser thật bằng mock.
4. Chạy `dotnet restore EStudy.slnx`, `dotnet build EStudy.slnx -c Release --no-restore`, `dotnet test EStudy.slnx -c Release --no-build`, `dotnet tool restore`, `dotnet ef migrations has-pending-model-changes --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build`, formatter file thay đổi, `npm ci && npm run build` trong client. Thêm job SQL/Chromium dùng completion thật vào CI khi dependency sẵn sàng.
5. Chỉ Ready for review khi tất cả checks trên final head xanh và SQL/Chromium đã quan sát pass. Không merge, không deploy. FR-07/UC-13 vẫn Planned cho runtime tới lúc có bằng chứng.
