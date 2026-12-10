# API contract dự kiến (.NET / SQL Server)

**Không có API thật.** `service.js` là mock action handler; tất cả path dưới là gợi ý contract. ID string UUID trong demo (seed readable ID); backend `uniqueidentifier` hoặc stable external key. Timestamp ISO UTC, DateTimeOffset; ngày/giờ lặp UTC+7. Actor lấy từ session/auth phía server, không tin input ownerId/actor. Input chưa có fieldErrors trong UI V6, server đề xuất `ProblemDetails`: `{code,message,fieldErrors:{field:[message]}}`; 400 validation, 401 chưa auth, 403 quyền, 404 không thấy, 409 conflict/expired/full; không dùng 422 riêng. Request JSON, response DTO dùng projection, không trả credential/answer correct khi thi/meeting URL cho public. List query `q,page,pageSize,sort,filter` với `{items,total,page,pageSize}`; demo table lọc/phân trang client. 200 cho mutation/update; 201 khi create; 204 khi delete draft. `POST ...` không dùng GET mutate. Payment/refund/review/transfer/submission trong transaction DB; unique constraint và idempotency key tương ứng.

## Commands

### L00-01 — `register`
- **Endpoint:** POST /api/auth/register
- Actor/guard: Guest; Public; chỉ Student.
- Request DTO: name:string; email:string unique; password:string demo ≥8; confirmPassword:string khớp. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: User sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Active.
- Reads/writes: User. Side effects/validation: Không tạo enrollment.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-REG-01.

### U00-01 — `profile`
- **Endpoint:** PUT /api/me/profile
- Actor/guard: Account; Account Active, own.
- Request DTO: name:string required; avatar?:string; bio?:string; specialties?:string; experience?:string; levels?:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: User/Profile sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Active → Active.
- Reads/writes: User/Profile. Side effects/validation: Profile dùng chung directory.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-REG-01 (model một phần).

### A02-01 — `createUser`
- **Endpoint:** POST /api/admin/users
- Actor/guard: Admin; STUDENT_CREATE/TEACHER_CREATE/ADMIN_ACCOUNT_MANAGE.
- Request DTO: name:string; email:string unique; password:string; confirmPassword:string; type:Student/Teacher/Admin; roleIds?:id[]. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: User sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Active.
- Reads/writes: User, UserRole, Audit. Side effects/validation: Audit; Admin cần role active.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RBAC-01 (một phần).

### A02-02 — `updateUser`
- **Endpoint:** PUT /api/admin/users/{id}
- Actor/guard: Admin; USER_UPDATE / ADMIN_ACCOUNT_MANAGE.
- Request DTO: id:id; name:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: User sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Không đổi status.
- Reads/writes: User, Audit. Side effects/validation: Audit.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-USER-01 (liên quan).

### A02-03 — `userStatus`
- **Endpoint:** POST /api/admin/users/{id}/change-status
- Actor/guard: Admin; USER_STATUS_MANAGE / ADMIN_ACCOUNT_MANAGE; khẩn thêm COURSE_SUSPEND.
- Request DTO: id:id; status:Active/Locked/Disabled; reason:string required; emergency?:bool. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: User sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Active ↔ Locked/Disabled.
- Reads/writes: User, Course, Notification, Audit. Side effects/validation: Cấm last super; Teacher có published course phải transfer/suspend.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-USER-01; TC-RBAC-04.

### A02-04 — `changeType`
- **Endpoint:** POST /api/admin/users/{id}/change-type
- Actor/guard: Admin; USER_TYPE_CHANGE.
- Request DTO: id:id; type:Student/Teacher; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: User sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Student ↔ Teacher.
- Reads/writes: User, Course, Enrollment, Audit. Side effects/validation: Chặn dữ liệu hoạt động; phiên cũ mất quyền.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-USER-01.

### A03-01 — `saveRole`
- **Endpoint:** POST /api/admin/roles (new); PUT /api/admin/roles/{id} (edit)
- Actor/guard: Super Admin; ROLE_MANAGE Super only.
- Request DTO: id?:id; name:string unique; description?:string; permissions:code[] nonempty. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Role sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New/Active → Active.
- Reads/writes: Role, RolePermission, Audit. Side effects/validation: Tự thêm quyền xem; không sửa system.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RBAC-01; TC-RBAC-04.

### A03-02 — `archiveRole`
- **Endpoint:** POST /api/admin/roles/{id}/archive
- Actor/guard: Super Admin; ROLE_MANAGE Super only.
- Request DTO: id:id. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Role sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Active → Archived.
- Reads/writes: Role, UserRole, Audit. Side effects/validation: Cấm role đang dùng/system.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RBAC-04.

### A03-03 — `assignRoles`
- **Endpoint:** PUT /api/admin/admin-accounts/{id}/roles
- Actor/guard: Super Admin; ROLE_ASSIGN Super only.
- Request DTO: id:id (Admin); roleIds:id[] active nonempty. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: UserRole sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Thay tập role.
- Reads/writes: UserRole, Role, Audit. Side effects/validation: Áp dụng ngay; last super.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RBAC-01; TC-RBAC-03; TC-RBAC-04.

