# UC-04 — Khám phá khóa học theo Topic

Base main: `6830f277900c284c5d2427775622402dc45ba171`. BR-012, FR-03, UC-04, UC-03 onboarding gate. Không đổi schema hoặc public projection, không thêm quyền, không tạo enrollment/session/profile khi đọc.

- GET /api/v1/catalog: topic tùy chọn, một slug từ Topic.Catalogue (grammar, vocabulary, speaking, listening, reading, writing, pronunciation, travel). Trim và không phân biệt hoa thường; bỏ trống là không lọc. Slug sai/không có trong danh mục trả 400 content.invalid_topic; topic hợp lệ không có kết quả trả 200 empty. Đây là quy ước đồng nhất với validation topic authoring hiện hành.
- AND title/level/topic trên version Published trước count; EXISTS VersionTopics, không nhân đôi version. Order PublishedAt DESC, Id ASC; 30/page, page clamp 1–1000; trang ngoài phạm vi vẫn giữ total và totalPages. Không hứa snapshot giữa nhiều request khi dữ liệu thay đổi đồng thời.
- Guest và Learner chưa onboarding được GET catalog/preview; preview lesson titles only. Enrollment/session vẫn theo guard hiện hành. Selector dùng danh mục sẵn có của Studio, reset tất cả filter và page, filter tồn tại trong Workspace qua Auth Modal và login/onboarding navigation.
- CI: xUnit và frontend build, SQL Server HTTP fixture và Chromium mock API. Chạy với database EStudyM0 riêng đã migrate và Mailpit loopback: `python3 tests/uc04_catalog.py --sql-container <container> --database EStudyM0UC04`. Browser: `npm run preview -- --host 127.0.0.1` trong client, `python3 tests/uc04_browser.py` (Playwright Chromium).
- Kết quả thực tế: chưa xác minh tại thời điểm tạo commit; xem Actions trên head của PR. Không suy diễn các kiểm tra cũ là đã pass.

## Chromium qua API thật trên Wave 0

Job `sql-http (uc04)` giữ các assertion HTTP/SQL và chạy thêm Chromium qua proxy Vite cùng origin với Development API. Cùng fixture SQL Server cô lập kiểm search + level + topic, số lượng/phân trang, preview allowlist, empty state, 390px/1280px và thiếu học liệu ẩn trong response. Sau browser run, script kiểm không có LearningProfile, Enrollment, Session hoặc SessionStartRequest. Job lưu hai ảnh EStudy từ fixture tổng hợp. Browser mock cung cấp thêm các ca server-error/retry và auth navigation.

## G-01.1/G-01.2 Guest landing and sentence demo (candidate)

Landing on Guest root reuses the current public catalog, grammar navigation, Teacher discovery and registration modal. The single original EStudy typing example uses the shared ActivityRenderer with an explicitly local answer check, not the authenticated Learning Engine or private rubric; no API call, enrollment, session, attempt, completion, profile or XP. Retry resets the component. FAQ uses native details/summary; legal copy/footer remain subject to D16/public-release approval. The actual UC04 SQL/HTTP/Chromium suite now covers wrong/correct/reset, keyboard submission and FAQ, register modal, catalog anchor and no learning writes at 390/768/1280. Authenticated feature behavior unchanged. Results pending exact-head CI; do not mark G-01.* Verified on authored tests alone.
- [First Guest live job](https://github.com/lehs-dev/EStudyV3/actions/runs/47507894627/job/145636260186) built successfully and reached wrong-answer feedback; retry locator failed after textarea value changed. Assert initial label, then locate the unique textbox by role in the named demo region across updates. Keep keyboard, correct/retry, navigation and SQL no-write assertions; no runtime change. Exact-head rerun required.
