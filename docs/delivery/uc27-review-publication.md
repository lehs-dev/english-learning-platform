# UC-27 — Quyết định duyệt và xuất bản

UC-27 áp dụng C03, BR-018 và AUTH-011. API lấy actor cùng grant hiện hành từ Identity. Approve cần `admin.access` và `content.approve`, Return cần `admin.access` và `content.review`, Publish cần `admin.access` và `content.publish`. UI gửi version revision và `reviewRequestId` đang chọn.

## Hợp đồng hiện tại

- Approve và Return ghim round Open của version đang InReview. Publish cần round Approved có quyết định độc lập và revision khớp. Cùng một Admin độc lập có thể approve rồi publish. Actor trùng author hoặc người nộp đã ghi trong lịch sử bị từ chối. Một thao tác trên revision cũ nhận `content.stale_revision`; ID vòng khác nhận `content.review_request_mismatch`.
- Các caller hiện có chỉ gửi revision vẫn được kiểm cùng invariant. Server chỉ chấp nhận khi đúng revision và tự tìm được round phù hợp. Có round durable mà trạng thái hoặc provenance sai thì thao tác từ chối.
- Legacy InReview có thể Return để tác giả sửa và nộp lại. Quyết định ghi audit với round null và giữ nguyên legacy evidence. Legacy thiếu vòng durable nhận `content.review_round_required` khi tạo approval hoặc publication mới. Những bản đã xuất bản trước migration giữ nguyên.
- `20261203201826_AddGovernanceAuditLogs` thêm bảng `governance.AuditLogs`. Một lần lưu chứa decision hoặc publication, version revision và audit. Audit ghi actor, loại thao tác, version, server time và cặp revision, cùng ID round nếu có. Audit dùng revision kết quả làm correlation với mutation, không ghi reason tự do, rubric hay thông tin xác thực. Migration giữ audit cũ theo dữ liệu nguồn và từ chối downgrade khi bảng đã có bản ghi. Dừng writer trước thao tác rollback bảo trì.

## Kiểm chứng và phần phụ thuộc

- `dotnet test EStudy.slnx -c Release --no-build` gồm Domain checks cho wrong round, historical submitter, independent publisher và legacy. Application test xác nhận mỗi lần chấp nhận stage đúng một audit.
- `python tests/uc27_publication_audit.py --sql-container <container> --database EStudyM0UC27Governance` dùng fresh SQL Server và Mailpit. Fixture kiểm 401/403 theo hiện trạng, sai vòng, stale revision, actor độc lập, audit reject/approve/publish rollback bằng SQL constraint và race hai approval. [Kiểm chứng candidate](verification.md)
- Chỉ tác giả có đường sửa content trong runtime này. Contributor provenance của editor được giao, linked-identity check, một publication active theo logical course và emergency version access phụ thuộc các lát cắt governance/Teacher và publication tiếp theo. Public deployment còn gated theo A03 và các điều kiện hiện hành.

GV04: privileged review/return/publish/takedown now require `IPrivilegedContentTransaction`. Existing private Development adapter verifies server principal ID and security stamp, reads current actor grants inside governance lock, and passes fresh actor into Application use case. Publication store can join only a transaction already holding the exclusive governance lock; it does not commit nested operations. Preserve Development-only starter permissions for current valid workflows, including content.review for return; exact new content.return production activation and MFA remain gated. Unit test denies revoked grant before review mutation/audit. No C03 historical provenance claim yet.
