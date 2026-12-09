# EStudy V6.2 Final Visual & Data Polish

09/12/2026 · Baseline `7dfb1bc` (PR #58) · Nhánh `integration/v62-final-polish`

## Giao diện và đối chiếu V6.2

- Guest và Learner đã được rà trên landing, đăng nhập, đăng ký, thiết lập sáu bước, trang chủ, Gõ câu, Từ vựng và ôn đến hạn, Ngữ pháp, IPA, Đọc & dịch, Video, Lộ trình, giáo trình, Cú EStudy, khóa học, bài được giao, hồ sơ, cài đặt và tiến độ.
- Teacher đã được rà trên Tổng quan, Khóa học, Học viên, Giao bài, Báo cáo và Hồ sơ. Admin đã được rà trên Tổng quan, Người dùng, Vai trò & quyền, Hồ sơ ứng tuyển, Kiểm duyệt khóa, Khóa học, Ghi danh, Kết quả học tập, Nội dung website, Thống kê và Hồ sơ. Các tab còn lại của reference được đối chiếu trong bảng phạm vi bên dưới.
- Giao diện giữ mascot, màu, kiểu chữ, thẻ, sidebar và vị trí cụm tài khoản của V6.2. Trang chủ có dải ngày học và biểu đồ thời lượng 7 ngày. Mục giáo trình hiển thị trạng thái đã học hoặc đã đạt. Bảng người dùng gộp tên và email để dành chỗ cho vai trò và trạng thái trên mobile.
- Bổ sung nền đóng menu mobile, màu tương phản cho tab hiện hành, focus và Escape cho hộp thoại, giới hạn nhập, phản hồi đang lưu, phân trang và tìm kiếm theo nội dung hiển thị. Danh mục báo tải, danh sách trống hoặc lỗi API kèm nút thử lại.

| Phân loại | Phần đối chiếu |
| --- | --- |
| Hoạt động đầy đủ | Landing và gõ thử, đăng nhập/đăng xuất, thiết lập học, Gõ câu, Từ vựng và SRS, Ngữ pháp, Đọc & dịch, clip nội bộ có phụ đề, Cú và từ điển, ghi danh khóa miễn phí, phiên thuộc khóa, giáo trình, XP và lịch sử. Teacher soạn nháp, sửa nội dung, gửi duyệt, xem học viên, giao bài tự học và xem kết quả. Admin khóa/mở tài khoản, cấp quyền soạn, duyệt hồ sơ, duyệt/xuất bản/ẩn khóa và công bố thông báo. |
| Hoạt động một phần | IPA và nhại video dùng ghi âm và tự đối chiếu. Thư mục giảng viên hiển thị người có khóa công bố cùng danh sách khóa. Học viên giữ liên kết video cá nhân trên thiết bị. Admin xem hồ sơ, lọc tài khoản theo vai trò, xem ghi danh/kết quả và lưu quyết định ứng tuyển. Việc kích hoạt Teacher mới là luồng V3 riêng. |
| Chưa triển khai | Kho học liệu dùng chung, ngân hàng câu hỏi và đề thi độc lập, kiểm tra xếp lớp, chấm tay bài tự luận, hồ sơ giảng viên công khai chi tiết, hỏi đáp, thông báo trong ứng dụng, khiếu nại, nhật ký quản trị V6.2 và CMS chỉnh toàn bộ website. |
| Ngoài phạm vi | AI, chấm giọng tự động, lớp trực tuyến, lịch dạy, giao dịch/hoàn tiền thật, gửi email thật, cộng đồng/bạn bè và tích hợp dịch vụ thương mại. Xác nhận email `@estudy.test` được mô phỏng có nhãn. |

## Seed và dữ liệu dashboard

- Fixture SQL sạch có 30 Learner, 5 Teacher, 3 Admin, 15 phiên bản khóa (10 Published, 3 InReview, 2 Draft), 51 bài học, 54 lượt ghi danh và 50 bài giao. Giữ các tài khoản và khóa chính của PR #58.
- Fixture bổ sung dùng ID ổn định và lấy mốc ngày tương đối theo lần seed đầu. Reset tái tạo các tình huống học để hoạt động gần đây vẫn xuất hiện trong buổi chấm.
- Có 71 phiên tự học (66 hoàn thành, 5 đang học) và 35 phiên khóa V3 trong khoảng 30 ngày. Có điểm tuyệt đối, điểm thấp, kết quả tự xác nhận, bài giao đúng hạn/muộn/quá hạn/đang làm/chưa làm và 8 hồ sơ Teacher (4 duyệt, 3 chờ, 1 từ chối). Lịch sử seed dùng đáp án của học liệu và chấm server. XP ghi vào ledger chung.
- Kho tự học có 61 mục authored theo chủ đề và trình độ A1–C2. Giáo trình **Tiếng Anh hằng ngày** và **Tiếng Anh trong lớp học** mở hai nhóm từ SQL riêng. Hoàn thành đủ mục trong nhóm đánh dấu đã học. Bài có điểm từ 80% đánh dấu đã đạt. Mỗi nhóm được cấp XP một lần. Phiên Travel cũ vẫn thuộc chủ đề tự học gốc.
- `/demo/home` trả XP, chuỗi ngày, thời lượng phiên học hoàn thành, hoạt động 7 ngày, tiến độ tự học, từ đến hạn, lịch sử hai nguồn và tiến độ giáo trình. `/demo/curriculum-vocabulary/{groupId}` trả học liệu của nhóm trong giáo trình đang chọn. `/catalog/demo-teachers` trả tên giảng viên và các khóa công bố để tra cứu công khai.
- `/teacher/demo` trả số học viên duy nhất, tình trạng ghi danh, phân bố trình độ, bài giao và tỷ lệ hoàn thành, điểm và hoạt động gần đây theo phạm vi của Teacher. `/admin/demo` trả các phân bố vai trò, phiên bản khóa, trạng thái hồ sơ, lượt ghi danh, kết quả và mức dùng học liệu. Các bảng và biểu đồ dùng dữ liệu đọc từ SQL.

## Kiểm chứng và bàn giao

| Kết quả | Kiểm tra |
| --- | --- |
| PASS | Build Release API `-m:1` và Vite production tuần tự. API có cảnh báo nền CS9107. |
| PASS | `CurriculumTests` 4/4 với `demo-light.runsettings`. Lượt đầu bị sandbox chặn socket nội bộ của VSTest, lượt chạy với loopback được cấp quyền đã qua. Unit JS reference 80/80, chạy tuần tự. |
| PASS | Reset đúng `EStudyM0DemoV62` trên SQL Server Developer loopback. Lần seed kế tiếp cho cùng số bản ghi và checksum bài giao/phiên. Có cảnh báo EF về truy vấn include nhiều collection từ seed cũ. |
| PASS | Smoke HTTP qua Vite và SQL thật cho bốn vai trò. Kiểm giáo trình hai nhóm, cách ly tài khoản, kết quả theo nhóm, XP một lần, đối chiếu dashboard, ghi danh, SRS, Teacher CRUD và giao bài, Admin xét duyệt và CMS. Hồ sơ, XP, phiên, bài giao, giáo trình và trạng thái ứng tuyển đọc lại được sau restart API. |
| PASS | Chromium 1280 px và 390 px theo lượt. Ghi 89 ảnh của app chính. Kiểm đăng ký có validation, thiết lập, menu/tài khoản, giáo trình và refresh, các tab Teacher/Admin, favicon, ba MP4, sáu VTT và bản ghi với micro giả lập. Các luồng chính không có lỗi console, HTTP 5xx hoặc tràn ngang toàn trang. Một lỗi 503 được chèn riêng để kiểm trạng thái lỗi và nút thử lại. |
| PASS | Kiểm lại tab hiện hành, trạng thái bảng tài khoản ở 390 px và tiến độ giáo trình sau restart với bản build CSS cuối. Ba tab trong khu vực học cùng giáo viên đo được tương phản 5,98:1. |
| SKIP | Full solution test, full CI local, load/benchmark/coverage và browser matrix theo giới hạn tài nguyên. Giọng TTS thực phụ thuộc thiết bị và giọng hệ điều hành. |

Thời lượng dùng khoảng từ lúc mở đến lúc hoàn thành phiên. Thống kê Teacher/Admin dùng cửa sổ 30 ngày. Bảng kết quả Admin hiển thị tối đa 150 phiên gần nhất trong cửa sổ đó. SQL dùng khoảng 1,31 GiB trên giới hạn container 3 GiB ở lần đo sau smoke. RAM khả dụng trước các lượt cuối còn khoảng 6,4–7,2 GiB. Sau kiểm thử, đã reset về fixture sạch và dừng stack demo, giữ volume SQL.

Lệnh chạy, reset và cấu hình thông tin đăng nhập cho các tài khoản giả có trong runbook. [Chạy Academic Demo](ACADEMIC-DEMO-RUNBOOK.md)