### T03-01 — `createCourse`
- **Endpoint:** POST /api/teacher/courses
- Actor/guard: Teacher; Teacher Active.
- Request DTO: title:string required. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Unpublished/Draft.
- Reads/writes: Course, CourseVersion. Side effects/validation: Ngày tương đối mặc định.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-01.

### T04-01 — `newDraft`
- **Endpoint:** POST /api/teacher/courses/{id}/draft
- Actor/guard: Teacher; Owner; published; chưa có draft.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: CourseVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Approved (giữ) + Draft.
- Reads/writes: CourseVersion. Side effects/validation: Clone nội dung, giữ logical IDs.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-03; TC-FINAL-02.

### T03-02/T05-01 — `saveDraft`
- **Endpoint:** PUT /api/teacher/courses/{courseId}/draft
- Actor/guard: Teacher; Owner; Draft/Rejected.
- Request DTO: id:id version; courseId:id; title:string; description:string; level:string; topic:string; skills:string; objectives:string; benefits:string; price:int VND; capacity:int; registrationOpensAt:ISO; registrationClosesAt:ISO; startsAt:ISO; endsAt:ISO; finalExamId?:id; sections:SectionDTO[]. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: CourseVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Draft/Rejected → Draft.
- Reads/writes: CourseVersion, Section, Lesson, ContentBlock. Side effects/validation: Aggregate PUT; không đổi bản công bố.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-01; TC-COURSE-05.

### T04-02 — `submitReview`
- **Endpoint:** POST /api/teacher/courses/{id}/submit-review
- Actor/guard: Teacher; Owner; đủ validation.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: CourseVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Draft/Rejected → PendingReview.
- Reads/writes: CourseVersion, ResourceVersion, Exam, Session, Audit. Side effects/validation: Check lịch, ngày, giá, học liệu, ràng buộc đã ghi danh.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-01; TC-COURSE-05.

### T04-03 — `withdrawReview`
- **Endpoint:** POST /api/teacher/courses/{id}/withdraw-review
- Actor/guard: Teacher; Owner; PendingReview.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: CourseVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: PendingReview → Draft.
- Reads/writes: CourseVersion. Side effects/validation: Giữ bản live.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-03 (manual).

### A06-01 — `review`
- **Endpoint:** POST /api/admin/course-reviews/{id}/decision
- Actor/guard: Admin; COURSE_REVIEW; PendingReview.
- Request DTO: id:id Version; decision:Approved/Rejected; checklist:bool true; reason:string khi reject. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: CourseVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: PendingReview → Approved/Rejected.
- Reads/writes: CourseVersion, Course, CourseReview, Audit, Notification. Side effects/validation: Approve cập nhật con trỏ; không restore suspension; notify Teacher.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-02; TC-COURSE-03; TC-RBAC-02.

### T03-03 — `closeRegistration`
- **Endpoint:** POST /api/teacher/courses/{id}/close-registration
- Actor/guard: Teacher; Owner; Published.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: registrationClosed=false → true.
- Reads/writes: Course. Side effects/validation: Giữ quyền học cũ.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-04.

### T03-04 — `cloneCourse`
- **Endpoint:** POST /api/teacher/courses/{id}/clone
- Actor/guard: Teacher; Owner.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New Draft.
- Reads/writes: Course, CourseVersion. Side effects/validation: Không copy lịch sử/lịch/Final; cấp logical IDs mới.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-05 (manual).

### T03-05 — `deleteDraft`
- **Endpoint:** DELETE /api/teacher/courses/{id}/draft-only
- Actor/guard: Teacher; Owner; không review/reference.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Unpublished Draft → Removed.
- Reads/writes: Course, CourseVersion. Side effects/validation: Không xóa dữ liệu có lịch sử.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-04.

### T03-06 — `archiveCourse`
- **Endpoint:** POST /api/teacher/courses/{id}/archive
- Actor/guard: Teacher; Owner; Published Ended; hết tồn đọng.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Published → Archived.
- Reads/writes: Course. Side effects/validation: Giữ entitlement xem lại; không bypass suspension.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-COURSE-04 (manual).

### A06-02 — `suspendCourse`
- **Endpoint:** POST /api/admin/courses/{id}/suspend
- Actor/guard: Admin; COURSE_SUSPEND.
- Request DTO: id:id Course; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Published → Suspended.
- Reads/writes: Course, Notification, Audit. Side effects/validation: Chặn học/tuyển sinh/link; notify.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ADMIN-01.

### A06-03 — `restoreCourse`
- **Endpoint:** POST /api/admin/courses/{id}/restore
- Actor/guard: Admin; COURSE_SUSPEND; owner Teacher active.
- Request DTO: id:id Course; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Suspended → Published.
- Reads/writes: Course, Notification, Audit. Side effects/validation: Giữ ngày cũ; notify.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ADMIN-01.

