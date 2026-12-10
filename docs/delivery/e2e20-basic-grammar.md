# D07 — Ngữ pháp cơ bản

Trang `/learn/grammar` lọc khóa học đã xuất bản theo CEFR và chủ đề `grammar`. Chi tiết `/learn/grammar/{courseVersionId}` gọi public preview với bộ lọc `topic=grammar`. URL ghim đúng physical version. Catalog và preview công khai chỉ đọc publication đang mở. Learner đã ghi danh bản cũ vẫn mở lesson từ Tiến độ sau khi khóa học xuất bản bản mới. [UC-24](uc24-versioning.md)

Learner đã hoàn thành onboarding đọc Enrollment của chính mình theo đúng version. Khi đăng ký từ Grammar, request gửi `expectedAccountId` cùng CSRF. Giao diện chạy Study, Practice và Test bằng cùng Session API, exercise renderer, required ACK và scoring engine. Sau khi mở phiên từ Grammar, nút **Về bài ngữ pháp** quay lại bài đã chọn và tải lại tiến độ.

Trạng thái bài được tính từ lesson progress. **Đã đạt** phản ánh từng đạt trong version đã đăng ký. **Đã hoàn thành** có result khi trước đó chưa đạt. **Đang học** có phiên mở trên cùng Enrollment và Lesson. **Chưa học** áp dụng khi chưa có các fact này. Trang hiển thị lỗi riêng nếu đọc trạng thái thất bại.

## Kiểm thử

Build Release, migrate một DB SQL Server mới có prefix `EStudyM0Grammar` và khởi động SQL Server/Mailpit theo [README](../../README.md). Suite dùng Vite và tự khởi động API Development.

```sh
python3 tests/e2e20_grammar.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0Grammar --screenshot-dir /tmp/e2e20
```

Fixture tạo hai khóa A1/A2 tự biên soạn từ HTTP Studio, gửi duyệt và xuất bản bằng các tài khoản độc lập. Câu hỏi gồm MCQ, fill-blank và typing với hướng dẫn bắt buộc xác nhận. Suite dùng khóa gắn topic khác để thử giới hạn của direct URL và hai Learner để kiểm scope tiến độ.

Local đạt 404 xUnit, Release, TypeScript/Vite và EF không drift. E2E-20 qua SQL Server, HTTP và Chromium ở 390/1280 px. Ta thấy bốn trạng thái trên UI, kiểm Complete thiếu ACK, 409 khi enrollment mang tài khoản cũ và 404 khi đọc tiến độ khác owner. Ca SQL xác nhận từng đạt vẫn giữ qua lần học lại điểm thấp và mọi kết quả cũ giữ nguyên sau khi publication chuyển. Demo Grammar hiện dùng fixture cách ly trên database thử nghiệm. Seed cho demo tích hợp cần bổ sung cùng lộ trình và các nội dung liên quan.
