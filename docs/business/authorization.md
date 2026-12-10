> **Tài liệu V3 lịch sử: chính sách demo mới 07/12/2026 ưu tiên.** Xem [DEMO-FIRST](../integration/DEMO-FIRST.md) và [rào RAM 16 GB](../integration/RESOURCE-LIMITS-16GB.md). Production/upgrade/security/full-test gates không bắt buộc cho local demo. Không chạy cả solution/CI matrix trên máy chủ dự án; chỉ reset DB demo local đã xác minh. Nội dung lịch sử giữ làm evidence/reference.

# Actors and Dynamic RBAC

Authorization dựa trên actor từ server principal, account state, current grants và resource scope. Mô hình target có bốn actor. Guest truy cập landing, catalog, preview và hồ sơ Teacher được duyệt công khai. Learner dùng workspace tự học và có thể đăng ký khóa học có Teacher. Teacher có account kind và workspace riêng. Admin dùng workspace quản trị với dynamic RBAC. Creator là role legacy M0 và Reviewer là trách nhiệm content review của Admin.

Account kind, quyền hiện hành, course ownership, Admin assignment, learning relationship và version contribution provenance là các căn cứ độc lập. Account link chỉ phục vụ Partnership, activation và audit. Course assignment cấp quyền trong scope đã khai báo, giữ ownership hiện tại. Quyền tutoring progress cần relationship đang hiệu lực, enrollment/course scope và policy dữ liệu tương ứng. Ownership, assignment hoặc quyền aggregate analytics riêng lẻ không cấp quyền xem hồ sơ học cá nhân.

## Permission và scope

| Hành động | Target authorization |
|---|---|
| Learner dùng profile, học, vocabulary hoặc progress | Account kind Learner đang active, cùng Learner identity và resource hợp lệ. Onboarding áp dụng ở use case yêu cầu. |
| Teacher tạo/sửa nội dung hoặc cấu hình threshold | Active Teacher, grant authoring hoặc scoring tương ứng, ownership hoặc assignment scope. Threshold chỉ chỉnh Draft. |
| Admin vào workspace | `admin.access` hiện hành và privileged MFA proof hợp lệ. |
| Admin approve/return/publish | Grant riêng cho từng hành động, review round/revision hợp lệ, độc lập với author/historical contributors và linked identities liên quan. Scope của reviewer assignment áp dụng khi được bật. |
| Admin emergency takedown | Grant unpublish riêng, đủ scope và reason/audit. |
| Admin quản lý role/delegation | Super Admin hợp lệ với `roles.manage` hoặc `roles.assign` tương ứng. |
| Admin suspend/reinstate | Authority và scope trên target account kind, kiểm tra thêm khi quản trị Admin khác. |
| Admin quản lý Teacher Partnership hoặc course assignment | Grant quyết định hoặc assignment tương ứng và current scope. |
| Admin moderation | Grant riêng theo thao tác và scoped case. Resolve/dismiss do assignee đủ quyền. |
| Teacher đọc course aggregate | Current grant và owner/assignment scope, suppression theo BR-052. |
| Admin đọc analytics | `admin.access` + `analytics.read` và explicit scope. |
| Admin cấu hình policy | Super Admin có quyền cấu hình tương ứng trên allowlisted policy. |

Application sở hữu catalogue 29 codes theo GV08. Runtime starter chỉ công nhận 9 codes hiện hành từ role claims Type = `permission`; catalogue membership không phải effective grant hay grantable scope. Exact ordinal matching, deny by default. Không tự kích hoạt dormant claims hoặc thêm grants cho role/user hiện hữu. Backend kiểm server principal, current DB grants, account state, scope và MFA khi privileged. Không tin stale cookie claims, caller-supplied UserId hoặc frontend hide. 401 chưa xác thực, 403 thiếu quyền, 404 resource ngoài scope theo contract, 409 stale state.

## A01 — Super Admin và delegation

**GV01/GV02/GV04/GV08 — Approved 05/12/2026.**

