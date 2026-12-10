> **Tài liệu V3 lịch sử: chính sách demo mới 07/12/2026 ưu tiên.** Xem [DEMO-FIRST](../integration/DEMO-FIRST.md) và [rào RAM 16 GB](../integration/RESOURCE-LIMITS-16GB.md). Production/upgrade/security/full-test gates không bắt buộc cho local demo. Không chạy cả solution/CI matrix trên máy chủ dự án; chỉ reset DB demo local đã xác minh. Nội dung lịch sử giữ làm evidence/reference.

# Local product runbook — Development/demo

Baseline main đã kiểm chứng: fb2a778203cf4d56dc81f30393ab72a91fe448e9. Các bước dưới đây thay legacy starter flow, chưa phải tuyên bố E2E handover cuối cùng. Mọi thao tác áp dụng trên database Development do operator quản lý.

## 1. Prerequisites và fresh database

.NET 10 SDK (global.json), Git, Node 22.12+, npm, Docker Compose, SQL Server 2022 Developer (x86-64 phù hợp; ARM dùng SQL Server host/VM hỗ trợ), Python 3.9+ và Chromium Playwright cho acceptance. FFmpeg cần thiết nếu thử media scaffold. Từ repo root:

```sh
cp .env.example .env
# Chỉnh MSSQL_SA_PASSWORD thành secret mạnh riêng local. Không commit .env.
docker compose up -d sqlserver mailpit
docker compose logs sqlserver
dotnet tool restore
dotnet restore EStudy.slnx
dotnet build EStudy.slnx -c Release --no-restore
read -rsp 'Local SQL password: ' SQL_PASSWORD; echo
export ConnectionStrings__StudyDb="Server=localhost,1433;Database=EStudyM0DemoLocal;User Id=sa;Password=${SQL_PASSWORD};Encrypt=True;TrustServerCertificate=True"
unset SQL_PASSWORD
export ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development
dotnet ef database update --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build
```

Đợi SQL ready trước migration. Chọn tên DB riêng nếu chưa có DB demo; không thay connection string của DB cần bảo toàn thành DB mới để che lỗi upgrade. Escape đúng SqlClient khi password chứa quote/semicolon. TrustServerCertificate và SMTP plaintext chỉ cho loopback local. Windows: dùng lệnh PowerShell tương đương. Dùng key ring bền vững mặc định LocalApplicationData/EStudy/DataProtectionKeys, hoặc thư mục private do process user sở hữu (Linux 0700) qua DataProtection__KeysPath; backup an toàn cùng DB, không xóa/đổi application name khi restart.

Backend:

```sh
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http
```

Terminal thứ hai:

```sh
cd client
npm ci
npm run typecheck
npm run build
npm run dev
```

Vite localhost:5173 same-origin proxy đến API localhost:5080. Health /health/live; OpenAPI /openapi/v1.json. Mailpit SMTP localhost:1025, inbox http://localhost:8025; Email__PublicOrigin=http://localhost:5173, mặc định sender no-reply@estudy.test. Cấu hình Email__Host/Port/EnableSsl/Username/Password/From/PublicOrigin qua secrets/env, không log link/token.

## 2. Safe populated upgrade

Dừng writer/API; xác nhận server, database, EF migration history, backup DB và key ring, kiểm restore trên bản sao. Build đúng commit cần cài. Dùng EF `migrations list` với các tham số project/startup/context giống trên, sau đó `database update` chỉ áp dụng pending migrations. Không chạy full idempotent script lịch sử trên DB đã nâng cấp (migration AddContentBlocksAndExercises có batch tham chiếu Instruction đã xóa). Không sửa migration đã áp dụng, tự chèn history, drop DB, `docker compose down -v`, reset MFA hoặc downgrade gây mất data. Nếu lịch sử có draft migration UC01 20261202212758 chưa merge, role Learner có claims bất thường hoặc bootstrap cũ khác provenance, dừng và lập remediation bảo toàn dữ liệu riêng. Xem [UC01](uc01-registration.md) và [checkpoint](execution-checkpoint.md). Xác nhận existing account, version pin, attempts/results, schedules, relationships và audit trên bản sao trước mở writer; migration thành công chưa đủ thay acceptance.

