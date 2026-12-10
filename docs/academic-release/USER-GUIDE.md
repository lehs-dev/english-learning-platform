# Hướng dẫn sử dụng EStudy

Mở `http://localhost:5173/` cho Guest, Learner và Teacher. Admin vào `http://localhost:5173/admin`. Dùng tài khoản giả trong hướng dẫn cài đặt. Trên điện thoại, dùng nút menu **Mở điều hướng** để hiện các mục. [Cài đặt và tài khoản](INSTALLATION-GUIDE.md)

## Guest · Xem và thử

1. Ở landing, nhập câu tiếng Anh trong ô gõ thử, dùng **Gợi ý** hoặc **Kiểm tra**. Kết quả này chỉ hiển thị trong khung thử.
2. Mở **Danh mục khóa học** trong khu vực **Học cùng giáo viên**. Tìm tên hoặc lọc **Trình độ**. Chọn một thẻ khóa để xem tên bài và nút **Đăng nhập để ghi danh**. Mục **Giảng viên** tìm theo tên và mở danh sách khóa đã xuất bản của người đó.
3. Bấm **Đăng ký**, nhập tên, email giả mới kết thúc bằng `@estudy.test`, mật khẩu và xác nhận. Ví dụ email `hocvien-bao-ve@estudy.test` và mật khẩu demo đủ rule. Hệ thống mô phỏng xác nhận email và mở thiết lập cho Learner mới. Muốn xem dữ liệu đã chuẩn bị, dùng **Đăng nhập** với `student@estudy.test`.

<details>
<summary>Ảnh Guest</summary>

![Landing EStudy với khung gõ thử](screenshots/guest-landing.webp)

Landing desktop với khung gõ mẫu bên phải.

![Danh mục khóa đã xuất bản](screenshots/guest-catalog.webp)

Danh mục công khai, ô tìm tên khóa và bộ lọc trình độ.

![Danh sách khóa của Ms. Thảo](screenshots/guest-directory.webp)

Thư mục giảng viên mở hai khóa đã xuất bản của Ms. Thảo.

![Hộp thoại Tạo tài khoản](screenshots/guest-register.webp)

Form **Tạo tài khoản** có nhãn email giả và xác nhận mật khẩu.

</details>

## Learner · Học và theo dõi kết quả

1. Sau đăng ký, lần lượt chọn **Trình độ**, **Mục tiêu**, **Giọng tiếng Anh**, **Mỗi ngày**, **Quyền riêng tư** và kiểm tra ở **Sẵn sàng**. Dùng **Tiếp tục** để chuyển bước, **Quay lại** để sửa rồi chọn **Bắt đầu học**. **Trang chủ** hiển thị mục tiêu ngày, nút **Điểm danh** khi chưa điểm danh, bài học gợi ý và khóa công bố.
2. Khi mở bài tự học, chọn chế độ và hình thức có sẵn, rồi bấm **Bắt đầu luyện**. Nhập hoặc chọn đáp án và **Kiểm tra**, hoặc chọn **Bỏ qua** ở mục được phép. Dùng **Tiếp tục** sau câu cuối để lưu kết quả. Sau tải lại, chọn **Tiếp tục phiên đang học** nếu phiên còn mở.
3. Mở **Tiến độ & xếp hạng** để xem lịch sử, biểu đồ bảy ngày và XP. Mở nút bánh răng **Mở cài đặt → Cài đặt & hồ sơ** để chỉnh hồ sơ/giọng, hoặc **Đăng xuất** khi chuyển vai trò.

