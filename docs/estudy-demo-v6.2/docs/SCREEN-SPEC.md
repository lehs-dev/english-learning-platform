# Screen specification / UI-to-DTO

Thiết kế dùng lại pastel V5.1, layout workspace sidebar và Learner 11 mục. CSS responsive table overflow, form hai cột → một ở 450px; chưa xác nhận ảnh browser. Tìm kiếm, lọc, phân trang `Table`, modal và form dùng chung `ui.jsx`. Mọi form dưới có mapping trực tiếp tên `Fields.key` → DTO → field model cùng tên (trừ `id` khóa path, `optionsText` → `options[]`, `password` → demo `credential`, `sections[]` → nested version, `recipientIds` → Enrollment.id, `score` → manualScore, `extra` → AttemptAllowance.extra, `sessionId` → LearningSession.id/Submission.requestId, `body` → ThreadMessage/TicketEvent.body). SQL tên cột gợi ý PascalCase; types xem data dictionary.

## Màn nghiệp vụ, input và guard
| Screen / action | Actor | Component / method | Field key/type/required/validation | Show/disable / permission | State / output | Side effect |
| --- | --- | --- | --- | --- | --- | --- |
| Auth / đăng ký | Guest | register | name:string; email:string unique; password:string demo ≥8; confirmPassword:string khớp | Public; chỉ Student | New → Active | Không tạo enrollment |
| Profile / lưu | Account | profile | name:string required; avatar?:string; bio?:string; specialties?:string; experience?:string; levels?:string | Account Active, own | Active → Active | Profile dùng chung directory |
| users/accounts / tạo | Admin | createUser | name:string; email:string unique; password:string; confirmPassword:string; type:Student/Teacher/Admin; roleIds?:id[] | STUDENT_CREATE/TEACHER_CREATE/ADMIN_ACCOUNT_MANAGE | New → Active | Audit; Admin cần role active |
| users/accounts / sửa tên | Admin | updateUser | id:id; name:string | USER_UPDATE / ADMIN_ACCOUNT_MANAGE | Không đổi status | Audit |
| users/accounts / khóa-vô hiệu-kích hoạt | Admin | userStatus | id:id; status:Active/Locked/Disabled; reason:string required; emergency?:bool | USER_STATUS_MANAGE / ADMIN_ACCOUNT_MANAGE; khẩn thêm COURSE_SUSPEND | Active ↔ Locked/Disabled | Cấm last super; Teacher có published course phải transfer/suspend |
| users / đổi loại | Admin | changeType | id:id; type:Student/Teacher; reason:string | USER_TYPE_CHANGE | Student ↔ Teacher | Chặn dữ liệu hoạt động; phiên cũ mất quyền |
| roles / tạo-sửa-sao chép | Super Admin | saveRole | id?:id; name:string unique; description?:string; permissions:code[] nonempty | ROLE_MANAGE Super only | New/Active → Active | Tự thêm quyền xem; không sửa system |
| roles / lưu trữ | Super Admin | archiveRole | id:id | ROLE_MANAGE Super only | Active → Archived | Cấm role đang dùng/system |
| accounts / gán role | Super Admin | assignRoles | id:id (Admin); roleIds:id[] active nonempty | ROLE_ASSIGN Super only | Thay tập role | Áp dụng ngay; last super |
| courses / tạo khóa | Teacher | createCourse | title:string required | Teacher Active | New → Unpublished/Draft | Ngày tương đối mặc định |
| courses / tạo bản sửa | Teacher | newDraft | id:id Course | Owner; published; chưa có draft | Approved (giữ) + Draft | Clone nội dung, giữ logical IDs |
| courses / lưu nháp, section/lesson/block | Teacher | saveDraft | id:id version; courseId:id; title:string; description:string; level:string; topic:string; skills:string; objectives:string; benefits:string; price:int VND; capacity:int; registrationOpensAt:ISO; registrationClosesAt:ISO; startsAt:ISO; endsAt:ISO; finalExamId?:id; sections:SectionDTO[] | Owner; Draft/Rejected | Draft/Rejected → Draft | Aggregate PUT; không đổi bản công bố |
| courses / gửi duyệt | Teacher | submitReview | id:id Course | Owner; đủ validation | Draft/Rejected → PendingReview | Check lịch, ngày, giá, học liệu, ràng buộc đã ghi danh |
| courses / rút duyệt | Teacher | withdrawReview | id:id Course | Owner; PendingReview | PendingReview → Draft | Giữ bản live |
| review / quyết định | Admin | review | id:id Version; decision:Approved/Rejected; checklist:bool true; reason:string khi reject | COURSE_REVIEW; PendingReview | PendingReview → Approved/Rejected | Approve cập nhật con trỏ; không restore suspension; notify Teacher |
| courses / đóng tuyển sinh | Teacher | closeRegistration | id:id Course | Owner; Published | registrationClosed=false → true | Giữ quyền học cũ |
| courses / sao chép | Teacher | cloneCourse | id:id Course | Owner | New Draft | Không copy lịch sử/lịch/Final; cấp logical IDs mới |
| courses / xóa nháp | Teacher | deleteDraft | id:id Course | Owner; không review/reference | Unpublished Draft → Removed | Không xóa dữ liệu có lịch sử |
| courses / lưu trữ | Teacher | archiveCourse | id:id Course | Owner; Published Ended; hết tồn đọng | Published → Archived | Giữ entitlement xem lại; không bypass suspension |
| courses / đình chỉ | Admin | suspendCourse | id:id Course; reason:string | COURSE_SUSPEND | Published → Suspended | Chặn học/tuyển sinh/link; notify |
| courses / khôi phục | Admin | restoreCourse | id:id Course; reason:string | COURSE_SUSPEND; owner Teacher active | Suspended → Published | Giữ ngày cũ; notify |
| courses / chuyển giao | Admin | transferCourse | id:id Course; teacherId:id; reason:string | COURSE_TRANSFER; Teacher mới Active, không trùng lịch | Owner cũ → mới | Owner scope chuyển; tài nguyên gốc giữ tác giả |
| resources / tạo-sửa | Teacher/Admin | saveResource | id?:id; type:enum; title:string; topic?:string; level?:string; skill?:string; payload:ResourcePayload; sourceResourceId?:id | Teacher own; Admin RESOURCE_CREATE/UPDATE shared | New/Draft → Draft (shared) hoặc Published (private) | Version mới; giữ bản pin |
| resources / publish | Admin | publishResource | id:id Resource | RESOURCE_PUBLISH; shared draft | Draft → Published | Đổi publishedVersionId; giữ lịch sử |
| resources / archive | Teacher/Admin | archiveResource | id:id Resource | Teacher own; Admin RESOURCE_ARCHIVE shared | Draft/Published → Archived | Ngăn chọn mới, pin cũ giữ |
| resources / sao chép riêng | Teacher | copyResource | id:id shared Published | Teacher Active | New → Published private | sourceResourceId, không đổi chung |
| CourseDetail / ghi danh free | Student | enrollFree | id:id Course | Student active, Published, Open, free, capacity | New/Revoked → Active | Idempotent; không Order free |
| CourseDetail / mua demo | Student | createOrder | id:id Course | Student active, Open, paid, chưa active enrollment | New → Pending | Snapshot giá/version; 15 phút; không giữ chỗ |
| OrderList / mô phỏng | Student | pay | id:id Order; outcome:Success/Failed/Cancelled | Student own; Pending; kiểm lại giá/slot/window | Pending → Paid/Failed/Cancelled; reconcile Expired | Success grant một lần; stale cancel |
| orders / hoàn tiền | Admin | refund | id:id Order; reason:string | REFUND_MANAGE; Paid, Payment Success, current enrollment | Paid → Refunded; Active → Revoked | Full refund; lịch sử giữ; chặn lặp |
| CourseLesson / xác nhận hoặc Typing finish | Student | completeBlock | courseId:id; lessonId:id; blockId:id; sessionId:id; earned?:int; total?:int | learn; thuộc published lesson; valid context | Block new → Completed; lesson nếu đủ block | Chống session trùng/khác chủ; không XP lặp |
| bank / tạo-sửa-sao chép | Teacher | saveQuestion | id?:id; stem:string; options:string[] ≥2 unique; correct:string member; explanation:string; skill:enum; level:string; stimulus?:string; weight:number >0 | Owner active; Reading/Listening cần stimulus | New/Active → Active | Đề đã lưu giữ snapshot |
| bank / lưu trữ | Teacher | archiveQuestion | id:id | Owner | Active → Archived | Ngăn chọn mới |
| exams / lưu, publish, clone | Teacher | saveExam | id?:id; title:string; purpose:enum; courseId?:id; skill:string; level:string; questionIds:id[] unique; durationMinutes:int>0; maxAttempts:int>0; passPercent:0..100; opensAt?:ISO; closesAt?:ISO; publish:bool | Owner, course scope, skill đúng; đề dùng rồi không sửa | New/Draft → Draft/Published | Snapshot câu + policy; Final thuộc khóa |
| exams / ngừng công bố | Teacher | retireExam | id:id Exam | Owner; không pin published course/bài giao | Published/Draft → Retired | Lịch sử giữ |
| practice / bắt đầu-tiếp tục | Student | startAttempt | id:id Exam; recipientId?:id; courseId?:id; lessonId?:id; blockId?:id | Student active, entitlement, window, lượt; Final đủ bài | New → InProgress | Resume một lượt đúng context; snapshot câu/deadline |
| AttemptView / chọn đáp án | Student | answer | id:id Attempt; questionId:id; answer:string option | Own InProgress; active entitlement | InProgress → InProgress | Autosave |
| AttemptView / nộp | Student | submitAttempt | id:id Attempt | Own; InProgress; active entitlement | InProgress → Submitted | Grade weighted; assignment/context; idempotent |
| exams / cấp thêm lượt | Teacher | allowance | id:id Exam; studentId:id; extra:int 1..20; reason:string | Own course; active enrollment | Append allowance | Không xóa attempt |
| assignments / lưu nháp hoặc giao | Teacher | saveAssignment | id?:id; courseId:id; title:string; instructions:string; type:Essay/Typing/Resource/Assessment; resourceVersionId?:id; examId?:id; opensAt:ISO; dueAt:ISO; allowLate:bool; maxSubmissions:int; maxScore:number; recipientIds:id[]; publish:bool | Owner; Published Ongoing; resource/exam valid, deadline within support | New/Draft → Draft/Published | Nếu publish gọi publishAssignment cùng transaction |
| assignments / giao nháp | Teacher | publishAssignment | id:id Assignment; recipientIds:id[] | Owner; Draft; đủ recipient active | Draft → Published | Snapshot người nhận; không tự thêm học viên mới |
| assignments / thêm người nhận | Teacher | addRecipients | id:id Assignment; recipientIds:id[] | Owner; Published, còn hạn | Append only | Không trùng cặp assignment/enrollment |
| tasks / bắt đầu | Student | startAssignment | id:id Recipient | Own, entitlement, hạn/lượt | NotStarted → InProgress (derived) | startedAt; không ghi điểm |
| tasks / nộp text/typing/resource | Student | submitAssignment | id:id Recipient; content?:string; sessionId:id; earned?:int; total?:int | Own; started; Published; deadline/lượt | InProgress → Submitted/Graded | Snapshot hạn/late; request ID chống lặp; assessment nộp qua attempt |
| assignments / chấm và công bố | Teacher | gradeSubmission | id:id Submission; score?:number 0..maxScore; feedback:string; publish:bool | Owner course; chỉ manual score Essay | Submitted → Graded nếu publish | Không ghi đè autoScore; feedback draft riêng bằng timestamp |
| assignments / gia hạn | Teacher | extendAssignment | id:id Assignment; dueAt:ISO | Owner; Published; chỉ tăng, ≤ endsAt | Published → Published | Hạn cũ trong sub snapshot; thông báo |
| assignments / thêm lần nộp | Teacher | retryAssignment | id:id Recipient; reason:string | Owner; Published; không Assessment | extraSubmissions +1 | Không xóa lần cũ |
| assignments / thu hồi | Teacher | withdrawAssignment | id:id Assignment; reason:string | Owner; Published | Published → Withdrawn | Giữ submission |
| schedule / tạo-sửa-bù | Teacher | saveSession | id?:id; courseId:id; title:string; startAt:ISO; endAt:ISO; meetingUrl?:HTTPS; note?:string; replacesSessionId?:id | Owner; time range, no overlap; future; makeup từ Cancelled | New → Scheduled; reschedule Scheduled | Hủy cũ giữ history, bù link |
| schedule / lặp tuần | Teacher | repeatSchedule | courseId:id; title:string; from:date; to:date; days:int[] 0..6; start:HH:mm; end:HH:mm; meetingUrl?:HTTPS; note?:string | Owner; range ≤180 ngày, tất cả sessions valid | New sessions Scheduled | Atomic: lỗi một buổi không lưu cả nhóm |
| schedule / hủy-đã dạy | Teacher | sessionStatus | id:id Session; status:Cancelled/Completed; reason:string nếu cancel | Owner; Scheduled; complete sau end | Scheduled → Cancelled/Completed | Giữ lịch sử |
| qa / đặt câu hỏi | Student | createThread | courseId:id; lessonId?:id; subject:string; body:string | Enrollment active; Ongoing | New → Open | Private; notify Teacher |
| qa / trả lời | Teacher/Student | threadReply | id:id Thread; body:string | Participant; Teacher owner, Student support period | Open/Answered → Answered (Teacher) / Open (Student) | Notify đối phương |
| qa / đóng | Teacher/Student | closeThread | id:id Thread | Participant | Open/Answered → Closed | Không thêm reply |
| tickets / gửi | Student | createTicket | courseId?:id; orderId?:id; category:enum; subject:string; description:string; evidence?:string | Student own course/order | New → Open | Không tự refund/suspend |
| tickets / nhận-xử lý-phản hồi | Admin | handleTicket | id:id Ticket; status:enum; assign?:bool; body?:string; internal?:bool | TICKET_HANDLE; transition hợp lệ; reopen reason | Open → InProgress → Resolved → Closed; reopen InProgress | Internal note không hiện Student |
| notifications / đọc tất cả hoặc một | Teacher/Student/Admin | readNotification | id?:id Notification | Own active | Unread → Read | readAt idempotent |
| students / nhắc học | Teacher | remind | id:id Enrollment; body?:string | Owner course | Không đổi enrollment | Thông báo demo |
| cms / lưu nháp | Admin | saveCMS | payload:SiteConfigDTO (headline, CTA, FAQ hợp lệ) | CMS_UPDATE | New Draft | Không đổi published |
| cms / publish nháp | Admin | publishCMS | Không body | CMS_PUBLISH; draft tồn tại | Draft → Published; cũ → Retired | Landing projection |
| legacy / lưu danh mục/module | Admin | saveLegacyCollection | key:string allowlist; rows:typed array; operation?:string UI only | Resource aggregate CREATE+UPDATE+ARCHIVE; modules CMS_UPDATE | New Draft | Giữ bản published |
| legacy / publish danh mục | Admin | publishLegacyCollection | key:string allowlist | RESOURCE_PUBLISH hoặc CMS_PUBLISH | Draft → Published; cũ → Retired | getContent projection cập nhật |

