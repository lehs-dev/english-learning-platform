> **Historical V3 reference — superseded where conflicting (2026-12-07).** The active owner-approved academic demo policy is [DEMO-FIRST](../integration/DEMO-FIRST.md), with [integration plan](../integration/INTEGRATION-PLAN.md) and [demo checklist](../integration/DEMO-CHECKLIST.md). Earlier production gates, scope exclusions, PR sequencing and evidence apply only as historical context, not current blockers. Original content follows.

# Final roadmap reconciliation — working evidence review

94 rows of [feature-parity.csv](../product/feature-parity.csv) reviewed against main fb2a778 and approved D01–D16. This is an interim conservative disposition, not a new master plan or final acceptance. "Implemented and verified" identifies the corresponding runtime slice with prior acceptance, not pixel parity or independent rerun of each row. Partial = runtime or UX evidence incomplete. Missing core / approved extension stays open; distinguish P0/P1 core from P2/P3 extension using source priority and policy; no automatic deferral. Approved deferred/out of scope includes explicit existing scope dispositions; where original decision awaits approval, do not enable unapproved provider or claim implemented. Public-release blockers stay separate.

Evidence: [main Verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47471128958), [checkpoint and earlier exact acceptance](execution-checkpoint.md), [policy D01–D16](../architecture/database/policies-rollout.md#owner-decisions-d01d16). Combined E2E-01–25, actor navigation/UX and fresh/populated local runbook rehearsal remain required before #49 closure. Product reference is design reference only; no scraped assets.

| ID | Feature | Priority | Disposition | Remaining evidence |
|---|---|---|---|---|
| G-01.1 | Landing và giới thiệu module | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| G-01.2 | Demo câu tương tác | P1 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| G-01.3 | FAQ, CTA, footer | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| G-01.4 | Link tải app và dialog mời cài | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| G-02.1 | Identity email và recovery | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| G-02.2 | OAuth và anti-bot UI tham chiếu | P3 | Approved deferred / out of scope | OAuth/provider linking not approved for current core; email flow verified. |
| G-03.1 | Catalog và discovery khoá | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| G-03.2 | Chi tiết và preview công khai | P1 | Partial | Catalog preview exists; exact CTA/guest accessibility combined QA pending. |
| G-03.3 | Teacher discovery, profile, offering | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-01.1 | Wizard và trình độ | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-01.2 | Mục tiêu, accent, thời lượng | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-01.3 | Quyền riêng tư trong onboarding | P2 | Partial | Scope/consent verified; legal/privacy copy and policy release review remain. |
| L-02.1 | Authenticated shell và sidebar | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-02.2 | Tour đầu tiên | P3 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-02.3 | Module cards / Hôm nay học gì | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-02.4 | Học tiếp và tóm tắt due | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-02.5 | Calendar check-in | P2 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-02.6 | Lộ trình, leaderboard, feed tóm tắt | P2 | Partial | Curriculum/leaderboard verified; feed deferred D12. |
| L-03.1 | Catalog gõ câu | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-03.2 | Lộ trình gõ câu theo CEFR | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-03.3 | Chủ đề / nhóm gõ câu | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-03.4 | Chi tiết bài và setup | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-03.5 | Focused learning và pause/resume | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-03.6 | InteractionMode và Difficulty | P2 | Missing core / approved extension | D05 versioned interaction/difficulty extension not verified. |
| L-03.7 | Phản hồi, hint, reveal, kết quả | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-04.1 | Vocabulary catalogue và tabs | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-04.2 | Collection detail và nhóm lồng | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-04.3 | Flashcard và luyện từ vựng | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-04.4 | Personal bank và ôn đến hạn | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-04.5 | Personal collections và lớp | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-05.1 | Grammar catalogue | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-05.2 | Topic grammar và practice state | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| L-05.3 | Guided grammar và ACK | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-05.4 | Tài liệu Grammar liên quan | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-05.5 | Mastery nhiều bậc và ôn lỗi | P2 | Missing core / approved extension | D07 basic grammar approved; multi-tier mastery extension beyond basic. |
| L-06.1 | Dictionary search và deep link | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-06.2 | Chi tiết lexical và liên kết | P2 | Partial | Canonical lookup verified; external lexical/audio source rights gate remains. |
| L-06.3 | Lưu sense từ Từ điển | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-07.1 | IPA catalogue, accents và nhóm âm | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-07.2 | Âm, nhóm âm cuối và cặp tối thiểu | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-07.3 | Luyện nghe, challenge và phrase | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-07.4 | Record/playback cục bộ | P3 | Missing core / approved extension | D09 local transient record/playback approved direction; mic cleanup/fallback acceptance absent. |
| L-07.5 | Speech grading | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-08.1 | Reading/Luyện dịch catalogue và chủ đề | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-08.2 | Dịch câu ngẫu nhiên hoặc theo bài | P2 | Missing core / approved extension | D10 deterministic authored variants/free unscored practice; no AI grading. |
| L-08.3 | Nguồn bài song ngữ và tìm kiếm | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-08.4 | Bài song ngữ và từ trong bài | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-08.5 | Bài cá nhân, dán link/text, AI | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-09.1 | Video catalogue, tiếp tục và kênh | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-09.2 | Video playback và subtitles | P2 | Partial | Media scaffold: runtime wired, fresh/upgrade/actual HTTP/Chromium not verified yet. |
| L-09.3 | Video interaction và nested tab | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-09.4 | Personal videos và giới hạn | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-09.5 | Video ngẫu nhiên | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-10.1 | Curriculum overview và chọn chương | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-10.2 | Chapter detail đa module | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-10.3 | Level-up assessment | P2 | Missing core / approved extension | D08 roadmap accepted; blueprint, retake timing and selection need acceptance review, not deferred. |
| L-10.4 | Placement assessment | P2 | Missing core / approved extension | D08 roadmap accepted; no fabricated Placement score or automatic level change. |
| L-10.5 | Luyện thi alias | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-11.1 | Daily Plan tasks và deep links | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-11.2 | Daily Goal và study timezone | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-11.3 | XP, streak, reversal | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-12.1 | Progress cá nhân, history và statistics | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-12.2 | Leaderboard periods, tie, anonymity | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-12.3 | Friends tìm, mời, block | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-12.4 | Public Learner profile | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-12.5 | Activity feed | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-13.1 | Hồ sơ, trình độ và sở thích UI | P1 | Implemented and verified | Prior slice gate; combined product QA pending. |
| L-13.2 | Account, privacy và data requests | P0 | Public-release blocker | Separate operational/privacy/legal acceptance. |
| L-14.1 | Dock tiện ích và quick lookup | P2 | Missing core / approved extension | Verify specific original acceptance on integrated head; keep open. |
| L-14.2 | Report content error và vi phạm | P2 | Partial | Typed moderation verified; specific content-error/suggestion intake parity needs check. |
| L-14.3 | Ý tưởng board, filters và submit | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-14.4 | Ý tưởng quick view/detail/vote/comments | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-14.5 | Tin nhắn và hỏi Teacher | P3 | Approved deferred / out of scope | Preserve approved scope limit; not a runtime claim. |
| L-15.1 | Legal index/footer | P0 | Public-release blocker | Separate operational/privacy/legal acceptance. |
| L-15.2 | Terms và Privacy VI/EN | P0 | Public-release blocker | Separate operational/privacy/legal acceptance. |
| T-01 | Teacher Partnership và activation | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| T-02 | Teacher dashboard | P1 | Partial | Verify specific original acceptance on integrated head; keep open. |
| T-03 | Public Teacher Profile | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| T-04 | Course Studio và versioning | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| T-05 | Offering và directed enrollment | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| T-06 | Roster và scoped Learner progress | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| T-07 | Assignment theo relationship | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| T-08 | Course analytics tổng hợp | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| T-09 | Teacher account/security/settings | P0 | Partial | Independent account/MFA-related recovery scope; support/break-glass unresolved. |
| A-01 | Admin Dashboard | P1 | Partial | Admin workflows available; dashboard consolidated UX not accepted. |
| A-02 | User management và session invalidation | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-03 | Dynamic RBAC | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-04 | Admin MFA | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-05 | Teacher application queue | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-06 | Public profile moderation | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-07 | Content governance | P0 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-08 | Moderation và disputes | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-09 | Read-only analytics và policy | P2 | Implemented and verified | Prior slice gate; combined product QA pending. |
| A-10 | Audit, ops và privacy | P0 | Public-release blocker | Separate operational/privacy/legal acceptance. |

## E2E-01–25 evidence disposition

The baseline acceptance plan is [here](../testing/acceptance-test-plan.md). Prior exact-main slice evidence below is not an independent combined walkthrough. Keep the QA gaps open; do not run tests against the operator's populated DB.

| Case | Main evidence or gap |
|---|---|
| E2E-01 Identity | UC01/02/03 live SQL/HTTP and UI slices in Verify; combined register/reset/onboarding walkthrough pending. |
| E2E-02 Governance | governance/governed-runtime Verify, current grants and rollback. |
| E2E-03 Admin MFA | mfa and governed-runtime Verify; support recovery when all factors lost remains gated. |
| E2E-04 Partnership | teacher-partnership and teacher-guidance Verify; independent Teacher activation. |
| E2E-05 Content | studio, UC22, UC23, UC26 and actual Teacher Studio; combined media authoring gate separate. |
| E2E-06 Learning | UC06/07/09, fresh SQL, real browser, scoring history. |
| E2E-07 Versioning | UC24/UC27 SQL publication switch and current approval audit. Media clone acceptance pending. |
| E2E-08 Takedown | text entitlement verified; media takedown/byte deny test added, pending exact gate. |
| E2E-09 Retention | retention workflow, canonical sense/rights redaction; external source P14 remains open. |
| E2E-10 Engagement | retention, governed-runtime and committed XP/leaderboard/goal tests; final integrated UI walkthrough pending. |
| E2E-11 Moderation | teacher-guidance moderation acceptance; private suggestion/content-error exact parity still review. |
| E2E-12 Analytics | UC25/30/P01 actual Teacher/Admin/SQL/HTTP/Chromium on main; no retrospective policy mutation. |
| E2E-13 Teacher-guided | teacher-guidance actual consent, scope, progress, transfers, revocation. |
| E2E-14 Guest to lesson | Partial; landing local demo and uninterrupted four-actor walkthrough need QA. |
| E2E-15 Module routing | Partial; per-slice real routes, combined Back/refresh/navigation still pending. |
| E2E-16 Daily Plan | implemented, prior acceptance of actual committed facts; combined UI walkthrough pending. |
| E2E-17 Curriculum | verified in [UC-X01](ucx01-curriculum.md); pinned curriculum/lesson facts. |
| E2E-18 Interaction/difficulty | D05 approved direction, non-default capability/variant implementation and acceptance not established. |
| E2E-19 Vocabulary collections | prior candidate collection and shared save/SRS tests, retention; combined QA pending. |
| E2E-20 Basic Grammar | verified in [D07](e2e20-basic-grammar.md); mastery extension separate. |
| E2E-21 Assignments | teacher-guidance actual scoped assignment/revoke/committed status. |
| E2E-22 Teacher profile | teacher-profiles and teacher-guidance actual approval/public/discovery. |
| E2E-23 Routes | partial per-slice deep link/negative authorization; combined route matrix pending. |
| E2E-24 UX | partial real 390/1280px and renderer tests; 768/1440, keyboard/focus/loading/empty/error and reference review not signed off. |
| E2E-25 Account isolation | governed-runtime, teacher-guidance and retention/leaderboard tests; combined switch/stale request walkthrough pending. |

Evidence links: [main Verify 17/17](https://github.com/lehs-dev/EStudyV3/actions/runs/47471128958), [main publication review acceptance](https://github.com/lehs-dev/EStudyV3/actions/runs/47471129016/job/145519679154), [media scaffold suite](https://github.com/lehs-dev/EStudyV3/actions/runs/47473340893). A green Verify workflow alone is not the E2E-24 UX sign-off or #49 handover.