### A07-01 — `transferCourse`
- **Endpoint:** POST /api/admin/courses/{id}/transfer
- Actor/guard: Admin; COURSE_TRANSFER; Teacher mới Active, không trùng lịch.
- Request DTO: id:id Course; teacherId:id; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Course sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Owner cũ → mới.
- Reads/writes: Course, Exam, Session (read), Notification, Audit. Side effects/validation: Owner scope chuyển; tài nguyên gốc giữ tác giả.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-USER-02.

### T06-01/A04-01 — `saveResource`
- **Endpoint:** POST /api/resources (new); PUT /api/resources/{id}/draft (edit)
- Actor/guard: Teacher/Admin; Teacher own; Admin RESOURCE_CREATE/UPDATE shared.
- Request DTO: id?:id; type:enum; title:string; topic?:string; level?:string; skill?:string; payload:ResourcePayload; sourceResourceId?:id. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Resource sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New/Draft → Draft (shared) hoặc Published (private).
- Reads/writes: Resource, ResourceVersion. Side effects/validation: Version mới; giữ bản pin.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RESOURCE-01; TC-RESOURCE-02.

### A04-02 — `publishResource`
- **Endpoint:** POST /api/admin/resources/{id}/publish
- Actor/guard: Admin; RESOURCE_PUBLISH; shared draft.
- Request DTO: id:id Resource. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Resource sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Draft → Published.
- Reads/writes: Resource, ResourceVersion, Audit. Side effects/validation: Đổi publishedVersionId; giữ lịch sử.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RESOURCE-01.

### T06-02/A04-03 — `archiveResource`
- **Endpoint:** POST /api/resources/{id}/archive
- Actor/guard: Teacher/Admin; Teacher own; Admin RESOURCE_ARCHIVE shared.
- Request DTO: id:id Resource. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Resource sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Draft/Published → Archived.
- Reads/writes: Resource, Audit. Side effects/validation: Ngăn chọn mới, pin cũ giữ.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RESOURCE-01.

### T06-03 — `copyResource`
- **Endpoint:** POST /api/teacher/resources/{id}/copy
- Actor/guard: Teacher; Teacher Active.
- Request DTO: id:id shared Published. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Resource sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Published private.
- Reads/writes: Resource, ResourceVersion. Side effects/validation: sourceResourceId, không đổi chung.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RESOURCE-02.

### L02-01 — `enrollFree`
- **Endpoint:** POST /api/courses/{id}/enroll
- Actor/guard: Student; Student active, Published, Open, free, capacity.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: CourseVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New/Revoked → Active.
- Reads/writes: CourseVersion, Enrollment, EnrollmentEvent, Notification. Side effects/validation: Idempotent; không Order free.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ENROLL-01.

### L02-02 — `createOrder`
- **Endpoint:** POST /api/orders
- Actor/guard: Student; Student active, Open, paid, chưa active enrollment.
- Request DTO: id:id Course. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Order sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Pending.
- Reads/writes: Order, CourseVersion. Side effects/validation: Snapshot giá/version; 15 phút; không giữ chỗ.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-PAY-01; TC-PAY-02.

### L02-03 — `pay`
- **Endpoint:** POST /api/orders/{id}/simulate-payment
- Actor/guard: Student; Student own; Pending; kiểm lại giá/slot/window.
- Request DTO: id:id Order; outcome:Success/Failed/Cancelled. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Order sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Pending → Paid/Failed/Cancelled; reconcile Expired.
- Reads/writes: Order, Transaction, Enrollment, EnrollmentEvent, Notification. Side effects/validation: Success grant một lần; stale cancel.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-PAY-01; TC-PAY-02; TC-RELOAD-01.

### A09-01 — `refund`
- **Endpoint:** POST /api/admin/orders/{id}/refund
- Actor/guard: Admin; REFUND_MANAGE; Paid, Payment Success, current enrollment.
- Request DTO: id:id Order; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Order sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Paid → Refunded; Active → Revoked.
- Reads/writes: Order, Transaction, Enrollment, EnrollmentEvent, Audit, Notification. Side effects/validation: Full refund; lịch sử giữ; chặn lặp.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-PAY-03; TC-RBAC-02.

### L03-01/T10-01 — `completeBlock`
- **Endpoint:** POST /api/learning-sessions/complete-block
- Actor/guard: Student; learn; thuộc published lesson; valid context.
- Request DTO: courseId:id; lessonId:id; blockId:id; sessionId:id; earned?:int; total?:int. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: LearningSession sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Block new → Completed; lesson nếu đủ block.
- Reads/writes: LearningSession, LessonProgress, CourseCompletion, Notification. Side effects/validation: Chống session trùng/khác chủ; không XP lặp.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-FINAL-01; TC-FINAL-02; TC-CONTEXT-01.

### T07-01 — `saveQuestion`
- **Endpoint:** POST /api/teacher/questions; PUT /api/teacher/questions/{id}
- Actor/guard: Teacher; Owner active; Reading/Listening cần stimulus.
- Request DTO: id?:id; stem:string; options:string[] ≥2 unique; correct:string member; explanation:string; skill:enum; level:string; stimulus?:string; weight:number >0. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Question sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New/Active → Active.
- Reads/writes: Question. Side effects/validation: Đề đã lưu giữ snapshot.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-03.

