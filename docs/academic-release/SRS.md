# Đặc tả yêu cầu phần mềm

## Mục tiêu và phạm vi

EStudy hỗ trợ luyện tiếng Anh theo CEFR A1–C2 bằng học liệu mẫu và cho phép trình diễn quy trình từ soạn khóa đến công bố, ghi danh và học. Một bản cài cục bộ có thể tạo lại dữ liệu để sinh viên diễn tập và giảng viên chấm. Các yêu cầu dưới đây mô tả phạm vi tại baseline `67b730a4a1e1f6222ec1c324495d5102518a53cd`. [Mục lục bàn giao](README.md)

**Đã triển khai** nghĩa là có đường thực thi trong app V6.2. **Mô phỏng** là thao tác có nhãn và giới hạn demo. **Một phần** là chỉ có các bước nêu trong mô tả. **Chưa triển khai** là khả năng nằm ngoài bản demo hiện tại. **Đã kiểm chứng** là kết quả có bằng chứng gắn với lần chạy và SHA trong báo cáo kiểm thử. Một yêu cầu có thể vừa triển khai vừa chứa bước mô phỏng. [Báo cáo kiểm thử](TEST-REPORT.md)

## Tác nhân

| Tác nhân | Mục tiêu và phạm vi |
| --- | --- |
| Guest | Trải nghiệm thử, tìm khóa miễn phí, xem giảng viên có khóa công bố và mở form đăng ký/đăng nhập |
| Learner | Thiết lập hồ sơ, tự học, ôn từ, xem tiến độ, chọn giáo trình, học khóa đã ghi danh, làm bài được giao và nộp hồ sơ ứng tuyển giảng viên |
| Teacher | Dùng workspace giáo viên, xem học viên thuộc khóa mình, giao bài tự luyện. Quyền soạn khóa cần được cấp riêng |
| Admin | Đăng nhập tại `/admin`, kiểm duyệt khóa Teacher, quản lý tài khoản, báo cáo, thống kê và nhật ký. Vai trò sản phẩm còn phụ trách biên soạn học liệu tự học |

## Yêu cầu chức năng

| Mã | Tác nhân | Yêu cầu và giới hạn tại baseline | Trạng thái |
| --- | --- | --- | --- |
| FR-01 | Guest, Learner | Xem danh mục và chi tiết khóa đang công bố, tìm theo tên hoặc trình độ, xem thư mục giảng viên và thông báo website. Khung gõ thử của Guest phản hồi tại trình duyệt và không tạo phiên có XP | Đã triển khai. Thư mục ở mức tên và khóa |
| FR-02 | Guest, Learner, Teacher, Admin | Đăng ký Learner bằng `@estudy.test`, đăng nhập bằng cookie đúng cổng, đọc lại phiên và đăng xuất | Đã triển khai. Xác nhận email được mô phỏng |
| FR-03 | Learner | Qua sáu bước thiết lập, lưu CEFR, mục tiêu, chứng chỉ quan tâm, giọng, số phút và tùy chọn chia sẻ. Xem và chỉnh hồ sơ | Đã triển khai. CEFR tự khai, tùy chọn chia sẻ được lưu |
| FR-04 | Learner | Điểm danh, xem kế hoạch theo CEFR và số phút, lịch sử tự học và học khóa, hoạt động bảy ngày, streak, XP và bảng xếp hạng toàn thời gian | Đã triển khai |
| FR-05 | Learner | Gõ câu theo bài và chế độ **Dịch sang Anh**, **Gõ lại**, **Nghe chép**. Lưu phiên, đối chiếu đáp án, xem kết quả và ôn câu sai | Đã triển khai |
| FR-06 | Learner | Học từ theo chủ đề hoặc trình độ, tạo bộ từ cá nhân từ kho đã lưu. Các chế độ sử dụng thẻ, chọn nghĩa hoặc gõ từ tùy học liệu | Đã triển khai trong kho authored |
| FR-07 | Learner | Ôn thẻ đến hạn, tự đánh giá mức nhớ và lưu lịch ôn mới theo P-05/v1 | Đã triển khai. Mức nhớ là tự đánh giá |
| FR-08 | Learner | Xem nội dung ngữ pháp, làm trắc nghiệm hoặc điền từ có đáp án tham chiếu | Đã triển khai |
| FR-09 | Learner | Nghe mẫu IPA, luyện nhại và ghi âm cục bộ để tự nghe lại. Các mục có đáp án được chấm theo đáp án authored | Một phần. Lượt tự xác nhận có điểm rỗng |
| FR-10 | Learner | Đọc văn bản có bản dịch mẫu, tra từ trong bài, xác nhận đã đọc hoặc làm bài đọc hiểu và dịch theo bộ đáp án | Đã triển khai |
| FR-11 | Learner | Phát video nội bộ cùng phụ đề EN/VI, luyện theo đoạn, nghe chép, chọn nghĩa, dịch hoặc nhại. Lưu liên kết video cá nhân trên trình duyệt | Một phần. Clip nội bộ và bài có đáp án hoạt động, nhại là tự xác nhận |
| FR-12 | Learner | Mở Cú EStudy để tra từ authored, phát âm bằng TTS, lưu từ và xem lịch sử tra | Đã triển khai trong dữ liệu mẫu |
| FR-13 | Learner | Chọn một phiên bản giáo trình công bố, mở bài V3 hoặc đúng nhóm từ SQL đang chọn. Hiển thị **Đã học** và **Đã đạt** theo kết quả | Đã triển khai với giáo trình seed |
| FR-14 | Learner | Ghi danh miễn phí vào phiên bản khóa đang mở, xem khóa của mình và trạng thái bài | Đã triển khai |
| FR-15 | Learner | Học theo lộ trình, dùng video/audio, thảo luận. Trắc nghiệm trong bài chấm tự động, hiện điểm và đáp án ngay, có thể làm lại và đọc lịch sử. Điểm độc lập với hoàn thành khóa | Đã triển khai |
| FR-16 | Teacher | Tạo bản nháp và sắp thứ tự bài/tài nguyên. Tạo, sửa, tìm, lưu trữ câu hỏi bốn lựa chọn. Dùng ngân hàng riêng để soạn tối đa một bộ trắc nghiệm mỗi bài. Gửi duyệt và tạo bản sửa từ khóa đã xuất bản | Đã triển khai |
| FR-17 | Teacher, Learner | Xem roster khóa của Teacher, giao hoạt động tự học cho Learner đang ghi danh và theo dõi điểm, hạn, trạng thái | Đã triển khai |
| FR-18 | Admin | Xem hàng chờ, trả bản sửa hoặc duyệt, xuất bản một phiên bản, ẩn khóa có lý do. Guest đọc danh mục sau công bố | Đã triển khai |
| FR-19 | Learner, Admin | Learner nộp hồ sơ ứng tuyển. Admin lưu quyết định duyệt/từ chối trên hồ sơ đang chờ | Một phần. Kích hoạt Teacher mới thuộc quy trình V3 riêng |
| FR-20 | Admin | Xem và lọc người dùng, khóa/mở tài khoản Learner hoặc Teacher, cấp/thu quyền soạn cho Teacher | Đã triển khai trong phạm vi demo |
| FR-21 | Teacher, Admin | Xem số liệu SQL theo phạm vi vai trò. Admin xem bảng khóa, ghi danh, kết quả và cập nhật thông báo website | Đã triển khai. CMS giới hạn ở thông báo |
| FR-22 | Admin | Trực tiếp soạn, quản lý và công bố học liệu do EStudy cung cấp cho phân hệ tự học | Còn thiếu giao diện và thao tác quản lý từ cổng Admin |