## 3. Controlled Super Admin và MFA

Đăng ký hai email local khác nhau qua UI, xác nhận email qua Mailpit. Một account dành riêng cho Admin bootstrap; một account Learner để học/đăng ký Teacher. Đăng nhập account Admin tương lai; đọc GUID chính mình bằng GET /api/v1/auth/me trong browser đã đăng nhập; logout và dừng API. Chỉ bootstrap một lần trên DB Development loopback, account confirmed đủ điều kiện, không phải quy trình recovery.

```sh
export GovernanceBootstrap__TargetId='<GUID của account đã xác nhận>'
export GovernanceBootstrap__Reason='Local product demo initial operator'
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http -- --bootstrap-governance
unset GovernanceBootstrap__TargetId GovernanceBootstrap__Reason
```

Khởi động lại, đăng nhập Admin, vào workspace MFA. Nhập mật khẩu hiện tại, enroll TOTP bằng authenticator, verify mã hiện tại, lưu recovery codes offline trong nơi bảo mật; không chụp/log secret hoặc dùng chung account. Các thao tác sensitive cần step-up còn hiệu lực; refresh/đăng nhập lại sau grant epoch đổi. Không dùng legacy `--seed-local` để thay thế controlled governance/MFA. Không dùng email/password-only bypass MFA.

Versioned upgrades có chủ đích, không tự nâng arbitrary legacy grants. Với initial managed role đúng provenance, dừng API và chỉ chạy version cần thiết; kiểm audit và permission hiện tại sau mỗi lần. Ví dụ Bash:

```sh
export GovernanceUpgrade__Database=EStudyM0DemoLocal
export GovernanceUpgrade__Reason='Enable approved demo capability'
export GovernanceUpgrade__Version=course-assignment/v1
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http -- --upgrade-governance
unset GovernanceUpgrade__Database GovernanceUpgrade__Reason GovernanceUpgrade__Version
```

Các version độc lập tiếp theo: uc25/v1, uc30-analytics/v1, p01-scoring/v1 (cùng command và biến, từng lần một). tg01/v1, tg02/v1, tg03/v1, tg05/v1 chỉ dành cho upgrade từ managed role shape cũ tương ứng, không chạy mù quáng trên role hiện hành. reports/v1 có grant/revoke theo course/version và moderator đích rõ ràng; không grant toàn bộ course mặc định. Kiểm contract trong [policies rollout](../architecture/database/policies-rollout.md) và tests/teacher_guidance_acceptance.py. Cấp role/permission qua governance UI theo scope đã duyệt, không tự sửa Identity tables; Teacher scoring cần content.scoring.configure, analytics cần teachers.analytics.read. Cấp quyền không đồng nghĩa cấp course/learner scope; xác nhận lại MFA nếu epoch đổi.

## 4. Bốn actors và nội dung gốc

Guest mở catalog/preview, không thấy draft, đáp án private hoặc learner state. Learner xác thực email, hoàn thành onboarding, chọn goal/level, học và lưu sense rõ ràng. Trong Cài đặt → Đăng ký hợp tác Teacher, gửi application; Admin MFA vào Admin · Hồ sơ Teacher, xét duyệt với lý do, không self-review. Learner dùng activation grant còn hạn, mật khẩu Learner hiện tại và đặt mật khẩu riêng cho Teacher; vào Đăng nhập Teacher bằng username được cấp, xác nhận recovery channel độc lập. Tạo/sửa profile, gửi review và publication. Teacher Studio tạo bản nháp, thêm section/lesson, instruction/required ACK và MCQ/fill-blank/typing gốc; submit review. Admin độc lập duyệt/publish theo revision và policy. Learner ghi danh phiên bản published, học Study/Practice/Test, xem result/history. Teacher tạo offering, Learner consent riêng, Teacher chỉ xem scoped roster/progress, giao bài; end/revoke phải chặn truy cập tiếp. Admin kiểm audit, analytics và policy; thử policy revision/activation, không sửa điểm historical.

