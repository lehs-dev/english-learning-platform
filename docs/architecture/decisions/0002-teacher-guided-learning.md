# ADR-0002 — Đăng ký học với Teacher trên learning engine chung

**Accepted — T01–T08 và D01, Phase 3.** Teacher là gia sư và dùng tài khoản độc lập theo Teacher Partnership A04. Bảng dưới ghi hợp đồng triển khai theo từng lát cắt. Việc mở runtime phụ thuộc các gate Identity, publication, learning facts và acceptance. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions)

## Context và gap

Đối chiếu `main` tại `6830f277900c284c5d2427775622402dc45ba171`.

| Khả năng | Bằng chứng hiện có | Gap cần xử lý |
|---|---|---|
| UC-05, UC-06 và UC-13 | UC-05 yêu cầu Learner hoàn tất onboarding, ghi danh unique theo Learner và published version, đồng thời trả lại Enrollment hiện có khi retry. UC-06 dùng Enrollment của actor để bắt đầu và truy xuất phiên. [Enrollment](../../../src/EStudy.Application/Learning/EnrollmentUseCases.cs) · [Session](../../../src/EStudy.Application/Learning/SessionUseCases.cs) | Enrollment chưa lưu Teacher, offering hay lịch sử quan hệ học tập. [#40](https://github.com/lehs-dev/EStudyV3/pull/40) chuẩn bị progress projection của chính Learner. |
| UC-18–24, UC-26–27 | Baseline có Creator Studio, sửa draft, review và publish starter. Nội dung thuộc CourseVersion với ownership và revision. [Use cases](../../business/use-cases.md#uc-18--tạo-course) · [Runtime](../../../src/EStudy.Application/Content/CourseUseCases.cs) | Hoàn thiện Teacher ownership/assignment, một active publication và versioning. Course owner, Admin assignment và provenance phục vụ content lifecycle. |
| Teacher Partnership | [#21](https://github.com/lehs-dev/EStudyV3/pull/21) có domain hồ sơ và unit tests. | Cần activation account riêng, current permissions, audit và workspace isolation. Cần hồ sơ Teacher công khai có quy trình duyệt độc lập với hồ sơ đăng ký đối tác. |
| UC-25 | [#35](https://github.com/lehs-dev/EStudyV3/pull/35) chuẩn bị contract tổng hợp theo cohort và chưa mở runtime. | Teacher progress theo cá nhân cần quyền, quan hệ và projection riêng. |
| UC-28–30 | Baseline có lookup DB cho permission và trạng thái account. RBAC, moderation và analytics/policy có dependency riêng. [Authorization](../../business/authorization.md) · [UC status](../../delivery/uc-status.md) | Cần kiểm tra revoke, suspend, scope và audit của Teacher. Mọi thao tác Admin xử lý tranh chấp cần permission và workflow có chủ sở hữu. |

## Thiết kế đã duyệt

- **Public Teacher Profile** là projection từ dữ liệu Teacher nhập để công khai và được phép hiển thị. Chỉ trả hồ sơ của Teacher active, đủ quyền, còn đáp ứng policy công khai. Tách nguồn dữ liệu khỏi Teacher Partnership, Identity và Learner Profile.
- **Teacher Offering** biểu diễn một Teacher cung cấp hướng dẫn cho một logical Course trong phạm vi ownership hoặc assignment hợp lệ. Một offering tham chiếu Course. Lúc đăng ký, server resolve active publication và xác nhận version Learner đã thấy. Nếu version đã đổi, yêu cầu Learner tải lại trước khi đăng ký. Học liệu và lịch sử tiếp tục pin CourseVersion.
- **Learning Relationship** là record có lifecycle độc lập, liên kết offering với Enrollment và Teacher account đã xác minh. Relation lưu provenance, thời điểm kích hoạt/kết thúc, state/revision và phiên bản thông tin chia sẻ đã được Learner xác nhận. Vai trò gia sư cho Enrollment hiện hữu chỉ được kích hoạt qua thao tác đăng ký có chủ ý.
- **Enrollment** tiếp tục unique theo Learner và CourseVersion. Ghi Enrollment mới hoặc dùng lại Enrollment, giữ chỗ nếu có capacity, tạo relationship và audit trong cùng SQL transaction. Retry cùng key và fingerprint trả outcome đã commit. Input thay đổi với cùng key hoặc relation active khác trên Enrollment trả conflict. Tiến độ riêng có trước activation giữ scope Learner.
- **Learning engine và progress** dùng Enrollment, CourseVersion, Session và committed progress facts hiện có. Completion của Enrollment và kết thúc relationship là hai transition riêng. Admin assignment mất hiệu lực hoặc emergency takedown được xét theo policy tương ứng khi kiểm tra đăng ký và đọc hiện hành.

Thiết kế target nằm trong các module hiện hành. Catalog đọc Public Teacher Profile và offering theo active publication. Application điều phối onboard, publication, account và quan hệ qua các port sẵn có hoặc bổ sung có chủ đích. Domain giữ lifecycle và invariants. Infrastructure thực hiện query đã scope, SQL transaction, unique constraints, concurrency và kiểm tra revocation. API và UI dùng cùng kết quả server, dẫn xuất actor từ principal. [Domain model](../../domain/model.md)

## Phương án so sánh

| Phương án | Đánh đổi |
|---|---|
| Thêm Teacher trực tiếp vào Enrollment | Một aggregate cho ghi danh và hướng dẫn có thể đơn giản hóa join. Việc chuyển hoặc kết thúc Teacher, tự học trước/sau quan hệ và provenance đòi đổi nghĩa Enrollment hoặc ghi đè lịch sử. |
| Dùng Enrollment và Learning Relationship riêng | Thêm record/query và invariant xuyên aggregate. Cho phép pin nội dung, giữ lịch sử ghi danh và thu hồi quyền Teacher theo lifecycle riêng. Đây là lựa chọn đã duyệt. |
| Tạo loại Course riêng dành cho Teacher | Gắn cách cung cấp khóa học vào content lifecycle. Một offering trên logical Course giữ arity Teacher theo policy và dùng chung CourseVersion, review, renderer, evaluator và learning history. |

## Vòng đời và quyền truy cập

- Guest và Learner khám phá chỉ những profile và offering đủ điều kiện công khai. Learner thấy Teacher, phiên bản đang mở và phạm vi dữ liệu trước khi xác nhận. Server re-read Teacher status, published snapshot và assignment/ownership trong transaction đăng ký. Precondition hoặc provenance conflict có outcome xác định để UI tải lại.
- Direct enroll đưa relation thành Active sau commit. Learner rút khỏi relation hoặc Teacher có quyền kết thúc kèm reason/notice. End và revoke giữ immutable activation/end timestamps, provenance, history và giải phóng chỗ. Suspend/revoke chặn Teacher đọc, ghi và nhận đăng ký kể từ request kế tiếp. Reinstate tài khoản không khôi phục quyền trên relation đã thu hồi. Rejoin hoặc transfer cần join chủ ý qua offering hợp lệ với consent mới, sau khi relation trước đã kết thúc.
- Query Teacher phải đồng thời có account kind Teacher active, effective permission hiện hành, đúng Teacher và quan hệ active cho chính Enrollment, pinned version và phạm vi offering còn hợp lệ. Scope áp dụng trước count, phân trang và projection. ID từ client chỉ dùng để định vị đối tượng. Cache private dùng `no-store`, UI xóa dữ liệu khi mất scope. Content ownership, content review, Creator grant và UC-25 cohort analytics để nguyên nghĩa.
- Teacher projection gồm alias Learner cho phép, course trong scope, completion/pass, scoped score, thời điểm học gần nhất và active time của facts được phép. Chỉ lấy facts đã commit của đúng Enrollment và pinned version, từ session bắt đầu trong khoảng hiệu lực của relationship. Query bỏ mọi session bắt đầu trước activation, kể cả khi Learner tiếp tục session đó sau direct enroll. Giữ raw answer, attempts, dữ liệu tài khoản, vocabulary/SRS, goals và history ngoài scope ở phía Learner. Cache private dùng `no-store`; reload hoặc đổi actor kiểm điều kiện quyền lại.
- Admin xử lý tranh chấp qua quyền và resource scope được duyệt. Audit ghi actor, action, resource, outcome, reason code phù hợp và thời điểm. Không lưu nội dung raw answer hoặc PII thừa trong audit. Precondition, state transition và audit phải commit nhất quán.

## Hợp đồng T01–T08 đã duyệt

| Quyết định | Hợp đồng lát cắt đầu | Gate |
|---|---|---|
| T01 Public Profile | Allowlist display name, approved avatar, intro, specialties, kinh nghiệm tự khai, supported CEFR và available offerings. Admin duyệt bản công khai độc lập. Update chỉ thay sau duyệt. Hide, suspend và revoke chặn list và direct detail. | TG-01. Public payload bỏ email, phone, Identity IDs, hồ sơ/evidence Partnership. |
| T02 Direct enrollment | Offering đang mở, Learner thấy Teacher/CourseVersion/sharing scope và xác nhận rõ trước ghi danh. Teacher accept từng Learner là lựa chọn mở rộng. | TG-02. Không sử dụng payment ở scope này. |
| T03 Offering và Relationship | Một Teacher mỗi Offering, logical Course có thể có nhiều Offerings hợp lệ. Một Enrollment pinned version tối đa một active relation. Join/reuse Enrollment + relation + sharing policy version, thời điểm, provenance, revision, audit cùng SQL tx, request key/fingerprint và expected version. | Concurrent/no duplicate, stale version, exact replay và rollback. |
| T04 Capacity | Null biểu thị unlimited. Capacity hữu hạn là số nguyên dương. Active relations chiếm ghế, end giải phóng. Capacity giảm giữ Learner hiện hữu. Chưa cần waitlist. | Check/reserve ở cùng tx, thử race tại ghế cuối. |
| T05 Scoped progress | Learner-approved alias, guided course, lesson completed/passed, scoped scores, thời điểm học cuối và active time trong scope. Chỉ committed facts đúng pinned version từ session bắt đầu từ activation trong relation đang active. | No-store, scope trước count/page, no stale actor state. Bỏ raw answers, detailed attempts, goals, email, vocab/SRS và unrelated/self-learning history. |
| T06 Lifecycle | Learner end hoặc Teacher end với reason/notice. Close offering giữ active relations. Transfer là end cũ + join mới có đồng ý riêng. Suspend/revoke chặn đọc ngay. Reinstate không revive quyền cũ. Course completion không end ngầm. Giữ self-learning access theo content policy và áp dụng explicit takedown P-07. | Withdraw/revoke/suspend/transfer, reactivation chỉ theo workflow và confirmation được duyệt. |
| T07 Teacher Workspace | Profile status, offering/capacity, roster/scoped progress, Studio, review/publication status, aggregate analytics và bảo mật tài khoản. | Account kind, capability và resource scope kiểm độc lập. Assignment sau TG foundation. |
| T08 Disputes | Admin đúng scope xử lý dispute, hide profile/close offering/suspend Teacher/end relation có reason và audit. Reuse UC-17/29 typed targets sau approval. | Force-end không cấp lại quyền đọc, audit atomic, no private history expansion. |

## Backlog và cửa kiểm chứng

| Lát cắt | Dependency | Acceptance |
|---|---|---|
| TG-01 — Teacher discovery và profile | Teacher active từ [#21](https://github.com/lehs-dev/EStudyV3/pull/21), RBAC [#20](https://github.com/lehs-dev/EStudyV3/pull/20), allowlist và visibility policy | Guest/Learner chỉ xem profile/offerings đủ điều kiện công khai. Omit hồ sơ suspend, private và dữ liệu Partnership. Ẩn hồ sơ có hiệu lực trong đường dẫn trực tiếp và danh sách. |
| TG-02 — Guided enrollment, danh sách và lifecycle | UC-03/05, publication [#42](https://github.com/lehs-dev/EStudyV3/pull/42), versioning [#25](https://github.com/lehs-dev/EStudyV3/pull/25) | Trình bày rõ tự học và có Teacher. Existing Enrollment được giữ. Test retry, race ghế cuối, stale publication, suspend/reinstate, withdraw/transfer và audit rollback trên SQL Server và HTTP/CSRF. |
| TG-03 — Learner roster và Teacher progress | TG-02, committed learning facts của [#36](https://github.com/lehs-dev/EStudyV3/pull/36), UC-13 [#40](https://github.com/lehs-dev/EStudyV3/pull/40), policy privacy/authorization | Teacher đúng quan hệ chỉ đọc Learner và phiên bản được phép. Test foreign Teacher, inactive relationship, quyền thu hồi, account switch, projection không PII và historical self-learning isolation. |
| TG-04 — Admin dispute và vận hành | TG-02/03, RBAC/MFA, scope/audit và policy dispute | Admin đúng quyền hành động có lý do và lịch sử. Test unauthorized cross-scope, concurrent update và rollback. Quản lý lớp, giao bài, nhận xét, booking, live call và payment nằm ngoài lát cắt này. |
| TG-05 — Teacher Assignment | TG-01–03, D02, một engine và committed facts | Một lesson đủ điều kiện, phiên bản được pin. Check relation trước giao/đọc, giữ history và không cấp XP trùng khi complete. [ADR-0007](0007-teacher-assignment.md) |

E2E-13 chỉ đủ khi chạy trên SQL Server và Chromium với quan hệ tạo qua flow thật, từ Teacher active → Guest/Learner tìm và xem profile → Learner đăng ký → học qua engine chung → Teacher xem đúng scope → Teacher ngoài scope bị từ chối → kết thúc/thu hồi theo policy. Sử dụng EF CLI cho migration tương lai sau khi thiết kế được duyệt. Kiểm tra fresh và populated upgrade độc lập, giữ Enrollment/Session IDs và lịch sử. Quan hệ chỉ được tạo từ đăng ký có provenance đã xác minh. Khi tạm ngừng tính năng, chặn ghi danh guided và đọc progress Teacher, giữ dữ liệu và đường tự học theo policy công bố. [Acceptance plan](../../testing/acceptance-test-plan.md)
