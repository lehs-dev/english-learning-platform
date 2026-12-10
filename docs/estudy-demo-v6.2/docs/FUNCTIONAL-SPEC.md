# Functional specification — V6.0 (implementation-oriented)

Mục tiêu: tự học song song khóa nhóm có Teacher; Admin giám sát, RBAC theo nhiệm vụ, không thay Teacher giảng dạy. Guest không có session; Student/Teacher là account type cố định; Admin có role; Super Admin bảo vệ quản trị. Không có backend, booking 1:1, tiền thật, certification, AI scoring. Các use case sau theo action thực; read/query và các exception UI chi tiết xem traceability/route map.

## Guest

### L00-01 — Auth / đăng ký
- Mục đích: Không tạo enrollment.
- Precondition: Public; chỉ Student.
- Trigger: thao tác Auth / đăng ký trên màn tương ứng.
- Main flow: nhập/chọn name:string; email:string unique; password:string demo ≥8; confirmPassword:string khớp; gọi `register`; validate quyền và dữ liệu; ghi User; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Active; side effect: Không tạo enrollment.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-REG-01.
## Account

### U00-01 — Profile / lưu
- Mục đích: Profile dùng chung directory.
- Precondition: Account Active, own.
- Trigger: thao tác Profile / lưu trên màn tương ứng.
- Main flow: nhập/chọn name:string required; avatar?:string; bio?:string; specialties?:string; experience?:string; levels?:string; gọi `profile`; validate quyền và dữ liệu; ghi User/Profile; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Active → Active; side effect: Profile dùng chung directory.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-REG-01 (model một phần).
## Student

### L02-01 — CourseDetail / ghi danh free
- Mục đích: Idempotent; không Order free.
- Precondition: Student active, Published, Open, free, capacity.
- Trigger: thao tác CourseDetail / ghi danh free trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `enrollFree`; validate quyền và dữ liệu; ghi CourseVersion, Enrollment, EnrollmentEvent, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New/Revoked → Active; side effect: Idempotent; không Order free.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ENROLL-01.

### L02-02 — CourseDetail / mua demo
- Mục đích: Snapshot giá/version; 15 phút; không giữ chỗ.
- Precondition: Student active, Open, paid, chưa active enrollment.
- Trigger: thao tác CourseDetail / mua demo trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `createOrder`; validate quyền và dữ liệu; ghi Order, CourseVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Pending; side effect: Snapshot giá/version; 15 phút; không giữ chỗ.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-PAY-01; TC-PAY-02.

### L02-03 — OrderList / mô phỏng
- Mục đích: Success grant một lần; stale cancel.
- Precondition: Student own; Pending; kiểm lại giá/slot/window.
- Trigger: thao tác OrderList / mô phỏng trên màn tương ứng.
- Main flow: nhập/chọn id:id Order; outcome:Success/Failed/Cancelled; gọi `pay`; validate quyền và dữ liệu; ghi Order, Transaction, Enrollment, EnrollmentEvent, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Pending → Paid/Failed/Cancelled; reconcile Expired; side effect: Success grant một lần; stale cancel.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-PAY-01; TC-PAY-02; TC-RELOAD-01.

### L03-01/T10-01 — CourseLesson / xác nhận hoặc Typing finish
- Mục đích: Chống session trùng/khác chủ; không XP lặp.
- Precondition: learn; thuộc published lesson; valid context.
- Trigger: thao tác CourseLesson / xác nhận hoặc Typing finish trên màn tương ứng.
- Main flow: nhập/chọn courseId:id; lessonId:id; blockId:id; sessionId:id; earned?:int; total?:int; gọi `completeBlock`; validate quyền và dữ liệu; ghi LearningSession, LessonProgress, CourseCompletion, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Block new → Completed; lesson nếu đủ block; side effect: Chống session trùng/khác chủ; không XP lặp.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-FINAL-01; TC-FINAL-02; TC-CONTEXT-01.

### L03-02 — practice / bắt đầu-tiếp tục
- Mục đích: Resume một lượt đúng context; snapshot câu/deadline.
- Precondition: Student active, entitlement, window, lượt; Final đủ bài.
- Trigger: thao tác practice / bắt đầu-tiếp tục trên màn tương ứng.
- Main flow: nhập/chọn id:id Exam; recipientId?:id; courseId?:id; lessonId?:id; blockId?:id; gọi `startAttempt`; validate quyền và dữ liệu; ghi Exam, Attempt, Enrollment, Allowance, Recipient; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → InProgress; side effect: Resume một lượt đúng context; snapshot câu/deadline.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-02; TC-FINAL-01.