- Super Admin là union từ active roles của đúng bảy capabilities: `admin.access`, `roles.manage`, `roles.assign`, `users.suspend`, `users.reinstate`, `system.configure`, `audit.read`. Không phụ thuộc role name. Structural eligibility yêu cầu account Active, không suspended, credential/activation hợp lệ; temporary lockout hay proof expiry không loại structural eligibility. Operational access thêm session, MFA, epoch và step-up hiện hành. Last eligible Super Admin check hậu trạng thái trong cùng governance transaction. Không tính PendingActivation/suspended, không tự backfill database zero-admin; bootstrap qua controlled tooling.
- MVP role/membership mutation chỉ eligible Super Admin, action grant tương ứng, MFA/step-up. Stable role ID, revision và Active/Archived; normalized unique name, không reuse archived identity, không archive còn membership, không hard delete có history. Cấm sửa role đang gán cho mình, tự assign/revoke, direct/indirect self-escalation và transitive delegation.
- Grant phải nằm trong current effective grants, exact catalogue, explicit server-side grantable allowlist; role chứa code ngoài scope không được cấp. Bảy core capabilities protected: không cấp thêm Super Admin qua ordinary Admin/public mutations; controlled provisioning/bootstrap mới cấp protected bundle. Không tước legacy grants chỉ vì policy mới. Không arbitrary caller scope hoặc delegation editor.
- Admin có `admin.access` + `roles.manage` đọc inventory toàn cục; membership/PII giới hạn scope. Mọi code mới chỉ enable sau reconcile dormant claims, explicit governed activation có provenance/audit, current grant semantics, resource scope, MFA và SQL/HTTP negative tests; không silent privilege escalation.
- Shared transaction `GovernanceSecurityTransaction`: Governance → Learner → Publication → Aggregate rows. Security writers và privileged content mutations kiểm current actor grants, target state, scope và hậu trạng thái trong transaction. Audit cùng mutation hoặc rollback. Effective grants/membership/role lifecycle, account suspend/reinstate, security stamp/password/factor và scope changes phải đổi authorization epoch; invalidate tất cả affected users atomically hoặc durable equivalent được kiểm chứng. Revoke/regrant không revive proof, không rely client refresh.

## A02 — Suspend và reinstate

**GV03 — Approved.** Admin có `admin.access`, `users.suspend` hoặc `users.reinstate`, current MFA proof và explicit AllLearners/AllTeachers scope trên target tương ứng; thiếu scope deny, Learner/Teacher không có admin authority không được quản trị người khác. Target có `admin.access` được bảo vệ như Admin bất kể account kind. Chỉ eligible Super Admin với action grant và current MFA/step-up quản trị Admin khác. Cấm self-suspend; reason/audit bắt buộc; bảo toàn last eligible Super Admin theo GV01.

Suspend chặn login, invalidate security stamp, increment authorization epoch, revoke privileged proofs và deny old cookie. Reinstate không revive cookie, không silent regrant hoặc reactivate relationship. Giữ learning history/ownership/audit; không cascade giữa linked Teacher/Learner.

## A03 — Admin MFA

**GV05/GV07 — Approved.** TOTP step 30 giây ±1 step, replay denial; 10 recovery codes entropy mạnh secure hashing, atomic one-time consumption. Seed cryptographically protected. Challenge TTL 5 phút; 5 failed attempts/5 phút; recent password reauthentication 5 phút; sensitive step-up 5 phút; privileged proof tối đa 8 giờ. Enrollment recent password proof; rotation thêm old factor proof. No remember-device, no default SMS/email fallback.

Bind proof với UserId, authenticated session, security stamp, authorization epoch, expiry và step-up timestamp khi cần. Không tin caller-supplied token/role claims. Concurrent TOTP/recovery race-safe; grant giữa phiên cần MFA, revoke/regrant không revive proof. Không log OTP/password/seed/QR/recovery codes. Không password/email-only MFA reset. Lost-all-factor verified support/break-glass giữ guard cho tới khi threat model, authority, runbook và acceptance hoàn chỉnh. Private demo có thể dùng valid accounts và real MFA sau runtime acceptance; public release giữ gates. Nếu local prototype chưa push, unified implementation trên candidate từ approved contract và #22 được phép; reconcile/replace local prototype sau, không PR cạnh tranh.

