# UC-02 — Đăng nhập, quên mật khẩu và bảo vệ phiên

## Quyết định đã duyệt

03/12/2026: Remember Me có, mặc định tắt; cookie thường ticket 8h, persistent 30d; token reset 30 phút; reset thành công thu hồi tất cả session cũ, yêu cầu đăng nhập lại và gửi email thông báo. Teacher login/recovery triển khai riêng khi Teacher Partnership. Auth Modal chung Login/Register dựa trên hình tham chiếu, dùng EStudy branding; không social login hoặc CAPTCHA trong task này. UC-01 xác thực email 24h không đổi.

## Contract và boundary

- BR-001–004, AUTH-009/012, FR-01, UC-01/02. Email login dùng Identity SignInManager, kiểm tra trạng thái/quyền hiện tại trong DB; không nhận role từ client. Default deny; lỗi login chung 401, 5 lần sai khóa 15m.
- Application PasswordRecoveryUseCases phối hợp input validation + ports. IdentityInput dùng chung password/email policy UC-01 (8–128, upper/lower/digit/special, confirmation). API thin endpoints, CSRF/limits. Infrastructure PasswordRecoveryAccess và SMTP adapter, DataProtectorTokenProvider riêng 30m; default 24h không đổi. Fragment URL bị xóa sau khi đọc, không lưu raw token. Mail gửi sau commit, SMTP failure không rollback reset.
- Reset chỉ cho email đã xác thực, eligible Learner và M0 verified email accounts (giữ legacy grants); Teacher bị loại trừ. Locked account có thể reset nhưng lockout vẫn theo Identity; không đổi suspension/grants. Admin MFA/recovery policy riêng trước public. Unknown/unconfirmed/suspended/account-throttled forgot trả 204; invalid syntax 400. IP và account 3/15m; reset 12/min/IP. Account throttle keyed eligible UserId, in-process; restart reset counters; distributed limits và SMTP timing side-channel là public gates, không cam kết constant-time.
- Identity ResetPasswordAsync kiểm tra stamp, purpose, expiry; EF update atomically PasswordHash/SecurityStamp bằng ConcurrencyStamp. Racing stale update trả 400 generic. Tất cả reset token cùng stamp cũ mất hiệu lực. SMTP notice best-effort, chưa outbox; lỗi delivery không được retry password change đã commit.
- Cookie lifetime cố định 8h/30d, no sliding, HttpOnly/SameSite=Lax/Secure ngoài Development. OnValidatePrincipal kiểm tra stamp/eligibility mỗi request, không renew. Cookie cũ bị từ chối ở request kế tiếp, không hủy request đã in-flight. Logout xóa cookie hiện tại, chưa server-side session registry. Legacy ticket age bị giới hạn theo policy mới. Dynamic permissions tiếp tục đọc từ DB.
- Không bảng/dependency/migration mới. Persistent private Data Protection key ring UC-01 vẫn bắt buộc. Public deployment guard giữ nguyên.
- Native Auth Modal login/register, forgot/resend; focus trap, Escape, focus restore, responsive. Confirm/reset mở route riêng; không auto-login. Không fake social/legal links.
- DOD src/, tests/, docs/ + client/. PR tiếng Việt, không đổi main trực tiếp.

## Verification plan

| ID | Check |
|---|---|
| UC02-T01 | Application invalid email/password/mismatch/token, generic no delivery, success notice |
| UC02-T02 | HTTP verified login, normal/persistent cookie, unconfirmed/suspended/locked deny, CSRF |
| UC02-T03 | Forgot valid/unknown/unconfirmed, IP/account throttles |
| UC02-T04 | Purpose/account binding, tampered/replay, concurrent reset one winner |
| UC02-T05 | Reset link/session qua restart; old password/cookies denied, unrelated account/roles preserved |
| UC02-T06 | Password changed mail, no auto-login, logout |
| UC02-T07 | Expiration policy/provider; actual elapsed 30m and 8h boundary nếu môi trường hỗ trợ |
| UC02-T08 | UC-01/M0/UC-04 regression, EF consistency, format, TS/Vite |
| UC02-T09 | Modal browser 320/768/1280, keyboard/focus/Escape, catalog state, direct email links |

Run Release build/tests/EF consistency, npm ci/typecheck/build, isolated SQL/Mailpit `tests/uc02_authentication.py`, UC01 and M0 workflow. See README. Không production DB. Kết quả thực tế ghi trong verification.md và PR; chưa claim pass.

## UC-02 — 03/12/2026, PR #10

