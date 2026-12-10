# Teacher Partnership — lát cắt TP-01: domain lifecycle

> Cập nhật tích hợp 04/12/2026: source #21 được reconcile vào #54 với policy mới nhất trong `docs/business/authorization.md`. Năm trường bắt buộc không trắng, FullName tối đa 160 và bốn trường còn lại tối đa 2.000 ký tự; reject bắt buộc reason. Unit tests giữ lifecycle gốc và bổ sung boundary/negative cases. Phần dưới là ghi chép lịch sử source PR; các đề xuất về requiredness/reject reason đã được duyệt, activation/recovery và exact permission catalogue vẫn giữ gate. Chưa nối Application/EF/API/UI, chưa có runtime provisioning hay SQL/HTTP acceptance.

Base: `6830f277900c284c5d2427775622402dc45ba171`, main ngày 03/12/2026. Hai lần đọc danh sách PR open trước khi tạo branch đều rỗng; kiểm tra lại trước khi merge. Không sửa Access.cs, Identity, DbContext, migration, Program.cs, client hoặc grant Creator legacy, để tránh giao nhau với UC-28, Identity và Teacher assignment.

## Phạm vi và acceptance criteria

Nguồn: [BR-045 và Teacher partnership](../business/rules.md#teacher-partnership--target-bổ-sung), [authorization](../business/authorization.md#teacher--role-riêng-owner-approved), [policy mục 6](../architecture/database/policies-rollout.md#6-teacher-partnership-onboarding-review-3--partnership-review), FR-20/21, DB-T19–21, prompt 03. Hạng mục ngoài 30 UC; **chưa có tính năng runtime**.

- Domain snapshot chứa đủ năm trường đã duyệt và enforce requiredness/length theo authorization hiện hành. Không DTO API hoặc thu thập hồ sơ thật.
- Submit tạo Pending; chỉ Pending có thể quyết định. Kiểm tra actor ID, revision cũ/mới, thời gian, không self-review (áp dụng cả reject như lựa chọn fail-closed). Domain không biết grant: Admin eligibility, account kind và current DB permission thuộc Application; linked-identity check cũng phải ở đó. Approve trong Domain chỉ mô hình hóa decision, **không** cấp quyền/account.
- Reapply của đúng Learner từ Rejected tạo snapshot Pending mới, nối PreviousApplicationId, không sửa dữ liệu/decision cũ. Không cho reapply từ Pending/Approved. Cần Application kiểm tra latest rejected; SQL constraint bảo đảm một Pending, unique request key và unique partner link. Domain không đảm bảo race hoặc idempotency qua process.
- Không được nối approve vào API trước khi transaction có account + role + link + notification + audit; retry phải trả outcome đã commit, không gọi lại domain transition trên terminal aggregate. Không public rollout, không migration.

## Quyết định cần owner/RBAC/Identity review trước các PR phụ thuộc

Bảng dưới là **đề nghị chốt**, chưa được coi là approved; không seed permission hay triển khai policy này bằng code ở TP-01.

| Gate | Đề xuất review | Điều kiện trước khi triển khai |
|---|---|---|
| Permission catalogue | admin.access + teachers.applications.review cho queue/detail/reject; admin.access + teachers.applications.approve cho approve; admin.access + teachers.assign cho assignment; quyền riêng đề xuất teachers.activation.reissue, users.suspend, users.recover (support không tự cấp). Teacher chỉ content.create và scoped authoring, content.scoring.configure khi quyền đã chốt. | Đồng thuận UC-28 exact codes, delegation, no self-grant, audit, current DB permission + account kind. Không grant trên Learner. |
| Requiredness / rubric | Đề nghị cả năm trường bắt buộc không trắng; FullName tối đa 160, bốn trường còn lại tối đa 2000 theo dictionary; kinh nghiệm và chứng chỉ có thể ghi không có; reviewer đánh giá tính đầy đủ, phù hợp giảng dạy và mô tả năng lực, không tự động đánh điểm, không bắt scan giấy tờ. Reject reason bắt buộc, lịch sử immutable. | Owner duyệt tiêu chí, quy tắc bằng chứng, giới hạn và privacy/retention; không tạo API trước khi chốt. |
| Username | Đề nghị t- + 128-bit random hex chữ thường, retry unique NormalizedUserName collision; không PII, không email giả, không dùng email Learner. | Identity review nullable email, normalized email unique, sign-in validation và collision handling. |
| Activation | Đề nghị 72h từ approve; recent reauthentication 5 phút, authenticated original Learner, no bearer in notification; grant expiry UTC, now >= expiry deny. Reissue bởi Admin grant riêng, revoke old grant trước tạo grant mới cùng transaction; audit chỉ IDs. | Owner duyệt TTL, reauth và reissue; SQL single winner; failed password validation không consume grant. |
| Recovery | Đề nghị Teacher recovery qua địa chỉ riêng đã verify, không reuse Learner email hoặc link để reset tự động; khi chưa có địa chỉ riêng chỉ support workflow đã duyệt, không fallback password tạm. | Owner chốt recovery proof, support permissions, abuse controls, MFA và session revocation. |
| Suspend / revoke | Đề nghị suspend Teacher chặn login và mọi session/API ngay, revoke security stamp và outstanding activation; không cascade Learner, không xóa lịch sử hay ownership; restore theo quyền và audit, không tự cấp role mới. | Owner duyệt suspend/reinstate, revoke vs suspend, xử lý course/assignment và pending activation; phối hợp UC-28. |

## Transaction / security gates cho các lát cắt kế tiếp

1. **TP-02 — Settings submit/reapply + Admin review:** form validation đã chốt, antiforgery, actor ID từ principal, unique Pending + request key, latest rejected lineage, optimistic revision; đọc hồ sơ chỉ đúng applicant / Admin grant. UI ở client/, API/Application/EF ở src/, SQL migration sinh từ main mới; audit metadata không chứa form text.
2. **TP-03 — approve & provisioning:** một SQL transaction cùng context cho decision, Identity account (distinct ID), unique username, Teacher-only role, PendingActivation, link, notification và audit. Fault injection ở account/role/notification/audit, rollback toàn bộ; unique profile bảo vệ race liên hồ sơ. Retry trả chính outcome đã commit. Notification chỉ username + authenticated deep link, không password/token. Không sửa account gốc.
3. **TP-04 — activation & workspace:** password do Teacher tự đặt qua Identity; consume grant atomically với password hash/state/audit; expiry/reissue/replay/concurrency/foreign Learner deny; PendingActivation không login; phân tách API và cookie/CSRF context, login mới không copy session, role name không thay permission. Kiểm Learner email login/recovery và dữ liệu cũ. 
4. **TP-05 — assignment / ownership:** phối hợp Content và Admin grant, scoped owner hoặc assignment, không implicit transfer hoặc quyền xem learner PII; contributor self-review. Legacy Creator inventory/backfill **PR review riêng**; không tự đổi grant, account kind, ownership hoặc email.

## Verification

TP-01: `dotnet test tests/EStudy.Domain.UnitTests/EStudy.Domain.UnitTests.csproj -c Release --filter FullyQualifiedName~TeacherApplicationTests` (VSTest). CI `verify` hiện có chạy toàn solution Release build, tests, EF pending-model check, frontend npm ci/build. Xem Actions đúng head của Draft PR; tài liệu này không tuyên bố kết quả trước khi CI chạy. Môi trường tác giả không có dotnet và không resolve được GitHub qua git CLI; sử dụng connector để tạo commit và Actions làm nguồn kiểm chứng.

| Test gate | Phạm vi TP-01 |
|---|---|
| Form snapshot, reapply, foreign applicant, terminal state | Domain tests |
| No self-approve/reject, stale revision, retry transition không ghi đè | Domain tests; không phải chứng minh Admin grant hay retry outcome |
| Concurrent submit/approve/reapply, account/role/notification/audit rollback | Chờ TP-02/03, real SQL Server với separate contexts và fault injection |
| Activation một lần, TTL/reissue, inactive deny, workspace cross-read, Learner login/history | Chờ TP-04, HTTP/SQL tests; Learner login không bị sửa trong TP-01 nhưng chưa chứng minh hồi quy SQL |
| Notification/audit không credential tái sử dụng | Chờ TP-03/04, kiểm payload và persisted rows/logs với synthetic secret; TP-01 không tạo notification/audit |

Không dùng kết quả domain unit để đánh dấu FR-20/21 hoàn thành; status runtime vẫn như main. Giữ Draft đến khi head cuối xanh và owner review. Không merge tự động.

## TP-02 — runtime application submission and read-only review (candidate)

- Uses existing domain transitions; only private EF materialization setters/constructors added. Migration generated by EF CLI in [scaffold CI](https://github.com/lehs-dev/EStudyV3/actions/runs/47379685537), with a Down guard if data exists. Fresh/upgrade, repeat update and model drift use existing verify jobs.
- Settings connects actual API for submit, status, prefilled reapply. No account mutation; the prior rejected snapshot is kept. Queue/detail read uses the explicit dedicated grant plus admin.access and pending active scope before pagination. No approve/reject route or UI actions: current Admin proof/linked identity gates not yet implemented. No default grant or public deployment. Optional local-only explicit reviewer seed uses a distinct registered account, never adds permission to ordinary ContentAdmin automatically.
- `tests/tp02_teacher_application.py` runs SQL/HTTP and Chromium actual API on 390/1280 in existing verify matrix (tp02). Rejection is a synthetic SQL fixture solely to exercise reapply; it is not a runtime rejection or E2E-04 completion. Evidence on integrated exact head pending.