## Yêu cầu phi chức năng

| Mã | Yêu cầu thực tế | Biên áp dụng |
| --- | --- | --- |
| NFR-01 | Vận hành Development cục bộ với một SQL Server, một API, một Vite. Build và kiểm thử tuần tự trên máy 16 GB | Script kiểm RAM. Docker demo giới hạn 3 GiB và 2 CPU. Không có cam kết tải hoặc SLA |
| NFR-02 | Identity lưu hash mật khẩu, dùng cookie HttpOnly, CSRF trên API ghi, kiểm tra vai trò và quyền sở hữu phía server | Các API Academic dựa trên đúng đích SQL loopback. Admin demo dùng quyền seed trong môi trường này |
| NFR-03 | Kết quả có điểm được tính phía server, có dữ liệu đọc lại sau refresh/restart. Có cơ chế chống cộng XP và chống ghi lặp theo nguồn | Phiên tự học cập nhật trong transaction, phiên khóa dùng revision/request key và ledger có unique index |
| NFR-04 | Màn hình demo dùng được ở desktop và mobile. Có phản hồi đang tải, lỗi, trạng thái rỗng hoặc thử lại ở các màn hình đã nối | Bằng chứng Chromium 1280/390 theo lượt. Media và TTS phụ thuộc trình duyệt, thiết bị |
| NFR-05 | Có thể áp migration và seed lặp trên DB demo. Reset cần lệnh riêng và xác minh đích local | Reset về fixture tổng hợp, giữ volume SQL |

## Giới hạn hệ thống

Các luồng trả tiền, lớp trực tuyến, AI chấm giọng, kiểm tra xếp lớp, cộng đồng, email thật trong bản demo và CMS toàn website nằm ngoài phạm vi. Một số API V3 vẫn được map để giữ code tái sử dụng. Màn hình V6.2 và bằng chứng kiểm thử xác định phạm vi trình diễn. [Giới hạn đã biết](KNOWN-LIMITATIONS.md) · [Tham chiếu API](API-REFERENCE.md)

Nguồn triển khai. [Entry React](../../client/src/main.jsx) · [Các module học](../../client/src/study/StudyPages.jsx) · [Endpoints Academic](../../src/EStudy.Api/AcademicEndpoints.cs) · [Endpoints V3 được nối](../../src/EStudy.Api/Program.cs) · [Quy tắc nghiệp vụ](BUSINESS-RULES.md)
