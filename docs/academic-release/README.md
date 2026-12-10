# EStudy V6.2 Academic Release

EStudy là đồ án học tiếng Anh chạy cục bộ bằng dữ liệu giả. Guest có thể gõ thử và xem khóa đã xuất bản. Learner có thể tự học, ôn từ, chọn giáo trình và ghi danh khóa có giáo viên. Teacher soạn khóa và giao bài. Admin duyệt, xuất bản và quản lý dữ liệu demo. Giao diện React/Vite V6.2 gọi API ASP.NET Core trên SQL Server.

| Mốc | Giá trị |
| --- | --- |
| Baseline chức năng sau PR #59 | `67b730a4a1e1f6222ec1c324495d5102518a53cd` |
| Head Final Visual & Data Polish | `a382163ccd317e43a3c39658ce3189d5f12adb83` |
| Phạm vi bàn giao | Feature Freeze, tài liệu kỹ thuật, sử dụng, kiểm thử và bảo vệ đồ án |
| Môi trường | Development, dữ liệu tổng hợp, máy 16 GB RAM |

Nguồn xác định phạm vi là `client/`, `src/`, `tests/`, `scripts/` và chuỗi migration tại baseline. Báo cáo tích hợp ghi các lượt chạy và sai khác theo từng mốc. Source V6.2 tham chiếu giúp đối chiếu màn hình. Đặc tả V3 lưu bối cảnh các quyết định trước đây. [Mốc tích hợp](../integration/IMPLEMENTATION-STATUS.md) · [PR #59](https://github.com/lehs-dev/EStudyV3/pull/59)

## Cách đọc

- Để chạy hoặc sử dụng, đọc [Cài đặt](INSTALLATION-GUIDE.md), rồi [Hướng dẫn theo vai trò](USER-GUIDE.md).
- Để bảo vệ, chọn thời lượng trong [Kịch bản trình diễn](DEMO-SCRIPT.md) và luyện [Câu hỏi phản biện](DEFENSE-QA.md). Mở sơ đồ tổng quan trước khi trình bày một luồng chi tiết.
- Để đối chiếu kỹ thuật, đi từ mã `FR` trong SRS sang Use Case, quy tắc, API và bảng truy vết trong Test Report.

## Mục lục

| Tài liệu | Dùng để |
| --- | --- |
| [SRS](SRS.md) | Xác định yêu cầu đã triển khai, mô phỏng, một phần và ngoài phạm vi |
| [Use Cases](USE-CASES.md) | Theo dõi thao tác và ngoại lệ của bốn vai trò |
| [Quy tắc nghiệp vụ](BUSINESS-RULES.md) | Giải thích điểm, XP, streak, SRS, giáo trình, giao bài và kiểm duyệt |
| [Thiết kế cơ sở dữ liệu](DATABASE-DESIGN.md) | Tra bảng, cột, khóa, constraint và dữ liệu JSON |
| [ERD](ERD.md) | Trình bày quan hệ tổng quan và quan hệ khóa ngoại theo nhóm |
| [Kiến trúc hệ thống](SYSTEM-ARCHITECTURE.md) | Hiểu hai engine học tập, deployment local và biên dữ liệu |
| [Tham chiếu API](API-REFERENCE.md) | Tra hợp đồng của ứng dụng chính và các route V3 còn map |
| [Sơ đồ tuần tự](SEQUENCE-DIAGRAMS.md) | Diễn giải mười luồng từ giao diện đến SQL |
| [Báo cáo kiểm thử](TEST-REPORT.md) | Tra bằng chứng theo SHA và đối chiếu FR/NFR |
| [Hướng dẫn sử dụng](USER-GUIDE.md) | Thao tác trên giao diện và xem ảnh thật của Final Polish |
| [Hướng dẫn cài đặt](INSTALLATION-GUIDE.md) | Clone, build, seed, chạy, dừng và reset local |
| [Kịch bản bảo vệ](DEMO-SCRIPT.md) | Chạy buổi demo 5, 10–15 hoặc khoảng 25 phút |
| [Câu hỏi phản biện](DEFENSE-QA.md) | Giải thích lựa chọn kỹ thuật và kết quả kiểm chứng |
| [Giới hạn đã biết](KNOWN-LIMITATIONS.md) | Nhận diện mô phỏng, phần còn thiếu và giới hạn bằng chứng |

Xem rào RAM trước khi build, chạy hoặc kiểm thử. [Giới hạn 16 GB](../integration/RESOURCE-LIMITS-16GB.md)