### L03-03 — AttemptView / chọn đáp án
- Mục đích: Autosave.
- Precondition: Own InProgress; active entitlement.
- Trigger: thao tác AttemptView / chọn đáp án trên màn tương ứng.
- Main flow: nhập/chọn id:id Attempt; questionId:id; answer:string option; gọi `answer`; validate quyền và dữ liệu; ghi Attempt, AttemptAnswer; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: InProgress → InProgress; side effect: Autosave.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-02.

### L03-04 — AttemptView / nộp
- Mục đích: Grade weighted; assignment/context; idempotent.
- Precondition: Own; InProgress; active entitlement.
- Trigger: thao tác AttemptView / nộp trên màn tương ứng.
- Main flow: nhập/chọn id:id Attempt; gọi `submitAttempt`; validate quyền và dữ liệu; ghi Attempt, AttemptSkillResult, Submission, LearningSession, Progress, Completion, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: InProgress → Submitted; side effect: Grade weighted; assignment/context; idempotent.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-02; TC-FINAL-01.

### L03-05 — tasks / bắt đầu
- Mục đích: startedAt; không ghi điểm.
- Precondition: Own, entitlement, hạn/lượt.
- Trigger: thao tác tasks / bắt đầu trên màn tương ứng.
- Main flow: nhập/chọn id:id Recipient; gọi `startAssignment`; validate quyền và dữ liệu; ghi AssignmentRecipient; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: NotStarted → InProgress (derived); side effect: startedAt; không ghi điểm.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-01; TC-ASSIGN-04.

### L03-06 — tasks / nộp text/typing/resource
- Mục đích: Snapshot hạn/late; request ID chống lặp; assessment nộp qua attempt.
- Precondition: Own; started; Published; deadline/lượt.
- Trigger: thao tác tasks / nộp text/typing/resource trên màn tương ứng.
- Main flow: nhập/chọn id:id Recipient; content?:string; sessionId:id; earned?:int; total?:int; gọi `submitAssignment`; validate quyền và dữ liệu; ghi Submission, LearningSession, Recipient, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: InProgress → Submitted/Graded; side effect: Snapshot hạn/late; request ID chống lặp; assessment nộp qua attempt.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-01; TC-ASSIGN-04; TC-SUBMIT-01.

### L03-07/T12-01 — qa / đặt câu hỏi
- Mục đích: Private; notify Teacher.
- Precondition: Enrollment active; Ongoing.
- Trigger: thao tác qa / đặt câu hỏi trên màn tương ứng.
- Main flow: nhập/chọn courseId:id; lessonId?:id; subject:string; body:string; gọi `createThread`; validate quyền và dữ liệu; ghi QuestionThread, ThreadMessage, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Open; side effect: Private; notify Teacher.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-QA-01.

### L03-10 — tickets / gửi
- Mục đích: Không tự refund/suspend.
- Precondition: Student own course/order.
- Trigger: thao tác tickets / gửi trên màn tương ứng.
- Main flow: nhập/chọn courseId?:id; orderId?:id; category:enum; subject:string; description:string; evidence?:string; gọi `createTicket`; validate quyền và dữ liệu; ghi SupportTicket; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Open; side effect: Không tự refund/suspend.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-TICKET-01.
## Teacher

### T03-01 — courses / tạo khóa
- Mục đích: Ngày tương đối mặc định.
- Precondition: Teacher Active.
- Trigger: thao tác courses / tạo khóa trên màn tương ứng.
- Main flow: nhập/chọn title:string required; gọi `createCourse`; validate quyền và dữ liệu; ghi Course, CourseVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Unpublished/Draft; side effect: Ngày tương đối mặc định.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-01.

### T04-01 — courses / tạo bản sửa
- Mục đích: Clone nội dung, giữ logical IDs.
- Precondition: Owner; published; chưa có draft.
- Trigger: thao tác courses / tạo bản sửa trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `newDraft`; validate quyền và dữ liệu; ghi CourseVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Approved (giữ) + Draft; side effect: Clone nội dung, giữ logical IDs.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-03; TC-FINAL-02.