### T07-02 — `archiveQuestion`
- **Endpoint:** POST /api/teacher/questions/{id}/archive
- Actor/guard: Teacher; Owner.
- Request DTO: id:id. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Question sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Active → Archived.
- Reads/writes: Question. Side effects/validation: Ngăn chọn mới.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-03 (manual).

### T08-01 — `saveExam`
- **Endpoint:** POST /api/teacher/exams; PUT /api/teacher/exams/{id}
- Actor/guard: Teacher; Owner, course scope, skill đúng; đề dùng rồi không sửa.
- Request DTO: id?:id; title:string; purpose:enum; courseId?:id; skill:string; level:string; questionIds:id[] unique; durationMinutes:int>0; maxAttempts:int>0; passPercent:0..100; opensAt?:ISO; closesAt?:ISO; publish:bool. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Exam sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New/Draft → Draft/Published.
- Reads/writes: Exam, Question snapshots, CourseVersion read. Side effects/validation: Snapshot câu + policy; Final thuộc khóa.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-01; TC-EXAM-03.

### T08-02 — `retireExam`
- **Endpoint:** POST /api/teacher/exams/{id}/retire
- Actor/guard: Teacher; Owner; không pin published course/bài giao.
- Request DTO: id:id Exam. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Exam sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Published/Draft → Retired.
- Reads/writes: Exam. Side effects/validation: Lịch sử giữ.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-03 (manual).

### L03-02 — `startAttempt`
- **Endpoint:** POST /api/exams/{id}/attempts
- Actor/guard: Student; Student active, entitlement, window, lượt; Final đủ bài.
- Request DTO: id:id Exam; recipientId?:id; courseId?:id; lessonId?:id; blockId?:id. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Exam sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → InProgress.
- Reads/writes: Exam, Attempt, Enrollment, Allowance, Recipient. Side effects/validation: Resume một lượt đúng context; snapshot câu/deadline.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-02; TC-FINAL-01.

### L03-03 — `answer`
- **Endpoint:** PUT /api/attempts/{id}/answers
- Actor/guard: Student; Own InProgress; active entitlement.
- Request DTO: id:id Attempt; questionId:id; answer:string option. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Attempt sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: InProgress → InProgress.
- Reads/writes: Attempt, AttemptAnswer. Side effects/validation: Autosave.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-02.

### L03-04 — `submitAttempt`
- **Endpoint:** POST /api/attempts/{id}/submit
- Actor/guard: Student; Own; InProgress; active entitlement.
- Request DTO: id:id Attempt. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Attempt sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: InProgress → Submitted.
- Reads/writes: Attempt, AttemptSkillResult, Submission, LearningSession, Progress, Completion, Notification. Side effects/validation: Grade weighted; assignment/context; idempotent.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-02; TC-FINAL-01.

### T08-03 — `allowance`
- **Endpoint:** POST /api/teacher/exams/{id}/allowances
- Actor/guard: Teacher; Own course; active enrollment.
- Request DTO: id:id Exam; studentId:id; extra:int 1..20; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: AttemptAllowance sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Append allowance.
- Reads/writes: AttemptAllowance, Notification. Side effects/validation: Không xóa attempt.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-EXAM-03.

### T09-01 — `saveAssignment`
- **Endpoint:** POST /api/teacher/assignments; PUT /api/teacher/assignments/{id}
- Actor/guard: Teacher; Owner; Published Ongoing; resource/exam valid, deadline within support.
- Request DTO: id?:id; courseId:id; title:string; instructions:string; type:Essay/Typing/Resource/Assessment; resourceVersionId?:id; examId?:id; opensAt:ISO; dueAt:ISO; allowLate:bool; maxSubmissions:int; maxScore:number; recipientIds:id[]; publish:bool. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Assignment sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New/Draft → Draft/Published.
- Reads/writes: Assignment, Recipient, Enrollment, Notification. Side effects/validation: Nếu publish gọi publishAssignment cùng transaction.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-03; TC-ASSIGN-04.

### T09-02 — `publishAssignment`
- **Endpoint:** POST /api/teacher/assignments/{id}/publish
- Actor/guard: Teacher; Owner; Draft; đủ recipient active.
- Request DTO: id:id Assignment; recipientIds:id[]. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Assignment sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Draft → Published.
- Reads/writes: Assignment, Recipient, Notification. Side effects/validation: Snapshot người nhận; không tự thêm học viên mới.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-03.

### T09-03 — `addRecipients`
- **Endpoint:** POST /api/teacher/assignments/{id}/recipients
- Actor/guard: Teacher; Owner; Published, còn hạn.
- Request DTO: id:id Assignment; recipientIds:id[]. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: AssignmentRecipient sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Append only.
- Reads/writes: AssignmentRecipient, Enrollment, Notification. Side effects/validation: Không trùng cặp assignment/enrollment.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-03.

