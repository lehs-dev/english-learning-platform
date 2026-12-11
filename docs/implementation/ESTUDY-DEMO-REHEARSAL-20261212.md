# Diễn tập EStudy trên trình duyệt ngày 12/12/2026

Diễn tập trên bản Docker local dùng SQL Server `EStudyM0DemoV62`. Thao tác từ giao diện Guest, Learner, Teacher và Admin bằng nút, liên kết, trường nhập, phím và tải lại trang. Các thay đổi kiểm thử dùng tài khoản và nội dung giả. `EStudy_UseCase_NghiepVu.html` dùng để đối chiếu các nhóm nghiệp vụ. [Phạm vi sản phẩm hiện hành](../PRODUCT.md)

## Kết quả trên giao diện

| Nhóm | Thao tác và kết quả quan sát được |
| --- | --- |
| UC01 · Guest | Gõ sai, xin gợi ý, gõ đúng, bỏ qua, kết thúc và chơi lại. Đăng ký email giả, đăng nhập, vào tài khoản dùng thử và đăng xuất. Chi tiết khóa hiện nút yêu cầu đăng nhập để ghi danh. Mailpit nhận thư và liên kết mở đúng form đặt lại. |
| UC02 · Hồ sơ học viên | Hoàn thành 6 bước thiết lập, mở và bỏ qua tour, đổi thời lượng ngày, bật và tắt giao diện tối. |
| UC03 · Tự học theo kỹ năng | Làm bài gõ câu mới, Test ngữ pháp, đọc hiểu, nghe mẫu IPA và tự xác nhận, phát video, chọn phụ đề, mở lời thoại và làm bài chọn nghĩa. Nút thu âm hiển thị phản hồi rõ khi trình duyệt từ chối mic. |
| UC04 · Lượt học và đánh giá | Tạm dừng, F5 và tiếp tục đúng bản nháp. Hủy bắt đầu lại giữ bản nháp. Xác nhận bắt đầu lại mở lượt trống. Nộp Test hiện 100% và lưu vào lịch sử. |
| UC05 · Từ điển và vốn từ | Tra `hello`, lưu từ, lật thẻ SRS, chọn **Nhớ**, nhận +2 XP và thấy hạn ôn mới. Tạo bộ riêng, thêm từ, đổi tên, F5 và hủy xác nhận xóa. |
| UC06 · Học cùng Teacher | Tìm khóa đã xuất bản, ghi danh, mở bài, phát MP4 và MP3, nộp Quiz sai rồi làm lại đúng, xem lời giải, hoàn thành và mở kết quả sau F5. Bản v1 lưu trữ vẫn có trong **Khóa của tôi**. |
| UC07 · Lộ trình và duy trì học | Điểm danh từ Trang chủ. Chọn **Tiếng Anh trong lớp học**, hoàn thành hai thẻ, thấy chương chuyển **Đã học**. Mở tiến độ, lịch sử và bảng xếp hạng. |
| UC08 · Bài giao và ứng tuyển | Theo liên kết bài giao, mở lượt mới, nộp 100% đúng hạn và đọc nhận xét. Nộp hồ sơ, xem lý do từ chối, gửi lại. Duyệt ứng viên độc lập rồi mở màn kích hoạt có hạn và các trường mật khẩu. |
| UC09 · Soạn khóa | Tạo khóa A1, thêm chương, bài giảng, văn bản, MP4 và MP3. Phát cả hai media trong preview. Mở và hủy các xác nhận xóa bản nháp, chương, bài và nội dung. |
| UC10 · Ngân hàng và trắc nghiệm | Tạo câu có bốn phương án, một đáp án đúng và lời giải. Chọn câu vào Quiz và nộp thử trong preview. Sửa lời giải trong ngân hàng, lưu trữ câu và tìm lại bằng bộ lọc. |
| UC11 · Phiên bản và hồ sơ công khai | Gửi duyệt, đọc góp ý, bổ sung ví dụ rồi gửi lại. Tạo bản sửa v2, lưu trữ bản v1. Lưu và gửi hồ sơ nghề nghiệp, Admin duyệt, danh bạ hiện chuyên môn và bằng cấp mẫu. |
| UC12 · Theo dõi học viên | Roster nhận lượt ghi danh. Giao một Quiz, sửa hướng dẫn, xem đúng hạn 100%, gửi nhận xét và thu hồi. Sau thu hồi, thẻ vẫn hiện điểm và nhận xét. Lọc báo cáo theo phiên bản và trả lời thảo luận. |
| UC13 · Tài khoản và quyền | Tạo Learner và Teacher liên kết. Thu rồi cấp lại quyền soạn, kiểm phiên Teacher cũ bị yêu cầu đăng nhập. Vô hiệu hóa và kích hoạt lại Teacher, đăng nhập và mở ngân hàng bằng phiên mới. |
| UC14 · Kiểm duyệt | Phân công người duyệt, mở nội dung và đáp án trong hồ sơ, gửi yêu cầu sửa rồi đọc góp ý ở Teacher. Duyệt khóa, hồ sơ ứng tuyển, hồ sơ công khai và lưu lý do từ chối. |
| UC15 · Công bố và báo cáo | Xuất bản, ẩn và khôi phục khóa giả. Learner báo cáo một bình luận thử. Admin phân công, ghi nhận điều tra, ẩn bình luận và lọc lại ở **Đã xử lý**. |
| UC16 · Điều hành | Lọc ghi danh theo khóa. Đối chiếu điểm của chính Learner diễn tập. Chọn thống kê 30 ngày và xem sự kiện thật trong nhật ký. Mục **Nội dung website** đã ẩn theo yêu cầu, đường dẫn cũ về **Tổng quan**. |
| Admin · Học liệu tự học | Lưu nháp, công bố bài gõ câu và F5. Learner tìm đúng tên, lọc A1, mở và đạt 100%. Admin lưu trữ, khôi phục rồi lưu trữ lại. Bài ẩn khỏi danh mục Learner và kết quả 100% vẫn có trong lịch sử. |

