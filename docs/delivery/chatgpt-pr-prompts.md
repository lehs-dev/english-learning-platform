> **Historical V3 reference — superseded where conflicting (2026-12-07).** The active owner-approved academic demo policy is [DEMO-FIRST](../integration/DEMO-FIRST.md), with [integration plan](../integration/INTEGRATION-PLAN.md) and [demo checklist](../integration/DEMO-CHECKLIST.md). Earlier production gates, scope exclusions, PR sequencing and evidence apply only as historical context, not current blockers. Original content follows.

# Prompt triển khai EStudy V3 qua GitHub

Mỗi lượt dán **prompt chung + một prompt công việc** vào ChatGPT đã kết nối `lehs-dev/EStudyV3`. Sau khi toàn bộ CI của PR xanh, chuyển URL PR, head SHA và run URL để review. Phân công theo [bảng UC](uc-status.md) · Nhóm 1 ChatGPT, Nhóm 2 Muse 2, Nhóm 3 Muse 1.

Với PR đang mở, dùng [prompt tiếp tục từ snapshot](#tiếp-tục-từ-integration-snapshot-03122026) cùng nguồn BR/AUTH và [rollout policy đã duyệt](../architecture/database/policies-rollout.md). Các prompt 00–20 giữ ngữ cảnh triển khai ban đầu. Khi có mục yêu cầu chốt đã được phê duyệt, áp dụng hợp đồng mới trong BR/AUTH và rollout.

## Prompt chung

> Làm công việc bên dưới trong `lehs-dev/EStudyV3`. Dùng GitHub đọc `main` mới nhất và PR đang mở trước khi tạo nhánh. Ghi base SHA, đọc `AGENTS.md` gần nhất, skill liên quan, `docs/business/use-cases.md`, `docs/business/rules.md`, `docs/business/authorization.md`, US/FR, ADR, API contract, mã và test hiện có. Trước khi sửa, ghi acceptance theo UC/BR/AUTH, actor và quyền trên resource, invariant, transaction owner, rủi ro race và migration. Thiết kế database M0–M7 có cả quyết định đã duyệt và đề xuất. Nếu policy ảnh hưởng bảo mật, quyền hoặc dữ liệu còn mở, đưa câu hỏi cụ thể cho chủ dự án và tiếp tục phần độc lập đã rõ.
>
> Mỗi PR triển khai là một lát cắt có hành vi trong `src/`, kiểm thử thực chất trong `tests/`, contract/truy vết/bằng chứng trong `docs/` và UI trong `client/` nếu người dùng cần thao tác. Dùng .NET 10 / C# 14, EF Core SQL Server, xUnit/VSTest, React/TS/Vite, API cookie cùng origin + CSRF. Giữ domain invariants trong aggregate, Application điều phối quyền và commit, Infrastructure thực hiện IO. Giữ hợp đồng caller và dữ liệu đã có. Với protected API, kiểm tra grant hiện tại và resource scope ở server. Viết bảng test ánh xạ đến AC, gồm luồng đúng, đầu vào sai, quyền/vượt scope, replay/concurrency và rollback ở nơi có rủi ro.
>
> Dùng GitHub Actions làm môi trường chạy. Giữ các job `.github/workflows/ci.yml` chạy trên PR: `dotnet restore EStudy.slnx`, `dotnet build EStudy.slnx -c Release --no-restore`, `dotnet test EStudy.slnx -c Release --no-build`, `dotnet tool restore`, `dotnet ef migrations has-pending-model-changes --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build`, và `npm ci` + `npm run build` ở `client/`. Chạy formatter phạm vi file C# đã sửa và ghi hiện trạng kiểm tra toàn solution nếu baseline còn diagnostics. Giữ assertion có ý nghĩa và điều tra mọi check thất bại.
>
> Với ghi dữ liệu, auth, schema hoặc concurrency, thêm ca chạy trên SQL Server thật vào CI. Dùng container và database cô lập theo từng ca, chỉ dùng dữ liệu tổng hợp, readiness có timeout, transactions/context tách biệt cho race và đồng hồ kiểm soát được cho rule thời gian. Chạy fresh và upgrade populated fixture khi đổi schema. Dùng Mailpit cho luồng email, Chromium cho hành vi UI quan trọng, và E2E API thật cho luồng mà mock không thể chứng minh. Dùng EF CLI trên runner được phép để sinh migration/designer/snapshot, xem SQL idempotent và kiểm tra model drift. Giữ migration đã merge và tránh kết nối DB dùng chung hoặc production.
>
> Mở draft PR về `main` để chạy CI, tiêu đề và nội dung tiếng Việt, commit message Conventional Commits bằng tiếng Anh. Theo dõi workflow, đọc job log, sửa nguyên nhân và chạy lại trên head mới; sync với `main` nếu có thay đổi giao nhau, rồi kiểm lại. Report rõ check nào pass, test count, head SHA, URL Actions, DB fresh/upgrade, phạm vi browser và phần đang chờ quyết định. Nếu GitHub integration thiếu quyền xem log hoặc job chưa chạy được, ghi rõ và giữ draft. Khi tất cả required check và regression job liên quan xanh trên đúng head SHA, chuyển Ready for review, gửi URL PR và bằng chứng. Dừng ở review, không tự merge hoặc deploy.

## Thứ tự mở PR

1. **00 trước.** Một PR khôi phục SQL smoke/upgrade đang đỏ và đưa các ca đó vào CI lâu dài. Giữ test độc lập để lỗi seed/migration không che lỗi nghiệp vụ.
2. **Sau 00**, chạy song song các nhánh ít giao nhau. Nhóm 1 mở 01/02 sau quyết định quyền và MFA. Nhóm 2 mở `06 → 07 → 08`, chuẩn bị 09 độc lập. Nhóm 3 mở 11, rồi phối hợp Nhóm 2 theo `12 → 13 → 14 → 15 → 16`. Làm `17 → 18` song song với engine khi nguồn từ vựng đã duyệt.
3. **Phụ thuộc dữ liệu và chính sách.** Chốt hợp đồng report ở 20 cùng Nhóm 1 rồi `20 → 05`. Làm 10 sau 16 và phạm vi Teacher đã duyệt. Làm 19 sau 15/16/18 và quyết định logical identity ở 08. Prompt 03 chạy theo quyết định Teacher và khả năng cấp quyền từ 01; 04 đọc thống kê khi nguồn dữ liệu tương ứng đã có. Với các nhánh đổi EF, tuần tự hóa việc merge và sinh lại migration chưa merge trên base mới khi cần.

## 00 — Khôi phục SQL CI UC-19/UC-20

> Sửa hồi quy đã merge trong một PR để cơ sở SQL trở lại xanh. Đọc `CourseStore.CommitReorderAsync`, aggregate reorder/move, `ContentBlock` validator, migration `20261202232314_AddContentBlocksAndExercises` và `tests/m0_workflow.py`, `tests/uc03_profile.py`, `tests/uc03_upgrade.py`. Reproduce hai lần đảo section và xem exception thực. So sánh position DB trong context mới, kể cả các hàng không đổi bị câu SQL offset tác động. Sửa persistence để giữ thứ tự liên tục 1..n theo đúng phạm vi, unique constraints và optimistic revision. Xác định cách nhận diện dữ liệu offset đã ghi dở nếu có, trình phương án khôi phục riêng khi thứ tự gốc không suy ra được.
>
> Bổ sung HTTP/test validator MCQ và fill-blank với answer `null`, mảng, số, boolean và shape sai. Kết quả phải là 400 `content.invalid_exercise`, giữ nguyên revision, block order và DB. Dùng seed `ContentBlocks` ở `uc03_profile.py` trên schema mới. Trong `uc03_upgrade.py`, giữ insert `Lessons.Instruction` ở migration cũ, rồi xác minh trên schema mới có đúng một instruction block ở position 1 với text chính xác; giữ kiểm tra account/grants, lesson ID, enrollment/version, session text đã pin và start key. Chứng minh backfill giữ Unicode, ký tự quote/newline và không nhân bản khi chạy lại.
>
> CI bắt buộc có SQL Server 2022 và Mailpit cô lập, ca fresh/upgrade/HTTP auth/Studio độc lập. Kiểm thử reorder trực tiếp, đảo rồi đảo lại, no-op, hàng thứ ba không đổi, reorder lesson, cross-section move, revision cũ/locked/foreign, hai writer và rollback. Tiếp tục M0 smoke đến publish/enroll/session sau khi hết lỗi reorder; chạy riêng UC-01/02/03, fixture upgrade và UC-20 ba schema hợp lệ. Đính kèm cả kết quả tái hiện và run xanh cuối cùng.

## 01 — UC-28 Role/user management và audit

> Chốt P-09 với chủ dự án trước phần ghi quyền: danh mục action, tập capability xác định Super Admin, grantable scope, bootstrap/recovery, suspend/reinstate và phạm vi quản lý tài khoản. Sau khi có quyết định, triển khai vertical slice role editor + assign/revoke và slice suspend/reinstate nếu cần tách PR. Tận dụng Identity `permission` role claims, AccountStates và kiểm tra grant từ DB; yêu cầu `admin.access` và grant tương ứng. Grant phải nằm trong cả effective grants và grantable scope của actor. Chặn tự nâng quyền qua sửa role đang gán cho mình, đổi membership hoặc delegation gián tiếp. Giữ ít nhất một Super Admin đủ khả năng hoạt động bằng lock/transaction SQL được duyệt trên mọi đường thay đổi liên quan. Audit cùng transaction với quyền/trạng thái, nêu actor/target/action/delta/reason phù hợp, tối thiểu hóa dữ liệu nhạy cảm.
>
> Test HTTP 401/403/CSRF, action grant thiếu, phạm vi cấp quyền hẹp, self-escalation trực tiếp/gián tiếp, concurrent revoke/suspend/role edit từ hai connection (chỉ mutation hợp lệ thắng, vẫn còn Super Admin), audit thất bại gây rollback, revocation có hiệu lực request tiếp theo trên cùng cookie, suspend vô hiệu phiên theo hợp đồng và upgrade giữ grant hiện có. Test UI role editor, lỗi revision và cấm quyền ở API kể cả khi tự tạo HTTP request.

## 02 — Admin MFA

> Chốt factor, enrollment, recovery, bootstrap, session freshness và remember-device nếu có. Làm MFA của Identity theo hợp đồng được duyệt, gồm enrollment/verify, challenge khi đăng nhập và recovery. Kiểm tra bằng chứng MFA trong phiên cùng quyền Admin hiện tại trên request đặc quyền. Cookie cũ hoặc Learner được cấp quyền Admin giữa phiên phải qua MFA theo policy. Bảo vệ enrollment/recovery bằng xác thực lại và CSRF theo contract, audit lifecycle mà không ghi seed, OTP hay recovery code.
>
> CI test thiếu/sai/hết hạn/replay factor, recovery use-once và race, lockout, password reset không vượt MFA, cookie bị thu hồi khi thay đổi factor theo policy, grant mới giữa phiên, revoke quyền, hồi quy UC-01/02/03. Dùng Mailpit cho email fixtures và Chromium cho challenge/recovery. Giữ public gate cho đến khi các điều kiện phát hành được duyệt và chứng minh.

## 03 — Teacher Partnership và ownership

> Phối hợp M1/M2, làm sau khi chốt permission catalogue, review rubric, requiredness, username format, activation TTL/reissue, recovery và suspend/revoke. Tách PR theo luồng nộp/xét hồ sơ, cấp/kích hoạt account và Teacher workspace/assignment. Learner gửi form Settings gồm họ tên, giới thiệu, kinh nghiệm, động lực và trình độ/chứng chỉ; bị reject có thể sửa/nộp lại. Admin đúng grant quyết định có history. Khi approve, tạo account Teacher riêng với username duy nhất, role Teacher, in-app notification cho Learner gốc và audit trong boundary đã duyệt. Learner cũ giữ nguyên role và dữ liệu, Teacher tự đặt mật khẩu khi kích hoạt, tách cookie/account context và quyền của hai workspace. Admin phân công Teacher theo resource scope. Lập inventory legacy Creator và kế hoạch backfill để review trước khi đổi grants.
>
> CI test nộp trùng/race/reapply, approve retry tạo đúng một account/notification, lỗi ghi giữa chừng rollback, no self-approve, account chưa active bị từ chối, activation một lần/hết hạn/reissue theo policy, hai account không đọc chéo API, Teacher tạo course, assignment chỉ bởi Admin đủ quyền, Learner email login/recovery và lịch sử giữ nguyên. Kiểm tra notification/audit không có mật khẩu hay token có thể tái sử dụng. Email cho Teacher thuộc lộ trình tương lai.

## 04 — UC-30 Thống kê và cấu hình

> Tách PR read-only analytics và PR cấu hình versioned. Chốt danh mục chỉ số/cửa sổ/phạm vi và danh mục policy được cấu hình. Áp `admin.access` + `analytics.read` hoặc `system.configure` theo hành động; DTO aggregate loại PII. Config có schema validation, lịch sử bất biến, effective time, revision, chuyển active version nguyên tử và audit. Consumer đã pin policy tiếp tục đọc đúng bản cũ. Giới hạn vào policy đã duyệt trong M0–M7.
>
> CI kiểm fixture đếm trước/sau filter, UTC boundary, empty, pagination nếu cần, API hai grant độc lập, không lộ PII, invalid payload, stale/conflicting activation, đúng một version active và audit rollback. Test consumer với cả policy cũ lẫn mới sau upgrade trên SQL Server.

## 05 — UC-29 Admin xử lý report

> Dùng report contract đã thống nhất ở UC-17. Tạo queue/detail phân trang, assign/investigate/resolve/dismiss với reason/outcome, revision và audit. Kiểm `admin.access` + grant `reports.resolve` và phạm vi/eligibility assignee. Nếu phạm vi gồm unpublish, dùng quyền riêng và chính sách P-07 đã duyệt; hiệu lực trên catalog, enroll/session và lịch sử có test riêng. Giữ report và audit nhất quán khi quyết định ảnh hưởng publication.
>
> CI test 401/403/CSRF, thiếu reason/target sai, truy cập ngoài phạm vi, không trả reporter PII quá quyền, hai moderator quyết định cạnh tranh, terminal/replay, audit rollback, missing unpublish grant và preservation của enrollments/sessions/history theo policy.

## 06 — UC-23/UC-26 Gửi duyệt và hàng chờ

> Mở rộng luồng M0 thành review request theo từng vòng, giữ authorization và version lock. Submit kiểm tra quyền/phạm vi author, content và exercise schemas hợp lệ cho evaluator được hỗ trợ, tạo đúng một vòng đang mở và chuyển InReview atomically. Tạo Admin queue phân trang/order ổn định và detail read-only cho version/vòng review với `admin.access` + `content.review`; assignment chỉ thêm khi policy được duyệt. Giữ khả năng đọc legacy với provenance thật nếu thiếu dữ liệu review cũ.
>
> CI test draft rỗng/invalid schema, foreign owner, stale revision, submit trùng/race, khóa mọi edit, return→edit→resubmit thành vòng mới, scope queue/detail, phân trang, phân biệt chờ review với đã approve chờ publish, và upgrade không dựng actor/timestamp giả. Chạy M0 smoke và browser cả Creator/Teacher scope hiện có và Admin.

## 07 — UC-27 Quyết định và publish

> Nối vào review request của 06. Approve, return có reason, publish sau approval độc lập; enforce grant tương ứng, revision và audit bền vững theo vòng. Chặn author/contributor tự approve/return kể cả multi-role và contributor cũ theo chính sách được duyệt. Làm rõ khác biệt giữa BR-018/AUTH-011 và điều kiện self-publish trong UC-27 với chủ dự án. Giữ grant approve/publish tách riêng. Phối hợp 08 về publication pointer và transaction khi chuyển version.
>
> CI test grant động bị thu hồi, self-review và contributor scope, reject/return reason rỗng, publish trước approved, lựa chọn self-publish đã chốt, hai Admin tranh cùng revision, return→resubmit, mỗi transition một audit, failure rollback, catalog chỉ thấy publication hợp lệ và DTO công khai không có đáp án.

## 08 — UC-24 Clone và phát hành version mới

> Chốt P-07 supersession/takedown và P-08 logical identity. Tạo draft mới từ version Published trong cùng course, qua review lại và chuyển active publication nguyên tử. Clone section/lesson/block/exercise và metadata theo đúng order, dùng physical IDs mới, giữ logical IDs đúng quyết định, kiểm provenance khi backfill CourseId/owner. Enrollment/session/progress hiện có tiếp tục pin version cũ khi supersession thông thường. Tách emergency takedown nếu policy chưa duyệt. Tách threshold override P-01 thành PR phối hợp với 13 khi phạm vi Teacher đã sẵn sàng. Chỉ chỉnh 0–100 trong version editable và pin nguồn theo thứ tự lesson > course > global.
>
> CI trên SQL Server với course có lịch sử: clone round-trip, IDs và nội dung đầy đủ, thay version mới không đổi score/lesson cũ, race clone/publish giữ version number hợp lệ và một active publication, rollback không tạo published mồ côi, không auto-upgrade enrollment, scoped Teacher/owner và audit. Test precedence threshold, khóa version và giữ snapshot cũ nếu có override.

## 09 — UC-21 Media và quyền sử dụng

> Chốt provider/storage, license evidence, loại và giới hạn file, scan/quarantine, lifecycle và accessibility trước khi ingest. Triển khai upload và attach media cho author có quyền trên draft. Xác minh bytes/type/size bằng dữ liệu thực, track immutable asset + license/attribution, quarantine trước Ready, kiểm quyền đọc/attach và giữ bản media của version đã phát hành. Xử lý lỗi giữa storage và DB có retry/compensation theo contract.
>
> CI test type/size sai, spoofed MIME, thiếu license, upload lỗi/đứt giữa chừng, retry, asset chưa Ready, sai owner, attach vào version bị khóa, URL/scope tải và quyền gỡ theo policy. Chạy browser kiểm thông báo upload/quarantine và fallback media; fixture dùng nội dung tổng hợp hoặc đã cấp quyền.

## 10 — UC-25 Teacher analytics

> Sau completion/progress và Teacher scope, chốt P-11 về mẫu số completion/error, thời gian lọc, minimum cohort/differencing và dữ liệu eligibility. Thêm query aggregate theo version trong phạm vi Teacher được cấp, gắn metadata giải thích mẫu số trong contract, empty state, bounds query. DTO chỉ trả số tổng hợp phù hợp policy, giữ version lịch sử và dùng dữ liệu đã commit của engine.
>
> CI SQL với counts xác định gồm retries, wrong→correct, nhiều version, empty, cohort dưới/ngang ngưỡng và tổ hợp filter có thể suy ngược danh tính. Test cross-Teacher deny, grant revoke, payload không có private learner identifiers/đáp án và query phân trang nếu có.

## 11 — UC-04 Lọc catalog theo Topic

> Reuse `Topic`/`VersionTopics`, thêm filter slug optional cùng title/level, áp cả filters trước count và stable pagination. Cập nhật API contract, selector/reset và empty/error state. Giữ Guest và Learner chưa onboarding có quyền preview Published; preview title-only theo hợp đồng hiện hành.
>
> CI SQL seed nhiều topic/level/version/status và đủ bản ghi để phân trang. Test count và order trên các filter kết hợp, slug sai/không có theo contract, Published-only, page trống, preview không tiết lộ đáp án và không tạo dữ liệu học. Browser test select/reset, empty/error và giữ filter qua auth.

## 12 — UC-07 Chấm bài và UC-22 Preview thật

> Nhóm 2 và 3 cùng xây contract dùng chung cho MCQ/fill-blank/typing do UC-20 author. Mỗi type có schema/renderer/evaluator version rõ, validation và scoring deterministic. Dùng safe DTO tách payload cho learner/preview khỏi answer key/rubric/feedback trước submit; thông tin Studio đặc quyền có contract riêng. Phối hợp chốt P-13 normalization trước khi mở rộng và P-03 cho hint/reveal/ack. Mở PR evaluator + preview tương tác draft dưới quyền author dùng chung renderer với Learner, chấm tạm qua server để thử nội dung. Preview chỉ trả kết quả mô phỏng, không ghi enrollment, session, answer, progress hay XP.
>
> CI unit cho answer shape, Unicode/dấu theo policy, missing option, blank count, đúng/sai và evaluator version lạ. HTTP kiểm draft foreign/stale/locked theo contract, safe DTO không lộ đáp án/feedback sớm, thực hiện preview không sinh dữ liệu học. Browser kiểm cùng input/render/feedback cho ba loại, lỗi schema hiển thị có nghĩa. Ca submit của Learner vào 14 sau snapshot 13.

## 13 — UC-06 Snapshot activity khi bắt đầu bài

> Mở rộng session start của PR #15 lên full ordered activity snapshot dùng authored blocks. Pin lesson/version, block payload, evaluator/schema IDs, required, points và mode settings đã duyệt. Dùng projection để Learner thấy activity đầu mà không thấy rubric. Pin effective threshold/source theo P-01 và nối override khi PR Teacher giao phần cấu hình. Giữ session trước UC-20 đọc được title/instruction đã lưu. Chốt cơ chế migration/compatibility dựa trên dữ liệu có thật và review trước khi thay contract start/read.
>
> CI fresh + populated upgrade: legacy text session, title/instruction sau reload, snapshot mixed blocks ordered, published revision mới không đổi session đã pin, request key replay và same-key khác payload 409, two-device start giữ một open, onboarding/foreign/wrong version deny, forceNew explicit giữ phiên cũ Abandoned, no answer leak ở mọi mode.

## 14 — UC-07 Submit answer

> Xây Learner submission vào Active session đã pin, reuse evaluator của 12. Validate exercise thuộc snapshot, trạng thái, expected revision và request-key/payload fingerprint. Server cấp attempt number, lưu history immutable và latest valid final attempt, trả feedback theo mode được duyệt. Cùng key/cùng payload trả kết quả đã ghi; cùng key/khác payload conflict; chữ sai nhưng input hợp lệ được tính theo evaluator. Chốt contract kiểm idle cùng 15 để submission sau deadline không vượt pause.
>
> CI xUnit và HTTP/SQL cho ba loại đúng/sai, malformed request không mutation, retry đồng thời, same key khác payload, hai key khác nhau, stale/foreign/guest/unonboarded, sai snapshot/terminal/paused, wrong→correct và correct→wrong, version cũ giữ evaluator đúng, failure rollback và trước submit không lộ answers. Browser kiểm submit, retry và feedback từ API thật.

## 15 — UC-09 Pause và resume

> Thêm pause chủ ý, auto-pause server ở `LastActivityAt + 120s`, resume có chủ ý và projection đủ cursor, mode/settings, latest attempts. Sử dụng clock server, đặt ngưỡng thống nhất cho read/resume/submit/complete, giữ một Active/Paused mỗi enrollment+lesson. Chốt tín hiệu tương tác/heartbeat trước phần mở rộng và phân loại emergency P-07 trước khi áp dụng access-block. Khi khôi phục phải đọc snapshot/attempt đã lưu, giữ thao tác chủ ý và xử lý stale UI response khi đổi account.
>
> CI với fake clock ở ngay dưới/đúng/trên 120s, cursor/settings/attempts qua reload, không đếm idle/background heartbeat, active interval server-only, pause/submit/resume/complete concurrency với revision, foreign/unonboarded/terminal deny, không nhân bản open session và giữ history khi restart. Browser pause/reload/resume/restart đa tab theo contract.

## 16 — UC-08/UC-13 Hoàn thành và tiến độ

> Tạo command Complete chỉ khi mọi required activity theo contract đã kết thúc. Tính theo latest valid final attempts trên snapshot, `earned / max × 100` theo decimal, so với pinned threshold trước làm tròn; `max=0` trả Passed null. Completed độc lập Passed. Commit result/progress và durable completion fact cần cho XP/SRS trong một boundary; replay trả cùng kết quả. Thêm Learner read model tiến độ của chính mình với version, score và activity, phân trang/bounds phù hợp và empty state. Nối phần tích hợp XP/SRS khi các consumer đã sẵn sàng.
>
> CI test thiếu required, required sai nhưng accepted, correct→wrong, 79.999…/80, max 0, incomplete không có result/progress, hai request cùng hoặc khác key, rollback giữ nhất quán, no duplicate completion fact, history nhiều phiên/version và foreign deny. Browser/API thật đi từ enroll/start → submit → complete → progress và reload.

## 17 — UC-10/UC-12 Từ vựng và từ điển

> Xác nhận nguồn entry/sense, audio/IPA, license, attribution theo P-14. Tạo dictionary bounded search, entry/sense detail và audio fallback, Learner xem nghĩa/IPA/audio và recall. Tạo kho của riêng Learner với add idempotent trên key learner+entry/sense, phối hợp 18 về stage 0 due now. Thu thập license evidence và kiểm quyền trước import. Việc tự thêm từ khi complete chỉ dùng entry đã cấu hình theo BR-036 và dedup.
>
> CI fixture có nhiều sense, no-result, search/validation/bounds, missing audio/license và đúng attribution, add lại/concurrent add chỉ có một mục, foreign deny, migration và semantic upgrade, browser lưu từ từ dictionary và xem kho. Nếu nối UC-08, test Complete retry không thêm trùng mục.

## 18 — UC-11 SRS đến hạn

> Reuse và đối chiếu `ReviewSchedule` với P-05 đã duyệt. Thêm due list và rate/review. Due khi `DueAt <= now` UTC từ server. Stage 0–6 với 1/3/7/14/30/60/90 ngày; Again về stage 0 và +10m, Hard −1, Good +1, Easy +2 trong bounds. Lưu old/new stage/due, rating, WasDue, policy version và thay lịch cùng review log atomically. Early review vẫn đổi lịch, giữ thông tin để không cấp due XP.
>
> CI test đúng mốc due, 4 ratings ở 2 biên stage, policy version và dữ liệu cũ, lịch độc lập giữa Learner, empty/date paging, ownership, invalid rating, retry không tạo hai log, khác payload cùng key, race trên cùng entry, rollback và early review không tạo eligibility XP. Browser có due list, rate và empty sau reload.

## 19 — UC-15 và theo dõi mục tiêu

> Sau engine/SRS, tách daily progress/time và XP/streak/check-in nếu cần. Reuse Settings UC-14, pin goal và IANA timezone theo study-day contract, dùng thời gian tương tác quan sát từ server và loại overlap. Chốt P-06 streak qualification và daily plan trước triển khai phần tương ứng. XP ledger atomic/idempotent dựa trên facts bền vững: +20 first lesson complete, +10 first perfect, +2 due successful review, +15 first daily goal, +50 section chỉ sau stable logical section. Dùng logical identity đã duyệt để chặn farm khi publish version mới; trì hoãn phần reward chưa có identity đáng tin cậy. Check-in không thưởng XP và không tạo study day.
>
> CI test retry/duplicate/race, ledger unique source, hoàn thành lại/clone version và first perfect semantics đã duyệt, early/Again không nhận due XP, một daily reward, multi-device intervals, UTC/local midnight/DST/timezone change không sửa ngày cũ, bỏ lỡ ngày reset theo policy, goal snapshot, check-in trùng, lỗi ghi ledger rollback nhất quán. Browser xác minh XP/streak/goal và empty state bằng dữ liệu thật.

## 20 — UC-17 Learner review và report

> Thống nhất contract với Nhóm 1 trước khi mở PR: report target/reason, status/assignee/outcome và scope phân quyền; chốt P-11 về enrollment đã rút, review visibility và abuse/rate-limit. Cho Learner đủ điều kiện upsert một review trên logical course, tách report intake với lý do hợp lệ và audit/identity scope đã duyệt. Chuyển phần moderation sang 05 dùng chung schema, không mở đường review bằng version khác khi không có enrollment đủ điều kiện.
>
> CI test guest/không enroll/foreign, withdrawn theo policy, rating/reason invalid, replay, hai writer giữ unique learner+course, review qua version mới, rate-limit và CSRF, report sai target/không nhìn được content, private fields không lộ qua public response, bootstrapped report vào queue Admin đúng phạm vi.

## M6 — Grammar, IPA, video, leaderboard và UC-16

> Mở PR riêng cho từng stretch đã được ưu tiên. Grammar dùng content schema và evaluator deterministic hiện có, kiểm hợp đồng giữa author/preview/Learner. IPA và video đi sau 09/17, chỉ dùng tài sản đã cấp quyền; CI kiểm playback/fallback, captions hoặc transcript theo yêu cầu, keyboard và các màn hình chính.
>
> Leaderboard đi sau ledger 19. Cần chốt eligibility/guest visibility, tie, alias, reversal và exclusion. Query từ ledger đã commit với kỳ ngày/tuần/tháng/all-time theo `Asia/Ho_Chi_Minh`; ShowName mặc định, Anonymous chỉ đổi tên hiển thị, không đổi điểm/hạng, không trả email/legal name/ID nội bộ. CI test boundary UTC+7, pagination/ties, reversal/exclusion và audit, đổi privacy có hiệu lực theo contract và không rò dữ liệu.
>
> UC-16 đang hoãn qua M0–M7. Giữ phần thiết kế hiện tại. Chỉ lập PR runtime sau khi có phê duyệt AI riêng và policy consent/quota/provider/retention; trong kế hoạch này giữ grading deterministic và không tạo AI SDK, endpoint, migration hoặc job.

## Tiếp tục từ integration snapshot 03/12/2026

> Đọc [issue #49](https://github.com/lehs-dev/EStudyV3/issues/49), [inventory full SHA từng PR](integration-ci-inventory.md) và [migration owners](integration-dependencies.md). Baseline lúc bàn giao là `6830f277900c284c5d2427775622402dc45ba171`. Xác minh lại head mình nhận trước khi đưa delta lên branch hiện hữu. Ghi full source SHA và worktree riêng. Nếu base đổi, xem ancestry và tránh áp hai lần migration được chia sẻ. Owner review mọi bước merge vào main.

| Khởi động lại | Prompt công việc và acceptance cần trả |
|---|---|
| Wave 0 · #26/#43/#34 | Review #26 với reorder legacy detector. So candidate `b6aa9992ac5e5d63268775b38b1799a7e78f2940`, lấy delta CI hợp nhất khi đồng bộ #43. Giữ 7 suite SQL và Chromium UC04. Đối chiếu #34 với rollout, consent future-only và T-24. |
| Governance · #20/#22/#21 | Hoàn thiện policy catalogue, scoped grant/suspend/reinstate và controlled recovery. Dùng shared SQL lock/current authority. Gắn MFA theo stamp/epoch và activation một lần cho Teacher account riêng. Chạy E2E-02–04 với race/audit rollback/revoke. |
| Learning snapshot/lifecycle · #45/#39 | Giữ canonical migration activities và #45 tests mới nhất. Đưa delta UI/lifecycle #39 vào cùng snapshot và shared guard. Chứng minh 120s ở biên, restore state, old sessions, no heartbeat/replay active-time, required instruction compatibility. |
| Learning answers/preview · #27/#32 | Review delta Test final attempt trên base #27. Hợp nhất evaluator/encoder/renderer; Test ACK không lộ điểm/correctness/rubric, invalid schema 400, exact replay, ignore replay cho active-time. Kiểm ACK instruction, hint/reveal bằng authored fields và scope preview/no writes. |
| Completion/progress · #36/#40 | Cắm vào merged learning stack. Pin threshold/source/version, exact decimal, MaxPoints 0, atomic result/progress/completion fact. Chạy E2E-06 với reload, race và cross-account. |
| Content · #31/#44 | Đối chiếu rerun #26 + #31 và #26 + #44 trong verification. Reconcile queue/detail sang đúng review-round contract, không dựng legacy actor/time. Chạy approve/return/re-submit, scope trước counts và E2E-05 khi ghép #42. |
| Publication · #42/#25 | Bắt buộc independent publisher, historical contributor denial và exact approval revision/round. Test active unique switch và emergency block, bảo toàn pinned history, logical IDs và quyền asset. E2E-07/08. |
| Retention · #48/#33/#41 | Nhận delta loại internal rights evidence trên #48. Chạy #33 chỉ delta kể từ `3229aa6d6d0c7719c9d69e1773ad8609c2db9409`, giữ một bank và một review log. Sửa điều hướng nhiều mục due. #41 dùng chung save và adapter chỉ với license đã xác minh. E2E-09. |
| Engagement · #38/#37 | Consume persisted completion/SRS/interval facts. Kiểm logical source keys, ledger reversal, qualified day, DST và multi-device overlap; Assemble leaderboard theo E03 và privacy trên query tiếp theo. E2E-10. |
| Teacher-guided · TG-01–04 | Dùng ADR 0002 để chọn lát cắt sau khi phạm vi công khai/chia sẻ/lifecycle được duyệt. Reuse UC-05 và engine. Prove access đúng Teacher + active relation và revoke bằng persisted flow E2E-13. |
| Moderation · #46/#23, Issue #29 | UC-17 là owner shared model. Tách review eligibility với report visible course. Contract typed FK/request keys, scope trước counts, current assignee và audit rollback. E2E-11. |
| Analytics · #35, Issue #19 | Dùng committed facts, Teacher cohort và eligible scope. Verify sealed 5-distinct denominators và no PII; tách UC-30 read-only và threshold policy allowlist. E2E-12. |
| Media/M6 · #24/#47 | Chuẩn bị private immutable storage, scanning, scope, rights, quarantine và fallback theo D02. Xác minh licensed source và provider trước runtime. Grammar dùng exercise đã có, AI giữ Hoãn. |
| M7 | Chạy toàn bộ ma trận E2E trên candidate tích hợp, restore thử từ backup, kiểm performance/accessibility, privacy và operational readiness. Report blocker và actual workflow theo head. |

## Phase 2 follow-up

Các prompt dưới sẵn để giao cho owner đang sở hữu PR. Full base/head của PR và candidate ở [CI inventory](integration-ci-inventory.md#phase-2-github-snapshot). Trước khi sửa, xác minh cả hai refs và dừng nếu có thay đổi ngoài delta. Giữ điều phối chung cho model snapshot, shared CI, `Program.cs`, `App.tsx`, `shared/api.ts` và capability catalogue. Dùng Draft khi contract hoặc runtime gate còn thiếu, chỉ báo Ready với expected scope, bằng chứng exact head và review của owner.

### BASE-26 — Studio và Wave 0

Owner #26 nhận delta [#53](https://github.com/lehs-dev/EStudyV3/pull/53) trên base `1434589543aec783e6fe0f3ca4122235a477358f`, head delta `5272df77e9bf663b23608d34495ddcd7b723f5fa`. Phạm vi `CourseStore.cs`, `tests/m0_workflow.py`, ghi chú UC19/20 và CI. Giữ root revision/positive Position/unique indexes và atomic transaction. Không đổi migration. Chạy SQL fresh/populated, malformed UC20, swap/back/no-op/move, legacy int limit, concurrent edit và rollback. Khi #26 được owner merge, owner #43 trên `db88b6d219fc466cecd20441bced77f1781259d2` đồng bộ baseline và nhận Catalog verifications qua `.github/workflows/ci.yml`, `tests/uc04_catalog.py` và docs UC-04. Giữ mock cases, thêm browser qua actual API và SQL, không lấn CourseStore unrelated. [Recommendations](integration-plan.md#khuyến-nghị-merge-phase-2)

### CONTENT-23-27 — Review chain

Owner #31 (`182816aa0c552d930c8963e5fc1c4462df47f003`) và #44 (`423e7bb614da6c175c6eaa7c8a433bdda55b3ab8`) bắt đầu từ main snapshot và candidate `35f40379be36c6c5f11d0a4baadec5bc21bbc3e5`. Giữ #31 làm owner ReviewRequests, LegacyReviewEvidence và submission audit migration. #44 sửa query/detail `AdminReviewStore.cs`, `AdminReviewQueue.cs`, UI của queue và HTTP/browser fixtures. Lấy actual open round ID/SubmittedAt/Revision theo contract, approved lane riêng và verified legacy fallback khi thiếu evidence. Giữ tests legacy riêng với seed M0. Không dựng historical content sau edit. #42 (`c6ce4ddc73d8829e4f9ed6ea9ea23cb6c543ed9c`) chịu trách nhiệm CourseVersion domain/authority, publication, decision provenance và audit, phối hợp `App.tsx` và repository. #25 (`41702b81f187b12ac887b0f116d3afb0059efc44`) nối clone sau publication gate, không duplicate schema. Ready nếu E2E-05/07/08 pass với current round, old enrollment, denied self-publish, audit rollback và takedown.

### LEARN-06-13 — Learning engine

Base snapshot xem inventory. #45 head `d725bc769bf95173c979ed503a935bc9939a5dc2`, #39 `401d33d7b3ed482062b30c7a6abc5df15c5e354f`, #27 `b81d0cfaec4262ef38c914ac7bffa53c7900a9c5`, #51 delta `b70eb865c80d5322860e52cd38ec85454c1ad797` trên #27, #32 `3448902f0fe1d0353f33b66da65c6cfd8cbcdefa`. Chốt #45 sở hữu activity snapshot migration. #39 idle/active guard, #27 answer/evaluator and Test delta #51, #32 shared encoder/renderer, #36 completion và #40 progress. Reconcile `Session.cs`, `SessionUseCases.cs`, `SessionStore.cs`, API DTO, `ActivityRenderer.tsx`, `App.tsx`, acceptance. Giữ một migration, cùng version/cache controls. B01–B04 required ACK, latest eligible final, Test secrecy, forbidden invalid/bypass, exact replay sau idle có authority. Ready khi E2E-06 actual SQL, HTTP/CSRF và Chromium trên unified head với fake clock, concurrent starts/answers/complete và committed Result/Progress.

### RETENTION-10-12 — Canonical bank và rights

Base bank #48 `3229aa6d6d0c7719c9d69e1773ad8609c2db9409`, delta #50 `547eaa40ed3fbbd8db3a5160f10c7747a64ea5d1`, #33 `3f6160ae5b007fb0ba639723d16975f184dcfb52` và #41 `6fcddfeac5dab60718c5832eaeae1926404dd405`. Đưa #50 vào #48 sau review, restack #33 delta trên bank mới và reconcile with #41. #48 độc quyền bank/save migration và canonical sense, #33 ReviewLogs và due policy, #41 bounded dictionary projection. Shared `StudyDbContext`/snapshot, Retention use cases, API and VocabularyPage. D01 policy P-14 internal evidence, output attribution, explicit Add. Không ingest nguồn mới chưa duyệt. Ready khi E2E-09/19 phần tương ứng, due/replay/rollback, populated upgrade bảo toàn stage và public projection không lộ evidence.

### GOV-28 — Governance trước guided

Base main `6830f277900c284c5d2427775622402dc45ba171`. #20 `394ef1848d3c77d5b4c2988b7a9db3597849a541`, #22 `638866637e65381e495a0f8f0e8568aee79fc960`, #21 `26e769298840f7f4fdbef613675412688a853447`. #20 giữ lock/audit/capability catalogue owner. #22 MFA/storage/epoch, #21 Teacher Partnership aggregate, provision/activation/outbox nếu cần và UI riêng. Reconcile identity/schema/snapshot, `Program.cs`, DI và auth UI. Áp A01–A04, fail closed scope/recovery, không cascade account link, không hạ production guard. Chờ capability exact/recovery D15 cho phần nhạy cảm. Ready khi E2E-02/03/04 SQL concurrency/current-grants, audit rollback, privilege proof, revocation, separate Teacher login và old Learner retained.

### UX-25 — Shell và route từng lát

Base docs #52 và merged runtime của slice được chọn. Handoff cho owner frontend trước khi chỉnh `App.tsx` và `shared/api.ts`. Phạm vi first-time Guest→Learner→Catalog/module→Lesson, dựa API live, [Screen inventory](../design/route-map.md), FR-25. Giữ aliases auth/fragment, CSRF, late response cancellation và profile defaults. Không tạo migration, fake metrics, UI chưa có permissions hoặc rewrite toàn bộ shell. Ready khi E2E-14/15/23/24 với actual API, keyboard và responsive, screenshot EStudy từ fixture hợp lệ.