- [CI bản tích hợp UC-18/UC-05](https://github.com/lehs-dev/EStudyV3/actions/runs/46987001817): Release build, **65/65 .NET tests** (18 Domain, 45 Application, 1 Architecture, 1 Infrastructure), EF consistency, TypeScript/Vite build đều đạt. Infrastructure test xác nhận cấu hình provider 30m, wrong purpose/security stamp và expired validation với test-only negative lifetime; không đợi mốc 30 phút thực.
- [SQL/Mailpit trước tích hợp UC-05](https://github.com/lehs-dev/EStudyV3/actions/runs/46986060960): migrations, UC-02, UC-01, M0/UC-04 regression đạt; kiểm tra concurrent reset exactly one winner, token replay/binding/purpose, API restart, email changed notice, old password/cookies denied, role preserved, unrelated session, CSRF, IP/account limit, suspended/locked deny. Cookie thường nonpersistent, Remember Me expiration gần 30d.
- [Runner bản tích hợp UC-05](https://github.com/lehs-dev/EStudyV3/actions/runs/46987001793): targeted formatter `--verify-no-changes` đạt (file C# thuộc PR, không generated); Playwright/Chromium với API mock đạt 320/768/1280px, modal focus/Escape/restore, chuyển tab, password matching/visibility, Remember Me, forgot/reset/confirm deep links và giữ search. Bản tích hợp UC-05: UC-02/UC-01 SQL đạt, M0 dừng ở fixture sáu login chạm 429; đã thay bằng sáu cookie jar độc lập của cùng synthetic authenticated account với CSRF riêng. Không nới rate limit hoặc bỏ race.
- Bản code kiểm chứng: `34eb59d`; các commit sau chỉ cập nhật bằng chứng tài liệu. No migration new; migration UC-18/UC-05 từ main giữ nguyên. Temporary runner workflows không thuộc feature PR. Không kết nối Cloud của reviewer/production.
- Chưa đo elapsed boundary đúng 30m/8h/30d; browser mock API không thay full browser-to-live-DB E2E. SMTP notification best effort, no outbox; per-account/IP throttle single-process, mất counter khi restart; timing side-channel, pre-account-takeover UC-01, persistent key store operational assurance/at-rest protection, admin MFA/recovery, Teacher provisioning, audit và session registry còn public gates. Public guard giữ nguyên.

- [SQL regression sau sửa fixture](https://github.com/lehs-dev/EStudyV3/actions/runs/46987482019): Lần chạy cuối sau sửa fixture đã đạt toàn bộ SQL/Mailpit UC-02, UC-01 và M0/UC-04/UC-05, gồm sáu enroll concurrent. [CI sau sửa fixture](https://github.com/lehs-dev/EStudyV3/actions/runs/46987483152) đạt.

## Review fixes — PR #10 (review `e1f1f13`)

- P2 login race: single-flight thuộc Workspace, synchronous ref giữ từ trước CSRF/login POST đến sau reconciliation /auth/me. Escape/X/chuyển tab không hủy request hoặc giải phóng khóa; modal mở lại hiển thị pending và không submit thêm. Thành công đóng modal và cập nhật actor; thất bại hiển thị lỗi, cho retry. Không dựa vào AbortController hoặc chỉ bỏ qua response vì browser có thể đã xử lý Set-Cookie.
- P2 stale logout: 204 hoặc 401 từ logout cùng chuyển về Guest, xóa actor/quyền/course/enrollment/topics và vô hiệu hóa private GET đang chờ; 403/429/5xx/network vẫn báo lỗi, không giả thành công. Không đổi backend/TTL/migration.
- UC02-T10: hold login A, close/reopen/switch tab, force submit B while pending; chỉ A được gửi, success đồng bộ A; failed A unlock, B retry thành công. UC02-T11: logout lỗi 503 giữ session, logout 401 xóa session/quyền/data; private GET về muộn không làm sống lại dữ liệu A khi B đăng nhập. Browser mock API; không thay backend integration.

### Review PR #10 — P2 session races

- [CI review fix](https://github.com/lehs-dev/EStudyV3/actions/runs/46989314977) at `34ab945`: Release restore/build, 65/65 .NET tests (18 Domain + 45 Application + 1 Architecture + 1 Infrastructure), EF model check and frontend build passed.
- [Chromium review regression](https://github.com/lehs-dev/EStudyV3/actions/runs/46989321388): npm ci/typecheck/build and all six browser checks passed (baseline modal and new session races at 320, 768, 1280px). UC02-T10/T11: held A login across Escape/reopen/tab switch; prevented B POST even with forced submit; success reconciles actor A; failure unlocks retry B; logout 503 preserves session, logout 401 clears session/permissions/private data; late A enrollment GET cannot reappear under B.
- Review follow-up changes only client, tests and docs; no backend or migration change. Prior SQL/Mailpit evidence remains recorded above; not rerun in this frontend-only follow-up. Reviewer reported 16 full-solution formatter diagnostics; no unrelated C# formatting in this fix. Actual elapsed TTL boundaries and live-API browser E2E remain unverified. No merge performed.
