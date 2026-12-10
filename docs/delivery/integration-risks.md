> **Historical V3 reference — superseded where conflicting (2026-12-07).** The active owner-approved academic demo policy is [DEMO-FIRST](../integration/DEMO-FIRST.md), with [integration plan](../integration/INTEGRATION-PLAN.md) and [demo checklist](../integration/DEMO-CHECKLIST.md). Earlier production gates, scope exclusions, PR sequencing and evidence apply only as historical context, not current blockers. Original content follows.

# Rủi ro tích hợp và phát hành

P0 là security, data integrity hoặc release blocker. P1 chặn chức năng chính/tích hợp. P2 là dependency sau hoặc enhancement. P3 là mục tùy chọn. Owner ghi theo nhánh hoặc chức năng. Bằng chứng chính xác theo SHA nằm trong [CI inventory](integration-ci-inventory.md) và [dependency matrix](integration-dependencies.md).

| Mức · rủi ro | Owner và PR | Bằng chứng · trạng thái | Gate và dependency |
|---|---|---|---|
| P0 · Reorder legacy corruption | Studio #26 | Main từng persist offset. Fix đã xanh trên head #26; legacy inventory mở. | Tái đọc SQL sau swap/back/no-op/move/rollback, detector read-only và phục hồi dữ liệu có provenance trước release. E2E-05. |
| P1 · Exercise schema sai | Studio #26, Engine #27 | #26 sửa malformed authoring; pinned schema/status vẫn cần kiểm. | 400 và không lưu khi schema sai, unknown version fail closed, hợp lệ nhưng sai lưu 0. E2E-06. |
| P0 · Answer leakage | Engine #45/#27, Preview #32 | Snapshot/ACK projection bất đồng; mở. | Assert allowlist wire ở read/start/submit, Test trước Complete và Studio preview scope. E2E-06. |
| P0 · Stale authorization | Governance #20/#22 | Main đọc current grants; mutation/stamp/epoch còn thiếu. | Next request revoke, suspend/reinstate và regrant giữa phiên. E2E-02/03. |
| P0 · Self-escalation | Governance #20 | Role inventory slice. | Test sửa role của chính mình, indirect delegation, scope và concurrent mutation. E2E-02. |
| P0 · Last Super Admin race | Governance #20/#22 | Lock và recovery runtime còn thiếu. | Hai SQL connections tranh revoke/suspend, còn Super Admin hợp lệ, audit rollback. E2E-02. |
| P0 · MFA bypass | Identity #22 | Draft có proof gate; integrated grant/regrant còn mở. | One-time recovery/TOTP, expiry, rate limit, stale proof và controlled recovery. E2E-03. |
| P0 · Teacher/Learner cross-account | Identity #21 | Domain draft; provision/activation chưa qua API. | AccountId/cookie độc lập, linked self-review, không cấp grant lên Learner gốc. E2E-04. |
| P0 · Audit rollback | Governance #20/#21/#31/#42/#23, Issue #19 | Transaction nhiều module chưa chứng minh. | Fault injection với audit và security/domain mutation trong cùng transaction. |
| P0 · Migration trùng hoặc drift | Integration #45/#27/#48/#33/#31 | Ancestry trùng đã xác định; final combined model mở. | Một migration mỗi owner, EF CLI, fresh/upgrade và model drift theo SHA. |
| P1 · Shared file conflict | Integration cùng các owner | 51 file giao nhau. CI Wave 0 đã reconcile. | Đọc từng hunk, giữ contract chung, chạy toàn bộ regression đã tác động. |
| P0 · Review provenance | Content #31/#42 | Current drafts tách owner và round. | Contributor cũ/linked identity bị từ chối; legacy ambiguity vào remediation. E2E-05. |
| P0 · Publication uniqueness và version history | Content #42/#25 | Clone và publication chưa phối hợp trên main. | Concurrent publish, đúng một active, giữ physical/logical IDs và old facts. E2E-07. |
| P0 · Emergency access sau takedown | Content #42, Engine #27/#36, Media #24 | Cần explicit block xuyên module. | Chặn live access/mutations và asset bytes, giữ history, audit resolution. E2E-08. |
| P1 · Session race hoặc replay sai | Engine #45/#39/#27/#36 | #27 stack một phần, Test new-key/idle cần gate. | Same/different-key và concurrent start/submit/complete; keep TTL, result và request key. E2E-06. |
| P1 · Score precision | Engine #36/#40, Issue #19 | Pinned policy và decimal chưa chứng minh end-to-end. | Zero max, exact 80% boundary rồi presentation rounding, nullable pass/score. E2E-06/12. |
| P1 · Active-time overlap | Engine #39, Engagement #38 | Chưa có merged interval facts. | Fake clock 120s, exclude poll/replay, union overlaps khi multi-device. E2E-10. |
| P1 · XP farming | Engagement #38, Content #25, Retention #33 | Ledger chưa tích hợp. | Unique source và logical IDs; reveal, retake, clone, early/Again, reversals. E2E-10. |
| P1 · DST/timezone | Engagement #38/#37 | Study day và ranking có timezone khác nhau theo policy. | Boundary 23h/25h, goal/timezone ngày sau, tuần thứ Hai và reversal đúng kỳ. E2E-10. |
| P0 · Media/dictionary rights | #24/#41/#48/#47, Issue #30 | Rights fixture và pending provider. DTO #48 cần lọc internal evidence. | Phê duyệt license riêng cho nghĩa/IPA/ví dụ/audio, public attribution và fallback. |
| P1 · Storage orphan | Media #24 | Private provider/compensation ADR mở. | Retry, rollback, reconcile orphan và protect referenced assets. |
| P0 · Quarantine sau publish | Media #24, Content #42 | Contract approved, chưa có runtime. | Scan failure không Ready, block bytes, giữ snapshot metadata và fallback. E2E-08. |
| P0 · Report scope | #46/#23, Issue #29 | Chưa có shared persistence. | Scope trước count/filter/page, typed 404, current assignee grants, terminal/replay. E2E-11. |
| P0 · PII exposure | Identity, Governance, #35/#46/#23/#48 | Quyền đọc và allowlist theo nhiều luồng còn mở. | Scope + no-store, kiểm raw payload audit, DTO và deletion workflow. |
| P0 · Cohort differencing | Analytics #35, Issue #19 | SQL oracle riêng. | Hai denominator ≥5 distinct Learners, sealed monthly release, cấm arbitrary slicing. E2E-12. |
| P0 · Teacher-guided privacy | TG-01–04 | ADR đề xuất, runtime chờ owner. | Check current learning relationship và scope trước projection, foreign/withdrawn denial. E2E-13. |
| P1 · UI stale response | Client #27/#39/#40/#41, TG-03 | Identity có regression; shared App/API tiếp tục thay đổi. | Delay request A, đổi account sang B, response A không hiện lại. |
| P2 · Navigation chưa có runtime | Product/client | UX matrix mô tả các gap. | Chỉ hiện navigation khi vertical slice có backend contract, loading/empty/error/retry. |
| P1 · Accessibility | Client/M7 | Browser feature tests theo phạm vi. | Keyboard, focus restore, contrast, reduced motion, 320/768/1280px, media caption/alt. |
| P0 · Deployment/recovery/privacy | Operations/M7 | Chưa có nghiệm thu release. | Public guard, backup/restore rehearse, export/delete, retention/legal hold, backup expiry và market/age decision. |
| P3 · M6 video mở rộng | Media #47 | Contract/UI test, chưa ưu tiên runtime. | Quyết định ưu tiên và rights/scanner/scoped delivery sau #24. |

