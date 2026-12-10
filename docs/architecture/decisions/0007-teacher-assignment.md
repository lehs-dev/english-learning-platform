# ADR-0007 — Teacher Assignment qua engine dùng chung

**Accepted direction, contract lát đầu đã xác nhận theo D02.** FR-30, UC-X07. TG-05 sau acceptance TG-01–03. Assignment tham chiếu một resource trong quan hệ học tập đang active và dùng engine chung. [ADR-0002](0002-teacher-guided-learning.md)

## Lựa chọn

Có thể gửi link thủ công, dùng profile/course-wide task hoặc persist assignment theo LearningRelationship. Link đơn lẻ không có version, scope và completion đáng tin. Course-wide task dễ mở dữ liệu ngoài quan hệ đã đồng ý. Đề xuất persist một assignment tới một lesson đủ điều kiện trong pinned Enrollment, với optional due date, authored instructions, audit và provenance. Chapter, nhóm từ, Grammar và multi-activity mở sau khi có typed eligibility chung. Không thêm classroom, chat hoặc engine đánh giá khác.

- Create/cancel/reissue kiểm Teacher active, permission hiện hành, exact active relation, allowed course/version và current revision. Learner nhận item qua own projection, có deep link vào Session/Result chung. Relation end/revoke chặn Teacher reads, writes và thông báo, giữ Learner history theo content policy.
- Mỗi assignment có instructions, optional `DueAt` UTC và điều kiện Completed mặc định. Passed chỉ áp dụng khi lesson có scored activities và capability hỗ trợ. Kết quả chỉ tính từ committed fact của session bắt đầu sau lúc giao, trong exact active relation. Prior completion giữ history riêng. `CompletedAt > DueAt` phân loại Late và vẫn ghi nhận completion. Lịch và timezone UI dùng cấu hình người xem.
- Báo cho Learner khi giao assignment. Cho phép nhận xét ngắn trong scope, giữ grade do engine đã commit. Projection từ committed fact link xử lý idempotent và giữ privacy cho unrelated history/vocab/security data. Daily Plan chỉ đọc item khi planner sẵn sàng và policy availability cho phép. XP đi theo learning fact, không có phần thưởng assignment riêng.
- Khi artifact unavailable do takedown, task cho biết không thể mở và giữ evidence. Không revive assignment ngầm sau reinstate/transfer. Reassignment là command có provenance mới.

E2E-21 gồm foreign Teacher/foreign version denied, same key replay, concurrent duplicate, due boundary fake clock, session dùng engine chung, late/withdraw giữ Learner history, revoked Teacher denies cache/API và một fact/XP. Migration chưa được chọn. Backfill không giả lập assignment. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions)