### T03-02/T05-01 — courses / lưu nháp, section/lesson/block
- Mục đích: Aggregate PUT; không đổi bản công bố.
- Precondition: Owner; Draft/Rejected.
- Trigger: thao tác courses / lưu nháp, section/lesson/block trên màn tương ứng.
- Main flow: nhập/chọn id:id version; courseId:id; title:string; description:string; level:string; topic:string; skills:string; objectives:string; benefits:string; price:int VND; capacity:int; registrationOpensAt:ISO; registrationClosesAt:ISO; startsAt:ISO; endsAt:ISO; finalExamId?:id; sections:SectionDTO[]; gọi `saveDraft`; validate quyền và dữ liệu; ghi CourseVersion, Section, Lesson, ContentBlock; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Draft/Rejected → Draft; side effect: Aggregate PUT; không đổi bản công bố.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-01; TC-COURSE-05.

### T04-02 — courses / gửi duyệt
- Mục đích: Check lịch, ngày, giá, học liệu, ràng buộc đã ghi danh.
- Precondition: Owner; đủ validation.
- Trigger: thao tác courses / gửi duyệt trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `submitReview`; validate quyền và dữ liệu; ghi CourseVersion, ResourceVersion, Exam, Session, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Draft/Rejected → PendingReview; side effect: Check lịch, ngày, giá, học liệu, ràng buộc đã ghi danh.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-01; TC-COURSE-05.

### T04-03 — courses / rút duyệt
- Mục đích: Giữ bản live.
- Precondition: Owner; PendingReview.
- Trigger: thao tác courses / rút duyệt trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `withdrawReview`; validate quyền và dữ liệu; ghi CourseVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: PendingReview → Draft; side effect: Giữ bản live.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-03 (manual).

### T03-03 — courses / đóng tuyển sinh
- Mục đích: Giữ quyền học cũ.
- Precondition: Owner; Published.
- Trigger: thao tác courses / đóng tuyển sinh trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `closeRegistration`; validate quyền và dữ liệu; ghi Course; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: registrationClosed=false → true; side effect: Giữ quyền học cũ.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-04.

### T03-04 — courses / sao chép
- Mục đích: Không copy lịch sử/lịch/Final; cấp logical IDs mới.
- Precondition: Owner.
- Trigger: thao tác courses / sao chép trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `cloneCourse`; validate quyền và dữ liệu; ghi Course, CourseVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New Draft; side effect: Không copy lịch sử/lịch/Final; cấp logical IDs mới.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-05 (manual).

### T03-05 — courses / xóa nháp
- Mục đích: Không xóa dữ liệu có lịch sử.
- Precondition: Owner; không review/reference.
- Trigger: thao tác courses / xóa nháp trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `deleteDraft`; validate quyền và dữ liệu; ghi Course, CourseVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Unpublished Draft → Removed; side effect: Không xóa dữ liệu có lịch sử.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-04.

### T03-06 — courses / lưu trữ
- Mục đích: Giữ entitlement xem lại; không bypass suspension.
- Precondition: Owner; Published Ended; hết tồn đọng.
- Trigger: thao tác courses / lưu trữ trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; gọi `archiveCourse`; validate quyền và dữ liệu; ghi Course; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Published → Archived; side effect: Giữ entitlement xem lại; không bypass suspension.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-04 (manual).

### T06-03 — resources / sao chép riêng
- Mục đích: sourceResourceId, không đổi chung.
- Precondition: Teacher Active.
- Trigger: thao tác resources / sao chép riêng trên màn tương ứng.
- Main flow: nhập/chọn id:id shared Published; gọi `copyResource`; validate quyền và dữ liệu; ghi Resource, ResourceVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Published private; side effect: sourceResourceId, không đổi chung.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RESOURCE-02.

### T07-01 — bank / tạo-sửa-sao chép
- Mục đích: Đề đã lưu giữ snapshot.
- Precondition: Owner active; Reading/Listening cần stimulus.
- Trigger: thao tác bank / tạo-sửa-sao chép trên màn tương ứng.
- Main flow: nhập/chọn id?:id; stem:string; options:string[] ≥2 unique; correct:string member; explanation:string; skill:enum; level:string; stimulus?:string; weight:number >0; gọi `saveQuestion`; validate quyền và dữ liệu; ghi Question; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New/Active → Active; side effect: Đề đã lưu giữ snapshot.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-03.