## Phase 2 delta

| Mức / vấn đề | Evidence hiện tại và trạng thái | Owner, gate |
|---|---|---|
| P0 | Legacy positions có thể làm staging SQL int overflow ở head #26. Guard/test trong #53 đạt SQL trên head riêng. Inventory dữ liệu thật chưa chạy. | Studio #26 nhận patch, rerun final head, review read-only detection và approved recovery. |
| P0 | #44 vẫn LegacyVersion sau ghép #31 và #42 giữ đường self-publish M0. Round/provenance/authority C03 còn mở. | #31/#44/#42/#25, current-round detail, no historical fabrication, one active publication, independent publication, takedown E2E-05/07/08. |
| P0 | Teacher scope/revocation T01–T08, last admin, MFA/recovery, Team Identity integration, AI deferred. | #20/#22/#21 và D01/D15. Publish chỉ khi E2E-02/03/04/13/22/25 và security checklist trong acceptance đạt. |
| P1 | #27 chứa partial #45/#39, merged renderer with #32 không full, #51 green riêng. ACK/idle/result embargo và atomic completion chưa cùng head. | Learning owners E2E-06, migrate one activity schema, keep race/update and exact replay. |
| P1 | Home/router state-only, no Curriculum/Daily Plan projection, required policy D03–D05. | Product/UX và engine owners. E2E-14–20/23–25 từng scope. |
| P1 | Branch protection API trả 403, required statuses chưa xác minh. | Repo owner kiểm protection trước merge. Exact checked runs giữ trong CI evidence. |
| P2 | License quyền nguồn, capacity/retention provider/storage và assessment chưa duyệt, screencast không có trong bộ tệp đã nhận. | D08–D11/D14/D16 và product owner. Quyền nguồn là gate trước ingest/public, video chỉ bổ sung evidence tương tác. |
| P3 | Boards, native app, social, personal media, payment/booking/chat outside current production scope. | Scope register D12/D13 và quyết định riêng nếu mở. |
