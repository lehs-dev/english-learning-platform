# Ca sử dụng EStudy V6.2

Sơ đồ Mermaid dùng các nút làm ca sử dụng. Mỗi đặc tả ghi điều kiện, luồng bình thường và tác động thấy được ở bản demo. [Yêu cầu FR/NFR](SRS.md) · [Sơ đồ tuần tự](SEQUENCE-DIAGRAMS.md)

```mermaid
flowchart LR
    Guest[Guest]
    Learner[Learner]
    Teacher[Teacher]
    Admin[Admin]
    subgraph EStudy["EStudy V6.2"]
      Catalog([UC-01 Khám phá khóa học])
      Auth([UC-02 Đăng ký và đăng nhập])
      Setup([UC-03 Thiết lập học tập])
      Home([UC-04 Theo dõi học tập])
      Self([UC-05 Luyện bài tự học])
      Bank([UC-06 Tra từ và quản lý kho])
      Review([UC-07 Ôn từ đến hạn])
      Path([UC-08 Học theo giáo trình])
      Enroll([UC-09 Ghi danh])
      Course([UC-10 Học bài trong khóa])
      Studio([UC-11 Soạn khóa và gửi duyệt])
      Publish([UC-12 Duyệt, xuất bản và ẩn khóa])
      Assign([UC-13 Giao và làm bài tự học])
      Apply([UC-14 Xét hồ sơ ứng tuyển])
      Users([UC-15 Quản lý tài khoản])
      Reports([UC-16 Xem số liệu và cập nhật thông báo])
    end
    Guest --> Catalog & Auth
    Learner --> Setup & Home & Self & Bank & Review & Path & Enroll & Course & Assign & Apply
    Teacher --> Studio & Assign & Reports
    Admin --> Publish & Apply & Users & Reports
```

## UC-01 · Khám phá khóa học · FR-01

- **Tác nhân** Guest, Learner.
- **Tiền điều kiện** Frontend và catalog API sẵn sàng để tải danh mục. Khung thử gõ nằm trên landing.
- **Luồng chính** Guest gõ câu mẫu, xem phản hồi, mở **Danh mục khóa học** hoặc **Giảng viên**, lọc theo tên/trình độ và mở chi tiết. Giao diện hiển thị danh sách bài của phiên bản đang công bố và nút **Đăng nhập để ghi danh** với Guest.
- **Ngoại lệ** Danh mục trống hiện thông báo. Lỗi tải có **Thử lại**. Phiên bản bị ẩn hoặc không công bố trả `404` ở catalog detail.
- **Hậu điều kiện** Có thể xem học liệu công khai ở mức giới thiệu. Bài thử gõ không ghi điểm/XP vào tài khoản.

## UC-02 · Đăng ký và đăng nhập · FR-02

- **Tác nhân** Guest đăng ký Learner. Learner, Teacher và Admin đăng nhập.
- **Tiền điều kiện** API Academic chạy trên đúng DB demo, trình duyệt nhận cookie. Teacher/Admin sử dụng tài khoản seed hoặc tài khoản đã được cấp theo luồng tương ứng.
- **Luồng chính** Guest mở **Đăng ký**, nhập tên, email giả và mật khẩu lặp lại. Server tạo Identity và trạng thái Learner, đánh dấu email đã xác nhận theo mô phỏng. UI đăng nhập và đọc thông tin tài khoản. Teacher dùng trang chính, Admin vào `/admin`. Khi chọn **Đăng xuất**, cookie phiên được thu hồi ở trình duyệt.
- **Ngoại lệ** Email ngoài miền demo, email trùng hoặc mật khẩu sai rule bị từ chối. Sai mật khẩu, sai cổng hoặc tài khoản bị đình chỉ trả `401`. Có giới hạn đăng ký và đăng nhập.
- **Hậu điều kiện** Phiên đã xác nhận đi vào đúng workspace. Learner mới đến thiết lập.

## UC-03 · Hoàn tất thiết lập học tập · FR-03

- **Tác nhân** Learner.
- **Tiền điều kiện** Đã đăng nhập. Learner mới có hồ sơ với `onboarded=false`.
- **Luồng chính** Chọn trình độ/chứng chỉ, mục tiêu, giọng, thời gian mỗi ngày, tùy chọn chia sẻ rồi xem lại. Chọn **Bắt đầu học**. API kiểm tra và lưu Academic profile cùng `identity.LearningProfiles` cho các use case V3.
- **Ngoại lệ** Trình độ mục tiêu thấp hơn hiện tại hoặc giá trị không hợp lệ bị chặn. Khi lưu lỗi, form hiển thị lỗi và giữ nháp trên thiết bị. Các luồng học cần thiết lập trả `403` khi chưa đủ điều kiện.
- **Hậu điều kiện** Mở **Trang chủ** và khôi phục thiết lập từ SQL sau tải lại.