### L03-05 — `startAssignment`
- **Endpoint:** POST /api/me/assignments/{id}/start
- Actor/guard: Student; Own, entitlement, hạn/lượt.
- Request DTO: id:id Recipient. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: AssignmentRecipient sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: NotStarted → InProgress (derived).
- Reads/writes: AssignmentRecipient. Side effects/validation: startedAt; không ghi điểm.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-01; TC-ASSIGN-04.

### L03-06 — `submitAssignment`
- **Endpoint:** POST /api/me/assignments/{id}/submissions
- Actor/guard: Student; Own; started; Published; deadline/lượt.
- Request DTO: id:id Recipient; content?:string; sessionId:id; earned?:int; total?:int. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Submission sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: InProgress → Submitted/Graded.
- Reads/writes: Submission, LearningSession, Recipient, Notification. Side effects/validation: Snapshot hạn/late; request ID chống lặp; assessment nộp qua attempt.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-01; TC-ASSIGN-04; TC-SUBMIT-01.

### T09-04 — `gradeSubmission`
- **Endpoint:** PUT /api/teacher/submissions/{id}/grade
- Actor/guard: Teacher; Owner course; chỉ manual score Essay.
- Request DTO: id:id Submission; score?:number 0..maxScore; feedback:string; publish:bool. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Submission sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Submitted → Graded nếu publish.
- Reads/writes: Submission, Notification. Side effects/validation: Không ghi đè autoScore; feedback draft riêng bằng timestamp.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-05; TC-USER-02.

### T09-05 — `extendAssignment`
- **Endpoint:** POST /api/teacher/assignments/{id}/extend
- Actor/guard: Teacher; Owner; Published; chỉ tăng, ≤ endsAt.
- Request DTO: id:id Assignment; dueAt:ISO. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Assignment sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Published → Published.
- Reads/writes: Assignment, Audit, Notification. Side effects/validation: Hạn cũ trong sub snapshot; thông báo.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-04.

### T09-06 — `retryAssignment`
- **Endpoint:** POST /api/teacher/assignment-recipients/{id}/retry
- Actor/guard: Teacher; Owner; Published; không Assessment.
- Request DTO: id:id Recipient; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: AssignmentRecipient sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: extraSubmissions +1.
- Reads/writes: AssignmentRecipient, Notification. Side effects/validation: Không xóa lần cũ.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-04 (manual).

### T09-07 — `withdrawAssignment`
- **Endpoint:** POST /api/teacher/assignments/{id}/withdraw
- Actor/guard: Teacher; Owner; Published.
- Request DTO: id:id Assignment; reason:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Assignment sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Published → Withdrawn.
- Reads/writes: Assignment, Notification. Side effects/validation: Giữ submission.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-ASSIGN-04.

### T11-01 — `saveSession`
- **Endpoint:** POST /api/teacher/sessions; PUT /api/teacher/sessions/{id}
- Actor/guard: Teacher; Owner; time range, no overlap; future; makeup từ Cancelled.
- Request DTO: id?:id; courseId:id; title:string; startAt:ISO; endAt:ISO; meetingUrl?:HTTPS; note?:string; replacesSessionId?:id. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: ScheduleSession sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Scheduled; reschedule Scheduled.
- Reads/writes: ScheduleSession, CourseVersion, Audit, Notification. Side effects/validation: Hủy cũ giữ history, bù link.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-SCH-01; TC-SCH-02.

### T11-02 — `repeatSchedule`
- **Endpoint:** POST /api/teacher/schedules/repeat
- Actor/guard: Teacher; Owner; range ≤180 ngày, tất cả sessions valid.
- Request DTO: courseId:id; title:string; from:date; to:date; days:int[] 0..6; start:HH:mm; end:HH:mm; meetingUrl?:HTTPS; note?:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: ScheduleSession sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New sessions Scheduled.
- Reads/writes: ScheduleSession, Notification. Side effects/validation: Atomic: lỗi một buổi không lưu cả nhóm.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-SCH-01 (manual).

### T11-03 — `sessionStatus`
- **Endpoint:** POST /api/teacher/sessions/{id}/status
- Actor/guard: Teacher; Owner; Scheduled; complete sau end.
- Request DTO: id:id Session; status:Cancelled/Completed; reason:string nếu cancel. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: ScheduleSession sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Scheduled → Cancelled/Completed.
- Reads/writes: ScheduleSession, Audit, Notification. Side effects/validation: Giữ lịch sử.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-SCH-02.

### L03-07/T12-01 — `createThread`
- **Endpoint:** POST /api/courses/{courseId}/threads
- Actor/guard: Student; Enrollment active; Ongoing.
- Request DTO: courseId:id; lessonId?:id; subject:string; body:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: QuestionThread sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Open.
- Reads/writes: QuestionThread, ThreadMessage, Notification. Side effects/validation: Private; notify Teacher.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-QA-01.

