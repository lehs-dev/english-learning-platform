# Tiến độ UC-01–30 trên main — 03/12/2026

Main đã đối chiếu là [`6830f277900c284c5d2427775622402dc45ba171`](https://github.com/lehs-dev/EStudyV3/commit/6830f277900c284c5d2427775622402dc45ba171). Dãy dưới đây ghi phạm vi runtime của main. [Inventory theo head](integration-ci-inventory.md) ghi PR Ready/Draft và kiểm thử trên từng head. [Use Cases](../business/use-cases.md), [quy tắc nghiệp vụ](../business/rules.md) và [chính sách đã duyệt](../architecture/database/policies-rollout.md) là tiêu chí target.

**6 hoàn thành · 12 một phần · 11 chưa triển khai · 1 hoãn.** ✅ là luồng chính được triển khai trong phạm vi ghi rõ. 🟡 là đã có nền tảng hoặc có lỗi hồi quy cần sửa. ⬜ là chưa có luồng chạy. ⏸ là hoãn theo quyết định sản phẩm. Các mốc phát hành public có tiêu chí riêng.

## Nhóm 1 — Identity, Governance & Admin · ChatGPT

| UC | Trạng thái và bằng chứng | Prompt |
|---|---|---|
| UC-01 Đăng ký | ✅ Learner, xác thực email, gửi lại link. [PR #5](https://github.com/lehs-dev/EStudyV3/pull/5) · [Ghi chú và test](uc01-registration.md) | — |
| UC-02 Đăng nhập | ✅ Email, Remember Me, logout, reset mật khẩu và vô hiệu phiên cũ. Teacher username/recovery và Admin MFA là luồng riêng. [PR #10](https://github.com/lehs-dev/EStudyV3/pull/10) · [Ghi chú và test](uc02-authentication.md) | — |
| UC-03 Profile | ✅ Onboarding và Settings cho CEFR, goal, accent, IANA timezone và privacy. Placement Test là extension đã ghi riêng. Leaderboard chưa có projection. [PR #16](https://github.com/lehs-dev/EStudyV3/pull/16) · [Ghi chú và test](uc03-learning-profile.md) | — |
| UC-28 Quản lý role/user | 🟡 Có quyền động đọc DB và kiểm tra tài khoản bị suspend. Role editor, cấp/thu hồi, thao tác suspend, last-super-admin và audit chưa có. [IdentityAccess](../../src/EStudy.Infrastructure/Identity/IdentityAccess.cs) · [API](../../src/EStudy.Api/Program.cs) | [01](chatgpt-pr-prompts.md#01--uc-28-roleuser-management-và-audit) |
| UC-29 Xử lý report | ⬜ Chờ hợp đồng chung và nguồn report từ UC-17. [UC-29](../business/use-cases.md#uc-29--xử-lý-report) | [05](chatgpt-pr-prompts.md#05--uc-29-admin-xử-lý-report) |
| UC-30 Cấu hình/thống kê | ⬜ Chưa có màn hình/API thống kê và versioned policy. [UC-30](../business/use-cases.md#uc-30--cấu-hìnhthống-kê) | [04](chatgpt-pr-prompts.md#04--uc-30-thống-kê-và-cấu-hình) |

**Admin MFA** ⬜ là gate public, có Draft [#22](https://github.com/lehs-dev/EStudyV3/pull/22). **Teacher Partnership** có domain draft [#21](https://github.com/lehs-dev/EStudyV3/pull/21); provisioning, activation và workspace vẫn chờ runtime. **Teacher-guided** có gap/ADR và backlog TG-01–04. [ADR 0002](../architecture/decisions/0002-teacher-guided-learning.md)

## Nhóm 2 — Soạn nội dung & Duyệt · Muse 2

| UC | Trạng thái và bằng chứng | Prompt |
|---|---|---|
| UC-18 Tạo course | ✅ Tạo course và draft trong Creator Studio hiện tại, gồm title, level, Summary/Objective và tối đa ba Topic. Teacher workspace và assignment thuộc hạng mục chuyển tiếp riêng. [PR #8](https://github.com/lehs-dev/EStudyV3/pull/8) · [Test](../../tests/EStudy.Application.UnitTests/CourseUseCaseTests.cs) | — |
| UC-19 Section/lesson | 🟡 Thêm/sửa/chuyển bài và API reorder đã merge. SQL smoke trả 500 khi đảo section lần thứ hai. [PR #13](https://github.com/lehs-dev/EStudyV3/pull/13) · [Smoke test](../../tests/m0_workflow.py) | [00](chatgpt-pr-prompts.md#00--khôi-phục-sql-ci-uc-19uc-20) |
| UC-20 Tạo exercise | 🟡 Có instruction/exercise block, MCQ, fill-blank, typing và migration. Probe .NET trên validator xác nhận MCQ/fill-blank ném `InvalidOperationException` với đáp án JSON `null`, mảng, số hoặc boolean. Fixture UC-03 còn tham chiếu cột `Lessons.Instruction` đã được migration UC-20 thay bằng block. [PR #18](https://github.com/lehs-dev/EStudyV3/pull/18) · [Validator](../../src/EStudy.Domain/Content/ContentBlock.cs) | [00](chatgpt-pr-prompts.md#00--khôi-phục-sql-ci-uc-19uc-20) |
| UC-21 Media | ⬜ Chưa có upload, quyền sử dụng, quarantine và attach. [BR-017](../business/rules.md#content) | [09](chatgpt-pr-prompts.md#09--uc-21-media-và-quyền-sử-dụng) |
| UC-22 Preview | 🟡 Studio có bản xem nhanh. Preview tương tác dùng chung renderer và evaluator của Learner còn thiếu. [Studio](../../client/src/app/App.tsx) | [12](chatgpt-pr-prompts.md#12--uc-07-chấm-bài-và-uc-22-preview-thật) |
| UC-23 Gửi xét duyệt | 🟡 UC này có trong đặc tả. Luồng M0 chuyển `InReview` và khóa sửa; cần review request theo từng vòng và kiểm tra tính hợp lệ nội dung trước submit. [Use case runtime](../../src/EStudy.Application/Content/CourseUseCases.cs) · [UC-23](../business/use-cases.md#uc-23--gửi-xét-duyệt) | [06](chatgpt-pr-prompts.md#06--uc-23uc-26-gửi-duyệt-và-hàng-chờ) |
| UC-24 Versioning | 🟡 Candidate đã kiểm clone, chuyển public version và giữ lịch sử Learner. Đã kiểm emergency takedown cho text lesson. Resolution, media access và quy trình đổi learning objective còn mở. [Contract và kiểm chứng](uc24-versioning.md) | [08](chatgpt-pr-prompts.md#08--uc-24-clone-và-phát-hành-version-mới) |
| UC-25 Analytics | ⬜ Chờ dữ liệu từ engine/progress, phạm vi Teacher và quy tắc ẩn cohort nhỏ. [BR-052](../business/rules.md#governance) | [10](chatgpt-pr-prompts.md#10--uc-25-teacher-analytics) |
| UC-26 Hàng chờ duyệt | 🟡 Admin có danh sách starter. Còn thiếu phân trang, xem chi tiết theo vòng duyệt và phạm vi được cấp nếu có assignment. [Query](../../src/EStudy.Infrastructure/Persistence/CourseStore.cs) | [06](chatgpt-pr-prompts.md#06--uc-23uc-26-gửi-duyệt-và-hàng-chờ) |
| UC-27 Duyệt/trả lại/publish | 🟡 Starter có đủ ba thao tác, grant riêng và chặn tác giả tự approve/return. Target đã duyệt independent publish, contributor provenance, review round/audit và emergency block. [M0 verification](verification.md) · [API](../../src/EStudy.Api/Program.cs) | [07](chatgpt-pr-prompts.md#07--uc-27-quyết-định-và-publish) |

## Nhóm 3 — Học tập, Ghi nhớ & Tương tác · Muse 1

| UC | Trạng thái và bằng chứng | Prompt |
|---|---|---|
| UC-04 Catalog | Topic filter, title/level, Published catalog, preview và phân trang; xem [UC-04 implementation & verification](uc04-catalog.md) · [Query](../../src/EStudy.Infrastructure/Persistence/CourseStore.cs) | [11](chatgpt-pr-prompts.md#11--uc-04-lọc-catalog-theo-topic) |
| UC-05 Enroll | ✅ Onboarding guard, unique enrollment theo version, concurrent retry trả enrollment hiện có, danh sách ghi danh của mình. [PR #9](https://github.com/lehs-dev/EStudyV3/pull/9) · [Test](../../tests/EStudy.Application.UnitTests/EnrollmentUseCaseTests.cs) | — |
| UC-06 Bắt đầu bài | 🟡 Có Study/Practice/Test, pin enrollment/lesson, request key và snapshot title/instruction. Còn thiếu snapshot đầy đủ và activity đầu từ engine. [PR #15](https://github.com/lehs-dev/EStudyV3/pull/15) · [Session use cases](../../src/EStudy.Application/Learning/SessionUseCases.cs) | [13](chatgpt-pr-prompts.md#13--uc-06-snapshot-activity-khi-bắt-đầu-bài) |
| UC-07 Trả lời | ⬜ Chưa có evaluate, submission và feedback của Learner. [UC-07](../business/use-cases.md#uc-07--trả-lời-câu-hỏi) | [12](chatgpt-pr-prompts.md#12--uc-07-chấm-bài-và-uc-22-preview-thật) · [14](chatgpt-pr-prompts.md#14--uc-07-submit-answer) |
| UC-08 Hoàn thành | ⬜ Chưa có complete, result và progress bền vững. [BR-022–029](../business/rules.md#learning) | [16](chatgpt-pr-prompts.md#16--uc-08uc-13-hoàn-thành-và-tiến-độ) |
| UC-09 Resume | 🟡 Đọc và dùng lại session đang mở. Còn thiếu pause/auto-pause, lưu và khôi phục cursor, submissions và settings. [Session](../../src/EStudy.Domain/Learning/Session.cs) | [15](chatgpt-pr-prompts.md#15--uc-09-pause-và-resume) |
| UC-10 Học từ vựng | ⬜ Chưa có entry/sense, kho cá nhân và luồng recall. [UC-10](../business/use-cases.md#uc-10--học-từ-vựng) | [17](chatgpt-pr-prompts.md#17--uc-10uc-12-từ-vựng-và-từ-điển) |
| UC-11 SRS | 🟡 Có hàm tính lịch và unit test. Chưa có hàng đợi đến hạn, review log, storage và UI. [ReviewSchedule](../../src/EStudy.Domain/Retention/ReviewSchedule.cs) · [Unit test](../../tests/EStudy.Domain.UnitTests/CourseTests.cs) | [18](chatgpt-pr-prompts.md#18--uc-11-srs-đến-hạn) |
| UC-12 Tra từ điển | ⬜ Chưa có search entry/sense, audio và lưu về kho. [UC-12](../business/use-cases.md#uc-12--tra-từ-điển) | [17](chatgpt-pr-prompts.md#17--uc-10uc-12-từ-vựng-và-từ-điển) |
| UC-13 Tiến độ | ⬜ Chưa có projection tiến độ, score và activity để Learner tra cứu. [UC-13](../business/use-cases.md#uc-13--xem-tiến-độ) | [16](chatgpt-pr-prompts.md#16--uc-08uc-13-hoàn-thành-và-tiến-độ) |
| UC-14 Đặt mục tiêu | ✅ Settings và Home dùng mục tiêu ngày được ghim. Active time, +15 XP và timezone đã kiểm qua API thật. Daily Plan ở UC-X02. [Triển khai và kiểm chứng](uc14-study-day.md) | [19 cho M5](chatgpt-pr-prompts.md#19--uc-15-và-theo-dõi-mục-tiêu) |
| UC-15 XP/streak/check-in | 🟡 XP ledger và streak từ lesson/SRS facts đã kiểm qua SQL và Chromium. Leaderboard read đã kiểm privacy và ties. Check-in, section bonus, reversal và fraud exclusion còn mở. [XP](uc15-xp-ledger.md) · [Study day](uc14-study-day.md) · [Leaderboard](uc15-leaderboard.md) | [19](chatgpt-pr-prompts.md#19--uc-15-và-theo-dõi-mục-tiêu) |
| UC-16 AI | ⏸ Chỉ thiết kế tương lai theo quyết định đã duyệt. [Chính sách AI](../architecture/database/policies-rollout.md#54-ai--deferred-architecture-only-approved) | [M6](chatgpt-pr-prompts.md#m6--grammar-ipa-video-leaderboard-và-uc-16) |
| UC-17 Review/report | ⬜ Chưa có rating upsert và report intake. [BR-048–052](../business/rules.md#governance) | [20](chatgpt-pr-prompts.md#20--uc-17-learner-review-và-report) |

Grammar, IPA, video và leaderboard là phạm vi mở rộng. Leaderboard chờ XP ledger thực; IPA, Dictionary và video cần licence/rights theo asset. [Chính sách rollout](../architecture/database/policies-rollout.md) · [Prompt M6](chatgpt-pr-prompts.md#m6--grammar-ipa-video-leaderboard-và-uc-16)

## Kiểm chứng

[GitHub Actions trên đúng main `6830f277`](https://github.com/lehs-dev/EStudyV3/actions/runs/47055976306) xanh cho backend/frontend. Mốc trước [`0b7313b`](https://github.com/lehs-dev/EStudyV3/actions/runs/47002205362) ghi 147 xUnit. #26 xác minh riêng reorder và validation ở head feature, kể cả SQL upgrade. [CI và blocker từng PR](integration-ci-inventory.md)

[Run SQL/Mailpit trước khi merge UC-20](https://github.com/lehs-dev/EStudyV3/actions/runs/46999586376/job/143888223539) đã qua upgrade fixture có dữ liệu UC-06, UC-03/UC-06 standalone, UC-02 và UC-01. Full smoke dừng tại lần thứ hai `POST …/sections/reorder` (HTTP 500). Xem [nhật ký xác minh](verification.md) cho kết quả sau khi pull.

## Phase 2 đối chiếu feature branches

| UC | Evidence / gate | Trạng thái tích hợp |
|---|---|---|
| 04, 19, 20 | #43 catalog, #26 reorder/validation, #53 SQL staging guard. Wave 0 giữ cả HTTP Studio và Catalog. | Đã verified trên candidate. Feature owner nhận baseline và chạy lại head, main vẫn partial. |
| 06–09, 13, 22 | Learning candidate đã tích hợp #45/#39/#27/#51/#36/#40/#32. Có required ACK, atomic Complete, result và Progress nối API. | UC-06/07/09/22 cùng đạt CI trên `d501627`, gồm completion/Progress 390 px. Hint/Reveal qua SQL/HTTP/Chromium trên `236f0f3`. Threshold overrides và emergency guard còn mở. [Evidence](verification.md#consolidated-learning--04122026) |
| 23, 26 | Candidate nhận #31 kiểm tra nội dung, mở `ReviewRequest` và ghi submission audit cùng transaction. #44 thêm hàng chờ phân trang và chi tiết chỉ đọc theo version với `LegacyVersion`. [UC-23](uc23-review-rounds.md) · [UC-26](uc26-admin-queue.md) | Candidate đạt fresh/upgrade SQL, HTTP và Chromium. Queue và detail đọc đúng round/revision, chỉ dùng legacy khi có evidence và chưa có round. |
| 24, 27 | Candidate tích hợp clone từ #25 với revision và lineage đã kiểm. Independent decision/publish dùng provenance hiện hữu. [UC-24](uc24-versioning.md) | Clone, publication switch và audit qua SQL/HTTP và Chromium. Contributor của editor được giao, linked identities và emergency block còn mở. |
| 10–12, UC-X04 | #48/#50 bank rights delta, #33 SRS, #41 Dictionary. Candidate bổ sung collection và group. | UC-10/11/12 và E2E-19 đã qua SQL, HTTP và Chromium. Group, Bank và Dictionary dùng một canonical Add. Audio còn phụ thuộc media. [UC-X04](ucx04-vocabulary-collections.md) |
| 14–15, 25, 29–30 | #38/#37 engagement, #35 aggregate contract, #23 moderation, #19 policy. | Cần tích hợp và kiểm chứng. |
| 28 | Inventory #20 đọc role theo quyền hiện hành và phân trang. | Candidate đạt HTTP và Chromium 390/1280 px. Role mutations, suspend/reinstate, MFA và audit là các phần phụ thuộc. [UC-28](uc28-role-inventory.md) |
| UC-X01–03, 05–10 | Cross-module/Guided/UX extensions theo [Use Cases](../business/use-cases.md#extension-use-cases-phase-2). | Proposed/Missing/Deferred theo [Feature parity](../product/feature-parity.csv). |

[CI theo từng head](integration-ci-inventory.md#phase-2-github-snapshot) · [Phase 2 verification](verification.md#phase-2-verification)