## Màn đọc / trạng thái
| Screen | Component | Read DTO/filter | Guard | Data/empty |
| --- | --- | --- | --- | --- |
| Auth login | authenticate | email:string; password:string demo | Account active, portal đúng type | Phiên UI; không token thật |
| Catalogue / filter, chi tiết | publicCatalog/publicCourse | q, level, teacherId, window, fee | Public projection Published only | Không payload/link/answers |
| Teacher directory | TeacherDirectory | teacherId filter | Active Teacher | Public info |
| Kho chung | SharedLibrary | type,q,resourceId | Shared Published only | Free view/practice, không paywall |
| Khóa của tôi/chi tiết bài | Catalog/CourseDetail/CourseLesson, canLearn | courseId, lessonId | Own enrollment; nội dung chỉ canLearn | Projection progress; không draft |
| Đề/lượt/kết quả | LearnerExams/AttemptView | examId, attemptId | Own result/entitlement; feedback policy | Score only nếu Assessment; solutions Practice |
| Bài giao và lần nộp | LearnerAssignments | recipientId,courseId | Own recipient | Late/overdue/progress derived |
| Lịch | Schedules Student | courseId,status | Own enrollment; link chỉ canLearn + Ongoing | Private URL gated |
| Đơn | OrderList | orderId,status | Own order | Snapshot/history |
| Thread list/detail | Threads | courseId,threadId,status | Student own enrollment/Teacher owner | Private |
| Ticket list | Tickets | ticketId,status | Own reporter; hide internal note | Reporter projection |
| Thông báo list | Notifications | recipient actor | Own | Unread count |
| Dashboard | TeacherStudio overview | owner scope | Teacher Active | Derived counts, net revenue |
| Khóa list/detail/preview | TeacherCourses/CourseEditor | id,q,status | Owner | Draft/live compare |
| Kho học liệu list/preview | ResourceLibrary | type/status/q | Shared published or own | Version/use count |
| Ngân hàng list | Bank | q,skill | Owner | Owner rows |
| Đề preview/lịch sử | ExamStudio | purpose,examId | Owner | Scoped |
| Bài giao/recipient/submission detail | TeacherAssignments | status,q,assignmentId | Owner course | Derived submitted count |
| Học viên list/detail | Enrollments | q,status,courseId | Owner course | Course only |
| Lịch list | Schedules Teacher | q,status | Owner | UTC+7 |
| Báo cáo | Reports | courseId,from,to | Owner | Formula xem spec |
| Dashboard | AdminPortal overview | actor scope | DASHBOARD_VIEW + quyền nguồn | Metrics từ store |
| User/Admin list/detail | Users | q,status | USER_VIEW / ADMIN_ACCOUNT_VIEW | No credential |
| Role/permission list | Roles | q | ROLE_VIEW | Read only trừ Super |
| Kho list/version/legacy | ResourceLibrary/LegacyCollections | q,status,key | RESOURCE_VIEW | Show latest + published |
| CMS preview | CMS | none | CMS_VIEW | Draft/published |
| Review list/detail | ReviewCourses | q,status,versionId | COURSE_VIEW | Read review content |
| Course oversight | Oversight | q,status,id | COURSE_VIEW | Enrollment/schedule counts only if permission |
| Enrollment list/detail | Enrollments | q,status,id | ENROLLMENT_VIEW; results require LEARNING_RESULT_VIEW | Read-only |
| Lịch | Schedules Admin | q,status | SCHEDULE_VIEW | Read-only |
| Kết quả | Results | q | LEARNING_RESULT_VIEW | Read-only |
| Orders/ledger/revenue | Orders/Revenue | q,status,from,to | ORDER_VIEW; REVENUE_VIEW cho gross/refund/net | Read ledger, date transaction |
| Tickets detail | Tickets admin | q,status,ticketId | TICKET_VIEW | Internal notes admin only |
| Reports | Reports | courseId,from,to | REPORT_VIEW + source permissions | Derived metrics |
| Audit | Audit | q | AUDIT_VIEW | Append only / read-only UI |