### T12-02/L03-08 — `threadReply`
- **Endpoint:** POST /api/threads/{id}/messages
- Actor/guard: Teacher/Student; Participant; Teacher owner, Student support period.
- Request DTO: id:id Thread; body:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: ThreadMessage sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Open/Answered → Answered (Teacher) / Open (Student).
- Reads/writes: ThreadMessage, QuestionThread, Notification. Side effects/validation: Notify đối phương.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-QA-01.

### T12-03/L03-09 — `closeThread`
- **Endpoint:** POST /api/threads/{id}/close
- Actor/guard: Teacher/Student; Participant.
- Request DTO: id:id Thread. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: QuestionThread sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Open/Answered → Closed.
- Reads/writes: QuestionThread. Side effects/validation: Không thêm reply.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-QA-01.

### L03-10 — `createTicket`
- **Endpoint:** POST /api/me/tickets
- Actor/guard: Student; Student own course/order.
- Request DTO: courseId?:id; orderId?:id; category:enum; subject:string; description:string; evidence?:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: SupportTicket sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New → Open.
- Reads/writes: SupportTicket. Side effects/validation: Không tự refund/suspend.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-TICKET-01.

### A10-01 — `handleTicket`
- **Endpoint:** POST /api/admin/tickets/{id}/handle
- Actor/guard: Admin; TICKET_HANDLE; transition hợp lệ; reopen reason.
- Request DTO: id:id Ticket; status:enum; assign?:bool; body?:string; internal?:bool. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: SupportTicket sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Open → InProgress → Resolved → Closed; reopen InProgress.
- Reads/writes: SupportTicket, TicketEvent, Notification, Audit. Side effects/validation: Internal note không hiện Student.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-TICKET-01.

### T13-01/L03-11 — `readNotification`
- **Endpoint:** POST /api/me/notifications/read (id optional)
- Actor/guard: Teacher/Student/Admin; Own active.
- Request DTO: id?:id Notification. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Notification sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Unread → Read.
- Reads/writes: Notification. Side effects/validation: readAt idempotent.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RELOAD-01 (manual).

### T10-02 — `remind`
- **Endpoint:** POST /api/teacher/enrollments/{id}/remind
- Actor/guard: Teacher; Owner course.
- Request DTO: id:id Enrollment; body?:string. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: Enrollment sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Không đổi enrollment.
- Reads/writes: Enrollment, Notification. Side effects/validation: Thông báo demo.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-REPORT-01 (manual).

### A05-01 — `saveCMS`
- **Endpoint:** PUT /api/admin/site-config/draft
- Actor/guard: Admin; CMS_UPDATE.
- Request DTO: payload:SiteConfigDTO (headline, CTA, FAQ hợp lệ). ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: SiteConfigVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New Draft.
- Reads/writes: SiteConfigVersion. Side effects/validation: Không đổi published.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-CMS-01.

### A05-02 — `publishCMS`
- **Endpoint:** POST /api/admin/site-config/publish
- Actor/guard: Admin; CMS_PUBLISH; draft tồn tại.
- Request DTO: Không body. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: SiteConfigVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Draft → Published; cũ → Retired.
- Reads/writes: SiteConfigVersion, Audit. Side effects/validation: Landing projection.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-CMS-01.

### A04-04/A05-03 — `saveLegacyCollection`
- **Endpoint:** PUT /api/admin/collections/{key}/draft
- Actor/guard: Admin; Resource aggregate CREATE+UPDATE+ARCHIVE; modules CMS_UPDATE.
- Request DTO: key:string allowlist; rows:typed array; operation?:string UI only. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: LegacyCollectionVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: New Draft.
- Reads/writes: LegacyCollectionVersion. Side effects/validation: Giữ bản published.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RESOURCE-LEGACY.

### A04-05/A05-04 — `publishLegacyCollection`
- **Endpoint:** POST /api/admin/collections/{key}/publish
- Actor/guard: Admin; RESOURCE_PUBLISH hoặc CMS_PUBLISH.
- Request DTO: key:string allowlist. ID path không cần lặp body; trường `?` nullable/optional; trường khác required theo ngữ cảnh.
- Response DTO: LegacyCollectionVersion sau mutation (id, trạng thái/field liên quan); projection server bỏ field bí mật. Transition: Draft → Published; cũ → Retired.
- Reads/writes: LegacyCollectionVersion, Audit. Side effects/validation: getContent projection cập nhật.
- Errors: 400 dữ liệu sai, 403 sai actor/scope, 404 ID không tìm thấy, 409 nếu transition/guard nghiệp vụ không thỏa; 401 khi thiếu phiên. Test: TC-RESOURCE-LEGACY.

