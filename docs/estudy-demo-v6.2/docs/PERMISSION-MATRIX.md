# Permission matrix

## Actor cố định và guard
- Guest: chỉ catalogue public projection, teacher directory, kho chung, landing. Không có private lesson/attempt/meeting link.
- Student: `need(Student)` active; `learn()` = enrollment Active + Course Published/Archived. `recipientGuard` đối chiếu recipient → enrollment/student + khóa + hạn + lượt. Attempt/history, order, ticket, thread, notification đều theo ID người sở hữu. Sau refund/đình chỉ chỉ lịch sử, không học mới.
- Teacher: `need(Teacher)` active, `own` lấy Course.ownerId; tài nguyên/câu/đề theo ownerId; lớp đã chuyển không còn quyền. Báo cáo scope khóa; không đọc tự học riêng.
- Admin: `permissions` hợp role active; `requirePermission` gọi lại từ state mới mỗi command. `isSuper` yêu cầu user Active/Admin/role system super. Portal không chỉ ẩn menu mà hiển thị 403 nếu hash ngoài quyền; service có guard riêng. Demo user sửa JS/storage có thể vượt; backend .NET kiểm mọi request.

| Module | Permission xem / route | Mutation | Seed role thường |
|---|---|---|---|
| Tổng quan | DASHBOARD_VIEW / overview + quyền nguồn | không | content, review, finance, support |
| User thường | USER_VIEW / users | STUDENT_CREATE, TEACHER_CREATE, USER_UPDATE, USER_STATUS_MANAGE, USER_TYPE_CHANGE | support |
| Admin account | ADMIN_ACCOUNT_VIEW / accounts | ADMIN_ACCOUNT_MANAGE, ROLE_ASSIGN (Super only) | không |
| Role | ROLE_VIEW / roles | ROLE_MANAGE (Super only), ROLE_ASSIGN | không |
| Resource | RESOURCE_VIEW / resources | RESOURCE_CREATE, RESOURCE_UPDATE, RESOURCE_PUBLISH, RESOURCE_ARCHIVE | content |
| CMS | CMS_VIEW / cms | CMS_UPDATE, CMS_PUBLISH | content |
| Review/course | COURSE_VIEW / review, courses | COURSE_REVIEW, COURSE_SUSPEND, COURSE_TRANSFER | review (không transfer), support (chỉ xem) |
| Enrollment | ENROLLMENT_VIEW / enrollments | không; revoke bằng refund | review, support |
| Schedule | SCHEDULE_VIEW / schedule | chỉ Teacher; admin read-only | review |
| Results | LEARNING_RESULT_VIEW / results | không | không |
| Commerce | ORDER_VIEW / orders | REFUND_MANAGE; REVENUE_VIEW để xem tổng tiền | finance |
| Ticket | TICKET_VIEW / tickets | TICKET_HANDLE | support |
| Report | REPORT_VIEW / reports + quyền nguồn | không | finance |
| Audit | AUDIT_VIEW / audit | append qua service, không sửa/xóa | không |
| Profile | account Active | profile tự sửa | tất cả |
| Reset demo | isSuper | local-only reset (không phải endpoint backend) | không |

`PERMISSIONS`, `ALL_PERMISSIONS`, `DEPS`, `SUPER_ONLY` trong `model.js` là danh mục thực. Super có tất cả quyền; role thường không được cấp `ROLE_MANAGE`, `ROLE_ASSIGN`, `ADMIN_ACCOUNT_MANAGE`. Khi lưu role `saveRole`, tự thêm quyền xem cùng nhóm (USER/RESOURCE/CMS/COURSE/ORDER/TICKET) cho mutation; `ENROLLMENT_VIEW`, `LEARNING_RESULT_VIEW`, `AUDIT_VIEW`, `ROLE_VIEW` độc lập. `REVENUE_VIEW` và `REFUND_MANAGE` kéo theo ORDER_VIEW. Role name unique không phân biệt hoa/thường. Không archive role đang gán, role super không sửa; không khóa/hạ quyền Super Active cuối cùng. Admin đang active phải có ít nhất một role active. Seed credentials 123456 là ngoại lệ; account mới validate mật khẩu demo.

Legacy aggregate resource editor: cần đồng thời RESOURCE_CREATE/UPDATE/ARCHIVE vì một bản danh mục có thể vừa thêm, sửa và bỏ hàng; publish vẫn RESOURCE_PUBLISH. Resource V6 riêng có quyền tách theo từng action. CMS modules cần CMS_UPDATE/PUBLISH. Admin xem review content không có quyền thay nội dung Teacher. Metrics lọc quyền nguồn; REPORT_VIEW không tự cấp ORDER/ENROLLMENT/RESULT.

Ma trận từng action, test và endpoint: `FEATURE-TRACEABILITY.md`. UI route guard và action guard là mô phỏng; không có API/SQL/role token server.