## Lỗi đã tái hiện và sửa

- **Màn trắng sau khi duyệt ứng viên.** Hạn kích hoạt gọi sai bộ định dạng ngày giờ. Cùng hồ sơ mở lại sau F5 và hiện hạn, các trường mật khẩu và nút kích hoạt. Console sạch trong lượt kiểm lại.
- **Bài gõ câu đã công bố tìm theo tên ra 0 kết quả.** Bộ lọc cũ chỉ xét tên nhóm. Danh mục giờ trả từng bài theo tên, nhóm và trình độ. Đã thử đúng bài trên A1, A2 và sau khi lưu trữ.
- **Hộp thoại phụ thuộc trình duyệt.** **Từ chối** hồ sơ và **Đổi tên** bộ từ chuyển sang form trong trang. **Bắt đầu lại**, **Thu hồi**, **Lưu trữ khóa**, các nút xóa của Teacher và bộ từ dùng xác nhận trong trang. Đã kiểm hủy và thực thi các thao tác có thể làm trên dữ liệu thử. Nút **Xem đáp án** của hoạt động Teacher cũ cũng dùng hộp xác nhận trong trang.
- **Bài giao và lượt học cũ.** Nộp Quiz trong lượt bắt đầu trước lúc giao vẫn giữ điểm khóa, còn bài giao hiện **Chưa làm**. Lượt mới chuyển sang **Hoàn thành đúng hạn · 100%**. Thẻ nhiệm vụ chưa hoàn thành có hướng dẫn ngay trên giao diện.
- **Mailpit của bản Docker.** Guest gửi yêu cầu và nhận được thư tại hộp thư demo. Liên kết mở đúng form đổi mật khẩu. SMTP đi qua loopback và chỉ nhận địa chỉ giả `@estudy.test`. [Cách chạy Mailpit cho bản Docker](../integration/ACADEMIC-DEMO-RUNBOOK.md#chạy-ba-container)

## Bằng chứng bổ sung và giới hạn

- Đối chiếu SQL cùng DB đang trình diễn. 17 khóa Teacher mẫu gồm 53 bài và 810 câu Quiz tại thời điểm kiểm tra. Mỗi bài có nội dung giảng và một Quiz. Mỗi câu có bốn lựa chọn và một đáp án hợp lệ. Giao diện build thành công. Frontend, API, SQL và Mailpit báo healthy. SQL Server giữ cùng phiên chạy giữa các lần cập nhật giao diện.
- Quy trình trên bao phủ các nhóm nghiệp vụ chính và các ca tái hiện được. Chưa chốt mọi biến thể của 84 mục trong tài liệu. Còn ca xác nhận xóa vĩnh viễn, bước gửi mật khẩu mới ở form khôi phục và kích hoạt Teacher, quyền mic và âm thanh vật lý trên máy trình chiếu.
- Guest hiện mở được danh mục và chi tiết khóa, sau đó phải đăng nhập để ghi danh. `PRODUCT.md` quy định danh mục và chi tiết dành cho Learner. Giữ hành vi đang chạy trong đợt diễn tập này. [Quy định Guest](../PRODUCT.md#guest)

## Kiểm lại sau phản hồi trên trình duyệt

- Guest mở **Xem danh mục** từ landing, lọc B1 và xem khóa **Giao tiếp trong môi trường làm việc** ở 1280 px và 390 px. Giáo trình hiện tên bài và nút đăng nhập để ghi danh. Đăng ký từ chối email sai định dạng và chấp nhận địa chỉ giả `@example.test`. Phiên mới có quyền Learner.
- Gõ câu A2 ghi đúng câu bỏ dấu chấm cuối và cho 1 điểm. Bóng đèn mở, ẩn rồi mở lại được. Câu đúng sau khi xem đáp án hiện **Chính xác! · Có hỗ trợ** và ghi 0 điểm. Chromium tải lại được kết quả 2/3 điểm. SQL Server có hai câu đúng tự làm và một câu đúng có hỗ trợ. Ô Điền từ ngữ pháp và Luyện dịch dùng cùng bố cục nhập với Gõ câu.
- Khi tắt giọng hệ thống trong Chromium headless, **Nghe chép**, từ **beautiful** và mẫu **about** nhận WAV thật từ API và phát đến sự kiện kết thúc. API sinh tệp khác nhau cho Anh–Anh và Anh–Mỹ. Kho từ chung có 4.923 đầu từ qua API, gồm 5.865 mục nghĩa Oxford trong SQL Server. Flashcard lật được.
- Ở cổng Giảng viên, nút **Mở trình soạn khóa** dẫn đến danh sách khóa. Form tạo mới hiển thị ở 1280 px và 390 px, giới hạn ba nhãn và lưu bản nháp A2. Tải lại trang mở đúng bản nháp. SQL Server xác nhận trạng thái `Draft`. Bản demo dùng lại SQL Server `EStudyM0DemoV62` hiện có.
- Build riêng API và frontend qua Docker thành công. `tests/academic_demo_study_materials.py` xác minh quyền, lưu phiên theo phiên bản học liệu, chấm điểm và SRS sau khi tích hợp Oxford. [Cách vận hành bản demo](../integration/ACADEMIC-DEMO-RUNBOOK.md)

## Kiểm lại dữ liệu Teacher và Admin

- SQL Server demo có 13 phiên bản đang công bố và 41 bài tại thời điểm kiểm tra. Mỗi bài có một bộ trắc nghiệm. **Bước đầu giao tiếp tiếng Anh** v1 còn bài gõ cũ và cửa sổ công bố đã kết thúc. Bản v3 đang công bố có bốn bộ trắc nghiệm.
- Chromium mở đường dẫn Teacher v1, theo liên kết đến đúng v3 rồi quay lại xem v1 trong **Lịch sử phiên bản**. Admin thấy Ms. Linh trong hàng chờ và mở được giáo trình của **Tiếng Anh tại quán cà phê**.
- Teacher thấy bài giao **Quiz mở đầu · Bước đầu giao tiếp tiếng Anh** cho Minh Anh. Learner mở bài giao và đến đúng bài **Câu đơn và to be · Bài 2** của v3. SQL Server ghi một ghi danh mẫu trên v3 và một bài Quiz. Chạy lại seed trên cùng DB giữ nguyên ID và hạn nộp.

## Kiểm lại sau khi đưa bài tập vào giáo trình

- Chromium chạy một luồng Guest, Teacher, Admin và Learner trên Docker local. Teacher tạo bản nháp và thêm bài trực tiếp, thử chọn tự động theo dải A1–B1 rồi chọn từng câu, tải MP4 và MP3 ngay tại bài. Xem trước phát cả hai tệp. Gửi lại cùng yêu cầu gắn tệp giữ nguyên số mục. Admin phát media và gửi góp ý. Teacher đọc góp ý rồi gửi duyệt lại để Admin duyệt và xuất bản. Learner thấy **1 bài học** cùng **1 bài test · 1 video · 1 audio** của khóa và bài, phát hai tệp, nộp trắc nghiệm và mở lại kết quả sau F5. Khóa giả của lần kiểm thử đã được ẩn khỏi danh mục.
- Ở 390 px, các nút soạn bài và số lượng nội dung của Learner nằm trong chiều rộng màn hình. API từ chối câu thiếu CEFR, C2 và bốn lựa chọn trùng, chọn tự động có phân bố theo cấp và bỏ qua câu đã chọn. Kết quả đếm dùng đúng phiên bản, kể cả đề cương phiên bản cũ mà Learner đã ghi danh.
- SQL Server `EStudyM0DemoV62` xác nhận khóa kiểm thử có một bài, một Quiz, một MP4 và một MP3 ở trạng thái `Ready`, cùng hai vòng duyệt `Returned` và `Approved`. Sau khi ẩn khóa kiểm thử, 14 phiên bản đang hiển thị có 41 bài và 41 Quiz. Các API Giao bài demo trả 404 và 68 bản ghi lịch sử vẫn còn trong SQL. Có 13 câu cũ chưa có trình độ, chờ Teacher bổ sung để đưa vào bộ mới.
- Build API và frontend qua Docker thành công. 61 unit test có trọng tâm về soạn khóa, duyệt và ghi danh đã qua. [Cách vận hành và tài khoản demo](../integration/ACADEMIC-DEMO-RUNBOOK.md)

## Kiểm tiếp khóa QA 1212 K7 trên trình duyệt tích hợp

Kiểm thử ngày 12/12/2026 (UTC+7) bằng chuột và bàn phím trên một tab của bản demo Docker local. Khóa **QA 1212 K7 - Greetings**, A2, v1, do Ms. Linh soạn. Tài khoản kiểm thử là `teacher@estudy.test`, `admin@estudy.test` và học viên riêng `qa-1212-k7@estudy.test`. Học viên mới dùng mật khẩu Learner của cấu hình demo và chọn trình độ A2 trong bước thiết lập. [Runbook](../integration/ACADEMIC-DEMO-RUNBOOK.md#tài-khoản-giả) · [Khóa ở Teacher](http://localhost:5173/#/teacher/courses/128129b9-42d9-45e1-8330-fd45034cbf9a) · [Khóa ở Học viên](http://localhost:5173/#/khoa-hoc/128129b9-42d9-45e1-8330-fd45034cbf9a)

### Thao tác và kết quả

| Thao tác | Kết quả quan sát được |
| --- | --- |
| Teacher đăng nhập lại, mở đúng v1 và bấm **Gửi duyệt**. | Ban đầu là **Yêu cầu sửa**, còn góp ý của Admin và tóm tắt `Browser QA demo. Example: Good morning, I am Linh. Nice to meet you.` Sau khi bấm, trang báo **Đã gửi kiểm duyệt** và chuyển sang **Chờ duyệt**. |
| Admin tìm `QA 1212 K7` trong hàng chờ, mở hồ sơ, bấm **Duyệt khóa học**, mở lại và bấm **Xuất bản khóa học**. | Hồ sơ v1 hiển thị đúng tóm tắt đã sửa. Duyệt chuyển sang **Đã duyệt · Chờ xuất bản**. Xuất bản chuyển khóa sang danh sách **Khóa đã xuất bản** với trạng thái **Hiện hành**. Cả hai nút thực thi ngay sau một lần bấm nên không có bước **Hủy** tại hai thao tác này. |
| Đăng ký học viên với xác nhận mật khẩu khác mật khẩu, đóng form rồi mở lại. Đăng ký đúng và nhấn Enter ở màn đăng nhập. | Lần sai hiện **Mật khẩu xác nhận chưa khớp**. Mở lại thấy form trống. Lần hợp lệ cho đăng nhập và hoàn tất thiết lập 6 bước. |
| Vào **Học cùng giáo viên**, tìm `QA 1212 K7`, mở khóa, bấm tên **Hello and introductions** trước khi ghi danh rồi chọn **Ghi danh**. | Trước ghi danh, tên bài là văn bản và bấm vào vẫn ở trang khóa. Sau ghi danh, hai bài thành liên kết và mở được. Khóa hiển thị **2 bài học · 1 bài test · 0 video · 0 audio**. Bài 1 có 1 bài test, bài 2 có 0. |
| Mở **Hello and introductions**, chỉ chọn `Good night` cho câu 1 rồi thử bấm **Nộp bài**. Chọn thêm `is` cho câu 2 và nộp. | Khi thiếu câu 2, nút bị khóa và bấm không gửi. Nộp đủ hai câu sai được **0/2 câu đúng · 0/2 điểm (0%)**, hiện lựa chọn đã nộp, đáp án `Good morning`, `am` và lời giải của cả hai câu. |
| Bấm **Hoàn thành bài học** sau lượt 0 điểm, sang **Goodbye and recap**, mở nội dung và bấm **Tạm dừng**. | Bài 1 hoàn thành với **+20 XP**. Mở được nội dung bài 2 và thấy **Bài học đã tạm dừng** sau khi bấm. Tiến độ khóa là **1/2**. |
| Quay lại bài 1, bấm **Học lại bài**, chọn `Good morning` và `am`, nộp rồi tải lại khi đang ở kết quả. | Lượt mới đạt **2/2 câu đúng · 2/2 điểm (100%)**. Dùng lệnh tải lại của trình duyệt tích hợp, thấy màn hình **Đang tải hồ sơ…** rồi cùng URL mở lại. Điểm, hai lựa chọn, hai lời giải và một mục lịch sử của lượt học này còn hiển thị. Hoàn thành lượt học lại nhận **+10 XP** do lần đầu đạt điểm hoàn hảo, tổng **30 XP**. |
| Học viên thử gửi bình luận toàn khoảng trắng, nhập một nháp và bấm **Hủy**, rồi mở lại và gửi câu hỏi hợp lệ. | Khoảng trắng không tạo bình luận. **Hủy** đóng form và mở lại thấy ô trống. Câu hỏi `QA 1212 K7: Can I say “Good morning” at 11 a.m.?` xuất hiện trong thảo luận bài 1. |
| Teacher tìm **Học viên QA 1212 K7**, mở lượt ghi danh, rồi vào **Báo cáo** áp dụng bộ lọc đúng v1. | Học viên có một ghi danh vào khóa QA, hoàn thành **1/2** bài và điểm Quiz cao nhất **100%**. Tổng quan hiện hai kết quả **0%** và **100%**. Báo cáo bài 1 hiện **2 lượt nộp**, trung bình **50%** và một bình luận chờ phản hồi. |
| Teacher mở thảo luận từ Báo cáo, nhập nháp trả lời và bấm **Hủy**, sau đó mở lại và gửi câu trả lời. Đăng nhập lại bằng học viên và mở bài 1. | Mở lại ô trả lời thấy trống. Học viên thấy phản hồi của **Ms. Linh · Giảng viên** ngay dưới câu hỏi, xác nhận dùng `Good morning` lúc 11 giờ và chuyển sang `Good afternoon` từ trưa. Tiến độ **1/2**, **30 XP** và liên kết **Kết quả gần nhất** còn hiển thị. |

### Lỗi giao diện

**Bộ lọc Tất cả bỏ sót hồ sơ Yêu cầu sửa**

- **Tái hiện ở phiên trước.** Trong Admin → **Kiểm duyệt khóa**, tìm `QA 1212 K7`, mở hồ sơ đang **Chờ duyệt** và gửi **Yêu cầu sửa** với góp ý hợp lệ. Giữ từ khóa và lần lượt chọn **Tất cả**, **Yêu cầu sửa**, rồi **Tất cả**.
- **Mong đợi.** Cả hai bộ lọc đều hiện hồ sơ khớp từ khóa trong trạng thái **Yêu cầu sửa**.
- **Thực tế.** **Tất cả** trả `0/0 mục`. **Yêu cầu sửa** trả `1/1` và hiện đúng khóa. Trở về **Tất cả** thì khóa biến mất. Lần kiểm tiếp đã đưa v1 qua vòng duyệt thứ hai đến **Hiện hành**. Số liệu tái hiện của trạng thái **Yêu cầu sửa** thuộc phiên trước.

**Gửi bình luận khoảng trắng thiếu phản hồi**

- **Tái hiện.** Dùng học viên đã ghi danh, mở **Hello and introductions** → **Viết bình luận**, nhập ba dấu cách, bấm **Gửi**.
- **Mong đợi.** Giao diện khóa nút **Gửi** hoặc yêu cầu nhập nội dung hợp lệ.
- **Thực tế.** Nút vẫn bật. Bấm **Gửi** giữ form mở và danh sách vẫn trống. Không thấy thông báo hướng dẫn trong form.

### Đối chiếu SQL Server và mục chưa xác minh

- Truy vấn chỉ đọc trên `EStudyM0DemoV62` qua `127.0.0.1` xác nhận v1 `Published`, đúng tóm tắt, hai vòng duyệt `Returned` và `Approved`, hai bài và một bộ `quiz/1`. Học viên có một ghi danh `Active`. Hai lượt nộp bài 1 có điểm `0/2` và `2/2`, cả hai phiên là `Completed` và lưu lời giải. Phiên bài 2 là `Paused`. Sổ XP ghi `LessonCompleted +20` và `LessonPerfect +10`. Thảo luận có đúng câu hỏi của Learner và một bản ghi Teacher trỏ đến câu hỏi qua `ParentId`.
- **Tải lại.** Lệnh tải lại của trình duyệt tích hợp đã xác minh dữ liệu. F5 và Ctrl+R giữ nguyên trạng thái mở của lịch sử trên màn hình, nên hai phím tắt chưa được xác nhận là đã tải lại tài liệu.
- **Media.** Phiên trước đã mở và đóng hộp tải, kiểm tra nút khi thiếu tệp. Tải lên thành công và phát video/audio chưa được kiểm trên khóa QA này. Bản v1 có **0 video · 0 audio**.
- Giữ khóa, ghi danh, lượt học và thảo luận trong DB demo để đối chiếu. Tab cuối mở đúng bài 1 bằng học viên QA. [Bài 1](http://localhost:5173/#/khoa-hoc/128129b9-42d9-45e1-8330-fd45034cbf9a/ebe0d5ee-4ee4-4b1a-8733-7c41b33daa1e) · [Kết quả 0/2](http://localhost:5173/#/khoa-hoc/128129b9-42d9-45e1-8330-fd45034cbf9a/ebe0d5ee-4ee4-4b1a-8733-7c41b33daa1e/56f598de-bd9c-4021-9159-ada284069f9a) · [Kết quả 2/2](http://localhost:5173/#/khoa-hoc/128129b9-42d9-45e1-8330-fd45034cbf9a/ebe0d5ee-4ee4-4b1a-8733-7c41b33daa1e/e4656d9e-5a44-4881-9aea-95ede081445c)

## Khắc phục hai lỗi sau lượt QA 1212 K7

- **Kiểm duyệt khóa.** Truy vấn danh sách mặc định tính cả **Yêu cầu sửa** trước khi tìm kiếm, đếm và phân trang. Hồ sơ ở trạng thái này hiển thị **Chờ giảng viên sửa và gửi lại**. Trên trình duyệt tích hợp, tìm `QA Kiểm duyệt 522ed73b` trước khi sửa cho `0/0` ở **Tất cả** và `1/1` ở **Yêu cầu sửa**. Sau khi cập nhật và tải lại, chuyển **Tất cả → Yêu cầu sửa → Tất cả** đều cho `1/1`. Bộ lọc **Chờ duyệt** trả `3/3` và mở được chi tiết hồ sơ. Kiểm tra HTTP đối chiếu đủ 5 hồ sơ với các bộ lọc trạng thái và tìm đúng hai hồ sơ trả về bằng tên hoặc ID. [Truy vấn](../../src/EStudy.Infrastructure/Persistence/AdminReviewStore.cs) · [Ca hồi quy HTTP](../../tests/academic_demo_smoke.py)
- **Thảo luận.** Form khóa **Gửi** khi ô trống. Nhập ba dấu cách trong **Viết bình luận** hoặc **Trả lời** giữ nút khóa và hiện **Nhập nội dung trước khi gửi.** Nội dung hợp lệ bật lại nút và bỏ thông báo. Đã bấm **Hủy** trên bản nháp thử. API trả HTTP 400 với yêu cầu toàn dấu cách. [Form](../../client/src/CourseDiscussion.jsx) · [Ca hồi quy trình duyệt](../../tests/academic_demo_studio.cjs)
- Build Docker cho API và frontend theo lượt, rồi cập nhật hai dịch vụ trên stack local hiện có. SQL Server giữ cùng container. Truy vấn chỉ đọc sau kiểm thử xác nhận khóa v1 **Published**, một ghi danh, hai lượt nộp `0/2` và `2/2`, một câu hỏi và một trả lời. Đã kiểm cú pháp hai tệp kịch bản hồi quy. Ca HTTP tập trung và kiểm tay trong trình duyệt đã qua. Hai kịch bản smoke đầy đủ chưa chạy ở lượt sửa này.

## Đồng bộ nút và biểu mẫu Teacher, Admin

- Dùng chung chiều cao cho nút chính và các trường một dòng, căn đáy thanh lọc, đặt nhãn phía trên ô nhập và làm rõ hiệu ứng khi di chuyển bằng bàn phím. Hộp thoại nhập liệu ngắn dùng chiều rộng gọn hơn. [CSS hai cổng](../../client/src/staff-workspace.css) · [Web Design Guidelines](https://github.com/vercel-labs/agent-skills/tree/main/skills/web-design-guidelines) · [Hướng dẫn bố cục form](https://designsystem.parliament.uk/how-tos/designing-forms/)
- Build và cập nhật riêng frontend Docker local. Trong trình duyệt tích hợp, kiểm form **Tạo khóa học** với tên, tóm tắt, trình độ và nhãn mẫu rồi bấm **Hủy**. Ô tên, ô trình độ và cặp nút đo được 44 px trên desktop. Tại **Kiểm duyệt khóa**, hai trường lọc đều cao 44 px và cùng hàng. Tìm hồ sơ trả về được `1/1`, xóa từ khóa trở về `5/5`. Form **Phân công người duyệt** nhận chọn người và lý do. Escape đóng form và trả focus về nút mở.
- Ở khung hẹp, form Teacher chuyển sang một cột và cả hai hộp thoại thử vừa chiều rộng. SQL Server xác nhận không phát sinh khóa `English for Travel` và hồ sơ `DEMO` vẫn chưa có người duyệt. Đã chụp màn hình form Teacher, hàng chờ và form Admin trên bản demo.

### Ô nhập và nút tích chọn

- Ô nhập, vùng văn bản và hộp chọn dùng nền nhẹ và viền rõ khi có focus. Checkbox và radio giữ thẻ input gốc, có dấu chọn riêng và trạng thái bị khóa. Nhãn Teacher và lựa chọn đáp án Admin đổi nền khi được chọn. [CSS chung](../../client/src/staff-workspace.css)
- Build và cập nhật frontend Docker local. Trên trình duyệt tích hợp, Teacher chọn đủ ba nhãn bằng chuột và Space, thấy các nhãn còn lại bị khóa, rồi bỏ chọn để mở lại. Admin nhập bốn phương án và chọn đáp án bằng Space và các phím mũi tên. Cả bốn nhãn đáp án cùng chiều rộng trên desktop. Khung hẹp giữ nội dung trong hộp thoại, còn trang nền Học liệu tự học vẫn có cuộn ngang. Đã đóng hai form thử và đối chiếu SQL Server, cả hai mẫu có `0` bản ghi. Ảnh desktop của hai form được gửi trong cuộc trò chuyện.

## Kiểm tra seed, SQL Server và độ ổn định demo

### Dữ liệu mới

| Khóa | Trình độ | Trạng thái | Số bài và quiz |
| --- | --- | --- | --- |
| Hỏi giờ và hẹn gặp bằng tiếng Anh | A1 | Đã công bố | 3 |
| Báo hành lý thất lạc tại sân bay | A2 | Đã công bố | 3 |
| Cập nhật tiến độ dự án bằng tiếng Anh | B1 | Đã công bố | 3 |
| Góp ý lịch sự trong nhóm | B1 | Chờ duyệt | 2 |
| Thảo luận cách giảm rác nhựa | B2 | Yêu cầu sửa | 2 |

Mỗi bài có hướng dẫn và hai câu hỏi biên soạn riêng cho demo. Mỗi câu có bốn lựa chọn khác nhau, một đáp án và lời giải. Seed thêm hai học liệu Gõ câu, hai Ngữ pháp, hai Đọc & dịch và ba ghi danh mẫu cho Minh Anh và Ngọc Hà. [Nguồn fixture](../../src/EStudy.Infrastructure/AcademicDemo/AcademicBootstrap.Rehearsal.cs)

### Kết quả kiểm tra

- Build API và frontend Docker theo lượt và cập nhật stack local hiện có. API tự nạp seed khi khởi động. Khởi động lại API lần hai trên cùng SQL Server `EStudyM0DemoV62` qua loopback cho cùng số bản ghi và cùng fingerprint của ID, phiên bản và revision. Danh mục từ 15 lên 18 phiên bản đang hiện. SQL đọc được 13 bài, 13 quiz, 26 câu hợp lệ và 6 học liệu mới. Khóa `QA 1212 K7` vẫn có hai bài đăng và hai lượt nộp đã lưu.
- `DBCC CHECKDB` ở chế độ `PHYSICAL_ONLY`, `MAXDOP = 1` báo 0 lỗi cấp phát và 0 lỗi nhất quán trong phạm vi lệnh. SQL không có khóa ngoại bị tắt hoặc mất trust. Giáo trình đang hiện có một bài QA `Goodbye and recap` chủ ý chỉ có bài giảng. Ngân hàng còn 13 câu cũ thiếu CEFR, giữ để tra cứu và chưa đủ điều kiện chọn tự động.
- `academic_demo_readiness.py` chạy tuần tự và đạt 84 ca HTTP, gồm mở hết 18 khóa trong danh mục và các nhóm API chính theo bốn vai trò. Hai bản ghi danh của Minh Anh thuộc khóa đã bị ẩn trả `404 content.not_found` khi mở giáo trình, đúng với bản ghi chặn trong SQL. [Lệnh kiểm trước buổi demo](../integration/ACADEMIC-DEMO-RUNBOOK.md#kiểm-tra-nhanh)
- Trình duyệt tích hợp mở danh mục Guest, đủ 13 mục Admin, 7 mục Teacher và 10 mục Learner. Admin đọc quiz và đáp án của hồ sơ mới đang chờ duyệt, rồi mở nội dung song ngữ của học liệu đã công bố. Teacher đọc đúng góp ý trên khóa B2 cần sửa. Minh Anh thấy ghi danh seed, hoàn thành bài **Báo chưa thấy vali** với 2/2 điểm và xem lại lời giải sau tải lại. SQL xác nhận lượt `Completed` cùng 20 XP hoàn thành và 10 XP điểm hoàn hảo. Clip **English greetings** phát từ tệp local và tải track phụ đề English. Log lỗi của tab trống trong lượt kiểm.
- Sửa cách đọc danh sách video cá nhân có định dạng cũ để tab **Video của tôi** luôn nhận một danh sách. Hai kiểm thử Node về dữ liệu cũ và dữ liệu sai dạng đã qua. Sửa tra cứu media seed để dùng lại entity EF đã được theo dõi khi cùng tệp được tham chiếu trước khi lưu. Lượt này đã kiểm tích hợp với fixture media hiện hành. [Kiểm thử video cá nhân](../../client/tests/saved-video-links.test.mjs) · [Seed media](../../src/EStudy.Infrastructure/AcademicDemo/AcademicBootstrap.PublishedLessons.cs)
- Phạm vi còn lại gồm tải lên tệp Teacher mới, âm thanh và mic trên thiết bị trình chiếu, luồng Mailpit đặt lại mật khẩu và diễn tập trên DB trống. Lượt kiểm dùng DB demo hiện hành và tập trung vào các màn hình và API kể trên.