| Màn hình | Thao tác mẫu |
| --- | --- |
| **Gõ câu** | Chọn **Lộ trình A1**, **Bài 1**, **Gõ lại**. Nhập câu xuất hiện, bấm **Kiểm tra**. Thử **Hiện đáp án hỗ trợ** trên một câu, rồi xem kết quả và tùy chọn ôn câu sai |
| **Từ vựng** | Ở **Khám phá**, chọn chủ đề hoặc tìm một từ và bấm **Lưu**. Qua **Từ vựng của tôi** để quản lý bộ từ, **Tất cả từ đã lưu** và **Ôn từ đến hạn**. Khi ôn, chọn **Chạm để lật thẻ** rồi chọn mức nhớ |
| **Ngữ pháp** | Mở **Động từ to be**, đọc giải thích, chọn **Trắc nghiệm** hoặc **Điền từ** rồi làm bài |
| **Phát âm** | Mở `/iː/`. Nghe mẫu, cho phép micro nếu muốn ghi âm và tự nghe lại. Dùng **Đã học / đã luyện** với mục tự xác nhận |
| **Đọc & Dịch** | Mở **A day in the city**, dùng **Hiện bản dịch** hoặc chạm một từ để mở Cú. Chọn **Đọc hiểu** để xem câu hỏi khi bài có bộ câu |
| **Video luyện tập** | Mở **English greetings · EStudy** hoặc **At the café · EStudy**. Dùng **Phụ đề**, chọn **English** hoặc **Tiếng Việt**, chọn một đoạn nghe. Chuyển **Nghe chép**, **Nghe & nhại**, **Chọn nghĩa** hoặc **Dịch** |
| **Cú EStudy** | Mở Cú, nhập `hello`, nghe phát âm hoặc lưu vào kho. Các thao tác bộ từ xuất hiện ở màn **Từ vựng của tôi** |
| **Lộ trình** | Ở **Giáo trình EStudy**, chọn **Tiếng Anh trong lớp học**, bấm **Chọn giáo trình**, mở **Trong lớp học**. Dùng **Thẻ ghi nhớ** để thấy **Đã học**. Dùng **Gõ từ** và đạt từ 80% để thấy **Đã đạt**. **Tiếng Anh hằng ngày** có mục bài khóa và nhóm từ đi lại |
| **Học cùng giáo viên** | Qua **Danh mục khóa học**, mở khóa và **Ghi danh miễn phí**. Chọn bài, **Hình thức**, **Mở bài học** rồi **Hoàn thành bài học** khi đủ mục. Ở **Bài được giao**, mở bài tự luyện có hạn, hướng dẫn và trạng thái |
| **Cài đặt & hồ sơ** | Chỉnh tên và **Lưu hồ sơ** hoặc mở **Thiết lập lại hành trình học** để chỉnh mục tiêu và giọng. Trong **Ứng tuyển giảng viên**, chọn **Tạo hồ sơ ứng tuyển** và **Gửi hồ sơ**. Các tài khoản Learner vẫn học bằng workspace hiện tại sau khi hồ sơ được duyệt |

<details>
<summary>Ảnh Learner</summary>

![Bước Sẵn sàng trên điện thoại](screenshots/mobile-onboarding-review.webp)

Bước 6 của thiết lập, bản tóm tắt và nút **Bắt đầu học**, 390 px.

![Trang chủ của Minh Anh](screenshots/learner-home.webp)

Trang chủ Learner mẫu với lộ trình A1, mục tiêu và nhóm học liệu.

![Bài 1 Gõ câu](screenshots/learner-typing-lesson.webp)

Chọn chế độ và hình thức ở bài **Câu đơn và to be**.

![Danh sách Ôn từ đến hạn](screenshots/learner-vocabulary-review.webp)

Kho từ đến hạn của Minh Anh và nút bắt đầu ôn.

![Bài Động từ to be](screenshots/learner-grammar-lesson.webp)

Giải thích cấu trúc và lựa chọn luyện tập trong module Ngữ pháp.

![Màn luyện âm i dài](screenshots/learner-ipa.webp)

Vị trí miệng, phát âm mẫu và lựa chọn luyện ở bài `/iː/`.

![Bài đọc A day in the city](screenshots/learner-reading-lesson.webp)

Bài đọc với nút nghe đoạn, hiện bản dịch và chế độ luyện.

![Video At the café](screenshots/learner-video.webp)

Video nội bộ với phụ đề, điều khiển đoạn nghe và lựa chọn bài tập.

![Giáo trình lưu trạng thái nhóm Trong lớp học](screenshots/learner-curriculum-persisted.webp)

Nhóm từ đã học trong **Tiếng Anh trong lớp học** sau khi tải lại.

![Danh sách Bài được giao](screenshots/learner-assignments.webp)

Các bài được giao, hạn và trạng thái tại khu vực học cùng giáo viên.

</details>

## Teacher · Soạn khóa và giao bài