## Query contracts
| Use case | Actor | Endpoint | Query/ID | Guard | Response DTO / read model | Entities |
| --- | --- | --- | --- | --- | --- | --- |
| L00-02 | Guest/Student/Teacher | POST /api/auth/login | email:string; password:string demo | Account active, portal đúng type | User, Role; Phiên UI; không token thật | User, Role |
| L01-01 | Guest/Student | GET /api/courses; GET /api/courses/{id} | q, level, teacherId, window, fee | Public projection Published only | Course, CourseVersion, Enrollment, User; Không payload/link/answers | Course, CourseVersion, Enrollment, User |
| L01-02 | Guest/Student | GET /api/teachers | teacherId filter | Active Teacher | User/Profile, Course; Public info | User/Profile, Course |
| L01-03 | Guest/Student | GET /api/resources; GET /api/resources/{id} | type,q,resourceId | Shared Published only | Resource, ResourceVersion; Free view/practice, không paywall | Resource, ResourceVersion |
| L03-12 | Student | GET /api/me/enrollments; GET /api/me/courses/{id}; GET /api/me/courses/{id}/lessons/{lessonId} | courseId, lessonId | Own enrollment; nội dung chỉ canLearn | Course, Version, Enrollment, Progress, Completion; Projection progress; không draft | Course, Version, Enrollment, Progress, Completion |
| L03-13 | Student | GET /api/exams; GET /api/me/attempts; GET /api/attempts/{id}/result | examId, attemptId | Own result/entitlement; feedback policy | Exam, Attempt; Score only nếu Assessment; solutions Practice | Exam, Attempt |
| L03-14 | Student | GET /api/me/assignments; GET /api/me/assignments/{recipientId} | recipientId,courseId | Own recipient | Assignment, Recipient, Submission; Late/overdue/progress derived | Assignment, Recipient, Submission |
| L03-15 | Student | GET /api/me/schedule | courseId,status | Own enrollment; link chỉ canLearn + Ongoing | ScheduleSession, Enrollment; Private URL gated | ScheduleSession, Enrollment |
| L03-16 | Student | GET /api/me/orders; GET /api/orders/{id} | orderId,status | Own order | Order, Transaction; Snapshot/history | Order, Transaction |
| L03-17 | Student/Teacher | GET /api/courses/{courseId}/threads; GET /api/threads/{id} | courseId,threadId,status | Student own enrollment/Teacher owner | Thread, Message; Private | Thread, Message |
| L03-18 | Student | GET /api/me/tickets; GET /api/me/tickets/{id} | ticketId,status | Own reporter; hide internal note | Ticket, TicketEvent; Reporter projection | Ticket, TicketEvent |
| L03-19 | Student/Teacher | GET /api/me/notifications | recipient actor | Own | Notification; Unread count | Notification |
| T01-01 | Teacher | GET /api/teacher/dashboard | owner scope | Teacher Active | Course, Enrollment, Submission, Thread, Session, Transaction; Derived counts, net revenue | Course, Enrollment, Submission, Thread, Session, Transaction |
| T03-07 | Teacher | GET /api/teacher/courses; GET /api/teacher/courses/{id}/draft | id,q,status | Owner | Course, Version, Review; Draft/live compare | Course, Version, Review |
| T06-04 | Teacher | GET /api/teacher/resources | type/status/q | Shared published or own | Resource, ResourceVersion; Version/use count | Resource, ResourceVersion |
| T07-03 | Teacher | GET /api/teacher/questions | q,skill | Owner | Question; Owner rows | Question |
| T08-04 | Teacher | GET /api/teacher/exams; GET /api/teacher/exams/{id}/attempts | purpose,examId | Owner | Exam, Attempt; Scoped | Exam, Attempt |
| T09-08 | Teacher | GET /api/teacher/assignments; GET /api/teacher/assignments/{id}/submissions | status,q,assignmentId | Owner course | Assignment, Recipient, Submission; Derived submitted count | Assignment, Recipient, Submission |
| T10-03 | Teacher | GET /api/teacher/courses/{id}/students; GET /api/teacher/courses/{id}/students/{studentId} | q,status,courseId | Owner course | Enrollment, Progress, Attempt, Recipient; Course only | Enrollment, Progress, Attempt, Recipient |
| T11-04 | Teacher | GET /api/teacher/schedules | q,status | Owner | Session, Course; UTC+7 | Session, Course |
| T13-02 | Teacher | GET /api/teacher/reports | courseId,from,to | Owner | Enrollment, Completion, Submission, Attempt, Transaction; Formula xem spec | Enrollment, Completion, Submission, Attempt, Transaction |
| A01-01 | Admin | GET /api/admin/dashboard | actor scope | DASHBOARD_VIEW + quyền nguồn | User, Course, Enrollment, Session, Ticket, Transaction; Metrics từ store | User, Course, Enrollment, Session, Ticket, Transaction |
| A02-05 | Admin | GET /api/admin/users; GET /api/admin/admin-accounts | q,status | USER_VIEW / ADMIN_ACCOUNT_VIEW | User, UserRole; No credential | User, UserRole |
| A03-04 | Admin | GET /api/admin/roles; GET /api/admin/permissions | q | ROLE_VIEW | Role, Permission, UserRole; Read only trừ Super | Role, Permission, UserRole |
| A04-06 | Admin | GET /api/admin/resources; GET /api/admin/collections/{key} | q,status,key | RESOURCE_VIEW | Resource, ResourceVersion, LegacyCollectionVersion; Show latest + published | Resource, ResourceVersion, LegacyCollectionVersion |
| A05-05 | Admin | GET /api/admin/site-config | none | CMS_VIEW | SiteConfigVersion; Draft/published | SiteConfigVersion |
| A06-04 | Admin | GET /api/admin/course-reviews; GET /api/admin/course-reviews/{versionId} | q,status,versionId | COURSE_VIEW | Course, Version, Review, Session, ResourceVersion; Read review content | Course, Version, Review, Session, ResourceVersion |
| A07-02 | Admin | GET /api/admin/courses; GET /api/admin/courses/{id} | q,status,id | COURSE_VIEW | Course, Version; Enrollment/schedule counts only if permission | Course, Version |
| A07-03 | Admin | GET /api/admin/enrollments | q,status,id | ENROLLMENT_VIEW; results require LEARNING_RESULT_VIEW | Enrollment, Progress, Attempt; Read-only | Enrollment, Progress, Attempt |
| A08-01 | Admin | GET /api/admin/schedule | q,status | SCHEDULE_VIEW | Session; Read-only | Session |
| A08-02 | Admin | GET /api/admin/learning-results | q | LEARNING_RESULT_VIEW | Attempt, Submission; Read-only | Attempt, Submission |
| A09-02 | Admin | GET /api/admin/orders; GET /api/admin/orders/{id}; GET /api/admin/revenue | q,status,from,to | ORDER_VIEW; REVENUE_VIEW cho gross/refund/net | Order, Transaction; Read ledger, date transaction | Order, Transaction |
| A10-02 | Admin | GET /api/admin/tickets; GET /api/admin/tickets/{id} | q,status,ticketId | TICKET_VIEW | Ticket, TicketEvent; Internal notes admin only | Ticket, TicketEvent |
| A11-01 | Admin | GET /api/admin/reports | courseId,from,to | REPORT_VIEW + source permissions | Enrollment, Completion, Attempt, Transaction; Derived metrics | Enrollment, Completion, Attempt, Transaction |
| A11-02 | Admin | GET /api/admin/audit-logs | q | AUDIT_VIEW | AuditLog; Append only / read-only UI | AuditLog |

