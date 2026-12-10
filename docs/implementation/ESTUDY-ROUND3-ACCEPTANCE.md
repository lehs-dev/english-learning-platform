# Checklist nghiệm thu EStudy vòng 3

Chạy stack Academic Demo trên máy trình diễn bằng tài khoản mẫu. Ghi ngày, commit, trình duyệt, hệ điều hành và kết quả, kèm ảnh hoặc log khi có lỗi. Dùng SQL Server demo chuyên dụng theo runbook. [Hướng dẫn khởi động](../integration/ACADEMIC-DEMO-RUNBOOK.md)

## Ca cần người nghiệm thu

| Kiểm tra | Thao tác | Kết quả mong đợi | Trạng thái |
| --- | --- | --- | --- |
| Giọng hệ điều hành trên Chrome | Chọn Anh–Anh rồi Anh–Mỹ ở hồ sơ Learner trên máy có hai giọng. Phát từ mẫu ở Luyện phát âm, rồi tải lại và phát ngay. | Âm thanh phát bằng giọng tiếng Anh theo cấu hình khi hệ điều hành có giọng đó. | Chờ kiểm thiết bị thực tế |
| TTS không có giọng phù hợp | Dùng máy hoặc cấu hình Chrome thiếu giọng. Thử Nghe mẫu, sau đó mở bài video có tài nguyên đóng gói. | Có thông báo khi TTS không dùng được. Video, bài đọc và lời thoại còn mở được. | Chờ kiểm thiết bị thực tế |
| Microphone thật | Từ chối quyền ở lần đầu. Sau đó cấp quyền, đọc một câu, dừng, nghe lại. Chuyển bài và thu lần nữa. | Thông báo rõ khi quyền bị từ chối. Nghe được bản ghi khi cấp quyền. Sau chuyển bài cần thu mới. | Chờ kiểm thiết bị thực tế |
| Media trên máy trình diễn | Mở video tự học, đổi phụ đề Anh/Việt, tắt và bật lại. Mở audio/video của khóa đã ghi danh. | Có tiếng, ảnh, phụ đề và lời thoại đúng tài nguyên. | Chờ kiểm thiết bị thực tế |
| Kiến trúc trong biên bản môn học | Đối chiếu yêu cầu với React/Vite và ASP.NET Core Minimal API dùng SQL Server. | Ghi xác nhận của giảng viên hoặc yêu cầu điều chỉnh cụ thể vào biên bản. | Chờ xác nhận MVC |

Chromium headless dùng danh sách giọng, nguồn âm thanh và thiết bị mô phỏng để kiểm quyền mic, phụ đề tải chậm và fallback.

## Ma trận tự học

| Module | Chế độ nội dung và loại câu hỏi | Hình thức đã chạy qua HTTP trên SQL |
| --- | --- | --- |
| Gõ câu | Gõ lại, nghe chép, dịch sang Anh · nhập văn bản | Study và Practice cho cả ba. Test cho nghe chép và dịch. API từ chối Test gõ lại. |
| Ngữ pháp | Trắc nghiệm · chọn đáp án. Điền từ · đúng một chỗ trống, nhập văn bản. | Study, Practice, Test cho cả hai. |
| Phát âm | Nghe và nhại · xác nhận. Phân biệt âm · chọn đáp án. | Study và Practice cho cả hai. Test cho phân biệt âm. API từ chối Test nghe và nhại. |
| Đọc và Dịch | Đọc · xác nhận. Đọc hiểu · chọn đáp án. Dịch · nhập văn bản. | Study và Practice cho cả ba. Test cho đọc hiểu và dịch. API từ chối Test đọc. |
| Video | Nghe chép và dịch · nhập văn bản. Chọn nghĩa · chọn đáp án. Nhại · xác nhận. | Study và Practice cho bốn chế độ. Test cho nghe chép, dịch, chọn nghĩa. API từ chối Test nhại. |
| Từ vựng | Flashcard · xác nhận. Chọn nghĩa · chọn đáp án. Gõ từ · nhập văn bản. Ôn đến hạn · tự đánh giá SRS. | Học và luyện thẻ, chọn nghĩa, gõ từ. Test cho chọn nghĩa và gõ từ. Ôn từ theo luồng SRS riêng. |
| Lộ trình | Điều hướng tới nội dung và hiện tiến độ | Dùng phiên của module đích. Chromium kiểm trang lộ trình. |

Mỗi tổ hợp dùng một bài đại diện. Test đọc lại kết quả theo module, hoạt động và mode. Hai phiên HTTP kiểm bắt đầu cùng phiên, trả lời đồng thời, gửi lại cùng mã, dùng mã cũ với nội dung khác, revision cũ, pause/resume và abandon. Lịch sử dài dùng tài khoản thử riêng và 151 bản ghi bổ sung trên SQL. [Script ma trận](../../tests/academic_demo_study_matrix.py) · [Script lịch sử](../../tests/academic_demo_history.py)

## Danh mục và evaluator

- Bản xuất kiểm cấu trúc toàn bộ 257 tổ hợp hoạt động/mode, gồm 599 mục nhập văn bản, 245 lựa chọn, 188 xác nhận và 97 mục SRS. Có 36 mục từ và hai bài đọc C1/C2 mới được biên soạn cho EStudy. [Nguồn học liệu](../../client/src/study/catalog.js) · [Kiểm bản xuất](../../scripts/export-v62-catalog.mjs)
- Câu A1 trạng từ tần suất mã a1-trang-tu-tan-suat-q3 tiếp tục xuất hiện ở Trắc nghiệm. Câu này thiếu chỗ trống nên bị loại khỏi Điền từ. Phiên đang có giữ snapshot.
- Với khóa có giáo viên, đối chiếu evaluator qua các unit test. Luồng thực tế kiểm typing/2, Quiz, dấu câu cuối, khoảng trắng, Unicode, bỏ trắng, trả lời sai, Reveal, retry và việc đọc đáp án đã nhập trong kết quả. [Unit evaluator](../../tests/EStudy.Domain.UnitTests/ExerciseEvaluatorTests.cs) · [Smoke HTTP](../../tests/academic_demo_smoke.py)

## Kịch bản trình diễn bốn vai

- [ ] Guest xem danh mục, hồ sơ Teacher và khóa có phí đang chờ mở đăng ký.
- [ ] Teacher tạo khóa thử với Text, video/audio và Quiz từ ngân hàng câu hỏi. Xem trước và gửi duyệt.
- [ ] Admin phân công duyệt, xem câu hỏi và media, xuất bản. Tra khóa và ghi danh theo mã, ngày, trạng thái và nguồn. Đối chiếu sự kiện ở Nhật ký.
- [ ] Learner ghi danh, mở bài, hoàn thành, xem giải thích và tiến độ. Learner thứ hai vào thảo luận cùng bài. Kiểm tải lại và thử mở tài nguyên bằng tài khoản khác.
- [ ] Teacher giao hai nội dung cho hai Learner và tra kết quả theo phạm vi. Admin xử lý báo cáo bình luận.
- [ ] Sau restart API, đọc lại ghi danh, Quiz, tiến độ, lịch ôn và nhật ký. Khi công bố bản kế tiếp, Learner cũ tiếp tục bản đã ghi danh. Learner mới thấy bản hiện hành.