## Chi tiết field đặc biệt
- CourseEditor: tab thông tin/giáo trình/preview, chương/bài/block add/remove/reorder giữ ID đến Lưu nháp. Bản Approved read-only; nút tạo draft; PendingReview chỉ rút, Rejected sửa. Bản công bố và draft so sánh. Tất cả ngày hiển thị UTC+7, nhập `datetime-local` → ISO. Nội dung resource chọn `resourceVersionId`, Practice chọn `examId`.
- PayloadEditor: Typing nhập mỗi dòng EN | VI; Vocabulary EN | VI | example. Text/Grammar/Reading textarea; Audio TTS/URL; Video/Document URL; IPA text + example. Parse sang typed payload, không JSON textarea.
- Bank: `optionsText` mỗi dòng một option → `options`, `correct` phải khớp một option; stimulus text cho Reading/Listening. Exam form `questionIds` checkbox theo thứ tự chọn, purpose, skill, course, duration, attempts, pass, open/close. Preview Teacher thấy đáp án; Learner chỉ policy.
- Assignment form `recipientIds` snapshot khi giao, chọn tất cả hoặc nhiều enrollment; Essay text, Typing reuse TypingStudio, Resource xác nhận, Assessment reuse engine. Latest/history tách.
- Admin Role checkbox theo nhóm, quyền source auto-add; account RoleIds multi. Không show permission super-only trong role thường. Confirmation bằng browser prompt/confirm cho thao tác phá hủy; lý do bắt buộc model.
- Empty list có “Không có dữ liệu phù hợp”; 403/404 card cho route không quyền/không thấy; `Feedback` lỗi validation ở màn/form. Hiện tại chưa có fieldErrors riêng từng input, không loading fake.
- UI-only: tab, search/filter, page, preview, open/close modal, reorder local, back, tour, link media/TTS, lật flashcard. Không tạo endpoint cho từng icon.
- Các form legacy `Catalog`: field schema trực tiếp trong `src/ContentManager.jsx` (grammarNotes, chapters, sounds, articles, words, sentences, grammar, questions, videos, plan); row DTO giữ cấu trúc cũ; `modules` field id/name/short/desc/count/icon/hidden. Publish aggregate version.
