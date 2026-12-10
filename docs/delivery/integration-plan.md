> **Historical V3 reference — superseded where conflicting (2026-12-07).** The active owner-approved academic demo policy is [DEMO-FIRST](../integration/DEMO-FIRST.md), with [integration plan](../integration/INTEGRATION-PLAN.md) and [demo checklist](../integration/DEMO-CHECKLIST.md). Earlier production gates, scope exclusions, PR sequencing and evidence apply only as historical context, not current blockers. Original content follows.

# Kế hoạch tích hợp EStudy V3

Baseline ngày 03/12/2026 là main `6830f277900c284c5d2427775622402dc45ba171`. Trạng thái PR và required evidence được cập nhật trong [issue điều phối #49](https://github.com/lehs-dev/EStudyV3/issues/49). Dùng [inventory PR/CI](integration-ci-inventory.md) để lấy source SHA, nhánh và run trước khi bắt đầu. Các run trên từng feature head chứng minh đúng phạm vi job được chạy.

## Nguồn chuẩn

| Nội dung | Nguồn |
|---|---|
| Hai hình thức học, reference và UX matrix | [Vision](../product/vision.md), [phân tích reference](../product/reference-analysis.md), [ma trận UX](../design/ux-ui.md) |
| A01–H01, BR/AUTH, trạng thái và workflow | [Rollout policy](../architecture/database/policies-rollout.md), [rules](../business/rules.md), [authorization](../business/authorization.md), [workflows](../business/workflows.md) |
| Teacher-guided discovery, enroll, scope và lifecycle | [ADR 0002 và TG-01–04](../architecture/decisions/0002-teacher-guided-learning.md) |
| Dependency, migration, branch ancestry và 51 file giao nhau | [Báo cáo dependency](integration-dependencies.md) |
| Runtime UC, gates, CI và bằng chứng bàn giao | [UC status](uc-status.md), [ma trận E2E](../testing/acceptance-test-plan.md#ma-trận-liên-tính-năng), [verification](verification.md) |
| Phân công tiếp theo và rủi ro | [Prompts](chatgpt-pr-prompts.md#tiếp-tục-từ-integration-snapshot-03122026), [risk register](integration-risks.md) |

## Thứ tự review và điều kiện merge

| Wave | Đề nghị review | Gate tiếp theo |
|---|---|---|
| 0 — Baseline | #26 trước. Sau đó review #43 với CI hợp nhất. Review #34 cùng phần chính sách AI để giải quyết nội dung Markdown trùng. | #26 xanh trên head riêng, #26 + #43 xanh trên Wave 0. Kiểm tra legacy position trước release. Rerun #31 và #44 trên baseline đã sửa. |
| 1 — Governance | #20 role inventory → mutation và audit → #22 MFA và #21 Teacher Partnership. | Current grants và lock trên tất cả security mutations, audit rollback, last Super Admin, stale MFA proof, account activation/isolation. Giữ production guard. |
| 2 — Learning | #45 snapshot → #39 lifecycle → delta #27 answers → #36 completion → #40 progress, reconcile #32 preview song song khi evaluator/renderer ổn định. | B01–B04, immutable snapshots, Test final/replay, idle, required instruction, error projection, committed facts và E2E-06. Dùng migration activities một lần. |
| 3 — Content | #31 review round → #44 queue/detail → #42 independent publish → #25 version clone. | Approval và contributor provenance đúng round/revision, một active version, old learning tiếp tục khi supersession, emergency block, history giữ nguyên. |
| 4 — Retention | #48 bank → delta #33 SRS → #41 dictionary. | Loại internal rights evidence khỏi learner DTO, giữ state khi replay, dùng một bank, verify quyền từng nguồn trước ingest. |
| 5 — Engagement | #38 XP/day/streak → #37 leaderboard. | Chỉ dùng completion/SRS/interval facts đã commit, exact grant/reversal và privacy effect; check DST, overlap và replay. |
| 6 — Teacher-guided | Review ADR 0002 → TG-01 → TG-02 → TG-03, TG-04 theo scope. | Duyệt public profile và dữ liệu chia sẻ. Verify quan hệ thật, learning engine chung, denial out of scope và revoke/withdraw ở E2E-13. |
| 7 — Mở rộng | #46 intake → #23 moderation, #35 cohort analytics, Issue #19 UC-30, #24 media và M6 grammar/IPA/video theo quyền. | Typed report/scope/audit, immutable versioned threshold, sealed cohorts, media scan/rights và privacy. |
| 8 — M7 | Kiểm chứng release candidate. | Release, unit/architecture, EF drift, SQL fresh/populated và HTTP/Chromium E2E. Kiểm tra accessibility, hiệu năng, privacy, backup/restore và vận hành. |

Chủ dự án duyệt và merge từng bước. Dùng nhánh candidate để kiểm tra giao điểm và lưu bằng chứng. Khi đưa delta vào feature branch, xác nhận source SHA trong inventory, so ancestry và `range-diff`, đối chiếu từng file chung và giữ mọi kiểm tra hiện hành.

## Quy tắc cắt candidate và migration

1. Chọn base sạch và resolve full SHA từ GitHub. Ghi source SHA vào commit/PR. Giữ nhánh của owner cho tới khi owner review và nhận delta.
2. Thống nhất contract và owner trước khi sửa shared aggregate, permission catalogue, audit, publication, API, client hoặc CI. Merge logic theo trách nhiệm từng bounded context.
3. Giữ migration đã dùng và sinh migration/snapshot cho model kết hợp bằng EF CLI khi cần. So idempotent SQL trước áp dụng. Chạy fresh và populated upgrade riêng, đối chiếu dữ liệu hiện có và fail closed khi provenance mơ hồ. Mọi thao tác DB trong đợt này dùng fixture cô lập.
4. Rerun final head ở SQL Server thật và Chromium. Run queued/in progress giữ trạng thái pending. Ghi rõ browser mock, browser dùng API thật, scope của fixture và blocker còn lại trong GitHub.
5. Review theo vertical slice có runtime, scope, persistence, transaction, API/UI, error handling, traceability và regression. Chỉ deploy sau public security gate, dữ liệu hợp pháp và vận hành.

## Khuyến nghị merge Phase 2

| Trình tự | Quyết định review và cổng |
|---|---|
| #26 và #53 | Đề nghị #26 nhận delta [#53](https://github.com/lehs-dev/EStudyV3/pull/53) trước merge main. Code review xác nhận root CAS lock trước staging, cùng SQL transaction, EF OriginalValue đồng bộ, restore cả vị trí không đổi, sort source/target trước Move. Exact new head #53 đã xanh với 159 xUnit, SQL fresh/populated, UC-01/02/03, Studio và HTTP. Owner kiểm required branch checks và chạy lại trên final #26 head sau khi nhận. Recovery legacy cần inventory được phép, mapping có provenance và không đụng published history ngoài quy trình. |
| #43 | Nhận baseline đã sửa và delta CI Wave 0, giữ code/filter contracts và đầy đủ Studio + Catalog tests. Xác minh guest/unonboarded parity, Published-only preview và no learning writes. Recommendation có điều kiện trên head riêng, sau #26. |
| #31 và #44 | Candidate chung chứng minh SQL/HTTP và Chromium Admin hiện có. Ưu tiên #31 round schema/submit, rồi queue #44 consume version+round+revision, scope trước page và giữ legacy fallback có provenance. Hai PR gốc vẫn cần sync/rerun. |
| #42 và #25 | Giữ Draft. Independent publish và historical contributors/linked identity C03, one active publication, audited takedown và cross-version history phải đạt trên candidate chain. UI và aggregate conflicts đã ghi. |
| #48/#50/#33/#41 | Duyệt #50 vào #48, giữ model bank duy nhất, rồi restack delta #33, xác minh #41 shared Add và D11. Chưa retarget stacked PR thẳng main. |
| #45/#39/#27/#51/#32/#36/#40 | Nghĩa Session/evaluator/renderer chung và giữ missing final commits theo dependency. Đề nghị hợp nhất #51 delta khi đã reconcile ACK, exact replay trước idle guard, no pre-Complete Test projection và atomic completion. Không merge riêng các hunk snapshot trùng. |
| #52 và #34 | #52 ghi quyết định T01–T08 và D01–D16. P-12 chứa policy AI hoãn M0–M7 và các cross-reference từ phạm vi #34. Xử lý #34 sau khi #52 đã land. |
| #20/#22/#21 | Giữ production guard. Ưu tiên last-Super-Admin/active grants/audit, MFA/proof và separate Teacher ID. TG-01–05 theo gate Identity, publication và committed facts trong ADR-0002/0007. |

[Exact evidence](verification.md#phase-2-verification) · [Roadmap slices](backlog.md#roadmap-phase-2) · [Handoff prompts](chatgpt-pr-prompts.md#phase-2-follow-up)
