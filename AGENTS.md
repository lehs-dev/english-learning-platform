# EStudy — hướng dẫn làm việc

## Nguồn yêu cầu và bằng chứng

- Quyết định mới nhất của chủ dự án được ưu tiên. [docs/PRODUCT.md](docs/PRODUCT.md) là nguồn yêu cầu nghiệp vụ hiện hành duy nhất trong repo. Dùng hai nguồn này để xác định hành vi mong muốn.
- Mã nguồn, dữ liệu trong SQL Server và giao diện đang chạy là bằng chứng hiện trạng. Dùng chúng để xác định chỗ cần sửa và kiểm tra kết quả.
- V6.2, các đặc tả cũ, roadmap, Master Prompt, ADR, skill và release gate cũ chỉ để tra cứu khi có nhu cầu cụ thể. Chỉ đọc phần liên quan trực tiếp đến nhiệm vụ. Đặc tả cũ không được ghi đè quyết định mới.
- Giữ bằng chứng kiểm thử, lịch sử quản lý dự án và tài liệu được tiểu luận tham chiếu.

## Phạm vi sửa và cách kiểm chứng

- Khi yêu cầu áp dụng cho cả phân hệ, rà soát toàn bộ phân hệ và dữ liệu mẫu liên quan. Ví dụ, kiểm tra quy tắc trắc nghiệm trên tất cả khóa Teacher mẫu hiện hành, kể cả các bài ngoài báo cáo lỗi.
- Giữ phần đang hoạt động tốt. Sửa có trọng tâm, tránh refactor diện rộng và tính năng ngoài phạm vi. Chủ động cải thiện bố cục, typography và tương tác khi liên quan. Dùng V6.2 để tham khảo, với quyền điều chỉnh giao diện theo nhu cầu của bản demo.
- Duy trì một app chính kết nối API thật qua HTTP, với .NET 10/C#14, EF Core và SQL Server. Chỉ dùng LocalStorage cho tùy chọn giao diện, bản nháp hoặc mô phỏng được ghi rõ. Khi API lỗi, không thay dữ liệu thật bằng dữ liệu giả. Giữ một quy tắc nhất quán cho XP, tiến độ và SRS.
- Xác minh thay đổi hành vi trực tiếp trên trình duyệt và SQL Server thật. Chọn luồng phù hợp với thay đổi, kiểm tra dữ liệu sau khi tải lại hoặc khởi động lại nếu liên quan đến lưu trữ. Unit test bổ sung bằng chứng. Có thể smoke test thủ công và ghi lại bước cùng kết quả. Thay đổi chỉ gồm tài liệu có thể kiểm tra bằng diff và liên kết.
- Giữ thay đổi đang làm trên nhánh hiện tại và bảo toàn dữ liệu. Tạo commit checkpoint chỉ gồm phần việc của nhiệm vụ. Không tự merge vào main, deploy hoặc archive. Ghi ngắn lỗi đã sửa, bằng chứng thực tế và phần còn thiếu. Ghi lệnh chạy/reset và tài khoản demo khi thay đổi cách vận hành.

## An toàn dữ liệu và bảo mật

- Giữ seed local chạy lặp lại được. Chỉ reset khi có ý định reset rõ ràng, cờ reset tường minh và đã xác minh kết nối, server local cùng tên DB demo. Không drop DB chưa xác minh, DB remote hoặc DB dùng chung. Không xóa volume dùng chung.
- Giữ Identity và băm mật khẩu, cookie/CSRF, danh tính người dùng do server xác định, kiểm tra quyền và quyền sở hữu, validation, truy vấn tham số hóa và giới hạn chức năng demo trong môi trường Development local. Đăng ký không tự cấp quyền Admin. Dùng dữ liệu và thông tin đăng nhập giả, bảo vệ bí mật, không public deploy. Ghi rõ các luồng MFA, email hoặc khôi phục được mô phỏng nếu có.
- Chấm kết quả có điểm ở server. Server xác định điểm, XP và chủ sở hữu, đồng thời ngăn ghi trùng khi nộp lại cùng một lượt. Dùng media local có quyền sử dụng. Ghi rõ hoạt động phát âm mô phỏng, chưa chấm hoặc hoãn, và không triển khai chấm phát âm bằng AI.

## Giới hạn máy 16 GB RAM

- Đọc [RESOURCE-LIMITS-16GB.md](docs/integration/RESOURCE-LIMITS-16GB.md) trước mọi build, test hoặc runtime. Quy tắc này bắt buộc và áp dụng cho cả agent phụ.
- Chỉ chạy một workload nặng tại một thời điểm và tối đa một SQL Server, API, Vite và Chromium theo rào RAM. Chạy build và kiểm thử có trọng tâm theo lượt. Không chạy app chính cùng reference, test cả solution, `act` hay ma trận kiểm thử nặng.
- Giữ khoảng 3 GB RAM available. Dừng hoặc hoãn workload của tác vụ nếu available dưới 2,5 GB hoặc mức sử dụng từ 85%. Không dừng tiến trình của chủ máy. Báo đúng những gì đã chạy và kết quả. Không xóa hoặc bỏ qua test để che lỗi.
