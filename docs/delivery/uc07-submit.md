# UC-07 — evaluator dùng chung với UC-22 (Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`. Branch riêng `feat/uc07-submit-evaluator`.
Nguồn: [UC-07/20/22](../business/use-cases.md), [BR-021/059](../business/rules.md), [P-03/13](../architecture/database/policies-rollout.md).

## Contract phối hợp với UC-22 PR #32

`EStudy.Domain.Content.ExerciseEvaluator.Evaluate(version, promptJson, rubricJson, maxPoints, responseJson)` là hàm thuần, không ghi dữ liệu, không đọc clock/DB, không phụ thuộc mode, không trả rubric. UC-22 gọi cùng evaluator sau khi authorize draft (shape selectedOptionIds / answers / text khớp contract PR #32); UC-07 chỉ truyền prompt/rubric từ activity snapshot đã pin.

| Version UC-20 | Response JSON | Chấm |
|---|---|---|
| mcq/1 | {"selectedOptionIds":["a"]} | Tập ID đúng chính xác, thứ tự không ảnh hưởng; ID lạ/trùng/mảng rỗng là malformed. |
| fill-blank/1 | {"answers":["one","two"]} | Theo thứ tự blank; mỗi blank khớp một accepted answer; đủ số blank. |
| typing/1 | {"text":"Hello"} | So với expected. |

P-13: NFC, trim và collapse Unicode whitespace; ordinal, giữ dấu, case và punctuation. UC-20 v1 chưa có cấu hình case/punctuation, không tự bỏ dấu hay tự nhận cấu hình mới. Mỗi exercise v1 chấm all-or-nothing (0 hoặc MaxPoints), không partial credit; cần owner xác nhận nếu muốn khác. Unknown version fail closed. Shape sai (kể cả duplicate/extra property, empty/whitespace-only) là lỗi, không phải attempt sai hợp lệ. Lỗi không chứa rubric/đáp án.

Theo B01, Study/Practice trả đúng/sai, điểm và feedback authored sau submit. Test chỉ xác nhận đã ghi và khóa activity khi đã có final attempt, kể cả sau khi mở lại phiên. Không trả answer key trong public DTO. Preview dùng projection như Study, không ghi attempts/progress/XP.

## Điều kiện tích hợp

- UC-06 branch snapshot: chỉ activity server đã pin; legacy text session không được submit bài từ course live.
- UC-09: dùng một guard deadline server `LastActivityAt + 120s`; authorize trước replay, replay cùng payload không mutation; request mới kiểm revision/state/deadline.
- Application là transaction owner; DB unique (SessionId, RequestKey), (SessionId, ExerciseId, AttemptNumber); update session revision/accepted submission nguyên tử, replay kiểm fingerprint, không sửa final attempt. Không tự merge.
- UI cùng response schema UC-22, không giữ rubric; giữ key khi retry network; key mới khi người dùng đổi đáp án.
- Hint, reveal và acknowledge bắt buộc của B01 cần các lát cắt runtime riêng.

## Verification

Unit tests: `dotnet test tests/EStudy.Domain.UnitTests/EStudy.Domain.UnitTests.csproj -c Release --filter FullyQualifiedName~ExerciseEvaluatorTests`. CI evaluator: 179/179; stack 6d7de4e: 201/201 unit tests, build Release và frontend pass; EF pending-model check fail trước khi scaffold. EF CLI đã tạo migration tại b7ba190. Acceptance UC-07 SQL/HTTP/Chromium riêng được thêm dưới đây; chỉ ghi nhận pass sau khi Actions xác nhận.

## Tích hợp stack (đang kiểm chứng)

UC-06 PR #45 tại 19f5cd30e279cf70ba8917ebbcf48cefb63b03ef; UC-09 PR #39 tại e93ca946a93fec017858e8740a7b146da046b029. Stack chỉ trên branch UC-07, không merge bất kỳ PR nào vào main. Giữ snapshot migration sinh bởi UC-06. Session root ghi final AnswerSubmission từ SessionActivity đã pin, không query course live. Latest derive theo max AttemptNumber. EF unique key/attempt, FK snapshot, optimistic Revision, SaveChanges transaction; same-key race re-read, distinct-key stale 409. Fingerprint SHA256 trên exerciseId, expected revision và answer JSON compact (giữ giá trị string/array, không dùng grading normalization). Request key trim, SQL BIN2/ordinal. Invalid không consume key. Idle guard UC-09 dùng trực tiếp; accepted answer refresh clock, replay không refresh. Test mode chỉ ACK trong khi làm và không lộ đúng/sai, điểm hay feedback. Session DTO allowlist ordered activities và latest post-submit result; client dùng renderer UC-22 đã pin, thêm null result cho Test.

HTTP: POST /api/v1/sessions/{id}/answers {exerciseId,revision,requestKey,answer}; owner/onboarding + CSRF, stale/paused/terminal 409, exercise ngoài snapshot 404. Exercise đã final trong Test với key mới trả 409 `learning.test_attempt_finalized`. Replay đúng key và payload trả lại ACK đã lưu; các exercise khác và retry Study/Practice vẫn theo contract hiện hành. Result: submissionId,exerciseId,attemptNumber,revision,occurredAt,evaluatorVersion,correct?,earnedPoints?,maxPoints,feedback?. Không gửi raw rubric/response. Replay trả result revision đã ghi. Chưa xác nhận SQL/HTTP/Chromium; cần migration bằng EF runner và test thật. Không chuyển Ready trước các gate.

UC-09 #39 head 401d33d7: dùng chính xác shared `SessionIdleGuard.RequireActiveAsync` trước stage attempt (sau authorize, replay lookup và validation không mutation), `RecordAcceptedActivity` khi accepted. Read dùng ObserveAsync. Dùng idle timeout đã pin hoặc legacy fallback 120. UC-06 head d725bc76: reconcile ordered activities và start/restart race fix, không lấy migration cạnh tranh. Các Draft vẫn review tuần tự; không merge main.

Acceptance: kiểm tra fresh migration và populated upgrade bằng DB cô lập (revert riêng migration UC07 khi table attempts trống, reapply; giữ snapshot/revision/start history), exercise thật của lesson khác, Practice projection, SQL race/rollback và Chromium real API. Không chạy downgrade trên DB chứa attempt hoặc deployment. Head 06fd445 đã pass HTTP/SQL và Chromium; head 57308aa đã pass verify trước khi mở rộng acceptance.

### Kiểm chứng giới hạn một final attempt trong Test

Candidate dựa trên head #27 `b81d0cfaec4262ef38c914ac7bffa53c7900a9c5`. Regression xUnit mới thất bại trên code gốc vì lần gửi thứ hai bằng key mới vẫn thành công. Sau sửa, `SessionSubmissionTests` đạt 15/15, toàn solution đạt 204/204 xUnit, Release build 0 cảnh báo/lỗi, EF không drift và frontend typecheck/build thành công. Chromium trên SPA build với HTTP mock xác nhận exercise Test đã nộp khóa khi mở lại và exercise khác vẫn cho nhập.

Ca HTTP/SQL Server và browser nối API được thêm vào `tests/uc07_submit.py`. Pull image SQL Server 2022 tại workspace thất bại `Forbidden`; cần chạy workflow UC07 trên exact head sau khi xuất bản candidate. Phần này chỉ thực thi giới hạn final attempt; idle guard trong replay, hint/reveal, instruction acknowledge và công bố feedback sau Complete cần kiểm chứng ở các phần phụ thuộc.

### Regression restart trên candidate tích hợp

Run gốc `47142600344` tại `cfbe2de5` lỗi browser sau khi SQL/HTTP đạt. Ca Chromium bắt mọi POST session nên có thể nhận phản hồi 409 của bước chọn Test; Playwright tự hủy hộp thoại xác nhận khi fixture chưa đăng ký handler. Ca sửa bắt riêng `forceNew: false` và `forceNew: true`, kiểm tra hủy giữ Study, xác nhận tạo Test với request key mới, và đọc lại phiên Study đã Abandoned. Guard backend tiếp tục yêu cầu restart rõ ràng.

Chạy `python tests/uc07_submit.py --sql-container <container> --database <database>` trên SQL Server đã migrate và Mailpit dành riêng cho test. Local đạt SQL/HTTP và Chromium 1280/390 px với .NET 10.0.114, Node 22.23.5, Python 3.12 và Playwright 1.51.0. Ca 390 px mở liên kết của Mailpit, xác thực qua UI, đăng nhập, onboarding, enrol, pause/resume, complete và đọc Progress qua API thật. Có thể thêm `--screenshot-dir <thư-mục>` để lưu ảnh fixture.

### B01 Hint và Reveal trên learning candidate

Creator có quyền trong phạm vi draft hiện tại có thể nhập Hint tối đa 2.000 ký tự khi thêm exercise. Session ghim Hint và rubric từ exercise. Study và Practice cho mở Hint đã cấu hình và xác nhận Reveal. Test từ chối cả hai thao tác. [B01/B04 và mode policy](https://github.com/lehs-dev/EStudyV3/blob/2cabf2b3bac8441bc7087887451f194e46c95722/docs/architecture/decisions/0003-learning-attempt-modes.md)

- Hai POST `/api/v1/sessions/{id}/exercises/{exerciseId}/hint` và `/reveal` dùng `{revision, requestKey}` cùng cookie, CSRF, onboarding và kiểm tra owner. Mỗi thao tác ghi một receipt trong cùng transaction thay revision phiên. Retry cùng key và revision trả receipt cũ. Đổi intent đã dùng key trả 409. Route group session trả `Cache-Control: no-store`.
- Receipt chỉ chứa nội dung hiển thị của Hint hoặc Reveal. Reveal dùng text của lựa chọn đúng, đáp án mẫu cho từng ô hoặc câu typing mẫu. Session read chỉ trả nội dung từng mở trong phiên thuộc người học. Giao diện cập nhật theo receipt đã commit.
- Hint giữ nguyên điểm. Reveal ghim điểm hiệu lực của exercise về 0, kể cả khi từng trả lời đúng hoặc retry đúng. Required exercise vẫn cần final attempt hợp lệ. Replay giữ phản hồi lịch sử. Completion trả trường `perfect`; Reveal ở bất kỳ exercise nào làm `perfect = false`, kể cả khi tổng điểm bắt buộc đạt 100%. Cấp XP thuộc UC-15.
- Migration `20261203195407_AddSessionAssistance` thêm Hint nullable, cờ attempt mặc định false và bảng receipt gắn FK tới session và block snapshot. Aggregate kiểm tra exercise thuộc đúng block. Downgrade từ chối khi đã có Hint hoặc learning assistance. Chạy migration trong phiên bảo trì khi API writer đã dừng.
- Kiểm chứng local bằng `dotnet test EStudy.slnx -c Release --no-build` (280/280), `npm --prefix client run build`, kiểm tra EF model drift, và `python tests/uc07_assistance.py --sql-container <container> --database <database> --screenshot-dir <thư-mục>` trên DB SQL Server fresh riêng. Ca HTTP/SQL kiểm quyền, CSRF, replay, attempt bất biến, required/optional Reveal và cạnh tranh với Complete. Chromium 390 px kiểm Study Hint/Reveal, reload và Test secrecy.
- Script idempotent tạo từ `20261203153458_AddSessionCompletion` đã chạy hai lần trên DB UC-07 cũ có dữ liệu. Hash của session, snapshot, start request, attempt và completion giống trước nâng cấp. Chạy script toàn lịch sử trên DB đã nâng cấp còn lỗi SQL Server `Invalid column name 'Instruction'` trong migration lịch sử. Lệnh local `dotnet ef database update` và script theo mốc đã cài được dùng để kiểm chứng.
- Pass threshold hiện pin 80% Global và so sánh trước khi làm tròn. Lesson/CourseVersion overrides cần catalogue quyền scoring, UC-30 global policy version và API cấu hình. Emergency access block cần content lifecycle để áp dụng cho enrollment, session và media.