### T07-02 — bank / lưu trữ
- Mục đích: Ngăn chọn mới.
- Precondition: Owner.
- Trigger: thao tác bank / lưu trữ trên màn tương ứng.
- Main flow: nhập/chọn id:id; gọi `archiveQuestion`; validate quyền và dữ liệu; ghi Question; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Active → Archived; side effect: Ngăn chọn mới.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-03 (manual).

### T08-01 — exams / lưu, publish, clone
- Mục đích: Snapshot câu + policy; Final thuộc khóa.
- Precondition: Owner, course scope, skill đúng; đề dùng rồi không sửa.
- Trigger: thao tác exams / lưu, publish, clone trên màn tương ứng.
- Main flow: nhập/chọn id?:id; title:string; purpose:enum; courseId?:id; skill:string; level:string; questionIds:id[] unique; durationMinutes:int>0; maxAttempts:int>0; passPercent:0..100; opensAt?:ISO; closesAt?:ISO; publish:bool; gọi `saveExam`; validate quyền và dữ liệu; ghi Exam, Question snapshots, CourseVersion read; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New/Draft → Draft/Published; side effect: Snapshot câu + policy; Final thuộc khóa.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-01; TC-EXAM-03.

### T08-02 — exams / ngừng công bố
- Mục đích: Lịch sử giữ.
- Precondition: Owner; không pin published course/bài giao.
- Trigger: thao tác exams / ngừng công bố trên màn tương ứng.
- Main flow: nhập/chọn id:id Exam; gọi `retireExam`; validate quyền và dữ liệu; ghi Exam; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Published/Draft → Retired; side effect: Lịch sử giữ.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-03 (manual).

### T08-03 — exams / cấp thêm lượt
- Mục đích: Không xóa attempt.
- Precondition: Own course; active enrollment.
- Trigger: thao tác exams / cấp thêm lượt trên màn tương ứng.
- Main flow: nhập/chọn id:id Exam; studentId:id; extra:int 1..20; reason:string; gọi `allowance`; validate quyền và dữ liệu; ghi AttemptAllowance, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Append allowance; side effect: Không xóa attempt.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-EXAM-03.

### T09-01 — assignments / lưu nháp hoặc giao
- Mục đích: Nếu publish gọi publishAssignment cùng transaction.
- Precondition: Owner; Published Ongoing; resource/exam valid, deadline within support.
- Trigger: thao tác assignments / lưu nháp hoặc giao trên màn tương ứng.
- Main flow: nhập/chọn id?:id; courseId:id; title:string; instructions:string; type:Essay/Typing/Resource/Assessment; resourceVersionId?:id; examId?:id; opensAt:ISO; dueAt:ISO; allowLate:bool; maxSubmissions:int; maxScore:number; recipientIds:id[]; publish:bool; gọi `saveAssignment`; validate quyền và dữ liệu; ghi Assignment, Recipient, Enrollment, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New/Draft → Draft/Published; side effect: Nếu publish gọi publishAssignment cùng transaction.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-03; TC-ASSIGN-04.

### T09-02 — assignments / giao nháp
- Mục đích: Snapshot người nhận; không tự thêm học viên mới.
- Precondition: Owner; Draft; đủ recipient active.
- Trigger: thao tác assignments / giao nháp trên màn tương ứng.
- Main flow: nhập/chọn id:id Assignment; recipientIds:id[]; gọi `publishAssignment`; validate quyền và dữ liệu; ghi Assignment, Recipient, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Draft → Published; side effect: Snapshot người nhận; không tự thêm học viên mới.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-03.

### T09-03 — assignments / thêm người nhận
- Mục đích: Không trùng cặp assignment/enrollment.
- Precondition: Owner; Published, còn hạn.
- Trigger: thao tác assignments / thêm người nhận trên màn tương ứng.
- Main flow: nhập/chọn id:id Assignment; recipientIds:id[]; gọi `addRecipients`; validate quyền và dữ liệu; ghi AssignmentRecipient, Enrollment, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Append only; side effect: Không trùng cặp assignment/enrollment.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-03.

### T09-04 — assignments / chấm và công bố
- Mục đích: Không ghi đè autoScore; feedback draft riêng bằng timestamp.
- Precondition: Owner course; chỉ manual score Essay.
- Trigger: thao tác assignments / chấm và công bố trên màn tương ứng.
- Main flow: nhập/chọn id:id Submission; score?:number 0..maxScore; feedback:string; publish:bool; gọi `gradeSubmission`; validate quyền và dữ liệu; ghi Submission, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Submitted → Graded nếu publish; side effect: Không ghi đè autoScore; feedback draft riêng bằng timestamp.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-05; TC-USER-02.

