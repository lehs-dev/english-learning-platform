# UC-19 / UC-20 — sửa regression SQL Server và exercise schema

Base: `6830f277900c284c5d2427775622402dc45ba171` (main, 03/12/2026). PR đã merge liên quan: #13 (UC19), #15 (UC06), #16 (UC03), #18 (UC20). Không có PR mở tại lần kiểm tra ban đầu. Không thay đổi migration/model snapshot, quyền, API contract, hay client.

## BR-009 / UC-19: persistence

[Verification baseline](verification.md#kiểm-tra-main-0b7313b--03122026) ghi nhận lần đảo section thứ hai HTTP 500. Phân tích code baseline: SQL cộng 100000 cho toàn bộ section/lesson; EF chỉ UPDATE Position của hàng có giá trị thay đổi so với snapshot. Ví dụ swap 1/2 trong version có section 3: section 3 có thể còn 100003, lesson không di chuyển còn 100001. No-op cũng bị ảnh hưởng. Đây là phân tích cơ chế; bằng chứng thực nghiệm dưới đây.

Tái hiện độc lập trên code main `6830f277` với test chỉ bổ sung log GET mới: [SQL Studio baseline](https://github.com/lehs-dev/EStudyV3/actions/runs/47058698793/job/144088451363). Trước move: section 1/2, lesson 1/2. Sau move: section 100001/100002, Greetings 100001, Farewells 1. Sau swap section lần đầu: section 1/2, Farewells 100001, Greetings 200001. Swap-back trả HTTP 500. Đây là database SQL Server test cô lập, không phải production. Run baseline cũng đỏ ở hai fixture UC03.

Sửa bằng cách khóa root theo revision gốc trong transaction trước staging, chọn offset theo max vị trí gốc/đích, đồng bộ OriginalValue của Position theo giá trị staging (tránh EF phát hiện chu trình unique-index) và buộc EF ghi lại Position mọi hàng đã stage. MoveLesson sắp xếp source/target theo Position trước khi chèn để không phụ thuộc thứ tự materialization của EF. Không nới CHECK Position >= 1 hoặc unique index, revision token vẫn được EF kiểm tra. Lỗi hoặc writer thua rollback. No-op vẫn đổi revision theo contract hiện có. Không tự retry user intent.

Reorder và move kiểm tra miền staging của SQL Server sau khi khóa revision gốc. Nếu vị trí hiện có cộng offset vượt `int.MaxValue`, API trả 409 `content.reorder_recovery_required` trước khi stage hàng con. Revision và dữ liệu giữ nguyên. Studio smoke dùng DB cô lập để kiểm chứng hai giá trị liền kề ngưỡng và thứ tự đọc lại sau khi thao tác thành công. Hai request cùng revision tranh chấp reorder/reorder và reorder/rename phải có đúng một request ghi thành công.

## BR-011 / UC-20

MCQ/fill-blank/typing nhận JSON object cho prompt và answer; non-object hoặc object không đúng schema trả 400 `content.invalid_exercise`, không tạo block hay đổi revision. Kiểm tra domain và HTTP. UC03 fresh fixture seed ContentBlocks, upgrade fixture vẫn seed Instruction legacy và xác nhận backfill chính xác; giữ các kiểm tra account, grant, lesson, enrollment, session và request key.

## Phát hiện và phục hồi dữ liệu cũ

Chỉ chạy truy vấn đọc trên bản sao DB đã được cấp phép; không chạy sửa production trong PR.

```sql
WITH s AS (
  SELECT Id, CourseVersionId, Position,
         ROW_NUMBER() OVER(PARTITION BY CourseVersionId ORDER BY Position, Id) AS Expected
  FROM content.Sections
)
SELECT * FROM s WHERE Position <> Expected;
WITH l AS (
  SELECT Id, SectionId, Position,
         ROW_NUMBER() OVER(PARTITION BY SectionId ORDER BY Position, Id) AS Expected
  FROM content.Lessons
)
SELECT * FROM l WHERE Position <> Expected;
```

Nếu có lệch: xuất danh sách ID/vị trí/revision, đối chiếu backup/audit và thứ tự tác giả đã xác nhận; không mặc định ORDER BY Position hoặc trừ 100000 là thứ tự đúng. Dừng writer cho version ảnh hưởng, backup, lập mapping ID → position 1..n từng scope, duyệt trước khi sửa. Với draft, reorder bằng danh sách ID đã xác nhận và revision mới; dữ liệu published phải có kế hoạch phục hồi được duyệt, không chỉnh tùy tiện vì enrollment/session ghim version. Kiểm tra int overflow trước staging dữ liệu bất thường, giữ unique constraint và transaction, chạy lại truy vấn phát hiện sau phục hồi. Không có bằng chứng đã kiểm tra DB dùng chung.

## Verification

Workflow `verify` giữ backend build/xUnit/EF drift và frontend build; thêm matrix SQL Server 2022 + Mailpit với DB fresh riêng cho fresh migration, populated upgrade, UC01, UC02, UC03, Studio/M0. Studio kiểm tra GET mới sau reorder để phát hiện position bị offset, swap/back/no-op, lesson reorder, cross-section move, stale revision, race hai request, rollback khi SQL save lỗi và ba exercise types. CI [lượt đầu](https://github.com/lehs-dev/EStudyV3/actions/runs/47057356445) xanh 7/8 job; Studio fail HTTP 500 tại lesson reorder. [Log chẩn đoán](https://github.com/lehs-dev/EStudyV3/actions/runs/47057747330/job/144085275293) xác nhận EF `InvalidOperationException` circular dependency trên index SectionId/Position vì snapshot gốc chưa đồng bộ với SQL staging. Đã sửa theo mô tả trên. Lượt `c19cd3a` gặp CS1929 do ghép hai kiểu property entry; tách vòng lặp, không đổi schema.

Code head `5852e827cfbad63254c90cb3a28bce06d96842d2`: [PR verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47058237580) và [push verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47058228804) đều xanh 8/8 job (16/16 check). Release build, xUnit 159/159 (70 domain, 87 application, 1 architecture, 1 infrastructure), EF không drift, frontend build; SQL Server + Mailpit: fresh migration/idempotency, populated upgrade, UC01, UC02, UC03 và Studio đều pass. [Studio log](https://github.com/lehs-dev/EStudyV3/actions/runs/47058237580/job/144086938264) xác nhận swap/back/no-op, lesson reorder/move, race, rollback, position liên tục; ba exercise types và malformed answer không đổi revision/blocks; các ca quyền, CSRF, enrollment/session/restart còn xanh. Không có browser E2E mới. Head chứa bản cập nhật tài liệu này phải được kiểm tra lại trước Ready for review.
