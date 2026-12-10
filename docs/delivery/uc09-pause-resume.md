# UC-09 — Pause / resume: giao ước tích hợp (Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`. BR-020/025/027, FR-05, US-04, [UC-09](../business/use-cases.md#uc-09--tiếp-tục-bài), [P-02/P-06/P-07](../architecture/database/policies-rollout.md).

## Transition contract (UC-06/07/08)

- Server UTC `TimeProvider.GetUtcNow()`, một timestamp cho mỗi quyết định; `now >= LastActivityAt + 120s` chuyển Active → Paused, `PausedAt = LastActivityAt + 120s`, giữ LastActivityAt. Lazy enforcement khi đọc/start replay/resume/pause/submit/complete; không cam kết worker.
- `Session.AutoPauseIfIdle(now, revision)` là rule dùng chung, không copy threshold. Mutation hợp lệ cập nhật Revision (token EF); race → 409 và đọc lại, không blind retry intent. Nếu guard pause trước submit/complete: commit riêng transition rồi trả 409 `learning.session_paused`; không ghi attempt/progress/XP. Không throw trước commit.
- Manual pause Active → Paused, nếu quá hạn dùng deadline; Paused là no-op. Explicit resume Paused → Active, xóa PausedAt, cập nhật LastActivityAt; resume Active còn hạn là no-op (không reset idle). Terminal không mutate, 409; foreign 404, không tiết lộ state. Start/replay chỉ trả open session, không tự resume Paused. ForceNew abandon old + tạo mới, giữ lịch sử; filtered unique index EndedAt IS NULL.
- Tín hiệu đề xuất: start mới, explicit resume và accepted học tập (submit/ack/cursor action có nghĩa). Background heartbeat, poll/read, focus/visibility, retry cùng key, invalid request không refresh LastActivityAt. Server không tin timestamp/duration client; không coi heartbeat là tương tác. Active interval accounting và serialize nonoverlap theo learner thuộc P-06 downstream, chưa có bảng interval tại base.
- P-07: cần explicit access-block flag theo version và audit; ordinary supersession không chặn snapshot. Emergency block phải kiểm tra trước start/resume/read learning content/submit/complete, trả 403 `learning.snapshot_access_blocked`, không lộ nội dung; history metadata tách riêng. Không suy luận từ Archived/reason text. Base chưa có cờ, chưa có policy runtime; không coi là đã giải quyết. Cần thống nhất với owner/UC-24 trước migration.
- UC-06 phải cung cấp snapshot/settings/cursor đầy đủ; UC-07 phải restore latest accepted attempts không leak đáp án; UC-08 dùng guard trên cùng aggregate Revision. Base chỉ có title/instruction và mode/threshold; chưa có attempts/complete runtime. Không tạo schema cạnh tranh.

## Verification gate

Boundary 119999/120000/120001ms; manual/repeated pause/resume, terminal/foreign, stale revision, heartbeat không refresh; SQL/API race pause-submit-resume-complete, reload cursor/attempts, restart history/one open, Chromium account-switch/multi-tab stale response. Chưa chạy; chưa đủ dependency. CI phải xanh trên head cuối mới đánh dấu hoàn thành.

## Runtime lát cắt độc lập
API `POST /sessions/{id}/pause` và `/resume` nhận `{revision}`, `GET /sessions/{id}` áp dụng idle và `Cache-Control: no-store`; DTO thêm `pausedAt`, `revision`. UI poll read-only khi visible, xác minh tài khoản qua `/auth/me`, generation guard, BroadcastChannel auth invalidation, URL session để reload. Full attempts/settings chưa có trên base. Không migration: Revision/PausedAt/LastActivityAt đã map. Test xUnit dùng TimeProvider cố định, không sleep ở deadline.

## Shared mutation guard
`SessionIdleGuard.RequireActiveAsync(session, now, unitOfWork, ct)` là application helper dùng chung cho UC-07/08: commit idle transition trước 409, gọi trước khi staged attempt/result/progress. Sau accepted learning action gọi `Session.RecordAcceptedActivity(now, revision)` với cùng server instant; không gọi từ retry/background. Chưa nối vào endpoint submit/complete vì chưa tồn tại trên base.

## CI regression
Workflow `.github/workflows/uc09.yml` dùng SQL Server 2022, Mailpit, API thật, Vite và Playwright Chromium thật; test `python3 tests/uc09_pause_resume.py --sql-container ... --database EStudyM0UC09` trên DB cô lập đã migrate. Boundary chính xác 119999/120000/120001ms dùng fake server TimeProvider tại Application/Domain; SQL test backdate 90/121s tránh race wall-clock. Cursor 3 là fixture SQL vì UC-07 chưa có accepted cursor mutation; không coi là đã test attempt restore. Chưa quan sát kết quả workflow trên head cuối.

CI runner cho Playwright pin `ubuntu-24.04` vì run 47058403919 trên `ubuntu-latest` (26.04) không hỗ trợ Chromium ở Playwright 1.51.0. Không skip browser tests. Run 47058127159: backend build và frontend build pass, unit fixture clock sai (đã đổi fake clock; giữ assertion), chưa claim final checks.