## UC-04 · Theo dõi học tập · FR-04

- **Tác nhân** Learner.
- **Tiền điều kiện** Đã thiết lập hồ sơ.
- **Luồng chính** Xem kế hoạch từ trang chủ, chọn **Điểm danh**, mở bài gợi ý. Sau khi học, đọc XP, streak, hoạt động bảy ngày và vào **Tiến độ & xếp hạng** để xem lịch sử hai engine.
- **Ngoại lệ** Lịch sử trống hiển thị lời nhắc. Điểm danh lại cùng ngày lưu một ngày. Khi lỗi API, UI báo lỗi và cung cấp thử lại ở màn tải.
- **Hậu điều kiện** Ngày hoạt động và kết quả đã lưu được phản ánh khi đọc lại dashboard.

## UC-05 · Luyện bài tự học · FR-05, FR-06, FR-08, FR-09, FR-10, FR-11

- **Tác nhân** Learner.
- **Tiền điều kiện** Đã thiết lập. Hoạt động và chế độ có trong catalog server hoặc thuộc nguồn từ được phép.
- **Luồng chính** Mở một module, chọn bài và hình thức, bấm **Bắt đầu luyện**. Server lưu snapshot hoặc tiếp tục phiên khớp. Learner nộp đáp án, bỏ qua mục có điểm hoặc tự xác nhận ở mục tương ứng. Sau mục cuối đã trả lời, chọn **Tiếp tục** để lưu kết quả, rồi có thể ôn câu sai.
- **Ngoại lệ** Kiểm tra yêu cầu hoạt động có thể chấm, giấu điểm và đáp án của mục chấm trong lúc làm. Câu dùng hỗ trợ tính 0. Thiếu mục chưa thể chốt. Phiên của tài khoản khác không truy cập được. Mic hoặc TTS có thể không khả dụng trên máy.
- **Hậu điều kiện** Ghi kết quả có điểm hoặc tự xác nhận theo loại mục. XP chỉ phát sinh theo điều kiện ledger. Tệp ghi âm thuộc trình duyệt trong phiên giao diện.

## UC-06 · Tra từ và quản lý kho · FR-06, FR-12

- **Tác nhân** Learner.
- **Tiền điều kiện** Đã thiết lập và tải từ điển EStudy.
- **Luồng chính** Mở Cú EStudy hoặc chạm từ ở bài đọc, tra `hello`, nghe mẫu nếu thiết bị hỗ trợ và lưu từ. Trong **Từ vựng của tôi**, tạo bộ, thêm từ đã lưu, đổi tên hoặc xóa bộ.
- **Ngoại lệ** Từ ngoài kho có thể không tìm thấy. Danh sách vượt giới hạn hoặc bộ trùng tên bị từ chối. Xóa bộ giữ từ trong kho, bỏ lưu từ sẽ bỏ lịch ôn của từ đó.
- **Hậu điều kiện** Kho, bộ từ và lịch sử tra cập nhật trên SQL. Từ mới lưu đến hạn ngay.

## UC-07 · Ôn từ đến hạn · FR-07

- **Tác nhân** Learner.
- **Tiền điều kiện** Có từ đã lưu với `dueAt` bằng hoặc trước giờ server.
- **Luồng chính** Vào **Từ vựng của tôi → Ôn từ đến hạn**, bắt đầu phiên, lật thẻ và chọn **Quên · 10 phút**, **Khó**, **Nhớ** hoặc **Dễ**. Server cập nhật bậc và hạn, rồi UI cho hoàn thành lượt ôn khi đã đánh giá đủ thẻ.
- **Ngoại lệ** Nếu thẻ đã được ôn hoặc bỏ lưu sau khi mở phiên, server từ chối câu đó và yêu cầu cập nhật. Đánh giá lặp cùng mục trong phiên đã ghi trả `changed=false`.
- **Hậu điều kiện** Lịch mới được lưu theo tài khoản. Điểm bài là `null`. Chỉ mức đủ điều kiện nhận XP của lượt ôn.

## UC-08 · Chọn và học theo giáo trình · FR-13, FR-14, FR-15

