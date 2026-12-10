> **Historical V3 reference — superseded where conflicting (2026-12-07).** The active owner-approved academic demo policy is [DEMO-FIRST](../integration/DEMO-FIRST.md), with [integration plan](../integration/INTEGRATION-PLAN.md) and [demo checklist](../integration/DEMO-CHECKLIST.md). Earlier production gates, scope exclusions, PR sequencing and evidence apply only as historical context, not current blockers. Original content follows.

# Test plan

## Commands
`dotnet restore EStudy.slnx`, `dotnet build EStudy.slnx -c Release --no-restore`, `dotnet test EStudy.slnx -c Release --no-build`, and `cd client && npm ci && npm run build`. Apply the initial migration to an isolated SQL Server database per the [README](../../README.md) before running `python3 tests/m0_workflow.py`. CI checks build, xUnit, model drift and the frontend build. See the [M0 report](../delivery/verification.md) for actual execution results.

| ID | Given / When / Then | Trace | Scope / status |
|---|---|---|---|
| T-01 | empty draft submit → conflict, unchanged | BR-008 | Domain test source |
| T-02 | author approves own in-review → denied | BR-018 | Domain test source |
| T-03 | publish before approval denied; Published immutable | BR-012,014 | Domain test source |
| T-04 | return blank reason denied; valid return + resubmit | BR-046–047 | Domain test source |
| T-05 | add lesson changes root revision | concurrency | Domain test source |
| T-06 | SRS Again/Hard/Good/Easy with explicit now | BR-033 | Domain theory source |
| T-07 | learner create denied; no commit | AUTH-004 | App test source |
| T-08 | Creator modifies other owner → 404 | BR-013 | App test source |
| T-09 | stale expected revision → 409 no mutation | concurrency | App test source |
| T-10 | Admin without approve permission denied | AUTH-004 | App test source |
| T-11 | project refs only allowed | NFR-08 | architecture test source |
| T-12 | two writers load same revision; one commit, one conflict | BR-047 | Verified on SQL Server in M0 |
| T-13 | DB model/migration roundtrip preserves private collection | NFR-05 | Verified on SQL Server in M0 |
| T-14 | anonymous mutate, forged owner, wrong permission, CSRF absent → deny | AUTH-010–012 | HTTP smoke passed in M0 |
| T-15 | permission revoked in DB while cookie active → next request 403 | AUTH-009 | HTTP smoke with Docker passed in M0 |
| T-16 | last super admin cannot be removed under race | AUTH-007 | SQL integration planned |
| T-17 | role edit escalation and audit atomic | AUTH-006,008 | SQL integration planned |
| T-18 | publish shows catalog; draft/inreview/approved hidden | BR-012 | HTTP and Chromium smoke passed in M0 |
| T-19 | enroll unique; session pin version; answer key duplicate/conflict | BR-019–021,029 | planned |
| T-20 | incomplete session cannot complete; completed != passed | BR-022–024 | planned |
| T-21 | two completion retries → one XP, progress consistent | BR-029,038 | SQL planned |
| T-22 | learner A cannot review B vocab; due log dedup | BR-030–035 | planned |
| T-23 | streak midnight/timezone and gap | BR-040–042 | planned |
| T-24 | AI runtime absent through M0–M7; deterministic exercises continue | P-12, BR-053–059 | Kiểm trên release head. Timeout/quota AI thuộc acceptance khi runtime AI được duyệt. |
| T-25 | published snapshot stays unchanged across new version | BR-014,026 | planned |
| T-26 | keyboard, mobile, error/empty/loading; no answer leak | NFR-02–04 | E2E planned |
| T-27 | report reason, unpublish audit, creator aggregate privacy | BR-050–052 | planned |

Manual baseline walkthrough README. On each mutation inspect persisted state and negative path. Test DB isolated; never reset live. Release checklist: build pass, unit+real SQL+HTTP integration, UI E2E, migration review, accessibility, audit/security, restore backup. Record actual results; no blanket skip/disable.