### T09-05 — assignments / gia hạn
- Mục đích: Hạn cũ trong sub snapshot; thông báo.
- Precondition: Owner; Published; chỉ tăng, ≤ endsAt.
- Trigger: thao tác assignments / gia hạn trên màn tương ứng.
- Main flow: nhập/chọn id:id Assignment; dueAt:ISO; gọi `extendAssignment`; validate quyền và dữ liệu; ghi Assignment, Audit, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Published → Published; side effect: Hạn cũ trong sub snapshot; thông báo.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-04.

### T09-06 — assignments / thêm lần nộp
- Mục đích: Không xóa lần cũ.
- Precondition: Owner; Published; không Assessment.
- Trigger: thao tác assignments / thêm lần nộp trên màn tương ứng.
- Main flow: nhập/chọn id:id Recipient; reason:string; gọi `retryAssignment`; validate quyền và dữ liệu; ghi AssignmentRecipient, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: extraSubmissions +1; side effect: Không xóa lần cũ.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-04 (manual).

### T09-07 — assignments / thu hồi
- Mục đích: Giữ submission.
- Precondition: Owner; Published.
- Trigger: thao tác assignments / thu hồi trên màn tương ứng.
- Main flow: nhập/chọn id:id Assignment; reason:string; gọi `withdrawAssignment`; validate quyền và dữ liệu; ghi Assignment, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Published → Withdrawn; side effect: Giữ submission.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ASSIGN-04.

### T11-01 — schedule / tạo-sửa-bù
- Mục đích: Hủy cũ giữ history, bù link.
- Precondition: Owner; time range, no overlap; future; makeup từ Cancelled.
- Trigger: thao tác schedule / tạo-sửa-bù trên màn tương ứng.
- Main flow: nhập/chọn id?:id; courseId:id; title:string; startAt:ISO; endAt:ISO; meetingUrl?:HTTPS; note?:string; replacesSessionId?:id; gọi `saveSession`; validate quyền và dữ liệu; ghi ScheduleSession, CourseVersion, Audit, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Scheduled; reschedule Scheduled; side effect: Hủy cũ giữ history, bù link.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-SCH-01; TC-SCH-02.

### T11-02 — schedule / lặp tuần
- Mục đích: Atomic: lỗi một buổi không lưu cả nhóm.
- Precondition: Owner; range ≤180 ngày, tất cả sessions valid.
- Trigger: thao tác schedule / lặp tuần trên màn tương ứng.
- Main flow: nhập/chọn courseId:id; title:string; from:date; to:date; days:int[] 0..6; start:HH:mm; end:HH:mm; meetingUrl?:HTTPS; note?:string; gọi `repeatSchedule`; validate quyền và dữ liệu; ghi ScheduleSession, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New sessions Scheduled; side effect: Atomic: lỗi một buổi không lưu cả nhóm.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-SCH-01 (manual).

### T11-03 — schedule / hủy-đã dạy
- Mục đích: Giữ lịch sử.
- Precondition: Owner; Scheduled; complete sau end.
- Trigger: thao tác schedule / hủy-đã dạy trên màn tương ứng.
- Main flow: nhập/chọn id:id Session; status:Cancelled/Completed; reason:string nếu cancel; gọi `sessionStatus`; validate quyền và dữ liệu; ghi ScheduleSession, Audit, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Scheduled → Cancelled/Completed; side effect: Giữ lịch sử.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-SCH-02.

### T10-02 — students / nhắc học
- Mục đích: Thông báo demo.
- Precondition: Owner course.
- Trigger: thao tác students / nhắc học trên màn tương ứng.
- Main flow: nhập/chọn id:id Enrollment; body?:string; gọi `remind`; validate quyền và dữ liệu; ghi Enrollment, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Không đổi enrollment; side effect: Thông báo demo.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-REPORT-01 (manual).
## Teacher/Student

### T12-02/L03-08 — qa / trả lời
- Mục đích: Notify đối phương.
- Precondition: Participant; Teacher owner, Student support period.
- Trigger: thao tác qa / trả lời trên màn tương ứng.
- Main flow: nhập/chọn id:id Thread; body:string; gọi `threadReply`; validate quyền và dữ liệu; ghi ThreadMessage, QuestionThread, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Open/Answered → Answered (Teacher) / Open (Student); side effect: Notify đối phương.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-QA-01.

