# Kế hoạch tích hợp V6.2 — local 16 GB

## Baseline
Source V6.2 đã import trực tiếp tại docs/estudy-demo-v6.2/ (115 file gốc khớp manifest Git blob, thêm 1 lockfile do chủ dự án bổ sung). Không cần ZIP/placeholder. [REFERENCE-STATUS](../estudy-demo-v6.2/REFERENCE-STATUS.md). Baseline main V3 3ae2f6e90ab3baf494187f91826ed2bad2d2b6bb, PR #56. CI trước merge là lịch sử, không chứng minh V6.2 tích hợp. JS test reference 80/80 chạy lại tuần tự; Vite build/.NET/SQL runtime chưa xác minh tại thời điểm chuẩn bị.

## 0. Rào RAM và baseline nhẹ
Đọc root AGENTS, DEMO-FIRST, RESOURCE-LIMITS-16GB, checklist. Kiểm git status, SDK, Node, RAM, SQL/Docker, port/process. Không full CI/act local. Reference npm ci/build/preview tuần tự rồi tắt server; xem screenshot gốc và so desktop/mobile. Backend build API project, một SQL local. Ghi blocker, không lặp vô hạn.

## 1. Adopt UI
Đọc README, SCOPE-MAPPING, docs/V6.2-SELF-STUDY.md, AGENT-INTEGRATION-V6.2.md, ROUTE-MAP, API-CONTRACT, QA và source. API/ERD demo chỉ đề xuất. Adopt src/public/index và dependency lock phù hợp vào client/; reference React 18/Vite 5, V3 React 19/Vite 7; chọn bộ nhất quán. Giữ CSS/JSX/mascot/assets/routes; proxy /api → localhost:5080, client 5173, auth cookie/CSRF. Thay mock service từng slice; không fallback giả.

## 2. Vertical slices
- Guest/Auth/Profile/Home/DailyPlan/Curriculum: /api/v1/auth, /profile, /learner-home, /daily-plan, /curricula, /catalog.
- Learning: Session/Enrollment/Lesson nếu phù hợp; nếu Self-study mapping tốn công, module nhẹ riêng. Study/Practice/Test khác Interaction Mode. Chấm server, đồng bộ XP/progress; tránh double submit. Typing copy/listen/translate, Grammar instruction/MCQ/fill.
- Vocabulary: /vocabulary/entries, /collections, /due, /{id}/review, /dictionary. ReviewSchedule P-05/v1 nếu thuận tiện; Entry.Id/sense ổn định, saved bank, sets CRUD nếu cần, Owl. Không import account/progress giả.
- IPA/local record; Reading bilingual/comprehension/translation; Video 3 MP4/6 VTT local, transcript/cue/quiz/dictation/shadowing. TTS/mic fallback; không AI grade. Media V3 hoặc clip tổng hợp local có quyền. Không chấm bịa.
- Teacher/Admin: dashboard, account, course/lesson/exercise CRUD, roster, assignment, review/publish, moderation, stats. Tận dụng V3, đơn giản workflow khi cần. Payment/refund/email/notification mô phỏng có nhãn. Không dead button luồng chính; peripheral deferred ghi rõ.
Xác minh endpoint/request/response thực tế trong Program.cs và endpoint classes. Cho phép DTO/API theo màn hình.

## 3. Seed/reset
Một SQL Server local thật. Cho phép schema/reset theo policy, seed đủ 3 role, 6 module, course, lesson, từ, due review, history/XP, assignment, pending/published/moderation. Seed deterministic/reproducible, authored data catalog.js/content.js, stable IDs. Không ép số lượng lớn. Runbook lệnh start/reset/seed cụ thể, guard local target.

## 4. Demo freeze
Build API/client tuần tự, focused tests, smoke từng role/luồng chính, refresh/restart/media/responsive. Một rehearsal đầy đủ và lặp phần lỗi nếu đủ RAM; không full matrix. Ghi PASS/FAIL/SKIP, quyết định, hạn chế; runbook/credentials giả/walkthrough/checkpoint. Không tự merge/archive.