## DTO lồng / projection quan trọng
- `SectionDTO {id, title, lessons: LessonDTO[]}`; `LessonDTO {id,title,required:bool,objective?:string,minutes?:int,blocks:BlockDTO[]}`; `BlockDTO {id,type,title?,payload?,resourceVersionId?,examId?}`. Order là index mảng. ID logic unique trong một version. Mỗi block inline hoặc resource/exam ref hợp lệ; `ResourcePayload` theo type: Text/Grammar `{text}`, Reading `{text,translation?}`, Typing `{pairs:[[en,vi],...]}`, Vocabulary `{words:[{en,vi,example?}]}`, Document/Video `{url,text?}`, Audio `{url?,text?}`, IPA `{text,example}`. HTTPS/local media demo, không upload thật.
- Public course DTO: `id,ownerId,author,title,description,level,topic,skills,objectives,benefits,price,capacity,seats,window,startsAt,endsAt,registrationOpensAt,registrationClosesAt,sections:[{id,title,lessons:[{id,title,required}]}]`. Không trả `payload`, final answers, meeting URL.
- Start attempt response đề xuất `{id,examId,attemptNo,title,deadlineAt,status,questions:[{id,stem,skill,options,weight,stimulus?}],answers}`; loại `correct,explanation` khỏi response kiểm tra. Answer chỉ gửi questionId/selected option; submit response `{id,status,earned,total,percent,passed,skills,submittedAt,submitReason,feedback?}`. Practice mới trả lời giải. Mock lưu snapshot đầy đủ local nên không bảo mật đáp án.
- Pay response `{id,status,amount,courseId,paidAt?,error?}`; stale order trả Cancelled và lý do; backend có thể dùng 409 kèm trạng thái. Checkout chỉ nhận courseId, không nhận giá từ client. Refund chỉ nhận reason, đọc amount đã trả.
- Publish assignment response `{id,status,recipientCount,opensAt,dueAt}`; mock trả Assignment và selector đếm Recipient. `recipientIds` là enrollmentId, không phải userId. Submission ID riêng và `sessionId` request dedup; backend cần server-issued LearningSession và không tin earned/total từ client.
- Profile/User response không chứa credential, role chỉ trả code hiệu lực cho chính user. Role DTO `{id,name,description,active,system,permissions}`. SiteConfigDTO `{headline,intro,eyebrow,cta,homeTitle,announcement,footer,legal,faq:[[question,answer]]}`. LegacyCollectionVersion row schema từ `ContentManager.schemas`; aggregate lưu version; publish không mutate danh mục gốc.
- Error example `{code:"CONFLICT",message:"Khóa đã đóng hoặc hết chỗ",fieldErrors:{}}`. UI dùng DomainError.message. Backend revalidate tất cả trường, ownership và concurrency; API list cần whitelist filters.