### T12-03/L03-09 — qa / đóng
- Mục đích: Không thêm reply.
- Precondition: Participant.
- Trigger: thao tác qa / đóng trên màn tương ứng.
- Main flow: nhập/chọn id:id Thread; gọi `closeThread`; validate quyền và dữ liệu; ghi QuestionThread; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Open/Answered → Closed; side effect: Không thêm reply.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-QA-01.
## Teacher/Admin

### T06-01/A04-01 — resources / tạo-sửa
- Mục đích: Version mới; giữ bản pin.
- Precondition: Teacher own; Admin RESOURCE_CREATE/UPDATE shared.
- Trigger: thao tác resources / tạo-sửa trên màn tương ứng.
- Main flow: nhập/chọn id?:id; type:enum; title:string; topic?:string; level?:string; skill?:string; payload:ResourcePayload; sourceResourceId?:id; gọi `saveResource`; validate quyền và dữ liệu; ghi Resource, ResourceVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New/Draft → Draft (shared) hoặc Published (private); side effect: Version mới; giữ bản pin.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RESOURCE-01; TC-RESOURCE-02.

### T06-02/A04-03 — resources / archive
- Mục đích: Ngăn chọn mới, pin cũ giữ.
- Precondition: Teacher own; Admin RESOURCE_ARCHIVE shared.
- Trigger: thao tác resources / archive trên màn tương ứng.
- Main flow: nhập/chọn id:id Resource; gọi `archiveResource`; validate quyền và dữ liệu; ghi Resource, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Draft/Published → Archived; side effect: Ngăn chọn mới, pin cũ giữ.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RESOURCE-01.
## Admin

### A02-01 — users/accounts / tạo
- Mục đích: Audit; Admin cần role active.
- Precondition: STUDENT_CREATE/TEACHER_CREATE/ADMIN_ACCOUNT_MANAGE.
- Trigger: thao tác users/accounts / tạo trên màn tương ứng.
- Main flow: nhập/chọn name:string; email:string unique; password:string; confirmPassword:string; type:Student/Teacher/Admin; roleIds?:id[]; gọi `createUser`; validate quyền và dữ liệu; ghi User, UserRole, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New → Active; side effect: Audit; Admin cần role active.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RBAC-01 (một phần).

### A02-02 — users/accounts / sửa tên
- Mục đích: Audit.
- Precondition: USER_UPDATE / ADMIN_ACCOUNT_MANAGE.
- Trigger: thao tác users/accounts / sửa tên trên màn tương ứng.
- Main flow: nhập/chọn id:id; name:string; gọi `updateUser`; validate quyền và dữ liệu; ghi User, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Không đổi status; side effect: Audit.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-USER-01 (liên quan).

### A02-03 — users/accounts / khóa-vô hiệu-kích hoạt
- Mục đích: Cấm last super; Teacher có published course phải transfer/suspend.
- Precondition: USER_STATUS_MANAGE / ADMIN_ACCOUNT_MANAGE; khẩn thêm COURSE_SUSPEND.
- Trigger: thao tác users/accounts / khóa-vô hiệu-kích hoạt trên màn tương ứng.
- Main flow: nhập/chọn id:id; status:Active/Locked/Disabled; reason:string required; emergency?:bool; gọi `userStatus`; validate quyền và dữ liệu; ghi User, Course, Notification, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Active ↔ Locked/Disabled; side effect: Cấm last super; Teacher có published course phải transfer/suspend.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-USER-01; TC-RBAC-04.

### A02-04 — users / đổi loại
- Mục đích: Chặn dữ liệu hoạt động; phiên cũ mất quyền.
- Precondition: USER_TYPE_CHANGE.
- Trigger: thao tác users / đổi loại trên màn tương ứng.
- Main flow: nhập/chọn id:id; type:Student/Teacher; reason:string; gọi `changeType`; validate quyền và dữ liệu; ghi User, Course, Enrollment, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Student ↔ Teacher; side effect: Chặn dữ liệu hoạt động; phiên cũ mất quyền.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-USER-01.

### A06-01 — review / quyết định
- Mục đích: Approve cập nhật con trỏ; không restore suspension; notify Teacher.
- Precondition: COURSE_REVIEW; PendingReview.
- Trigger: thao tác review / quyết định trên màn tương ứng.
- Main flow: nhập/chọn id:id Version; decision:Approved/Rejected; checklist:bool true; reason:string khi reject; gọi `review`; validate quyền và dữ liệu; ghi CourseVersion, Course, CourseReview, Audit, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: PendingReview → Approved/Rejected; side effect: Approve cập nhật con trỏ; không restore suspension; notify Teacher.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-COURSE-02; TC-COURSE-03; TC-RBAC-02.

