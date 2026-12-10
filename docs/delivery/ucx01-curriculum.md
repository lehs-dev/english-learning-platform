# UC-X01 — Lộ trình học tập

Curriculum ghép bài ngữ pháp, bài gõ câu và nhóm từ vựng vào các chương có thứ tự. Mỗi lộ trình có logical `PathId` và một số phiên bản. Catalog liệt kê bản Published mới nhất theo PathId. Chọn lộ trình là thao tác riêng với `expectedAccountId` và `expectedSelectionId`. SQL Server giữ một lựa chọn hiện tại trên mỗi Learner, đánh dấu thời điểm kết thúc lựa chọn cũ và ghi lựa chọn mới trong cùng transaction. Learner vẫn có thể mở đường dẫn phiên bản cũ mình từng chọn và đọc tiến độ đã ghi.

Chương và hoạt động được kiểm bên trong đúng phiên bản. Learner chỉ có thể mở hoạt động qua lộ trình đang chọn. Lesson reference ghim physical CourseVersion và Lesson. Supersession vẫn cho phép mở phiên bản cũ nếu Learner có Enrollment tương ứng. Nhóm từ ghim đúng collection, group và canonical senses đang được phép đọc. Deep link chỉ phân giải đích. Learner xác nhận ghi danh khi cần, rồi dùng cùng Session API và Progress từ committed facts. Lộ trình đề xuất hoạt động khả dụng chưa hoàn thành đầu tiên theo thứ tự chương và bài. Thực hành nhóm từ chưa tạo completion fact riêng.

Migration `20261204082624_AddVersionedCurricula` thêm composition, chapter, typed item và selections, với khóa ngoại hai cột ở cả Lesson và VocabularyGroup. Khi database có composition, downgrade bị từ chối để giữ lựa chọn và lịch sử. Đọc [ADR-0004](../architecture/decisions/0004-curriculum.md) cho policy. Emergency takedown và Daily Plan còn phần triển khai riêng.

## Dữ liệu demo Development

Chuẩn bị SQL Server localhost và database riêng tên bắt đầu bằng `EStudyM0Demo`. Migrate và seed [từ vựng gốc](demo-vocabulary.md). Qua Studio và Admin review, xuất bản hai course A1 độc lập chứa một lesson gõ câu và một lesson trong course gắn `grammar`. Giữ GUID của mỗi version và lesson từ Studio. Chạy với connection string của database demo.

```sh
export DemoCurriculum__SentenceVersionId='<ID phiên bản bài gõ câu>'
export DemoCurriculum__SentenceLessonId='<ID bài gõ câu>'
export DemoCurriculum__GrammarVersionId='<ID phiên bản bài ngữ pháp>'
export DemoCurriculum__GrammarLessonId='<ID bài ngữ pháp>'
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http -- --seed-demo-curriculum
```

Lệnh kiểm đúng publication A1, lesson và nhóm từ do EStudy biên soạn, sau đó tạo **Tiếng Anh hằng ngày**. Chạy lại với cùng các reference giữ nguyên composition. Gọi lệnh đồng thời được tuần tự hóa theo SQL transaction. Lệnh chỉ hoạt động trong Development với SQL Server loopback và database demo.

## Kiểm thử

Build Release, migrate database mới `EStudyM0DemoCurriculum` và chạy SQL Server, Mailpit và cài dependency Vite/Chromium theo [README](../../README.md).

```sh
python3 tests/e2e17_curriculum.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0DemoCurriculum --screenshot-dir /tmp/e2e17
```

Fixture xuất bản học liệu qua HTTP thật. Hai phiên bản composition được thiết lập trong SQL cô lập để kiểm chuyển phiên bản, authorization, rollback và mở lại tài nguyên. Lệnh seed Development được kiểm riêng qua cùng API.

Local đạt 415 xUnit, Release, TypeScript/Vite và EF không drift. E2E-17 đạt SQL Server/HTTP/Chromium 390/1280 px, gồm chọn và đổi lộ trình qua UI, exact scope, race khi đổi version, giữ pin v1 và mở cùng lesson từ các entry points. Seed Development từ chối sai môi trường và lesson khác parent, hai lần chạy đồng thời chỉ tạo một composition. Script delta idempotent chạy hai lần trên database đã có dữ liệu, giữ hash năm bảng hiện hữu. Downgrade có composition bị từ chối, giữ checksum lựa chọn và migration history.