- **Tác nhân** Learner.
- **Tiền điều kiện** Đã thiết lập. Có phiên bản giáo trình đã phát hành.
- **Luồng chính** Mở **Lộ trình**, chọn giáo trình rồi bấm **Chọn giáo trình**. Mở mục khả dụng. Với bài khóa, hệ thống phân giải phiên bản/bài và ghi danh nếu thiếu. Với nhóm từ, hệ thống tải các mục đúng nhóm SQL để học. Hoàn thành rồi quay lại xem **Đã học** hoặc **Đã đạt**.
- **Ngoại lệ** Lựa chọn cũ hoặc đổi tài khoản gây `409`. Mục tạm ẩn hay nhóm không thuộc giáo trình đang chọn trả `404`. Chọn nghĩa yêu cầu ít nhất hai nghĩa phân biệt.
- **Hậu điều kiện** Có một lựa chọn đang hoạt động. Tiến độ bài khóa lấy từ phiên V3 đã hoàn thành. Tiến độ nhóm từ lấy từ phiên tự học của nhóm đó.

## UC-09 · Ghi danh khóa công bố · FR-14

- **Tác nhân** Learner, Guest chuyển sang đăng nhập.
- **Tiền điều kiện** Learner đã thiết lập. Phiên bản có cửa sổ công bố đang mở và chưa bị chặn.
- **Luồng chính** Tìm khóa, mở chi tiết, chọn **Ghi danh miễn phí**. API kiểm actor và phiên bản rồi tạo ghi danh. Quay về danh mục để xem **Khóa của tôi**.
- **Ngoại lệ** Chưa đăng nhập thì UI mở form. Phiên bản không khả dụng bị từ chối. Retry cho cùng Learner và phiên bản trả ghi danh cũ nếu vẫn được phép.
- **Hậu điều kiện** Ghi danh khóa phiên bản cụ thể, có thể chọn bài và hình thức học.

## UC-10 · Học bài trong khóa V3 · FR-15

- **Tác nhân** Learner.
- **Tiền điều kiện** Có ghi danh do mình sở hữu và còn được phép mở phiên của phiên bản đã ghim.
- **Luồng chính** Chọn bài, chọn **Học**, **Luyện tập** hoặc **Kiểm tra**, bấm **Mở bài học**. Đọc hoặc xác nhận hướng dẫn khi được yêu cầu, trả lời bài tập, rồi **Hoàn thành bài học**. Có thể tạm dừng và tiếp tục. UI tải kết quả và tiến độ.
- **Ngoại lệ** Revision cũ, phiên đã tạm dừng, thiếu mục bắt buộc hoặc yêu cầu snapshot không khớp bị từ chối. Sau khi Admin ẩn khóa, không tiếp tục phiên bị chặn. Chủ sở hữu vẫn đọc được kết quả đã hoàn thành theo quyền còn lại.
- **Hậu điều kiện** Snapshot, kết quả và grant đủ điều kiện được lưu. Lịch sử Learner có tiêu đề khóa nguồn.

## UC-11 · Soạn khóa và gửi duyệt · FR-16

- **Tác nhân** Teacher.
- **Tiền điều kiện** Có quyền soạn khóa. Sửa một phiên bản được phép với revision mới nhất.
- **Luồng chính** Vào **Khóa học → + Tạo khóa học**, nhập thông tin, **+ Thêm bài học**, **+ Thêm bài tập** gõ câu, rồi **Gửi duyệt**. Với khóa công bố, có thể **Tạo bản sửa** để soạn một phiên bản mới.
- **Ngoại lệ** Thiếu bài hoặc nội dung bài không hợp lệ thì không vào hàng duyệt. Bản nháp có lịch sử duyệt không xóa được bằng thao tác **Xóa bản nháp**. Thu quyền soạn khiến Studio bị chặn, roster vẫn khả dụng.
- **Hậu điều kiện** Một lượt duyệt đang mở gắn với phiên bản `InReview`. Teacher có thể sửa và gửi lại khi Admin yêu cầu sửa.

## UC-12 · Duyệt, xuất bản và ẩn khóa · FR-18