## Teacher Partnership

### Application và review

Learner active nộp trong Settings. Năm trường bắt buộc có nội dung gồm họ tên tối đa 160 ký tự, giới thiệu, kinh nghiệm, động lực và trình độ/chứng chỉ tối đa 2.000 ký tự mỗi trường. Có thể khai chưa có kinh nghiệm hoặc chứng chỉ. MVP review thủ công theo rubric, không bắt buộc scan giấy tờ và không dùng AI. Một pending application mỗi Learner. Reapply tạo immutable submission mới, giữ reviewed history.

**GV06 — Approved.** Reject cần current `teachers.applications.review`, MFA/step-up theo policy, exact revision, reason, resource scope, terminal outcome/audit, no linked self-review. Approve cần current `teachers.applications.approve`, MFA/step-up, exact revision, scope và no linked self-review. Không dùng fixture thay actual reject acceptance.

### Provisioning và activation

Approve provision atomically một Teacher account riêng/UserId riêng/AccountKind Teacher/PendingActivation cho mỗi Learner; username unique `t_` + random identifier không PII; unique immutable account link, outcome receipt, audit và in-app notification. Replay trả outcome cũ, không duplicate provisioning. Scoped authoring template được duyệt, không copy Learner grants hay arbitrary grants. Learner giữ account, profile, credentials và history.

Activation grant một lần TTL 72 giờ, bind Teacher và original Learner; original Learner active session và password reauthentication trong 5 phút; Teacher tự đặt password theo existing policy. Secure grant storage, validate expiry, consume grant + set password + activate + audit atomically. Không raw activation secret trong notice/audit. Notification dẫn authenticated workflow. PendingActivation không login. Reissue chỉ PendingActivation: current `teachers.activation.reissue`, MFA/step-up, reason, revoke previous grants, TTL 72 giờ, audit/notification; không reset Active Teacher password.

Teacher active login bằng username/password riêng, session/workspace riêng. Link không switch identity, không cookie sharing/cross-account access, không tự cấp learning history. Teacher authoring/assignment theo granted scope. Không tự backfill Creator thành Teacher.

### Operational recovery

**GV07 — Approved.** Development bootstrap controlled command/tool, environment guard, không public endpoint/hardcoded production credentials. Operational Super Admin provisioning verified operator, explicit target, reason, audit và shared governance lock. Không auto recovery vì tất cả Super Admin lockout. Teacher active được đăng ký independent recovery email và verify ownership bằng approved token flow; không dùng Learner link hoặc email làm recovery authority sau activation. Lost-all-channels support recovery giữ deferred tới khi threat model/runbook/authority đầy đủ. Email notification là hạng mục sau.

### Permission catalogue

**GV08 — Approved.** Chấp thuận toàn bộ technical identifiers trong 27-code catalogue hiện có; thêm `teachers.activation.reissue` và `teachers.profiles.review`. Exact ordinal. Runtime activation theo A01, không dùng `admin.access` thay action grant. Catalogue approval không tự mở runtime feature.

### TG-01 — bounded public profile capabilities

`teachers.profiles.manage-own` is an explicit non-legacy, non-ordinary-delegable managed Teacher template capability; it does not confer offering, progress or assignment scope. `teachers.profiles.review` is explicitly activated for scoped Admin MFA review. New initial provisioning includes only the additional review capability; new Teacher provisioning includes own-profile capability. Existing Development databases require operator command `--upgrade-governance` with `GovernanceUpgrade__Database` exactly matching local connection database, `GovernanceUpgrade__Version=tg01/v1`, and `GovernanceUpgrade__Reason`. No automatic migration of grants. The transaction verifies known managed-role provenance, advances affected epochs, records an audit, and is repeatable without changes. It cannot create a Super Admin, restore membership or reactivate accounts. A prior visibility epoch never revives; fresh profile review is required after security epoch changes.