1. Đăng nhập ở trang chính bằng `teacher@estudy.test`. **Tổng quan** hiển thị số phiên bản, số học viên và bài giao. **Học viên** hiển thị roster theo khóa. **Hồ sơ** cho phép đổi tên hiển thị.
2. Vào **Khóa học → + Tạo khóa học**, nhập tên, trình độ, tóm tắt và mục tiêu, bấm **Lưu**. Trong khóa, chọn **+ Thêm bài học**. Nhập tên và hướng dẫn, lưu rồi chọn **+ Thêm bài tập**, nhập **Đề bài** và **Câu tiếng Anh tham chiếu**. Chọn **Gửi duyệt**. Admin thấy phiên bản ở hàng chờ. Khi Admin gửi góp ý qua **Yêu cầu sửa**, mở lại bản cần sửa rồi gửi duyệt tiếp.
3. Vào **Giao bài → + Giao bài**. Chọn người nhận theo khóa đang học, nhập **Tiêu đề**, **Hướng dẫn**, chọn **Bài tự học** và **Hạn (giờ Việt Nam)**. Bấm **Giao bài**. Sau khi Learner làm, mở lại bảng để đọc kết quả và **Báo cáo** để xem tổng hợp.
4. Nếu thấy thông báo thiếu quyền soạn, liên hệ Admin của buổi demo để cấp lại. Roster và giao bài vẫn dùng theo khóa thuộc phạm vi.

<details>
<summary>Ảnh Teacher</summary>

![Tổng quan Teacher Ms. Linh](screenshots/teacher-overview.webp)

Các số liệu về khóa, ghi danh và bài giao của Ms. Linh.

![Form Tạo khóa học](screenshots/teacher-new-course-modal.webp)

Hộp thoại **Tạo khóa học** ở workspace Teacher.

![Form Giao bài học tự luyện](screenshots/teacher-assignment-modal.webp)

Form chọn người nhận, hoạt động và hạn giao giờ Việt Nam.

![Trang Báo cáo của Teacher](screenshots/teacher-reports.webp)

Báo cáo phạm vi Teacher với tình trạng ghi danh, trình độ và kết quả bài giao.

</details>

## Admin · Duyệt, xuất bản và quản lý demo

1. Mở `/admin`, đăng nhập `admin@estudy.test`. Trong **Kiểm duyệt khóa**, tìm hàng chờ và bấm **Xem hồ sơ**. Xem từng bài, chọn **Duyệt khóa học** hoặc **Yêu cầu sửa** kèm ghi chú. Nếu đã duyệt, mở lại **Xem hồ sơ** rồi **Xuất bản khóa học**.
2. Cũng trong **Kiểm duyệt khóa**, bảng **Khóa đã xuất bản** có **Ẩn khóa**. Nhập lý do để **Xác nhận ẩn khóa** hoặc chọn **Hủy**. Dùng một khóa thử nếu diễn tập thao tác này.
3. Trong **Người dùng**, tìm theo tên/email, lọc vai trò, dùng **Khóa** hoặc **Mở khóa** theo trạng thái. **Vai trò & quyền** cho phép bật/tắt quyền soạn khóa cho Teacher. Trong **Hồ sơ ứng tuyển**, xem hồ sơ chờ, chọn **Duyệt hồ sơ** hoặc **Từ chối**.
4. Xem **Khóa học**, **Ghi danh**, **Kết quả học tập** và **Thống kê**. Trong **Nội dung website**, nhập thông báo và **Công bố thông báo**. Đăng xuất hoặc về trang chính để kiểm hiệu ứng trên danh mục công khai.

<details>
<summary>Ảnh Admin</summary>

![Cổng Quản trị EStudy](screenshots/admin-login.webp)

Form đăng nhập tại đường dẫn `/admin`, có tài khoản trải nghiệm quản trị.

![Admin mở hồ sơ phiên bản khóa chờ duyệt](screenshots/admin-review-modal.webp)

Chi tiết nội dung khóa trong hộp thoại kiểm duyệt.

![Bảng Người dùng trên mobile](screenshots/final-mobile-admin-users.webp)

Bảng người dùng ở 390 px sau lượt kiểm bố cục cuối.

![Màn Nội dung website](screenshots/admin-cms.webp)

Form thông báo được công bố trên website.

</details>

## Nguồn ảnh

22 ảnh chụp app chính từ lượt Chromium Final Polish trên head PR #59. Ảnh desktop rộng 1280 px và ảnh có chú thích mobile rộng 390 px. Đã chuyển PNG sang WebP, giữ nguyên khung hình và dữ liệu fixture thời điểm chụp. Các ảnh minh họa UI và trạng thái, kết quả kiểm thử nằm trong báo cáo. [Final Polish Report](../integration/FINAL-POLISH-REPORT.md) · [Báo cáo kiểm thử](TEST-REPORT.md)
