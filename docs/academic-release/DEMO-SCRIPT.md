# Kịch bản bảo vệ đồ án

> Kịch bản dưới đây thuộc mốc bàn giao Academic Release. Với buổi bảo vệ, dùng các bước đối chiếu Guest, Learner và Teacher trong [runbook hiện hành](../integration/ACADEMIC-DEMO-RUNBOOK.md#kịch-bản-chấm) theo [PRODUCT.md](../PRODUCT.md).

## Chuẩn bị chung

- Khởi động stack trước giờ chấm. Trong buổi diễn tập riêng, reset DB demo đã xác minh để các trạng thái seed sạch và từ đến hạn sẵn sàng. Trong buổi chấm, dùng cùng dữ liệu giữa các vai trò để giảng viên thấy khóa vừa tạo xuất hiện trong danh mục. [Chạy, seed và reset](../integration/ACADEMIC-DEMO-RUNBOOK.md)
- Với Docker, mở bốn địa chỉ theo vai trò để giữ phiên riêng trong cùng trình duyệt. Khi dùng Vite trên host, mở `http://localhost:5173/`, dùng `/admin` cho Admin và đăng xuất khi đổi vai trò. Nhập email và mật khẩu từ `.env`. [Địa chỉ mặc định](../integration/ACADEMIC-DEMO-RUNBOOK.md#chạy-ba-container)
- Dữ liệu nhập nhanh cho khóa mới. Tên **Chào hỏi ở thư viện – Bảo vệ**, kèm hậu tố dễ nhớ nếu đã diễn tập. Trình độ **A1**, bài **Chào bạn mới**, hướng dẫn **Viết một câu chào và giới thiệu tên**. Đề bài **Viết: Xin chào, tôi là Linh.** và đáp án `Hello, I am Linh.`. Chuẩn bị đoạn text này trong ghi chú để dán.
- Fixture thay thế khi cần. **Tiếng Anh tại quán cà phê** chờ duyệt, **Giao tiếp tiếng Anh hằng ngày** đã xuất bản, **Làm quen và chào hỏi** có đáp án `Hello, I am Minh.`. **Ôn câu giới thiệu bản thân** là bài giao seed của Minh Anh. [Nguồn fixture](../../src/EStudy.Infrastructure/AcademicDemo/AcademicBootstrap.cs)

## Bản ngắn · 5 phút

| Mốc | Tài khoản và thao tác | Kết quả mong đợi và dự phòng |
| --- | --- | --- |
| 0:00–0:25 | Guest. Giới thiệu ứng dụng V6.2, mở danh mục và tìm tên khóa sẽ tạo | Danh mục SQL đang có khóa seed. Nếu màn mất kết nối, kiểm health và mở ảnh danh mục trong hướng dẫn |
| 0:25–2:00 | `teacher@estudy.test`. Mở **Khóa học**, tạo khóa A1 bằng dữ liệu đã chuẩn bị, thêm một bài với hướng dẫn và bài tập, **Gửi duyệt**, đăng xuất | Teacher thấy **Chờ duyệt**. Nếu không kịp nhập, dùng khóa chờ duyệt seed ở bước kế |
| 2:00–3:20 | `admin@estudy.test` ở `/admin`. Mở **Kiểm duyệt khóa**, tìm đúng tên, **Xem hồ sơ → Duyệt khóa học**. Mở lại hàng, **Xuất bản khóa học**, đăng xuất | Hàng chuyển sang bảng đã xuất bản. Nếu revision cũ, tải lại hàng trước khi xác nhận |
| 3:20–4:35 | Guest mở `/` rồi danh mục. Tìm khóa vừa công bố. Mở chi tiết, **Đăng nhập để ghi danh**, đăng nhập `student@estudy.test`, bấm **Ghi danh miễn phí** | Guest thấy khóa, chi tiết Learner mở được bài. Nếu phải dùng khóa seed đã ghi danh, trình bày trạng thái **Khóa của tôi** và nói rõ ghi danh đã được seed |
| 4:35–5:00 | Learner. Mở bài vừa ghi danh hoặc quay lại **Khóa của tôi**, chốt bằng hai engine và XP Ledger | Chỉ ra ID phiên bản được ghim và tiếp tục được sau tải lại. Nếu thiếu thời gian, dùng sơ đồ tổng quan để kết thúc |

## Bản tiêu chuẩn · 10–15 phút

| Mốc | Tài khoản và thao tác | Kết quả mong đợi và dự phòng |
| --- | --- | --- |
| 0:00–1:30 | Guest gõ thử, mở danh mục. Nếu cần minh họa onboarding, dùng form email giả mới và hoàn thành sáu bước với mặc định | Phản hồi gõ và màn **Sẵn sàng**. Nếu mất thời gian tạo tài khoản, dùng ảnh bước 6 và đăng nhập Learner seed |
| 1:30–5:30 | Teacher tạo và gửi khóa. Admin duyệt rồi xuất bản. Guest tìm khóa. `student@estudy.test` ghi danh và mở bài V3 | Trình diễn chuỗi thay đổi một phiên bản từ nháp tới công khai. Khi không thể tạo mới, công bố khóa chờ duyệt seed rồi ghi danh chính khóa đó |
| 5:30–7:30 | Learner trả lời `Hello, I am Linh.` trong khóa mới, **Hoàn thành bài học**. Về Home rồi **Tiến độ & xếp hạng** | Có điểm và tiêu đề khóa trong lịch sử. Nếu dùng lớp seed, dùng đáp án khớp bài seed ở phần chuẩn bị |
| 7:30–10:00 | Learner vào **Gõ câu → Lộ trình A1 → Bài 1 → Gõ lại**. Dùng hỗ trợ ở một câu. Vào Cú tra `hello`, mở **Ôn từ đến hạn** và chọn **Quên · 10 phút** | Hai loại kết quả, XP theo điều kiện và hạn ôn mới. Nếu từ đã được ôn, chọn thẻ còn đến hạn hoặc mở chi tiết lịch đã lưu |
| 10:00–12:30 | Learner chọn **Tiếng Anh trong lớp học**, học hết hai thẻ ở **Trong lớp học**, quay lại **Lộ trình**, tải lại | Mục **Đã học** và tiến độ bền sau refresh. Nếu dùng `demo@estudy.test`, giải thích trạng thái **Đã đạt** đã có ở fixture |
| 12:30–15:00 | Teacher xem roster, **Giao bài** và **Báo cáo**. Admin xem bảng kết quả nếu còn giờ. Kết thúc bằng ERD tóm tắt | Chỉ ra bài giao đang làm, đúng hạn hoặc muộn dựa trên dữ liệu seed. Dùng ảnh Teacher/Admin nếu API đang phục hồi |

## Bản mở rộng · khoảng 25 phút

| Mốc | Tài khoản và thao tác | Kết quả mong đợi và dự phòng |
| --- | --- | --- |
| 0:00–3:00 | Guest thử gõ, đọc khóa công khai, đăng ký email mới, chọn CEFR A1, giọng, 15 phút/ngày, hoàn thành thiết lập | Home của tài khoản mới có hồ sơ và trạng thái trống. Dùng tài khoản seed nếu không thể tạo mới |
| 3:00–8:30 | Teacher tạo khóa bằng dữ liệu chuẩn bị, tạo bài và exercise rồi gửi duyệt. Admin xem hồ sơ, duyệt, xuất bản. Guest tìm khóa, Minh Anh ghi danh | Cho thấy cùng tên khóa và thay đổi trạng thái. Nếu gặp lỗi khi tạo, chuyển sang khóa chờ duyệt seed và nói rõ điểm chuyển |
| 8:30–11:30 | Learner học bài vừa ghi danh, nộp câu chính xác, hoàn thành. Mở lịch sử và cho thấy V3 đã có kết quả | Điểm trả từ server, lịch sử có tên khóa. Có thể tải lại trang để xác minh. Dự phòng dùng khóa V3 mẫu và kết quả seed |
| 11:30–15:30 | Teacher giao cho **Minh Anh · Giao tiếp tiếng Anh hằng ngày** hoạt động `go-cau/lo-trinh-a1/bai-1` trong danh sách **Bài tự học**. Đặt hạn ngày mai, chọn tiêu đề **Ôn câu chào – Bảo vệ**. Minh Anh mở **Bài được giao**, làm một phiên mới rồi Teacher quay lại bảng | Trạng thái đúng hạn và có điểm nếu làm chế độ có điểm. Chọn phiên mới khi đã có kết quả cũ. Nếu thiếu thời gian, dùng bài giao seed để đối chiếu các trạng thái và giải thích cách khớp theo `AssignedAt` |
| 15:30–19:00 | Learner tra `hello`, lưu/ôn một thẻ. Trong giáo trình **Tiếng Anh trong lớp học**, học hai từ bằng thẻ rồi mở **Gõ từ** khi còn giờ | **Quên** dời lịch 10 phút. Nhóm đã học sau khi chốt, gõ đúng `book` và `quiet` có thể chuyển sang **Đã đạt**. Nếu seed đã đạt, dùng Learner vừa đăng ký để minh họa thay đổi |
| 19:00–21:30 | Learner mở Ngữ pháp và Đọc & Dịch, sau đó mở **English greetings · EStudy**, chọn phụ đề và phát một đoạn. Thử nghe mẫu IPA hoặc ghi âm nếu mic sẵn sàng | Phụ đề và bài có đáp án chạy được. Nếu mic/TTS gặp lỗi, trình bày phần tự xác nhận và phát media nội bộ |
| 21:30–23:30 | Admin mở **Hồ sơ ứng tuyển** và **Kết quả học tập**, công bố thông báo thử. Guest tải lại trang. Nếu còn giờ, trình diễn ẩn một khóa thử sau khi đã xác minh ghi danh | Admin thấy kết quả hai nguồn. Guest thấy thông báo và trạng thái công khai mới. Dùng ảnh đã chụp nếu thao tác UI bị gián đoạn |
| 23:30–25:00 | Trình bày kiến trúc, ERD và bằng chứng trên PR | Giải thích Identity/XP chung, JSON Academic, FK của luồng V3 và các phần mô phỏng |

Nếu cần cắt thời gian, giữ luồng **Teacher tạo → Admin duyệt và xuất bản → Guest thấy → Learner ghi danh**, rồi trình bày một ví dụ có kết quả lưu. Dùng ảnh Final Polish để minh họa màn thay thế và ghi rõ phần nào dùng dữ liệu seed. [Ảnh thật](USER-GUIDE.md) · [ERD](ERD.md) · [Bằng chứng](TEST-REPORT.md)
