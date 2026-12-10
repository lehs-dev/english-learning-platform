# Dependency, migration và xung đột tích hợp

Snapshot ngày 03/12/2026, main [6830f277900c284c5d2427775622402dc45ba171](https://github.com/lehs-dev/EStudyV3/commit/6830f277900c284c5d2427775622402dc45ba171). Đối chiếu 26 PR mở theo `git diff main...head` và dùng `git merge-base`, `git log --left-right --cherry-mark`, `git merge-tree --write-tree` cho các cặp trọng yếu. Cả 26 PR khai báo base `main` trên GitHub. Bảng dependency phân biệt quan hệ commit, dependency nghiệp vụ và điều kiện nghiệm thu. Chi tiết CI thuộc báo cáo CI theo head.

## Dependency matrix

| Wave | Nguồn | Dependency và phần cần nghiệm thu |
|---|---|---|
| 0 | [#26](https://github.com/lehs-dev/EStudyV3/pull/26) UC-19/20 | Sửa reorder SQL/EF tracker, exercise validation, UC-03 fixture và regression. Review đầu tiên. #31 và #44 cùng rẽ từ main trước fix. |
| 0 | [#43](https://github.com/lehs-dev/EStudyV3/pull/43) UC-04 | Chạy lại catalog preview và SQL sau #26. Giữ Topic filter qua chuyển đổi active publication của #42. |
| 0 | [#34](https://github.com/lehs-dev/EStudyV3/pull/34) UC-16 | Reconcile AI hoãn M0–M7 vào tài liệu authoritative. Giữ evaluator deterministic và scope CI hiện hành. |
| 1 | [#20](https://github.com/lehs-dev/EStudyV3/pull/20) UC-28 | Danh mục đọc là nền cho mutation/audit và shared lock bảo vệ last Super Admin. Đối chiếu grants với A01/A02 trước khi #22/#21/#31/#44/#42 dùng permission đang hiệu lực. |
| 1 | [#22](https://github.com/lehs-dev/EStudyV3/pull/22) MFA | Dùng current grants, recent MFA proof và revocation cùng Identity/Super Admin. Giữ sửa fixture UC-03 của #26 và gate stale proof sau revoke/regrant. |
| 1 | [#21](https://github.com/lehs-dev/EStudyV3/pull/21) Teacher Partnership | Cần permission Admin theo #20, MFA theo #22 khi áp dụng, provisioning/activation/notification atomic, scope Teacher độc lập. Tiền đề account kind cho Teacher-guided. |
| 2 | [#45](https://github.com/lehs-dev/EStudyV3/pull/45) UC-06 | Chủ migration SessionActivities. Giữ final race tests, snapshot lấy từ enrolled version và giữ legacy text sessions khi upgrade. |
| 2 | [#39](https://github.com/lehs-dev/EStudyV3/pull/39) UC-09 | Phối hợp #45 và #27 trên Session/Revision/clock. Chủ pause/resume UI, shared idle guard và tests deadline. |
| 2 | [#27](https://github.com/lehs-dev/EStudyV3/pull/27) UC-07 | Stack một phần #45/#39 và evaluator chung #32. Giữ phần delta AnswerSubmissions, một đường chấm v1, no-retry Test, ai nhận feedback khi nào và concurrency/replay. |
| 2 | [#36](https://github.com/lehs-dev/EStudyV3/pull/36) UC-08 | Scoring phụ thuộc snapshot, attempt, reveal/ack và shared guard. Cần atomic result/progress/completion fact và trường hợp không có exercise tính điểm. |
| 2 | [#40](https://github.com/lehs-dev/EStudyV3/pull/40) UC-13 | Consume persisted completion/progress từ #36 và pinned version từ #45. Chứng minh empty trước onboarding, ever passed, best score và history. |
| 2 | [#32](https://github.com/lehs-dev/EStudyV3/pull/32) UC-22 | Dùng chung evaluator/encoder/renderer với #27/#45, giữ preview scope, no writes, approve file/DTO collision có parity test. |
| 3 | [#31](https://github.com/lehs-dev/EStudyV3/pull/31) UC-23 | Sau fix #26, dùng current grants từ #20. Chủ ReviewRequests + audit và provenance legacy. #44/#42 đọc/ghi cùng round hiện hành. |
| 3 | [#44](https://github.com/lehs-dev/EStudyV3/pull/44) UC-26 | Rerun với #26. Nối queue/detail vào workflow #31 và current permission scope từ #20 trước count/filter/page. |
| 3 | [#42](https://github.com/lehs-dev/EStudyV3/pull/42) UC-27 | Nối #31 rounds, #20 publisher grant và P-07/P-08 cho active publication, supersession, emergency block. |
| 3 | [#25](https://github.com/lehs-dev/EStudyV3/pull/25) UC-24 | Clone dùng logical identity P-08 và independent publication #42. Giữ IDs lịch sử, đợi invariant một active publication trước expose API. |
| 4 | [#48](https://github.com/lehs-dev/EStudyV3/pull/48) UC-10 | Chủ one bank, canonical sense, shared read/save và VocabularyBank migration. Rights ingest/media qua P-14/#24. |
| 4 | [#33](https://github.com/lehs-dev/EStudyV3/pull/33) UC-11 | Stack toàn bộ #48. Review phần ReviewLogs/SRS và dùng due-successful fact cho #38. |
| 4 | [#41](https://github.com/lehs-dev/EStudyV3/pull/41) UC-12 | Dùng một bank/read port #48. Cần quyền nguồn theo P-14 và #24 khi có audio. Mock browser là bằng chứng contract. |
| 5 | [#38](https://github.com/lehs-dev/EStudyV3/pull/38) UC-15 | XP/Daily goal lấy facts đã commit từ #36/#33, interval guard từ #39, logical section/lesson #25, versioned policy issue #19. |
| 5 | [#37](https://github.com/lehs-dev/EStudyV3/pull/37) Leaderboard | Consume XP ledger #38 và privacy mode theo E03/G02. Kiểm time window Asia/Ho_Chi_Minh và reversal/tie. |
| 6 | Teacher-guided học với gia sư | Cần account kind #21, publication #42 và engine #45/#39/#27/#36. Learning relationship khác Teacher Partnership. Teacher progress dùng relationship scope và committed progress, phối hợp #35. |
| 7 | [#46](https://github.com/lehs-dev/EStudyV3/pull/46) UC-17 | Owner shared report model/migration, phối hợp [issue #29](https://github.com/lehs-dev/EStudyV3/issues/29) và #23. Review logical course cần Active/Completed enrollment; report course đang hiển thị không cần enroll. |
| 7 | [#23](https://github.com/lehs-dev/EStudyV3/pull/23) UC-29 | Dùng shared report model #46, dynamic scope #20, evidence/audit atomic và action P-07 nếu liên quan takedown. |
| 7 | [#35](https://github.com/lehs-dev/EStudyV3/pull/35) UC-25 | Facts #36/#40, active Teacher từ #21 và owner/assignment scope; áp dụng cohort/time/filter policy F03. ADR 0002 governs tutoring progress cá nhân. |
| 7 | [Issue #19](https://github.com/lehs-dev/EStudyV3/issues/19) UC-30 | Reconcile G01/G02 vào mask/suppress, policy version effective time và audit; dùng runtime grants #20 và facts đã commit. |
| 7 | [#24](https://github.com/lehs-dev/EStudyV3/pull/24) UC-21 | P-14 và D02 trước storage/scanner thật. Review quarantine theo #42, read entitlement theo #45, phối hợp #41/#47. |
| 7 | [#47](https://github.com/lehs-dev/EStudyV3/pull/47) Video | Media #24 và pinned snapshot #45/#25. Giữ fallback, caption/transcript và QA trước mở; phụ thuộc ưu tiên M6. |

## Stack và delta quan sát được

| Cặp | Ancestor chung | Cách reconcile |
|---|---|---|
| [#45](https://github.com/lehs-dev/EStudyV3/pull/45) / [#27](https://github.com/lehs-dev/EStudyV3/pull/27) | [19f5cd30e279cf70ba8917ebbcf48cefb63b03ef](https://github.com/lehs-dev/EStudyV3/commit/19f5cd30e279cf70ba8917ebbcf48cefb63b03ef) | Giữ duy nhất migration `20261203072735_AddSessionActivitySnapshots`. #27 đã đưa logic same-key race vào `57308aa`. Đem final #45 `5de73cf` và `d725bc7` vào review/regression, giữ tests SQL upgrade và concurrent start. |
| [#39](https://github.com/lehs-dev/EStudyV3/pull/39) / [#27](https://github.com/lehs-dev/EStudyV3/pull/27) | [e93ca946a93fec017858e8740a7b146da046b029](https://github.com/lehs-dev/EStudyV3/commit/e93ca946a93fec017858e8740a7b146da046b029) | `SessionIdleGuard.cs` hai head có cùng blob `51506d54`. Bao gồm UI và HTTP/SQL/Chromium từ final #39, giữ answer flow #27. Một domain lifecycle/Revision, tránh cập nhật LastActivityAt khi read/replay. |
| [#32](https://github.com/lehs-dev/EStudyV3/pull/32) / [#27](https://github.com/lehs-dev/EStudyV3/pull/27) | [3d944d39603904826c436442d1e65bbf023420f8](https://github.com/lehs-dev/EStudyV3/commit/3d944d39603904826c436442d1e65bbf023420f8) | `ExerciseEvaluator.cs` hai head cùng blob `160bad95`. Renderer đã diverge. Hợp nhất ACK nullable ở #27 với DraftPreview #32, nối `ActivityViewEncoder` cho snapshot mà giữ wire compatibility/legacy. |
| [#48](https://github.com/lehs-dev/EStudyV3/pull/48) / [#33](https://github.com/lehs-dev/EStudyV3/pull/33) | [3229aa6d6d0c7719c9d69e1773ad8609c2db9409](https://github.com/lehs-dev/EStudyV3/commit/3229aa6d6d0c7719c9d69e1773ad8609c2db9409), chính head #48 | Review delta `3229aa6..3f6160a` gồm năm commit. Giữ một VocabularyBank migration, một ReviewLogs migration; nếu SHA đổi vì merge/rebase, dùng range-diff và so sánh migration bytes trước áp delta. |
| [#48](https://github.com/lehs-dev/EStudyV3/pull/48) / [#41](https://github.com/lehs-dev/EStudyV3/pull/41) | main `6830f277` | Đã đồng bộ canonical ID, Unicode/lowercase/collapse ASCII spaces và save route với issue #28/#30. #41 đăng ký `UnavailableDictionaryCatalogue`. Chỉ nối adapter SQL sau quyền nguồn P-14, giữ evidence nội bộ. |
| [#26](https://github.com/lehs-dev/EStudyV3/pull/26) / [#31](https://github.com/lehs-dev/EStudyV3/pull/31) / [#44](https://github.com/lehs-dev/EStudyV3/pull/44) | main `6830f277` cho cả ba cặp | #26 sửa foundation nhưng chưa nằm trong #31/#44. Rerun SQL/content Studio trên candidate và lưu exact SHA. |
| [#31](https://github.com/lehs-dev/EStudyV3/pull/31) / [#44](https://github.com/lehs-dev/EStudyV3/pull/44) / [#42](https://github.com/lehs-dev/EStudyV3/pull/42) / [#25](https://github.com/lehs-dev/EStudyV3/pull/25) | main `6830f277` cho các cặp liền kề | Review, queue, publication và clone là dependency nghiệp vụ. Đưa final approval gắn đúng round và source revision, test old enrollments và concurrent publication. |

**Chênh lệch đã xác nhận ở #27**. Bản [b81d0cfa](https://github.com/lehs-dev/EStudyV3/commit/b81d0cfaec4262ef38c914ac7bffa53c7900a9c5) tăng AttemptNumber cho một key mới dù Session đang ở Test và exercise đã final. B01 yêu cầu từ chối lần làm mới sau final, vẫn replay cùng key/payload. Mapping invalid pinned exercise hiện trả 409; kiểm HTTP 400 theo B02 cho invalid schema. `SessionActivityDto` parse JSON riêng trong khi Preview `ActivityViewEncoder` đã có fail-closed branch. Kiểm bảo toàn nullable ACK, correct/score/feedback sau Complete và cả DTO thiếu/malformed/unknown schema. Không đánh dấu release gate bằng số lượng attempt test cũ. [Session.cs](https://github.com/lehs-dev/EStudyV3/blob/b81d0cfaec4262ef38c914ac7bffa53c7900a9c5/src/EStudy.Domain/Learning/Session.cs#L215), [SessionUseCases.cs](https://github.com/lehs-dev/EStudyV3/blob/b81d0cfaec4262ef38c914ac7bffa53c7900a9c5/src/EStudy.Application/Learning/SessionUseCases.cs#L273), [ActivityViewEncoder.cs](https://github.com/lehs-dev/EStudyV3/blob/3448902f0fe1d0353f33b66da65c6cfd8cbcdefa/src/EStudy.Application/Content/ActivityViewEncoder.cs)

## Migration ordering

Baseline có tám migration, từ `20261202185543_InitialCreate` đến `20261202235644_LearningProfile`. Năm migration bổ sung khác nhau đã thấy trên các PR. Khi giữ các ID hiện tại, bảng dưới đây theo thứ tự EF. Đặt thứ tự merge theo dependency nghiệp vụ ở trên và xác minh đường upgrade thực tế sau mỗi đợt.

| ID EF | Owner | Phạm vi và điều kiện |
|---|---|---|
| `20261203072625_AddReviewRounds` | #31 | EFs tạo ReviewRequests, LegacyReviewEvidence, ReviewSubmissionAudits với FK từ CourseVersions/Identity. SQL copy evidence M0 thực có. Giữ legacy và provenance; #44/#42 consume cùng round, không dựng submit timestamp. |
| `20261203072735_AddSessionActivitySnapshots` | #45, có cùng bytes migration trong #27 | Ba cột nullable ở Sessions, SessionActivities FK Restrict, unique position/exercise; không backfill. Legacy nullable tiếp tục đọc từ text đã lưu. Chứng minh fresh/upgrade và cùng key/mode race. |
| `20261203073135_VocabularyBank` | #48, thừa kế nguyên vẹn trong #33 | `retention` schema, canonical sense, một bank và SQL UQ/FK/check. Chứng minh bank Add idempotent và giữ stage/due. |
| `20261203073805_ReviewLogs` | #33 | FK bank ID, unique item/request key; phụ thuộc VocabularyBank. Chứng minh rollback của log và schedule trong một transaction, giữ Rev/P-05 version. |
| `20261203073836_AddAnswerSubmissions` | #27 | FK `(SessionId, BlockId)` vào SessionActivities và FK Sessions, unique request key và exercise/attempt. Phụ thuộc #45. Chứng minh release từ populated baseline giữ cursor/revision/request keys và history. |

- Coordinator chốt base được phép triển khai và đối chiếu `__EFMigrationsHistory` ở các môi trường được phép đọc. Giữ nguyên mọi migration đã merge hoặc đã áp trên DB cần hỗ trợ. Một migration ID chỉ ánh xạ một nội dung.
- Tích hợp mapping theo từng dependency rồi dùng local manifest `dotnet-ef` 10.0.14 để sinh migration/snapshot từ base. Chỉ tái sinh migration PR khi xác nhận chưa merge và chưa áp ở môi trường cần giữ, đồng thời lưu source SHA và review lại SQL. Nếu ID đã áp, giữ bytes, dùng migration mới cho delta và kiểm cả hai đường nâng cấp.
- Snapshot ở #27 chứa learning schema, #33 chứa retention schema, #31 chứa review schema. Ghép mapping và dùng EF CLI xác lập snapshot chung. Review script SQL idempotent, failed transaction, integrity, constraints, locks và FK order trước khi xét release; không sửa snapshot/designer thủ công.
- Hai cổng môi trường SQL Server riêng: migrate sạch từ zero và migrate populated từ baseline đã hỗ trợ. Upgrade fixture chứa ID và version, grants, enrollment, sessions/requests, review evidence và vocabulary/reviews nếu có trong baseline dùng để thử. Kiểm số hàng, FK và quyền, replay qua HTTP, concurrency khác context, rollback và Chromium trên candidate. `Down` của các migration mới xóa các bảng dữ liệu tương ứng, cần rehearsal backup/restore trước release. Mọi bằng chứng gắn final head, dùng SQL Server thật.

## Các xung đột quan trọng

`git merge-tree` chỉ xác nhận xung đột văn bản ở cặp SHA đã đọc. Hợp được bằng Git vẫn cần nghiệm thu hành vi. Ký hiệu # theo PR cùng repo ở bảng dependency.

| Head pairs | Git báo conflict |
|---|---|
| #26 + #31 | `docs/README.md` |
| #26 + #44 | Ghép văn bản được; cần SQL regression trên cùng head |
| #45 + #27 | `api.ts`, `api-contract.md`, `SessionUseCases.cs`, `Session.cs`, `SessionTests.cs` |
| #39 + #27 | `App.tsx`, `api.ts`, `api-contract.md`, `SessionUseCaseTests.cs` |
| #27 + #32 | `App.tsx`, `ActivityRenderer.tsx` |
| #48 + #33 | Fast-forward theo ancestry |
| #48 hoặc #33 + #41 | `App.tsx`, `Program.cs`, `DependencyInjection.cs` |
| #31 + #44 | Ghép văn bản được; queue vẫn cần chuyển sang round model |
| #31 + #42 | `CourseVersion.cs` |
| #42 + #25 | `docs/requirements/functional.md`; publication contract vẫn cần hợp nhất |
| #20 + #21 hoặc #22 | Ghép văn bản được; cần recheck auth grants, MFA và transaction |

Các nhóm cùng chạm source cần phân công một người reconcile. `App.tsx` giữ navigation và response cùng account, `api.ts` giữ cookie/CSRF và mode-specific DTO, `Program.cs`/DI giữ route, grant và adapter thật, `CourseStore/CourseVersion` giữ reorder, provenance và publication, `SessionUseCases/SessionStore/Session` giữ revision và history, `StudyDbContext`/snapshot giữ thứ tự EF, CI giữ existing checks. Nhóm `docs/business` và `docs/delivery` cập nhật từ canonical policy, traceability và evidence mới.

### Danh sách file cùng được sửa

26 PR tạo diff với 190 đường dẫn phân biệt; 51 đường dẫn xuất hiện từ hai PR. Đếm bao gồm phần kế thừa trên stack. Cột PR là tín hiệu phối hợp; bảng `merge-tree` trên phản ánh conflict đã thử.

| File | PR chạm |
|---|---|
| `client/src/app/App.tsx` | #20, #27, #32, #33, #39, #41, #42, #43, #44, #45, #48 |
| `src/EStudy.Api/Program.cs` | #20, #27, #32, #33, #39, #41, #43, #44, #48 |
| `docs/architecture/api-contract.md` | #20, #27, #39, #42, #43, #44, #45 |
| `docs/requirements/functional.md` | #25, #26, #33, #42, #43, #45, #48 |
| `src/EStudy.Infrastructure/Persistence/CourseStore.cs` | #26, #27, #31, #39, #42, #43, #45 |
| `src/EStudy.Infrastructure/DependencyInjection.cs` | #20, #32, #33, #41, #44, #48 |
| `docs/README.md` | #26, #31, #33, #39, #48 |
| `docs/business/use-cases.md` | #27, #32, #34, #43, #45 |
| `docs/delivery/uc-status.md` | #20, #33, #43, #44, #48 |
| `src/EStudy.Infrastructure/Persistence/Migrations/StudyDbContextModelSnapshot.cs` | #27, #31, #33, #45, #48 |
| `src/EStudy.Infrastructure/Persistence/StudyDbContext.cs` | #27, #31, #33, #45, #48 |
| `.github/workflows/ci.yml` | #20, #26, #42, #43 |
| `client/src/shared/api.ts` | #27, #39, #42, #45 |
| `docs/delivery/verification.md` | #26, #33, #45, #48 |
| `src/EStudy.Domain/Content/CourseVersion.cs` | #25, #26, #31, #42 |
| `tests/EStudy.Application.UnitTests/SessionUseCaseTests.cs` | #27, #31, #39, #45 |
| `src/EStudy.Application/Content/CourseUseCases.cs` | #31, #42, #43 |
| `src/EStudy.Application/Learning/SessionUseCases.cs` | #27, #39, #45 |
| `src/EStudy.Domain/Learning/Session.cs` | #27, #39, #45 |
| `src/EStudy.Infrastructure/Persistence/SessionStore.cs` | #27, #39, #45 |
| `tests/EStudy.Application.UnitTests/CourseUseCaseTests.cs` | #31, #42, #43 |
| `tests/EStudy.Domain.UnitTests/CourseTests.cs` | #26, #31, #42 |
| `tests/EStudy.Domain.UnitTests/SessionTests.cs` | #27, #39, #45 |
| `.github/workflows/retention.yml` | #33, #48 |
| `client/src/app/VocabularyPage.tsx` | #33, #48 |
| `client/src/shared/ActivityRenderer.tsx` | #27, #32 |
| `docs/delivery/uc06-activity-snapshot.md` | #27, #45 |
| `docs/delivery/uc07-submit.md` | #27, #32 |
| `docs/delivery/uc09-pause-resume.md` | #27, #39 |
| `docs/delivery/uc10-vocabulary.md` | #33, #48 |
| `src/EStudy.Application/Learning/SessionActivityDto.cs` | #27, #45 |
| `src/EStudy.Application/Learning/SessionIdleGuard.cs` | #27, #39 |
| `src/EStudy.Application/Retention/VocabularyUseCases.cs` | #33, #48 |
| `src/EStudy.Domain/Content/ContentBlock.cs` | #26, #31 |
| `src/EStudy.Domain/Content/ExerciseEvaluator.cs` | #27, #32 |
| `src/EStudy.Domain/Learning/SessionActivity.cs` | #27, #45 |
| `src/EStudy.Domain/Retention/LearnerVocabulary.cs` | #33, #48 |
| `src/EStudy.Domain/Retention/VocabularyEntry.cs` | #33, #48 |
| `src/EStudy.Infrastructure/Persistence/Migrations/20261203072735_AddSessionActivitySnapshots.Designer.cs` | #27, #45 |
| `src/EStudy.Infrastructure/Persistence/Migrations/20261203072735_AddSessionActivitySnapshots.cs` | #27, #45 |
| `src/EStudy.Infrastructure/Persistence/Migrations/20261203073135_VocabularyBank.Designer.cs` | #33, #48 |
| `src/EStudy.Infrastructure/Persistence/Migrations/20261203073135_VocabularyBank.cs` | #33, #48 |
| `src/EStudy.Infrastructure/Persistence/VocabularyMapping.cs` | #33, #48 |
| `src/EStudy.Infrastructure/Persistence/VocabularyStore.cs` | #33, #48 |
| `tests/EStudy.Application.UnitTests/VocabularyUseCaseTests.cs` | #33, #48 |
| `tests/EStudy.Domain.UnitTests/ExerciseEvaluatorTests.cs` | #27, #32 |
| `tests/EStudy.Domain.UnitTests/SessionPauseTests.cs` | #27, #39 |
| `tests/EStudy.Domain.UnitTests/VocabularyTests.cs` | #33, #48 |
| `tests/uc03_profile.py` | #22, #26 |
| `tests/uc10_upgrade.py` | #33, #48 |
| `tests/uc10_vocabulary.py` | #33, #48 |

## Phase 2 dependency delta

So ancestry trên refs đã tải cho từng PR. Cột left/right là số commit reachable riêng trong `rev-list --left-right --count A...B`. Kết quả textual merge không thay cho policy/runtime/CI.

| Cạnh | Kết quả hiện tại | Handoff |
|---|---|---|
| #26 → #43, #31, #44 | #26 không là ancestor của các head gốc, lần lượt 15/3, 15/4, 15/2. #43 conflict CI, #31 conflict link docs, #44 merge tree sạch. | #53 bổ sung guard trên #26. Candidate Wave 0 giữ SQL Studio và Catalog. Candidate review-chain ghép #31/#44 với #53. Feature owners đồng bộ sau #26 và rerun trên exact new heads. |
| #31 → #44 → #42 → #25 | #31/#44 ghép được, queue vẫn LegacyVersion. #31/#42 conflict CourseVersion, #44/#42 conflict App.tsx, #42/#25 conflict functional.md. | #31 sở hữu ReviewRequest và migration, #44 tiêu thụ đúng round, #42 chính sách approve/publish và audit, #25 clone. C03 independent publisher và one active publication còn là blocker. |
| #48 → #50/#33, #41 | #48…#50 = 0/1, #48…#33 = 0/8, #50…#33 = 1/8. Merge-tree #50+#33 sạch, trial Phase 1 đã verify. | Nhận #50 vào #48, restack #33 chỉ delta ReviewLogs và reuse Add. #41 preserve bounded search, map canonical IDs và source rights. |
| #45/#39 → #27 → #51, #32 | #45…#27 = 2/14, #39…#27 = 5/15, #27…#51 = 0/1, #32…#27 = 4/11. #51 merge #45/#39/#32 có conflicts. | Bring missing final behavior/tests through ancestry review. Shared Session lifecycle, encoder/renderer/evaluator, ACK, Test final and exact replay. Re-run HTTP/Chromium on unified head, before #36/#40. |
| #52 ↔ #34 | Text conflict trên bảy file docs về sources AI, no runtime change. | Giữ canonical #52, tham chiếu #34 và giải quyết cùng owner. Nếu chọn #34 trước, rebase #52 và giữ future-only qualifiers. |
| Governance, engagement và mở rộng | #20 inventory, #22 policy/mock, #21 Domain-only. #38/#37 chưa có runtime ledger/leaderboard. #46/#23/#35/#24/#47 và #19 có dependency trên public/security/rights và facts. | Giữ mỗi owner và gate ở [integration plan](integration-plan.md). Review theo vertical slice, tránh schema cạnh tranh. |

## Phase 2 migration ordering

1. Chốt schema đã áp dụng ở main và isolated DB fixture. #26/#53/#43 không có migration mới. UC03 upgrade giữ old Account/Grant, Lesson/Enrollment/Session/RequestKey, legacy Instruction backfill sang ContentBlocks.
2. #31 sở hữu `20261203072625_AddReviewRounds`. #44 đọc duy nhất ReviewRequests, #42 bind decision to exact round/revision, #25 preserve course/version/logical origins. Recovery chỉ từ evidence có thật. Shared snapshot chọn từ model hợp nhất sau CI, không sửa migration từng áp dụng.
3. #45 sở hữu một `20261203072735_AddSessionActivitySnapshots`, phần trùng #27 reconcile by ancestry and bytes. #39 lifecycle + #27/#51 attempts, rồi completion/progress #36/#40. Định nghĩa ACK/Reveal/scoring before generating subsequent migration, không thêm schema InteractionMode khi chưa chốt owner.
4. #48 `20261203073135_VocabularyBank`, #50 projection/rights delta trước #33 `20261203073805_ReviewLogs`. Chứng minh isolated populated upgrade đã có prior bank, preservation, one date/log và rollback atomic.
5. Rà song song non-conflicting governance #20/#22/#21 với single permissions/audit owner, chưa generate new TG/curriculum/daily plan/assessment/schema trong docs. Run actual SQL fresh/populated, kiểm FK/UQ, concurrency, error rollback và old request replay. Giữ facts provenance, backup/roll-forward kế hoạch trước public theo policy.

[Current migration list và owners](#migration-ordering) · [ERD impacts](../architecture/database/erd.md#9-phase-2-domain-và-schema-impact)