- **Tác nhân** Admin, sau đó Guest/Learner xác nhận độ hiển thị.
- **Tiền điều kiện** Admin có quyền tương ứng. Hồ sơ duyệt hiện hành của phiên bản đã gửi.
- **Luồng chính** Mở **Kiểm duyệt khóa → Xem hồ sơ**, chọn **Duyệt khóa học** hoặc **Yêu cầu sửa** kèm góp ý. Sau duyệt, mở hồ sơ lần nữa và **Xuất bản khóa học**. Để ẩn khẩn cấp, ở **Khóa đã xuất bản** chọn **Ẩn khóa**, nhập lý do và xác nhận.
- **Ngoại lệ** Revision, lượt duyệt hoặc phiên bản đang công bố thay đổi trả `409`. Contributor và tài khoản liên kết không được tự kiểm duyệt/xuất bản nội dung liên quan.
- **Hậu điều kiện** Phiên bản công bố có cửa sổ hoạt động, Guest tìm thấy từ danh mục. Ẩn khóa ghi access block và audit để chặn học nội dung và loại phiên bản khỏi danh mục.

## UC-13 · Giao bài và theo dõi kết quả · FR-17

- **Tác nhân** Teacher, Learner nhận bài.
- **Tiền điều kiện** Teacher sở hữu phiên bản có Learner đang ghi danh `Active`. Có bài tự học dùng được trong danh sách giao.
- **Luồng chính** Teacher mở **Giao bài → + Giao bài**, chọn người nhận, bài, hướng dẫn và hạn giờ Việt Nam, lưu. Learner mở **Học cùng giáo viên → Bài được giao**, làm bài tự học. Teacher xem lại trạng thái và điểm ở **Giao bài** hoặc **Báo cáo**.
- **Ngoại lệ** Sai phạm vi khóa, hạn quá khứ hoặc quá xa bị từ chối. Dùng lại request ID với nội dung khác trả `409`. Nộp sau hạn vẫn có thể làm bài và xuất hiện là muộn.
- **Hậu điều kiện** SQL lưu bài giao. Trạng thái được suy ra từ phiên khớp hoạt động và thời điểm, với kết quả hoàn thành đầu tiên làm mốc.

## UC-14 · Ứng tuyển giảng viên · FR-19

- **Tác nhân** Learner, Admin.
- **Tiền điều kiện** Learner có phiên hợp lệ để nộp form. Admin có hồ sơ `Pending` khi quyết định.
- **Luồng chính** Learner mở mục ứng tuyển trong **Cài đặt & hồ sơ**, gửi tên, giới thiệu, kinh nghiệm, động lực và thông tin chuyên môn. Admin mở **Hồ sơ ứng tuyển**, chọn **Duyệt hồ sơ** hoặc **Từ chối** kèm lý do.
- **Ngoại lệ** Hồ sơ đã đổi revision hoặc đã xử lý phải tải lại. Trường bắt buộc hoặc lý do từ chối thiếu bị từ chối.
- **Hậu điều kiện** Learner đọc được trạng thái đã lưu. Duyệt hồ sơ trong demo chỉ thay đổi hồ sơ.

## UC-15 · Quản lý tài khoản demo · FR-20

- **Tác nhân** Admin.
- **Tiền điều kiện** Đăng nhập cổng Admin. Cấp/thu quyền soạn cần thêm quyền phân vai.
- **Luồng chính** Dùng **Người dùng** để tìm, lọc và khóa/mở tài khoản có lý do. Trong **Vai trò & quyền**, cấp hoặc thu quyền soạn khóa của Teacher.
- **Ngoại lệ** Admin được bảo vệ khỏi thao tác đình chỉ demo. Đích không phải Teacher bị từ chối khi đổi quyền soạn. Revision cũ cần tải lại.
- **Hậu điều kiện** Trạng thái hoặc quyền được cập nhật. Security stamp đổi để phiên cũ được kiểm lại.

## UC-16 · Báo cáo và thông báo website · FR-21

- **Tác nhân** Teacher, Admin.
- **Tiền điều kiện** Đã vào workspace đúng vai trò.
- **Luồng chính** Teacher xem **Báo cáo** về roster, bài giao và hoạt động thuộc phạm vi. Admin xem **Thống kê**, **Ghi danh**, **Kết quả học tập** rồi vào **Nội dung website** để **Công bố thông báo**. Guest tải lại để thấy nội dung.
- **Ngoại lệ** Dữ liệu trống hiển thị trạng thái tương ứng. Thông báo quá 400 ký tự bị từ chối. Chuỗi rỗng gỡ nội dung thông báo khỏi trang.
- **Hậu điều kiện** Báo cáo được tổng hợp từ dữ liệu SQL. Thông báo lưu trong `academic.Site`.