## UC-02 — Authentication & recovery

Trace FR-01, UC-01/02, BR-001–004, AUTH-009/012, NFR-02–04/09. See [UC-02 notes](../delivery/uc02-authentication.md) for policy, detailed cases UC02-T01–T09 and commands; [verification](../delivery/verification.md) records observed evidence. Use real SQL Server/Mailpit for account, token, cookie and concurrent reset checks; browser test with mock API covers only UI. Enrollment race uses independent HTTP sessions initialized from one real synthetic authenticated cookie; each request obtains its own CSRF token. This tests six concurrent enrollment operations without hitting the independent login rate limit; rate limit itself remains covered by auth tests.

Optional UI test: run the Vite preview on loopback port 4173, install Playwright and Chromium in an isolated test environment (not a runtime dependency), then `python3 tests/uc02_browser.py`. No production API or user accounts. Provider expiry test uses expired test-only options, not actual elapsed 30 minutes; verify elapsed boundaries and deployed key storage before public release.

## UC-03 — Learning Profile

Trace FR-02/UC-03/14/BR-005,006,041,043/US-01,02. Domain and app tests cover field invariants, immutable failed mutation, expected account/revision and gate. Real SQL `tests/uc03_profile.py`: auth/CSRF, no profile until complete, invalid IANA and field values, concurrent create/update, same account isolation, grants preserved. M0 regression completes profile before enroll and retains six concurrent requests. Browser mock `tests/uc03_browser.py`: wizard/defaults/placement extension/settings and stale response on account switch at 320/768/1280. Actual results see verification.md. No production DB.

UC-03 PR #16 review regression: browser timezone Asia/Kolkata alias, unsupported timezone requires choice; before profile catalog+preview available, enroll goes to wizard without POST, explicit enrollment only after save; options 503 retry then 401 returns Guest. Unit options authorization; HTTP guest options 401 and incomplete-profile catalog parity. See delivery/uc03-learning-profile.md and verification.md.

## Ma trận liên tính năng

Chạy trên SQL Server/Mailpit và HTTP thực, thêm Chromium dùng API thực khi có UI. Ghi commit, workflow/job, test count và kết luận từng gate vào [verification](../delivery/verification.md). [Inventory CI](../delivery/integration-ci-inventory.md) giữ bằng chứng theo feature head.