Chỉ dùng câu/lesson do EStudy tự biên soạn, không copy AIO, dictionary/audio/video bên ngoài khi chưa có quyền. Với DB riêng prefix EStudyM0Demo, dừng API:

```sh
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http -- --seed-demo-vocabulary
```

[Demo vocabulary](demo-vocabulary.md) có exact fixture và idempotency. Xuất bản 2 course A1 chứa sentence và grammar lesson qua UI, lấy GUID thật từ Studio, sau đó theo [curriculum demo](ucx01-curriculum.md#dữ-liệu-demo-development):

```sh
export DemoCurriculum__SentenceVersionId='<published version GUID>'
export DemoCurriculum__SentenceLessonId='<lesson GUID>'
export DemoCurriculum__GrammarVersionId='<published version GUID>'
export DemoCurriculum__GrammarLessonId='<lesson GUID>'
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http -- --seed-demo-curriculum
unset DemoCurriculum__SentenceVersionId DemoCurriculum__SentenceLessonId DemoCurriculum__GrammarVersionId DemoCurriculum__GrammarLessonId
```

Media #24/#47 là increment đang nghiệm thu, không có trên main baseline ở đầu runbook. Trên media scaffold, mặc định disabled; operator bật DevelopmentMedia__Enabled=true trên loopback, cấu hình từng DevelopmentMedia__Approved__N__Sha256, MimeType, RightsKind (EStudyOwned hoặc SyntheticFixture), LanguageCode=en, Evidence, Attribution cho video/webm, text/vtt, text/plain riêng. SHA-256 của đúng bytes, evidence do operator xác minh trước, không lấy metadata từ user làm rights proof. FFmpeg phải cài sẵn. Studio gắn bộ ba vào instruction draft. Private SQL payload demo giới hạn 16 MiB video / 64 KiB text; decode/hash allowlist không thay thế production scanner, object storage/quota/retention review còn riêng. Không bật trên public.

## 5. Tests, troubleshooting và release gates

```sh
dotnet test EStudy.slnx -c Release --no-build
dotnet ef migrations has-pending-model-changes --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build
npm --prefix client run typecheck
npm --prefix client run build
```

SQL/HTTP/Chromium: làm theo [.github/workflows/ci.yml](../../.github/workflows/ci.yml) đúng HEAD. Dùng DB cô lập riêng tên EStudyM0... và keys tạm của test, không dùng DB demo/product, dừng API thường vì test tự chạy host. Chuẩn bị Python venv, pip install playwright==1.55.0, python -m playwright install --with-deps chromium, Vite port 5173. Legacy m0_workflow.py chỉ là regression. Teacher-guidance acceptance cần checkout/build prior candidate f5709b9d663e0ce113979407f4a2393e2b92a53a, DB EStudyM0TeacherGuidance migrated theo prior candidate rồi script upgrade. Lệnh và SQL setup exact trong CI; không thay fixtures bằng mocks hoặc chạy trên DB có dữ liệu. Main evidence [Verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47471128958).

Nếu SQL không ready, kiểm compose logs và DB/port; migration mismatch thì bảo toàn backup và điều tra history. Nếu mail chưa đến, kiểm Mailpit/SMTP/origin, resend; nếu cookie/MFA lỗi sau grant/restart, kiểm key ring và đăng nhập/MFA lại theo flow, không seed bypass. Nếu 403/409, kiểm active account, scope, step-up, revision và refresh; không retry mutation bằng stale revision. Nếu frontend lỗi, kiểm proxy/API health, npm ci và port; nếu media không khả dụng, kiểm exact rights/hash, Ready, pinned enrollment/session/version và quarantine/takedown.

Public release chưa được duyệt: operational recovery/break-glass, privacy/export/delete/retention/age/legal, provider/license (P14), scanner/storage/backup/restore/SLA, TLS/hardening, approved production hosting và final actor/UX acceptance. Không phát hành credentials, fixture personal data, third-party source hoặc tuyên bố toàn bộ core nghiệm thu khi #49 còn mở.
