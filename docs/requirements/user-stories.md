# User Stories & Acceptance Criteria

Mỗi dòng có dạng Là [actor], tôi muốn [capability], để [value]. AC dùng Given actor/ownership phù hợp; When thực hiện hành động; Then outcomes dưới đây. Chi tiết failure ở UC và test plan.

| ID | Actor | Want | Value | Acceptance criteria |
|---|---|---|---|---|
| US-01 | Learner | chọn trình độ | nhận nội dung phù hợp | Profile valid A1–C2; save/reload; invalid reject |
| US-02 | Learner | đặt mục tiêu ngày | duy trì thói quen | Minutes range 5–180; timezone valid; update persists |
| US-03 | Learner | biết nên học gì tiếp | không mất định hướng | Due review và unfinished lesson ưu tiên; empty state |
| US-04 | Learner | resume bài | không mất công học lại | Resume cursor/version; prior answers intact |
| US-05 | Learner | gõ câu | nhớ cấu trúc | Evaluator versioned theo P-13, giữ original input và response đúng mode |
| US-06 | Learner | nghe mẫu | học phát âm | Play/pause/speed; missing audio fallback |
| US-07 | Learner | nhận phản hồi ngay | hiểu lỗi | Study/Practice có feedback và Reveal state. Test chỉ ACK trước Complete. Replay cùng key dedup. |
| US-08 | Learner | xem giải thích | hiểu đáp án | Study/Practice giải thích sau submit, Test sau Complete. Không lộ answer key trước submit. |
| US-09 | Learner | đổi độ khó | học phù hợp | Mode snapshot; settings change next session |
| US-10 | Learner | lưu từ | ôn lại | Unique user/entry; another user denied |
| US-11 | Learner | xem từ đến hạn | không quên | due <= server now; sorted; empty state |
| US-12 | Learner | ghi nhận mức nhớ | lịch ôn phù hợp | Rating updates stage and due; duplicate unchanged |
| US-13 | Learner | xem từ thường sai | tập trung ôn | Own attempts only; deterministic sort |
| US-14 | Learner | xem tiến độ | biết đã đi bao xa | Completed vs passed; pinned version |
| US-15 | Learner | xem streak | duy trì thói quen | Once per valid study day; gap resets |
| US-16 | Learner | nhận XP | có động lực | Server ledger, retry no duplicate |
| US-17 | Learner | ẩn thành tích | bảo vệ riêng tư | Anonymous display hides identity without removing rank/XP; learner participation mandatory (eligible accounts) |
| US-18 | Teacher | tạo khóa học no-code | chia sẻ chuyên môn | Teacher đủ grant/scope tạo Draft. Learner bị từ chối. Creator là legacy M0. |
| US-19 | Teacher | sắp xếp chương/bài | tổ chức nội dung | Unique order, owner only, locked version denied |
| US-20 | Teacher | chọn exercise template | tạo bài nhanh | Schema validates per type; invalid answer rejected |
| US-21 | Teacher | tái sử dụng học liệu | tiết kiệm thời gian | Copy/reference explicit; published snapshot unchanged |
| US-22 | Teacher | preview như Learner | kiểm tra trải nghiệm | No XP/progress; same renderer |
| US-23 | Teacher | gửi duyệt | đưa học liệu lên catalog | Valid → InReview; empty/invalid denied; locked editing |
| US-24 | Teacher | xem lý do trả lại | sửa học liệu | Reason required and visible to owner; resubmit allowed |
| US-25 | Teacher | xem câu sai nhiều | cải thiện bài | Pinned version và tháng UTC đã đóng, suppress mỗi denominator dưới 5 distinct Learners, không lộ định danh. |
| US-26 | Admin | xem hàng chờ | kiểm duyệt | Requires admin.access + content.review; only appropriate states |
| US-27 | Admin | trả lại hoặc duyệt | bảo đảm chất lượng | Reason khi return. Author/historical contributor và linked identities bị chặn approve/return/publish. Approval gắn round/revision. |
| US-28 | Admin | quản lý quyền | bảo vệ hệ thống | Chặn escalation, giữ last Super Admin, audit cùng transaction, revoke ở request kế tiếp. |
| US-29 | Admin | xử lý báo cáo | duy trì chất lượng | Permission, status, reason and audit |
| US-30 | Admin | xem AI usage trong thiết kế tương lai | kiểm soát chi phí | Hoãn ngoài M0–M7. Usage aggregates không có PII, có cơ chế quota và provider errors khi tích hợp được duyệt. |

Các story diễn tả target, gồm policy mode/threshold, lifecycle, XP/SRS và leaderboard đã duyệt. Xem [BR/AUTH](../business/rules.md) và [trạng thái giao hàng](../delivery/uc-status.md). UC-30 hiện có mục tiêu riêng gồm [read-only analytics và versioned pass threshold](../business/rules.md#admin-analytics-versioned-policy-và-privacy). AI usage/quota giữ ở [thiết kế tương lai](../architecture/database/policies-rollout.md#54-ai--deferred-architecture-only-approved).

Learner nộp Teacher Partnership bằng Settings, nhận trạng thái và có thể nộp lại sau reject. Approve provision đúng một Teacher account riêng và báo trong ứng dụng cho Learner gốc. Teacher xác thực vào workspace bằng username hệ thống cấp và mật khẩu tự đặt. Cơ chế activation, expiry/reissue và recovery chờ duyệt. [Acceptance về quyền và activation](../business/authorization.md#teacher-partnership)

Teacher-guided discovery, enrollment và progress theo relationship có [backlog và acceptance riêng](../architecture/decisions/0002-teacher-guided-learning.md#backlog-và-cửa-kiểm-chứng).