| ID | Luồng cần chứng minh và tiêu chí âm | Evidence tại snapshot main |
|---|---|---|
| E2E-01 Identity | Register → verify → login → onboarding → Settings → reset → invalidate cookie cũ; CSRF, token replay, cookie và account isolation. | Có các suite HTTP UC-01/02/03; Chromium mock có sẵn. Chuỗi liên tính năng live E2E chưa chạy. |
| E2E-02 Governance | Bootstrap → grant/revoke → cookie hiện tại mất grant → concurrent mutation → fault audit rollback → còn Super Admin hợp lệ. | #20 role inventory slice. |
| E2E-03 Admin MFA | Enroll → challenge → privileged action → replay/recovery → reset → revoke/regrant → deny stale proof. | #22 draft, HTTP/SQL identity và browser mock. |
| E2E-04 Teacher Partnership | Apply → reject/reapply → approve → notify → activate riêng → Teacher login → isolation; linked self-review và reuse activation bị chặn. | #21 domain draft. |
| E2E-05 Content | Teacher draft → section/lesson/exercise → reorder → preview → submit → độc lập approve/return/publish. Giữ positions và revision/ownership khi lỗi. | #26 SQL Studio với Creator M0. #31/#44 cần rerun trên candidate. |
| E2E-06 Learning | Guest preview → enroll → session snapshot → answer → pause/resume → complete/result → progress/reload; Test chỉ ACK, replay khác với retry, race và idle. | Restart, Completion và Progress đạt trên candidate `d501627`, gồm Chromium với SQL Server/HTTP thật. Hint/Reveal đạt local trên `236f0f3`. [Kiểm chứng](../delivery/verification.md#consolidated-learning--04122026) |
| E2E-07 Versioning | Publish v1 → Learner enroll/start → clone v2 → review/publish → catalogs chuyển active version → v1 enrollment tiếp tục học, IDs/history giữ nguyên. | #25/#42 draft; cần publication switch và upgrade fixture. |
| E2E-08 Emergency takedown | Emergency block → deny catalog/new enroll/start/resume/submit/complete/media → preserve history → resolution audit. | Text lesson đã kiểm SQL/HTTP/Chromium gồm race với Complete và giữ history. Media entitlement và resolution còn mở. [UC-24](../delivery/uc24-versioning.md#emergency-takedown) |
| E2E-09 Retention | Dictionary detail → save canonical sense → bank → due rating → schedule/log → replay/race → reload; scope, rights và internal evidence redaction. | #48/#33 SQL/browser từng phần; chờ #41 adapter và P-14. |
| E2E-10 Engagement | Complete → first XP → perfect → retake/clone không trùng → due SRS → goal/streak → leaderboard → đổi privacy; overlap/DST, reversal. | XP, goal, overlap, streak và rollback đạt SQL/HTTP/Chromium trong E2E-20 và UC-11. Leaderboard periods, ties, pagination và privacy đã kiểm SQL/HTTP/Chromium. Fraud exclusion và reversal còn mở. [E03](../delivery/uc15-leaderboard.md) [Bằng chứng](../delivery/uc14-study-day.md) |
| E2E-11 Moderation | Review/report → scoped queue → assign/investigate → resolve/dismiss → audit → retry/rollback; redact intake và scope trước counts. | #46/#23 chờ shared migration/runtime. |
| E2E-12 Analytics | Committed learning facts → scoped Teacher rates → suppress cohort → aggregate Admin → activate policy → old consumer giữ pin. | #35 có SQL oracle; UC-30 theo Issue #19. |
| E2E-13 Teacher-guided | Teacher active/public theo duyệt → khám phá → ghi danh → học bằng engine chung → Teacher đọc đúng enrollment progress → foreign Teacher denied → revoke/withdraw. | [ADR 0002](../architecture/decisions/0002-teacher-guided-learning.md). Cần quan hệ được lưu thật và policy đã duyệt. |

Mỗi suite dùng database riêng. Schema thay đổi cần fresh và populated upgrade độc lập, kiểm IDs, grants, versions, enrollment, request keys và history. Dùng fake clock cho deadline và context/request riêng cho race. CI theo đúng SHA cuối, giữ Release, xUnit, Architecture, EF drift, TypeScript, npm build, SQL và browser gates.

## Phase 2 E2E 14-25

Mỗi ID là gate trước khi đánh dấu feature tương ứng Complete. Các extension có điều kiện áp dụng khi feature được bật. Dùng SQL Server/Mailpit, HTTP/CSRF và Chromium nối API thật trên exact final SHA. Chi tiết URL/screen ở [route map](../design/route-map.md). Mốc evidence ở [verification](../delivery/verification.md#phase-2-verification).

| ID | Hành trình và điều kiện thành công | Kiểm tra âm và persistence | Trạng thái |
|---|---|---|---|
| E2E-14 | Guest landing → register → verify → onboarding → Home → first lesson. | Invalid/expired token, duplicate register, từ chối stale auth và quyền profile, refresh, demo tạo zero Enrollment/Session/XP. | Có suite UC-01/02/03 độc lập. Chuỗi actual API chưa chạy. |
| E2E-15 | Dashboard → module → collection/topic → detail → focused lesson → Back/refresh/resume. | Course/version mismatch 404, no duplicate start, restore selection/settings và cursor. | Các PR có lát cắt. Integrated router chưa có. |
| E2E-16 | Generate plan thật → open task → complete → update/reload, cùng study day. | Concurrent generate/replay, stale unavailable, DST/due changes, fake clock, no duplicate XP. | Chờ D04, ADR-0005 và committed facts. |
| E2E-17 | Chọn lộ trình → chương → học qua module → tiến độ → mở lại. | Shared lesson facts, exact chapter/item, unavailable resource và pinned history. | SQL Server/HTTP/Chromium kiểm luồng D03. HTTP kiểm giữ path history và từ chối launch sau takedown. [UC-X01](../delivery/ucx01-curriculum.md) |
| E2E-18 | Choose eligible interaction/difficulty → Start → snapshot → pause/resume. | Unsupported combo before mutation, query tamper không đổi rubric, version/settings pin, no duplicate replay. | Chờ D05, ADR-0006, engine. |
| E2E-19 | Open collection/group → learn → explicit Add → bank → due SRS. | Same sense from two lists, selected group membership, own/no-store, exact rating replay, empty state. | #48/#50/#33 đã kiểm bank/SRS ở stack. Collection chưa có. |
| E2E-20 | Grammar topic → read Instruction → required ACK → quiz → feedback → progress. | Complete từ chối thiếu ACK. Dùng chung renderer, scoring và committed Progress. | Đạt SQL Server/HTTP và Chromium 390/1280 px trên candidate. [D07](../delivery/e2e20-basic-grammar.md) |
| E2E-21 | Active Teacher relation → assign published lesson → Learner học qua shared renderer → scoped status. | Foreign/stale/closed relationship denied, before-assign cutoff, deadline với fake clock, revoke/hide cache, no duplicate facts. | Chờ D02 và TG-05. |
| E2E-22 | Teacher draft profile → Admin review → publish → discover → hide/suspend. | Update chỉ public sau duyệt, list/detail deny, no private fields, no stale cache. | Chờ T01/T08 và TG-01. |
| E2E-23 | Direct URL → refresh → Back/Forward → invalid parameter/unknown route → foreign resource. | No auth bypass, safe return, mutation chỉ explicit click, signed-in/missing grant/negative paths. | Route acceptance theo từng slice, chưa có router mới. |
| E2E-24 | Core workflows tại 390/768/1280/1440 px, keyboard, focus và error/loading/empty states. | Touch, text resize, permission dialogs, Space không chiếm input, chụp ảnh của EStudy ở viewport thật. | Chờ UI từng slice. Không có visual baseline mới trong PR tài liệu. |
| E2E-25 | Account switch, withdraw/revoke/suspend/reinstate/transfer và Anonymous leaderboard. | Request trước đổi actor không ghi lại stale data, không cross-account PII, anonymous rank không link ra profile. | Cần TG-03 và ledger/projection/revocation integration. |

### Teacher-guided security

| Gate | Verification tối thiểu |
|---|---|
| Discovery và profile | Duyệt version mới, hide/suspend/revoke chặn cả list, trực tiếp và cache. Kiểm no email/phone/account/application payload. |
| Enrollment, capacity và audit | Unauthorized offering denied, stale publication conflict, existing Enrollment dùng lại. Separate requests tranh ghế cuối, một active relation mỗi Enrollment. Rollback không mồ côi Enrollment/relationship/audit. |
| Safe scoped projection | Query đúng Teacher, active relation, offering, pinned version, start cutoff và window. Deny prior self-learning, session bắt đầu trước activation, Teacher khác và foreign learner. Scope trước count/filter/page. |
| Lifecycle | Withdraw, suspend/revoke và transfer chặn Teacher cũ, reinstate không tự regrant. Replay/restart không hồi sinh relation. Account switch xóa cache riêng. Self-learning tiếp tục nếu content policy cho phép. |
| Assignment | Nếu duyệt TG-05, lịch sử/cancel/late theo D02, dùng committed facts, giữ một XP và không để Teacher truy cập sau end. |

Các bộ test chạy có chứng cứ HTTP và browser khác loại. UI fixtures và Chromium mock kiểm rendering, browser nối API và SQL kiểm persistence, authority và actual integration. Kiểm reviewer/Teacher/admin coverage ở gates tương ứng trước public.
