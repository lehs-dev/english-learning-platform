# UC-X04 — Bộ từ vựng

Learner đã hoàn thành hồ sơ có thể tìm bộ từ qua tiêu đề, CEFR và chủ đề, mở nhóm bằng deep link và học bằng Flashcard, Recall hoặc Recognition. Disclosure của thẻ, câu trả lời Recall và lựa chọn Recognition thuộc lượt luyện hiện tại. Tự lưu một nghĩa dùng chung `POST /vocabulary/{entryId}/add` với Bank và Dictionary, kèm `expectedAccountId` và CSRF. Cùng một sense đi qua nhiều nhóm vẫn chỉ có một Bank item. SRS vẫn áp dụng P-05/v1 cho mục đã lưu.

SQL Server lưu `VocabularyCollections`, `VocabularyGroups` và `VocabularyGroupEntries` từ migration `20261204081551_AddVocabularyCollections`. Membership ghim canonical entry ID và thứ tự trong nhóm. Chỉ collection Published được đọc. `groupId` phải thuộc đúng slug. Group lọc nguồn được duyệt và sense đã retire trước khi phân trang. Lát hiện tại dùng bộ văn bản EStudy viết và bật qua [seed Development](demo-vocabulary.md), với attribution công khai trên sense. Quyền audio thuộc tuyến media. Khi DB đã có bộ từ, migration chặn downgrade làm mất membership.

## Kiểm thử

Chạy `dotnet test EStudy.slnx -c Release --no-build` và `npm --prefix client run build`. Sau khi migrate database `EStudyM0DemoCollections` mới trên SQL Server local, chạy `python tests/ucx04_collections.py --sql-container <container> --database EStudyM0DemoCollections --screenshot-dir <thư-mục>`. E2E-19 kiểm authorization, lọc CEFR và topic trên cùng nhóm, scope, rights, shared Add, SRS, tương tác trình duyệt và trạng thái sau reload.

Kiểm chứng 04/12/2026 đạt 402 xUnit, build Release, TypeScript/Vite và EF không drift. SQL Server/HTTP và Chromium 390/1280 px đạt, kể cả Back/Forward, mở thẳng deep link, và dùng lại Bank item sau khi ôn chuyển stage 0 sang 1. Script idempotent từ `20261203201826_AddGovernanceAuditLogs` chạy hai lần trên DB UC-12 có 15 sense, 3 Bank items và 1 ReviewLog. Hash của cả ba bảng giữ nguyên sau migrate và seed. Downgrade khi đã có collection bị từ chối và giữ 16 membership cùng migration history. Workflow `retention` chạy E2E-19 và lưu ảnh ở artifact `e2e19-collections-actual-api`.
