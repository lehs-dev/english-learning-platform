# ADR-0005 — Daily Plan ghim theo study day

**Accepted direction theo D04.** FR-22 và UC-X02. Tạo plan bằng rule-based planner. Daily Goal, check-in, streak và XP dùng policy fact hiện hành. Quy tắc version đầu và DP01–DP04 được owner duyệt; giữ acceptance và release gates. [Rules](../../business/rules.md#xp-daily-goal-và-streak)

## Quy tắc version đầu

1. Xác định study day từ server UTC instant và timezone trong Learner settings. Dùng date địa phương làm khóa unique cùng Learner ID. Chụp timezone, date, ranh giới UTC của ngày theo timezone, mục tiêu phút và algorithm version khi materialize. Ranh giới dùng giờ địa phương đầu ngày và đầu ngày kế tiếp để xử lý ngày DST. Thay đổi timezone/goal không sửa plan đã ghim.
2. Lấy các đề mục có quyền, pin version và đủ metadata để ước tính. Thứ tự là resume phiên đang mở (last activity giảm dần, SessionId tăng dần), assignment đến hạn trước cuối study day kể cả quá hạn (DueAt tăng dần, AssignmentId tăng dần), due SRS (DueAt tăng dần, canonical sense ID tăng dần), rồi curriculum item chưa complete (chapter order, item order, stable item ID). Các assignment thiếu due date chưa tham gia nhóm ưu tiên này. Các ngưỡng trên coi assignment hôm nay hoặc quá hạn là sắp đến hạn ở version đầu.
3. Duyệt tuần tự theo thứ tự đó, đưa task vào khi estimated duration fits phần budget còn lại, có estimate dương và có availability. Dùng metadata authored/versioned hoặc duration rule đã pin theo loại task. Bỏ qua task không có estimate và tiếp tục xét task sau. Hợp nhất lesson trùng theo pinned resource, giữ nhiệm vụ ưu tiên cao nhất và context đủ để projection cập nhật từ cùng fact. Trả partial/empty state với reason khi ít hoặc không có task.
4. Materialize qua command idempotent. Transaction giữ một plan và các task keys ổn định mỗi Learner/study day. GET chỉ đọc. Retry dùng key/fingerprint, ràng buộc unique giữ một plan khi race. Regenerate theo revision, giữ completed và in-progress còn hợp lệ, tính budget trên thời lượng ước tính các task được giữ. Pending resource mất quyền hoặc đã takedown ghi reason và được thay bằng task hợp lệ nếu còn budget. Giữ key khi vẫn là cùng task scope.
5. Deep link có opaque task ID để khôi phục context. Server kiểm own plan, exact target/version, authority và availability. Completion chỉ lấy từ committed fact khớp task scope; thời lượng ước tính không tính active time, click không ghi completion. Giữ historical dates, completion và facts khi regenerate, hết ngày hoặc mất quyền. XP do learning facts theo rules hiện hành.

## Acceptance trước implementation

| Fixture | Kỳ vọng |
|---|---|
| Ngày qua DST và đổi zone/goal | Hai ngày kề nhau với ranh giới UTC chính xác, đọc lại snapshot cũ giữ dữ liệu đã ghim. |
| Phiên mở, assignment hôm nay/quá hạn, due SRS và curriculum trùng lesson | Thứ tự và tie-break ổn định qua lần đọc, trùng resource dùng một task, context dùng cùng committed fact. |
| Budget không đủ cho ứng viên đầu, ứng viên sau còn phù hợp | Chọn task sau có estimate hợp lệ; trả partial/empty và không suy ra active time. |
| Hai materialize đồng thời và regenerate với revision cũ | Một plan, task IDs ổn định, stale revision có conflict. GET hoặc deep link không thêm hàng. |
| Takedown, revoke relation hoặc thay lịch SRS | Task completed và in-progress hợp lệ được giữ, pending unavailable ghi reason, history và XP không đổi do planner. |

[Decision register](../database/policies-rollout.md#phase-2-owner-decisions) · [E2E-16](../../testing/acceptance-test-plan.md#phase-2-e2e-14-25)

## DP01–DP04 — owner approved

| Decision | Approved policy |
|---|---|
| DP01 | Ưu tiên authored/versioned duration hợp lệ. V1 Instruction 60s, MCQ 30s, Fill-blank 45s, Typing 60s, due SRS 30s/sense, new vocabulary 60s/sense. Lesson là tổng scope; Resume chỉ activity chưa hoàn thành theo committed state. Unsupported/missing estimate bỏ qua có reason, không dùng 0. Pin duration version, không ghi active time. |
| DP02 | Resume, eligible due/overdue assignment, due SRS, next incomplete curriculum item, incomplete available lesson trong existing Enrollment. Tie-break ADR như trên; fallback Enrollment theo latest committed activity giảm dần, creation giảm dần, stable ID tăng dần; section/lesson ordering. Không auto-enroll, blocked content hoặc duplicate pinned lesson. Partial/empty với safe discovery CTA. |
| DP03 | Committed review đúng pre-review schedule revision (gồm Again) hoàn thành cycle. Again vẫn reset P-05/v1, due 10 phút, không +2 XP hoặc qualify streak. Cycle sau chỉ khi due và materialize/regenerate. Persist provenance, replay không duplicate. |
| DP04 | Instant UTC đầu tiên thuộc local date, earliest overlap, first valid gap. Test Havana, New York 23/25h và đổi timezone/goal. Giữ pinned date/zone/goal và invariants ADR. |


Resume lấy phiên Active hoặc Paused qua Enrollment đúng owner. Đọc plan không gọi Session command vì idle guard có thể cập nhật phiên. SRS lấy các mục đã đến hạn theo một UTC cutoff và sắp theo canonical entry ID khi trùng thời điểm. Curriculum dùng đúng composition và resource đã ghim. Teacher Assignment có thể vắng mặt khi module chưa mở.

## Receipt replay

Replay của cùng request fingerprint chỉ đọc projection hiện hành của **plan ID đã ghi nhận**, kể cả sau regeneration. Không khôi phục revision cũ hoặc tạo lại task, không chạy mutation lần hai. Task launch kiểm quyền và window hiện tại.
