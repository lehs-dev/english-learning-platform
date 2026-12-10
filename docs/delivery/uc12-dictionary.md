# UC-12 — Tra từ điển (lát cắt đọc, Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`. Branch: `uc12/dictionary-search-20261203-1420`. Phối hợp [#30](https://github.com/lehs-dev/EStudyV3/issues/30) với UC-10/11/21. Không phải trạng thái hoàn thành UC-12.

## Acceptance / contract tạm

- UC-12 / FR-09 / BR-017: Learner đủ điều kiện theo LearnerOnboarding.RequireCompletedAsync, actor server, GET search/detail authenticated và Cache-Control: no-store. UI/API dùng chung onboarding guard UC-10; đây là lựa chọn đồng bộ scope hiện hành. Không dựa vào role từ client.
- GET /api/v1/dictionary?q=...&limit=20: tiếng Anh ban đầu, prefix, raw/normalized tối đa 200 UTF-16 code units, NFC/lower invariant, trim, collapse ASCII spaces theo UC-10 head deff5019a2712599fb8268b23a2a67acd885a575, hỗ trợ chữ/số/dấu nối/apostrophe; thiếu hoặc sai → 400 dictionary.invalid_query. limit 1–50, mặc định 20; đọc tối đa limit+1 tại adapter, trả accountId/items/hasMore. Adapter phải order ổn định normalized term/sense key/ID, không trả retired. No-result 200 items=[]; adapter unavailable → 503 dictionary.unavailable, không giả no-result.
- GET /api/v1/dictionary/{entryId}: ID (public field id, như VocabularyEntryDto) của một canonical sense theo physical data dictionary M4 (UQ LanguageCode+NormalizedTerm+SenseKey), không gom các nghĩa thành một ID. 404 missing; trả displayTerm, meaning, POS, IPA/example tùy có, source/license/attribution (evidence nội bộ không serialize ra DTO). Wire fields dùng cùng canonical ID và vocabulary fields UC-10 #48; UC-12 giữ evidence nội bộ, đề nghị UC-10 không expose reference nội bộ nếu có dữ liệu nhạy cảm. Audio tùy có; chỉ chấp nhận path cùng origin với GUID asset (dự kiến, chờ UC-21 thống nhất endpoint); thiếu rights/audio lỗi → IPA fallback, không autoplay. Không có asset thật.
- P-14 chưa duyệt nguồn: adapter runtime fail closed 503; không gọi provider, không scrape, không ingest, không bật synthetic fixture runtime. Fixture tự viết trong test, không sao chép từ điển/audio. Kiểm metadata bắt buộc là defense-in-depth, không thay cho evidence approval. Chủ dự án cần duyệt provider/dataset, license/version, quyền lưu và hiển thị IPA/meaning, attribution, quyền audio riêng (accent, tác giả, checksum/evidence), fixture. Không gửi query đến bên ngoài.
- BR-030/031: UC-10 sở hữu schema, shared save command/endpoint, transaction và SQL uniqueness (UserId, EntryId); UC-12 không tạo store/route ghi cạnh tranh. Đã đọc UC-10 #48 head deff5019a2712599fb8268b23a2a67acd885a575 và xác nhận ở #28/#30/#48: POST /api/v1/vocabulary/{entryId}/add {expectedAccountId}, trả LearnerVocabularyDto gồm revision, policy P-05/v1; stage 0 due now, retry không reset. UI gọi đúng endpoint UC-10, kiểm entryId phản hồi, cookie + CSRF qua api helper. Mock browser kiểm request/retry/failure, nhưng route thật chưa có trên main; runtime adapter đang khóa nên không sinh dữ liệu giả hoặc báo lưu thành công. Chờ migration/adapter UC-10, P-14 và xác nhận tích hợp bank refresh.
- Không migration, không DB writes, không có transaction UC-12 trong lát cắt đọc. Khi tích hợp phải chứng minh race/retry, scope, rollback trên SQL Server, migration fresh/upgrade nếu thay schema UC-10.

## Kiểm thử

Head trước db76f7a6349e55d57e8e9a7fd58b47cf6dcc6926: [push verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47058650528) và [Chromium mock](https://github.com/lehs-dev/EStudyV3/actions/runs/47058650545) xanh; head mới cần kiểm lại. Trước đó browser lỗi do runner Ubuntu 26.04, đã pin Ubuntu 24.04, không bỏ assertion.

| Acceptance | Test |
|---|---|
| Validation, NFC, bounds | DictionaryUseCaseTests |
| Nhiều nghĩa, distinct ID, no-result/detail, attribution | DictionaryUseCaseTests |
| Missing license, missing/invalid audio, controlled adapter failure | DictionaryUseCaseTests |
| Learner eligibility | DictionaryUseCaseTests (port fake, deny ineligible/incomplete; chưa chứng minh HTTP SQL) |
| Save dedup/scope | Browser mock kiểm route/body/retry cùng sense; SQL race/ownership thực chờ UC-10 |
| Chromium search/detail/save/no-result, audio fallback, adapter 503, logout | tests/uc12_browser.py, mock API fixture tổng hợp; CI riêng uc12-browser; không chứng minh HTTP/SQL thật |

CI thêm workflow Chromium mock độc lập (ubuntu-24.04 vì Playwright 1.51 không hỗ trợ ubuntu26.04-x64 trên runner ubuntu-latest) để không xung đột CI SQL PR khác. CI giữ verify hiện có: restore, Release build/test, EF drift và client build. Không claim pass cho tới khi có Actions đúng head. Giữ Draft vì chưa có P-14 và save integration.

## Candidate hợp nhất

Source #41 tại `6fcddfe` giữ route bounded và shared Add. Candidate bật adapter SQL Server cho lexicon tự biên soạn đã seed bằng Development CLI. Dictionary dùng cùng ID và bộ chuẩn hóa như Vocabulary, áp prefix tiếng Anh và lọc retired trước khi lấy tối đa limit+1. DTO giữ source, license và attribution. Catalog hiện chỉ cung cấp text và ví dụ đã biên soạn. Audio, provider bên ngoài và quick lookup overlay còn chờ các lát liên quan. [Lexicon và lệnh seed](demo-vocabulary.md)

Learner mở `/learn/dictionary?q=&sense=` trong navigation sau onboarding. Search/deep link, Back/Forward và reload giữ mục đã chọn. Nút lưu gửi ID nghĩa chính xác tới UC-10. Retry giữ một bank row và schedule. Nếu tài khoản đã đổi, client bỏ dữ liệu cũ và server từ chối Add với expectedAccountId cũ.

Release build 0 lỗi/cảnh báo, 380 xUnit, TypeScript/Vite và EF drift đạt. `tests/uc12_dictionary_live.py` qua SQL Server, HTTP và Chromium 390/1280 px trên DB Development fresh. Ca kiểm gồm scoped access, quyền nội dung, nghĩa retired và ngoại ngữ, audio chưa có quyền, exact-sense Add/retry sau rating, bank/due, điều hướng và stale cookie. Mock contract riêng đạt 320/768/1280 px, gồm trạng thái lỗi audio và source unavailable. CI retention upload ảnh fixture actual API.
