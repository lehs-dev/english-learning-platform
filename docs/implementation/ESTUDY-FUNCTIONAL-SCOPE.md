# Phạm vi chức năng EStudy

EStudy là đồ án học tiếng Anh tự học kết hợp học theo khóa giảng viên thiết kế. Bản chạy dùng một SPA React/Vite với giao diện V6.2, một ASP.NET Core Minimal API .NET 10 và một SQL Server. Nhóm V3 cấp dữ liệu course version, publication, enrollment, Identity và session. Module Academic Demo cấp học liệu tự học, Runner và dashboard V6.2. [Kiến trúc](../academic-release/SYSTEM-ARCHITECTURE.md)

| Vai trò | Chức năng và trạng thái |
| --- | --- |
| Guest | Landing, danh mục khóa, danh bạ giảng viên và đăng ký Learner bằng email `@estudy.test`. Xác nhận email là mô phỏng cục bộ. |
| Learner tự học | Gõ câu, từ vựng, ngữ pháp, IPA, đọc và dịch, video, từ điển, SRS, điểm danh, streak, XP, Daily Plan, lịch sử, hồ sơ và mục tiêu. Hồ sơ hỗ trợ ảnh đại diện riêng tư. Mailpit cục bộ dùng để trình diễn đặt lại mật khẩu. IPA và shadowing cho tự thu/nghe lại. Các ca chấm tự động có đáp án xác định trên server. |
| Learner học cùng Teacher | Ghi danh, học theo phiên bản đã ghim, làm và làm lại Quiz trong bài, xem tiến độ và kết quả. Có thảo luận theo bài, lưu trạng thái riêng của phiên và theo dõi nhiệm vụ do Teacher giao. |
| Teacher | Soạn nháp, nhóm và chuyển bài giữa các section, sắp thứ tự Text, Video, Audio và Quiz và gửi kiểm duyệt. Teacher quản lý ngân hàng câu hỏi riêng, giao bài tự học, bài trong khóa hoặc Quiz, theo dõi ghi danh và báo cáo nhiệm vụ theo bộ lọc. Lưu trữ khóa đóng ghi danh mới và giữ quyền học của người đã ghi danh. Tài khoản Teacher liên kết có xét hồ sơ, kích hoạt và đăng nhập riêng. |
| Admin | Kiểm duyệt, xem đáp án Quiz/media theo quyền, xuất bản, ẩn hoặc khôi phục phiên bản hiện hành. Có duyệt hồ sơ Teacher, sửa thông báo, audit, xử lý report bình luận và analytics. Một số thao tác vòng đời tài khoản và hàng chờ report dùng chung vẫn đang mở. |

- Test và Practice của Runner tự học tiếp tục phục vụ luyện tập cục bộ. Phạm vi học có hướng dẫn dùng Quiz trong bài. Quyết định loại các phân hệ Practice, Assessment, Placement Test và Final Assessment độc lập, cùng chứng chỉ năng lực. XP, lượt học và CEFR tự khai dùng để theo dõi việc học.
- Thảo luận theo bài là phạm vi cộng đồng của đồ án. Chat realtime, livestream và lớp video call nằm ngoài phạm vi.
- Metadata học phí VND thuộc Studio và danh mục. Checkout, doanh thu và hoàn tiền chờ quyết định sản phẩm. [Phương án thanh toán](PAYMENT-OPTIONS.md)
- Video và audio dùng nội dung có quyền. Giọng TTS và microphone phụ thuộc trình duyệt. Kết quả tự xác nhận và điểm chấm xác định hiển thị theo hai loại hoạt động tương ứng.
