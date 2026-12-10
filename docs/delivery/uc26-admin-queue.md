# UC-26 — Hàng chờ kiểm duyệt (Draft, lát cắt M0)

Base SHA: `6830f277900c284c5d2427775622402dc45ba171`. Phạm vi UC-26 / US-26 / FR-17 / AUTH-009–012. Không chỉnh schema, không thay đổi UC-23/UC-27 domain transitions hoặc grants. Chưa hoàn tất UC-26: review round và policy assignment là dependency bắt buộc trước Ready for review.

## Contract & policy

- API `GET /api/v1/admin/courses/queue?page=1&pageSize=20&status=InReview`: status bỏ trống (không gửi param) = InReview + Approved; hai filter đúng tên; page 1..1000000, pageSize 1..50. 400 input sai, empty trả items=[], totalPages=0, trang vượt cuối trả items=[] và giữ số trang yêu cầu. Order Title ASC, Id ASC trên SQL Server, không tải lessons/answers vào list. Offset ổn định khi tập dữ liệu không đổi; thay đổi đồng thời có thể làm dịch trang, không cam kết snapshot xuyên request.
- Item: courseVersionId, courseId, versionNumber, title, level, status, revision, reviewRequestId (null M0), round (null M0), provenance (LegacyVersion).
- API `GET /api/v1/admin/courses/{id}/review-detail?revision={revision}`: chỉ InReview/Approved, đúng version id; 404 khi không eligible/không tồn tại; 409 revision cũ; trả item + content (CourseDto) + reviewerId thực có từ CourseVersion. GET-only, no-store, no tracking, không gọi commit. Revision chỉ freshness guard, không phải review round id. Không tạo actor/timestamp/vòng giả, không đọc lịch sử cũ khi nội dung đã được sửa. Legacy status/ReviewerId có thật; không khẳng định lịch sử decision đầy đủ.
- Cả hai đọc grant hiện hành từ server actor qua GetActor; yêu cầu admin.access AND content.review trước query. AUTH-011 áp dụng với approve/return tại domain hiện có, không tự suy ra rằng author không được đọc. Assignment reviewer chưa được bật/phê duyệt chi tiết trong main; M0 global review access giữ nguyên. Khi policy được duyệt phải áp scope trước count/page và detail, đồng nhất với endpoint legacy.
- `GET /admin/courses` cũ (max 50) giữ tương thích M0, không đổi caller. UI chuyển sang queue/detail mới; preview read-only không có editor. Các nút quyết định UC-27 tách khu vực và giữ permission contract hiện hành (review cho return, approve/publish riêng). Đây không phải role chỉ đọc toàn bộ: content.review hiện cũng cho phép return theo authorization.md.

## Handoff UC-23 / UC-27 (đã gửi comment, cần xác nhận)

Đã đối chiếu [Draft PR #31](https://github.com/lehs-dev/EStudyV3/pull/31) tại `ea4971bc52c241b3f2c52d27be9d77ee429181fd` và [comment phối hợp](https://github.com/lehs-dev/EStudyV3/pull/31#issuecomment-7370983549). Theo database dictionary, shape đề xuất duy nhất là content.ReviewRequests: Id, CourseVersionId, Round, Status (Open/Returned/Approved), SubmittedBy, SubmittedAt, AssignedAdminId?, DecidedBy?, DecidedAt?, Reason?, Rev. UQ (CourseVersionId, Round), tối đa một open. Shape UC-23 thực tế có SubmittedRevision, Revision, SubmissionAudit; chưa có AssignedAdminId vì assignment policy chưa duyệt. Queue durable dùng Open + SubmittedAt ASC, Id ASC, Approved là lane riêng; round là số vòng được ghi từ lúc nâng cấp, không phải tổng lịch sử. UC-23 sở hữu entity, migration, submit invariant; UC-27 sở hữu decision transitions. UC-26 tiêu thụ projection, không sở hữu migration. Cần chốt thêm immutable submitted content snapshot hoặc cơ chế pin nếu đọc vòng Returned sau edit/resubmit; không ánh xạ nội dung hiện tại thành snapshot cũ. Khi contract UC-23 có thật: list lấy vòng hiện hành theo Id/Round, detail kiểm tra cả version + reviewRequestId và scope; legacy chỉ fallback khi không có dữ liệu thật. Không giả lập assignment hay ReviewRequests trong database đang dùng.

## Test / evidence

- Application: AdminReviewQueueTests — 403 trước query khi thiếu một trong hai grants; pagination/status validation; legacy revision/missing.
- SQL/browser: xem tests/uc26_admin_queue.py và workflow UC-26. Test fixture synthetic trên database SQL Server cô lập; API cookie thật và Chromium qua Vite. Workflow riêng `.github/workflows/uc26-admin-queue.yml` giữ verify hiện có và chạy full M0 smoke trên DB riêng (không nới test; baseline reorder #26 đang xử lý). Chưa có bằng chứng test ngoài scope assignment hoặc durable multi-round, do dependency chưa tồn tại. Legacy return/edit/resubmit chỉ chứng minh không gán lịch sử giả.
- Chưa quan sát kết quả CI tại thời điểm commit. Không đánh dấu FR-17/UC-26 complete.

## Candidate hợp nhất

Worktree tích hợp dùng dữ liệu UC-23. Queue chọn review round mới nhất của version khi round và version khớp revision, trạng thái và reviewer nếu Approved. SQL áp điều kiện đủ tư cách và status trước count và phân trang theo Title/Version ID. Version chỉ mang `LegacyVersion` khi có bằng chứng migration và chưa từng có round. Candidate dùng grant global hiện hành của M0, reviewer assignment thuộc scope khi được bật.

Detail nhận `revision` và `requestId` của round đã chọn. Round durable thiếu ID trả 400 `content.review_request_required`, ID sai hoặc version ngoài queue trả 404, revision lỗi thời trả 409. Truy vấn nội dung kiểm lại chính selection để vòng đã Return không trả nội dung mới. UI gửi ID vòng và xóa detail khi mất quyền. C03 mutation, contributor provenance và independent publication vẫn có gate riêng.

`dotnet test EStudy.slnx -c Release --no-build` đạt 305/305. `python tests/uc26_admin_queue.py --sql-container <container> --database EStudyM0UC26DurableScope --screenshot-dir <thư-mục>` đạt SQL Server/HTTP và Chromium 1280 px. Ca kiểm dùng Studio submit thật, legacy evidence fixture, phiên bản thiếu evidence, wrong round, stale revision, return/resubmit, filtering, pagination và grant revocation.
