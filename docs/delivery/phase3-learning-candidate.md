# Phase 3 learning integration candidate

Candidate `integration/phase3-learning` dùng Wave 0 `4eba8d11490b8f1ffb3a073598452a63ea7ab807`. Merge graph chứa #45, #39, #27/#51, #36, #40 và #32. API phục vụ Learner theo chủ sở hữu Enrollment và CourseVersion đã pin. Studio Preview đọc draft theo revision và dùng cùng evaluator, projection và renderer.

## Ghi kết quả và đọc tiến độ

- Creator có thể bật `requiresAcknowledgment` khi thêm một instruction block. Session chụp cờ tại Start. Instruction có cờ dùng `POST /api/v1/sessions/{id}/instructions/{blockId}/acknowledge` với `revision` và `requestKey`. Cờ mặc định là false cho dữ liệu hiện có. ACK giữ timestamp đầu tiên và không tham gia scoring.
- `POST /api/v1/sessions/{id}/complete` nhận `revision` và `requestKey`. Session root kiểm tra required ACK và lượt final hợp lệ trên snapshot, dùng chung server clock, idle guard và revision với Submit/Pause/Resume. Legacy session thiếu snapshot trả `learning.snapshot_required` và có thể bắt đầu lại. Test tiếp tục trả ACK-only khi Submit hoặc replay cùng key. `GET /api/v1/sessions/{id}/result` trả kết quả đã commit và feedback của lượt cuối cho Learner sở hữu session.
- `learning.SessionCompletions` có một row mỗi `SessionId`. Row là result đồng thời là durable completion fact. Cùng giao dịch EF ghi `Status`, `EndedAt`, revision và fact. Exact replay trả persisted result. SQL projection đọc fact đã commit nên bản ghi kết quả và Progress cùng xuất hiện sau transaction. Migration `AddSessionCompletion` chỉ thêm cột và bảng. Các migration snapshot và submission giữ nguyên.
- `GET /api/v1/progress` và các child `/{enrollmentId}/lessons`, `/{enrollmentId}/activity` đọc trong scope Enrollment. Lesson progress lấy ever-passed, best non-null score, first completion và last session. Retake thêm một history row, số bài hoàn thành vẫn tính theo lesson. `MaxPoints = 0` giữ score và pass là null. `/learn/progress` kết nối client đã xác thực với API và hỗ trợ tải lại dữ liệu.

## Acceptance của candidate

Job UC-07 chạy isolated SQL Server, HTTP qua cookie/CSRF và Chromium qua Vite proxy. Kiểm chứng populated upgrade của snapshot/submission, required instruction, khóa Test final, thiếu required và owner mismatch, đồng thời replay, rollback bị từ chối lúc ghi fact, scoring fail/no-score và Progress. Luồng Chromium 390px bắt đầu bằng đăng ký và hồ sơ, đi qua Enrollment, Test, Pause/Resume, Result và Progress. Flow UC-07 desktop giữ coverage Study cho MCQ, fill-blank và typing.

Feature PR và `main` vẫn cần sync trên baseline được owner merge rồi chạy acceptance theo head riêng. Candidate hợp nhất đã kiểm chứng explicit restart ở 1280 px và Mobile Completion ở 390 px. B01 Hint/Reveal có authoring và kiểm thử SQL/HTTP/Chromium riêng. [Kiểm chứng candidate hợp nhất](verification.md#consolidated-learning--04122026) Takedown của #42 cần version access guard cho learning mutations và regression history. XP/ledger và Teacher-scoped progress cần consumer cùng acceptance riêng.
