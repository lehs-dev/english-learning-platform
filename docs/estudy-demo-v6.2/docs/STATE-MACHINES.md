# Máy trạng thái V6

Nguồn thực thi: `src/v6/model.js`, `service.js` (execute/reconcile), `store.js`. English enum là dữ liệu, nhãn Việt thuộc UI. Mọi command có guard account Active; Teacher owner course; Student own enrollment/recipient. Khi guard lỗi không commit bản sao. Bảng mô tả transition đã triển khai; trường hợp chưa có UI hoặc chưa đủ rule ghi ở GAPS.md. Mã lỗi service: VALIDATION, FORBIDDEN, NOT_FOUND, CONFLICT (và các thông báo cụ thể); HTTP mapping dự kiến ở API-CONTRACT.md.

| Entity: From | Action | Actor/permission | Guard | To | Side effects | Lỗi |
|---|---|---|---|---|---|---|
| CourseVersion Draft/Rejected | saveDraft | owner | trường hợp khóa có ghi danh: giữ điều kiện/bài bắt buộc | Draft | bản đang publish không đổi | validation/conflict |
| Draft/Rejected | submitReview | owner | title, objective, benefits, price, dates, capacity, required blocks, final hợp lệ, lịch | PendingReview | audit | validation |
| PendingReview | withdrawReview | owner | chưa duyệt | Draft | giữ published pointer | conflict |
| PendingReview | review (Approved) | COURSE_REVIEW | pending, valid | Approved | course pointer mới; Unpublished thành Published; review/audit/notify | conflict/validation |
| PendingReview | review (Rejected) | COURSE_REVIEW | lý do | Rejected | review/audit/notify; không đổi pointer | validation |
| Approved | tạo draft | owner | không sửa trực tiếp | Approved + Draft | versionNo mới; ID logic giữ | forbidden |
| Course Published | closeRegistration | owner | own | Published + registrationClosed | chặn ghi danh, giữ nội dung | forbidden |
| Published | suspendCourse | COURSE_SUSPEND | lý do | Suspended | audit, notify; giữ order/history | validation |
| Suspended | restoreCourse | COURSE_SUSPEND | lý do; teacher active | Published | audit, notify; không đổi ngày | validation |
| Published Ended | archiveCourse | owner | không còn quyền lợi đang chạy; không suspend | Archived | không tuyển mới | conflict |
| Draft không tham chiếu | deleteDraft | owner | không enrollment/order/review | bị xóa | dọn draft | conflict |
| User Active | userStatus | USER_STATUS_MANAGE hoặc super | lý do; guard teacher/last super | Locked/Disabled | audit; có lựa chọn đình chỉ khi khóa khẩn | conflict |
| Locked/Disabled | userStatus | quyền tương ứng | role hợp lệ | Active | audit | validation |
| Student/Teacher | changeType | USER_TYPE_CHANGE | không có khóa active đang phụ trách; lý do | Teacher/Student | giữ lịch sử, audit | conflict |
| Role active | saveRole | super | tên unique; permission catalog + deps; không system | active | quyền hiệu lực thao tác kế tiếp, audit | validation |
| active | archiveRole | super | không role system, không được dùng | inactive | audit | conflict |
| UserRole tập cũ | assignRoles | super | role active, guard last super | tập mới | union quyền, audit | forbidden/conflict |
| Enrollment không có/Revoked | enrollFree / pay success | Student | active, course published, open/còn chỗ, price; không duplicate | Active | grant/reactivate event, notify | conflict |
| Active | refund | REFUND_MANAGE | Paid, lý do | Revoked | refund transaction, audit, notify, history giữ | conflict |
| Order mới | createOrder | Student | khóa có phí, open | Pending | amount/title/version snapshot, expiry; reuse pending hợp lệ | conflict |
| Pending | pay Success | Student owner | recheck version/amount/window/capacity/expiry | Paid | payment success + enrollment | conflict hoặc terminal cancel/expired |
| Pending | pay Failed/Cancelled | Student owner | pending | Failed/Cancelled | thất bại ghi transaction failed; không enrollment | conflict |
| Pending | reconcile | hệ thống khi đọc/dispatch | hết hạn | Expired | không cấp quyền | — |
| Paid | refund | REFUND_MANAGE | chưa refund, lý do | Refunded | Refund Success, revoke enrollment | conflict |
| Exam Draft | saveExam (publish=true) | owner | scope, MCQ, skill, time/attempt/pass | Published | snapshot câu hỏi và cấu hình | validation |
| Exam Published | retireExam | owner | không phá Final đang dùng | Retired | chặn lượt mới; lịch sử giữ | conflict |
| Attempt mới | startAttempt | Student | scope/quyền, deadline, maxAttempts, Final progress, assignment context | InProgress | snapshot, deadlineAt | conflict/forbidden |
| InProgress | answer | Student owner | trước deadline, option hợp lệ | InProgress | autosave | validation |
| InProgress | submitAttempt / reconcile | Student owner / hệ thống | manual hoặc timeout | Submitted | grade snapshot, submission nếu recipient hợp lệ, completion nếu đủ | conflict |
| Submitted | submitAttempt lặp | Student owner | cùng id | Submitted | trả kết quả cũ, không tính lại | — |
| AttemptAllowance | allowance | owner | learner enrolled, lý do | thêm record | tăng lượt theo examId | validation |
| Assignment Draft | publishAssignment | owner | khóa ongoing, recipients active, dates, payload | Published | snapshot recipients + notifications | validation |
| Published | addRecipients | owner | còn hạn, active, chưa có | Published | thêm recipient | conflict |
| Published | extendAssignment | owner | hạn mới không lùi, trong hỗ trợ | Published | giữ due snapshot cũ ở submission, notify/audit | validation |
| Published | withdrawAssignment | owner | lý do | Withdrawn | giữ submissions, notify | validation |
| Recipient NotStarted | startAssignment | Student owner | thời hạn/enrollment | InProgress (derived) | startedAt | conflict |
| NotStarted/InProgress/Submitted/Graded | submitAssignment | Student owner | lượt còn, context, deadline/late | Submitted hoặc Graded (derived) | thêm submission; chống lặp session/content | conflict |
| Submission chưa chấm | gradeSubmission | owner | essay score trong range | điểm nháp hoặc feedback published | notify nếu công bố | validation |
| Recipient bất kỳ | retryAssignment | owner | lý do | thêm lượt | giữ lần cũ, notify | validation |
| Session mới | saveSession / repeatSchedule | owner | ngày trong khóa, no overlap, HTTPS, giờ hợp lệ | Scheduled | sinh sessions hữu hạn | conflict |
| Scheduled tương lai | saveSession (id) | owner | trong khóa, no overlap | Scheduled | ghi history, notify | conflict |
| Scheduled tương lai | sessionStatus (Cancelled) | owner | lý do | Cancelled | giữ history, notify | validation |
| Scheduled đã qua | sessionStatus (Completed) | owner | sau endAt | Completed | không suy ra điểm danh | conflict |
| Cancelled | tạo bù | owner | session ref đúng khóa, không trùng | Cancelled + Scheduled mới | replacesSessionId | validation |
| Thread mới | createThread | Student enrolled | ongoing, own | Open | message/notify | forbidden |
| Open/Answered | threadReply | participant | Student trong hỗ trợ; Teacher có thể xử lý tồn | Open nếu Student, Answered nếu Teacher | message/notify | forbidden |
| Open/Answered | closeThread | participant | own | Closed | giữ lịch sử | forbidden |
| Ticket mới | createTicket | Student | order/course liên quan | Open | ghi event | forbidden |
| Open/InProgress/Resolved/Closed | handleTicket | TICKET_HANDLE | state transition hợp lệ; reopen có lý do | InProgress/Resolved/Closed | reply/event/visibility/audit/notify | validation |
| Resource mới | saveResource | teacher owner/RESOURCE_CREATE | type/payload valid | Draft (shared) / Published (private) | ResourceVersion tương ứng | validation |
| Published | saveResource | owner/RESOURCE_UPDATE | quyền; không archive | Published + Draft version (shared) hoặc Published version mới (private) | giữ version cũ | conflict |
| Draft version | publishResource | RESOURCE_PUBLISH | draft | Published | cập nhật pointer, giữ bản pin cũ | conflict |
| Draft/Published | archiveResource | owner/RESOURCE_ARCHIVE | tồn tại | Archived | không chọn mới, version cũ còn | conflict |
| CMS Published | saveCMS | CMS_UPDATE | payload | Published + Draft | public vẫn cũ | validation |
| CMS Draft | publishCMS | CMS_PUBLISH | có draft | Published | pointer theo version cuối, audit | conflict |
| Legacy collection | saveLegacyCollection / publishLegacyCollection | resource permissions | whitelist key, payload array | Draft/Published | projection theo danh mục, audit | validation |

## Lưu vs tính
- Lưu: reviewStatus, publicationStatus, registrationClosed, accessStatus, order/transaction status, exam/attempt status, assignment status, session status, ticket/thread status, resource/version status, user/role active. `Assignment.Closed` chưa có command UI riêng.
- Tính từ thời điểm: window NotOpen/Open/Full/Closed, phase Upcoming/Ongoing/Ended, overdue/late; `late` dùng dueSnapshot. Active enrollment không chuyển Completed, completion là record riêng.
- Progress = số logical lesson required có progress / số required (làm tròn %); final pass từ attempt. Không dùng XP làm điểm thi. Điểm weighted và skill tính từ snapshot. Dashboard/revenue đọc store; gross/refund/net tính từ transaction thành công.
- Reconcile khi app hoạt động/đọc store/action; không chạy cron khi đóng browser. Không đảm bảo transaction đa tab đồng thời; backend phải dùng transaction + unique constraints.
