# UC-01 — Registration and email confirmation (M1)

Owner approved 03/12/2026: optional display name (not legal full name), required email/password/confirmation; minimum 8 characters with uppercase, lowercase, number, special character; maximum 128 retained from M0. Confirm email via link valid 24 hours before login. SMTP configurable, Mailpit local. Registration exclusively creates Learner; Teacher via separate partnership, Admin via management. Reference screencast/registration screenshot informs concise single-column form, original EStudy styling, no Google/Apple implementation.

## Scope and invariants
- BR-001–004, AUTH-004/006/012; registration grants only baseline Learner role, no client-supplied role/kind/permissions. Keep Identity unique normalized email and username.
- Optional display name trimmed, max 40, no control characters; store on AccountStates (available before UC-03), do not require onboarding fields.
- Identity creates user and password hash, role membership, account state in one explicit SQL Server transaction. Migration resolves Learner by normalized name; only creates a zero-claim role if absent. Existing ID/membership/claims untouched. Registration refuses a Learner role with claims, before account creation. No LearningProfile before onboarding. EmailConfirmed false, AccountKind Learner, ActivationState Active. Duplicate email/username returns same 204; known SQL unique conflicts translated, unexpected failures not swallowed.
- Confirm uses ASP.NET Core Identity DataProtection token, 24h, no auto-login; fragment link carries id/token to SPA, POST confirmation after explicit user action and CSRF. Confirmed email required in password sign-in and actor resolution (legacy M0 email accounts must confirm too). No raw tokens/password in logs. New resend token valid 24h; previous valid tokens may remain valid until first successful confirmation. IP rate limit is baseline; distributed/per-recipient throttling and pre-account-takeover review required before public deployment.
- SMTP send after commit; generic 204 even if SMTP delivery fails, resend as recovery. No external network call within DB transaction. Use trusted configured origin, no request Host. Local SMTP TLS off only loopback; production requires TLS, secrets, stable DataProtection keys, validated deployment config. No mail provider production connection here.
- Existing M0 local Creator/Admin grants retained for isolated smoke only; do not automatically reclassify privileged accounts as Teacher/Admin, do not auto-promote. Full AccountKind backfill and workspace policy/Teacher login belong to coordinated M1 identity migration/UC-02; missing states for preexisting M0 accounts handled as legacy. Public deployment guard stays enabled.

## Migration and verification
Local Chat container has no .NET SDK, SQL Server, Docker or direct GitHub network. A separate, read-only GitHub Actions branch regenerated the unmerged migration `20261202220052_LearnerRegistration` from the M0 baseline with EF CLI, and passed build, 26 tests and pending-model-changes check. Generated designer/snapshot are unchanged; intentional conditional SQL data migration added to Up, Down preserves all role rows. Old draft ID must not be applied together with the replacement; see README for isolated fixture guidance. No temporary CI workflow is included in the feature branch. Apply the migration with:
```sh
dotnet tool restore
dotnet restore EStudy.slnx
dotnet build EStudy.slnx -c Release --no-restore
dotnet build EStudy.slnx -c Release --no-restore
dotnet ef migrations script --idempotent --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build
dotnet ef database update --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build # isolated local DB only
```
Fresh/upgrade isolated SQL checks cover different-ID Learner roles, membership and permission preservation. If existing Learner has claims, upgrade preserves them; registration refuses to assign it until authorized remediation. No silent changes to grants. CI pending-model-changes remains intact. Audit foundation not implemented in UC-01 draft; add safe registration audit when M1 audit ready. Persistent private key ring configured via DataProtection:KeysPath; explicit restart test added. Validate immutable SMTP settings before API starts; no provider connectivity probe. Actual token expiry boundary and Cloud durable mount/redeploy remain operational verification gates.

## Verification plan
- Unit: invalid/missing/mismatched password, email and display name, duplicate generic/no delivery, invalid confirmation.
- Real SQL: two concurrent registrations normalized same email; role failure rolls back user; check Learner membership/state and no privileged claim; no orphan user/state; fresh/upgrade migration.
- HTTP with Mailpit: valid registration, unconfirmed login denied, link captured, invalid token/CSRF denied, confirmation accepted, login works, resend unknown/duplicate generic, cross-account/tampered/expired token rejected, rate limits, SMTP outage committed account can resend; regression content workflow.
- Browser: /register responsive, label and keyboard focus, password visibility, matching confirmation, /confirm-email fragment removed, /login redirects after successful sign-in. No social auth.
- Commands: dotnet build/test/format, EF pending-model-changes, npm ci/typecheck/build, Python HTTP smoke. Initial GitHub Actions backend build/test and frontend build passed; EF-generated migration then passed 26 tests and pending-model-changes on generation runner. Fresh SQL Server migration, UC-01 HTTP/SQL/Mailpit acceptance and M0 regression steps passed on isolated [verification run 46975405431](https://github.com/lehs-dev/EStudyV3/actions/runs/46975405431). The first run failed because its SQL assertion did not quote the reserved identity schema; fixed the test query. The upgrade of an existing populated M0 database, actual 24-hour expiry boundary, visual browser QA and production delivery/security controls were not exercised. No claim of full public-release readiness.

## Review PR #5 — ba vấn đề cần sửa

- P1: không dùng HasData cho dynamic role. Conditional SQL trong migration chỉ tạo khi normalized name chưa tồn tại, không đổi role ID/membership/claims. Fixture `tests/uc01_upgrade.py` kiểm tra upgrade cả safe và unsafe legacy roles, fail closed đăng ký nếu role có claim. Migration thay thế bản draft chưa merge; không sửa migration M0 đã merge.
- P2: persist Data Protection key ring, explicit application name, private writable directory. `tests/uc01_registration.py` phát token trước khi dừng process, xác nhận sau khởi động process mới dùng cùng key store.
- P2: immutable SmtpSettings validated before listening, invalid origin/port/sender/host fails startup; SMTP outage remains recoverable after commit. No secret values in errors. Test four invalid startup configs.
- Cloud must set persistent mount via `DataProtection__KeysPath`; no direct changes to Cloud deployment by this PR. Old ephemeral tokens may need resend. Production key-at-rest protection and deployment guard remain separate gates.