### A06-02 — courses / đình chỉ
- Mục đích: Chặn học/tuyển sinh/link; notify.
- Precondition: COURSE_SUSPEND.
- Trigger: thao tác courses / đình chỉ trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; reason:string; gọi `suspendCourse`; validate quyền và dữ liệu; ghi Course, Notification, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Published → Suspended; side effect: Chặn học/tuyển sinh/link; notify.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ADMIN-01.

### A06-03 — courses / khôi phục
- Mục đích: Giữ ngày cũ; notify.
- Precondition: COURSE_SUSPEND; owner Teacher active.
- Trigger: thao tác courses / khôi phục trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; reason:string; gọi `restoreCourse`; validate quyền và dữ liệu; ghi Course, Notification, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Suspended → Published; side effect: Giữ ngày cũ; notify.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-ADMIN-01.

### A07-01 — courses / chuyển giao
- Mục đích: Owner scope chuyển; tài nguyên gốc giữ tác giả.
- Precondition: COURSE_TRANSFER; Teacher mới Active, không trùng lịch.
- Trigger: thao tác courses / chuyển giao trên màn tương ứng.
- Main flow: nhập/chọn id:id Course; teacherId:id; reason:string; gọi `transferCourse`; validate quyền và dữ liệu; ghi Course, Exam, Session (read), Notification, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Owner cũ → mới; side effect: Owner scope chuyển; tài nguyên gốc giữ tác giả.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-USER-02.

### A04-02 — resources / publish
- Mục đích: Đổi publishedVersionId; giữ lịch sử.
- Precondition: RESOURCE_PUBLISH; shared draft.
- Trigger: thao tác resources / publish trên màn tương ứng.
- Main flow: nhập/chọn id:id Resource; gọi `publishResource`; validate quyền và dữ liệu; ghi Resource, ResourceVersion, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Draft → Published; side effect: Đổi publishedVersionId; giữ lịch sử.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RESOURCE-01.

### A09-01 — orders / hoàn tiền
- Mục đích: Full refund; lịch sử giữ; chặn lặp.
- Precondition: REFUND_MANAGE; Paid, Payment Success, current enrollment.
- Trigger: thao tác orders / hoàn tiền trên màn tương ứng.
- Main flow: nhập/chọn id:id Order; reason:string; gọi `refund`; validate quyền và dữ liệu; ghi Order, Transaction, Enrollment, EnrollmentEvent, Audit, Notification; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Paid → Refunded; Active → Revoked; side effect: Full refund; lịch sử giữ; chặn lặp.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-PAY-03; TC-RBAC-02.

### A10-01 — tickets / nhận-xử lý-phản hồi
- Mục đích: Internal note không hiện Student.
- Precondition: TICKET_HANDLE; transition hợp lệ; reopen reason.
- Trigger: thao tác tickets / nhận-xử lý-phản hồi trên màn tương ứng.
- Main flow: nhập/chọn id:id Ticket; status:enum; assign?:bool; body?:string; internal?:bool; gọi `handleTicket`; validate quyền và dữ liệu; ghi SupportTicket, TicketEvent, Notification, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Open → InProgress → Resolved → Closed; reopen InProgress; side effect: Internal note không hiện Student.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-TICKET-01.

### A05-01 — cms / lưu nháp
- Mục đích: Không đổi published.
- Precondition: CMS_UPDATE.
- Trigger: thao tác cms / lưu nháp trên màn tương ứng.
- Main flow: nhập/chọn payload:SiteConfigDTO (headline, CTA, FAQ hợp lệ); gọi `saveCMS`; validate quyền và dữ liệu; ghi SiteConfigVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New Draft; side effect: Không đổi published.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-CMS-01.

### A05-02 — cms / publish nháp
- Mục đích: Landing projection.
- Precondition: CMS_PUBLISH; draft tồn tại.
- Trigger: thao tác cms / publish nháp trên màn tương ứng.
- Main flow: nhập/chọn Không body; gọi `publishCMS`; validate quyền và dữ liệu; ghi SiteConfigVersion, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Draft → Published; cũ → Retired; side effect: Landing projection.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-CMS-01.

