# Kết quả kiểm thử thực tế — V6.0

## Tổng hợp

| Kiểm tra | Actual | Bằng chứng / giới hạn |
|---|---|---|
| V5.1 baseline model | 16/16 PASS | Chạy lại trên nguồn gốc trước sửa |
| `npm test` V6.0 | **57/57 PASS, 0 FAIL, 0 SKIP** | Node v22.16.0 / npm 10.9.2; `test-output.txt` là TAP log lần chạy cuối. 16 test cũ + 41 mới |
| Cú pháp JS/JSX | **27/27 file, 0 syntax diagnostics** | TypeScript `transpileModule` cho toàn bộ `src` JS/JSX; `syntax-output.txt`; không phải bundler/module/runtime test |
| `npm install --fetch-retries=0 --fetch-timeout=10000 --no-audit --no-fund` | BLOCKED | DNS `EAI_AGAIN` với npm registry; không tải được dependency Vite/React |
| `npm run build` | BLOCKED | `vite: not found` (dependency chưa cài); `build-output.txt` |
| `npm run dev` | BLOCKED | `vite: not found`; `dev-output.txt` |
| Browser | NOT RUN | Đã thử harness QA transpile tạm bằng thư viện React có sẵn trong môi trường, không phải production build. Chromium chặn localhost `ERR_BLOCKED_BY_ADMINISTRATOR`. Không xác nhận UI runtime; không có screenshot |
| UI/UX 1440/768/390, console, reload/cross-tab, tất cả role | NOT RUN | Cần chạy ở máy có npm registry/trình duyệt. CSS responsive có trong source nhưng không có bằng chứng visual |
| Self-study regression toàn module | NOT RUN | Giữ source và chạy 16 test model cũ; chưa đủ chứng minh UI không regression |

## Phạm vi 41 test mới

38 scenario ID gắn với phần model của bảng yêu cầu; `TC-REG-02` chỉ manual. 3 test thêm: legacy collection publish/guard, context reuse khác chủ, essay double submit. Kết quả từng ID nằm ở `TEST-CASES.md` và `test-output.txt`. Các assertion có thể chỉ bao phủ một phần expected (ví dụ TC-REG-01 chỉ đăng ký, TC-SCH-03 kiểm entitlement, TC-RELOAD-01 serialize chứ không trình duyệt, TC-REPORT-01 ledger). Không báo 39/39 acceptance PASS.

## Cách nghiệm thu tiếp ở máy nhóm

```sh
npm install
npm test
npm run build
npm run dev
```

Mở `/` và `/admin` trên cùng origin, reset seed, chạy checklist `TEST-CASES.md` theo README. Kiểm browser console và network, responsive và mọi role; đánh dấu actual và lưu ảnh/screenshot khi chạy thật. Không bỏ qua case thiếu ở `GAPS.md`. Không coi test model là chứng minh an toàn server hoặc đồng bộ transaction nhiều tab.