### A04-04/A05-03 — legacy / lưu danh mục/module
- Mục đích: Giữ bản published.
- Precondition: Resource aggregate CREATE+UPDATE+ARCHIVE; modules CMS_UPDATE.
- Trigger: thao tác legacy / lưu danh mục/module trên màn tương ứng.
- Main flow: nhập/chọn key:string allowlist; rows:typed array; operation?:string UI only; gọi `saveLegacyCollection`; validate quyền và dữ liệu; ghi LegacyCollectionVersion; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New Draft; side effect: Giữ bản published.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RESOURCE-LEGACY.

### A04-05/A05-04 — legacy / publish danh mục
- Mục đích: getContent projection cập nhật.
- Precondition: RESOURCE_PUBLISH hoặc CMS_PUBLISH.
- Trigger: thao tác legacy / publish danh mục trên màn tương ứng.
- Main flow: nhập/chọn key:string allowlist; gọi `publishLegacyCollection`; validate quyền và dữ liệu; ghi LegacyCollectionVersion, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Draft → Published; cũ → Retired; side effect: getContent projection cập nhật.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RESOURCE-LEGACY.
## Super Admin

### A03-01 — roles / tạo-sửa-sao chép
- Mục đích: Tự thêm quyền xem; không sửa system.
- Precondition: ROLE_MANAGE Super only.
- Trigger: thao tác roles / tạo-sửa-sao chép trên màn tương ứng.
- Main flow: nhập/chọn id?:id; name:string unique; description?:string; permissions:code[] nonempty; gọi `saveRole`; validate quyền và dữ liệu; ghi Role, RolePermission, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: New/Active → Active; side effect: Tự thêm quyền xem; không sửa system.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RBAC-01; TC-RBAC-04.

### A03-02 — roles / lưu trữ
- Mục đích: Cấm role đang dùng/system.
- Precondition: ROLE_MANAGE Super only.
- Trigger: thao tác roles / lưu trữ trên màn tương ứng.
- Main flow: nhập/chọn id:id; gọi `archiveRole`; validate quyền và dữ liệu; ghi Role, UserRole, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Active → Archived; side effect: Cấm role đang dùng/system.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RBAC-04.

### A03-03 — accounts / gán role
- Mục đích: Áp dụng ngay; last super.
- Precondition: ROLE_ASSIGN Super only.
- Trigger: thao tác accounts / gán role trên màn tương ứng.
- Main flow: nhập/chọn id:id (Admin); roleIds:id[] active nonempty; gọi `assignRoles`; validate quyền và dữ liệu; ghi UserRole, Role, Audit; UI đọc lại aggregate.
- Alternative/exception: thiếu field hoặc dữ liệu sai → thông báo validation; không quyền → 403; target không tồn tại → 404; trạng thái/hạn/số lượt sai → conflict, không ghi thay đổi.
- Postcondition: Thay tập role; side effect: Áp dụng ngay; last super.
- Output: entity đã cập nhật hoặc projection tương ứng; test TC-RBAC-01; TC-RBAC-03; TC-RBAC-04.

## Quy tắc báo cáo / giá trị khóa
- Một Course = một đợt học nhóm. Nội dung miễn phí dùng chung không bị paywall, phần riêng, lịch và feedback là giá trị khóa.
- Ghi danh active đếm theo lượt, một student/course. Dashboard theo snapshot hiện tại. Progress = số bài bắt buộc có hoàn thành / tổng bài bắt buộc ×100; block Typing/Practice cần phiên hoàn thành; media xác nhận. Completion một record, Final nếu được chọn. Không lấy assignment hay XP làm tốt nghiệp.
- Assignment: tiến độ nộp = recipients có submission / tổng; late dựa dueSnapshot của latest submission; overdue khi chưa nộp và quá hạn. Điểm máy weighted / maxScore; Essay manual score chỉ hiển thị sau feedbackPublishedAt.
- Báo cáo cohort theo ngày ghi danh: completion trong cohort / số enrollment; bài nộp đúng hạn / số recipient đã nộp; trung bình percent của attempt Submitted (không Practice) trong cohort + khoảng ngày, không mẫu số thì —. Doanh thu độc lập lọc ngày transaction UTC+7, gross Payment Success, refund Refund Success, net = gross-refund.
- Teacher chỉ xem course scope hiện tại; Admin xem theo quyền nguồn.
- Hạn chế thực tế và chức năng chưa đủ: `GAPS.md`.
