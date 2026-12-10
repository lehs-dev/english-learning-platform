# Câu hỏi phản biện và trả lời

## Phạm vi và kiến trúc

**1. EStudy giải quyết bài toán gì?** Một SPA cho học tiếng Anh với tự học, giáo trình và khóa có giáo viên. Buổi bảo vệ chứng minh luồng từ soạn, duyệt, công bố đến ghi danh, làm bài và lưu kết quả trong SQL Server cục bộ.

**2. Tại sao dùng giao diện V6.2?** Source V6.2 cung cấp cách trình bày, học liệu mẫu và cách thực hiện thao tác. App dùng JSX/CSS ở `client/`, nối HTTP thật, giữ một số component V3 cho màn học khóa.

**3. Tại sao hai Learning Engine?** Các module V6.2 có catalog tự học và snapshot theo chế độ. V3 đã có enrollment ghim phiên bản, nội dung quan hệ và use case phiên khóa. Hai engine phục vụ hai loại học liệu trong cùng API và database. [Kiến trúc](SYSTEM-ARCHITECTURE.md)

**4. Phần nào dùng chung?** Identity cấp cùng Learner ID, `identity.LearningProfiles` phục vụ use case V3, `engagement.XpLedger` nhận grant hai nguồn. `/demo/home` hợp lịch sử và streak. P-05/v1 tính lịch ôn cho cả hai kiểu kho.

**5. Vì sao có thao tác trực tiếp EF trong module Academic?** Bản demo cần nhiều màn hình đọc/ghi dữ liệu đơn giản. `AcademicStudy` và `AcademicStaff` thực hiện truy vấn trong code scoped và bảo vệ các cập nhật quan trọng bằng transaction. Luồng V3 dùng tiếp use case và domain cho nội dung, ghi danh và phiên. [Mã Academic](../../src/EStudy.Infrastructure/AcademicDemo)

**6. Client nói chuyện với backend thế nào?** Browser gọi `/api/v1` trên cổng Vite 5173. Vite chuyển tiếp tới ASP.NET Core ở 5080. `shared/api.ts` gửi cookie cùng origin và lấy token CSRF trước khi POST. [HTTP helper](../../client/src/shared/api.ts)

**7. Lỗi API có làm app chuyển sang dữ liệu mẫu cục bộ không?** Các view remote báo lỗi hoặc thử lại. Dữ liệu cố định như văn bản bài đọc và video mẫu được đóng gói trong frontend, còn kết quả và tiến độ học lấy từ API. Nháp và tùy chọn trình bày lưu cục bộ.

## Database và phân quyền

**8. Bốn bảng Academic là gì?** `academic.Learners` lưu profile/kho từ JSON. `academic.Sessions` lưu snapshot và trạng thái học. `academic.Assignments` lưu giao bài theo Teacher, Learner, phiên bản và hạn. `academic.Site` giữ thông báo của website. [Schema](DATABASE-DESIGN.md)

**9. Tại sao dùng JSON cho phiên tự học?** Snapshot có nhiều dạng item như `text`, `choice`, `confirm`, `rating`. Một payload giữ đề và đáp án của phiên cùng câu trả lời. SQL vẫn chịu trách nhiệm PK, FK tài khoản và index truy vấn theo chủ sở hữu. Code kiểm cấu trúc payload.

**10. Liên kết nào chỉ có ở mức logic?** Một completion key `tu-vung/giao-trinh-{groupId}` chỉ ra nhóm từ đã học. Giao bài khớp khóa hoạt động, Learner và thời gian. Các khóa ngoại thực nối cột ở hai bảng, như `engagement.XpLedger.AcademicSessionId` tới `academic.Sessions.Id`. [ERD](ERD.md)

**11. Đâu là khóa logic của một course?** Nhiều hàng `content.CourseVersions` cùng `CourseId` và khác `Number`. Cửa sổ công bố mở xác định phiên bản thấy trong catalog. Ghi danh giữ `CourseVersionId` cụ thể. Không tách riêng bảng `Courses`.

**12. Phân quyền dựa vào gì?** Cookie xác định người dùng, API đọc trạng thái và quyền server. Nhóm Academic kiểm loại Learner, Teacher hoặc Admin. Điều kiện ownership và scope áp dụng tiếp ở use case. `X-EStudy-Account` là điều kiện kiểm tài khoản đang hiển thị có khớp cookie.

**13. Teacher nào cũng tạo được khóa không?** Quyền soạn đến từ `Permissions.Create`, được cấp qua role `AcademicTeacher` trong demo. Teacher mất role có thể xem roster theo khóa được sở hữu. Admin có `AssignRoles` mới thay quyền đó.

**14. Vì sao Guest đăng ký không thành Admin?** Endpoint chỉ tạo `AccountState.NewLearner`, không nhận trường role. Cổng `/admin` dùng tài khoản Admin đã seed, được kiểm theo `AccountKind` và quyền server. [Đăng ký và đăng nhập](../../src/EStudy.Infrastructure/AcademicDemo/AcademicAccounts.cs)

**15. Khi Admin duyệt hồ sơ ứng tuyển thì IAM đổi gì?** Demo lưu quyết định lên `TeacherApplications`. Duyệt hồ sơ không kích hoạt Teacher. V3 có bước tạo/cấp grant và kích hoạt riêng, không có đường nối đầy đủ trong màn demo.

## Session, SRS, XP và tiến độ

**16. Điểm tự học được tính ra sao?** Server so lựa chọn hoặc chuỗi chuẩn hóa với snapshot. Mỗi mục chấm được nhận 1 khi đúng và không dùng hỗ trợ. Mục bỏ qua, sai hoặc có hỗ trợ nhận 0. Phần trăm dựa trên tổng mục chấm được, làm tròn số nguyên.

**17. Phân biệt Học, Luyện tập và Kiểm tra ở hai engine?** Academic lưu một câu trả lời cho mỗi mục, `Test` ẩn đáp án và điểm khi đang làm. V3 dùng revision, request key và nhiều attempt theo mode, `Test` chặn attempt thứ hai. Hoàn thành V3 đi qua evaluator và snapshot được ghim. [Quy tắc phiên](BUSINESS-RULES.md)

**18. Tại sao IPA hoặc SRS đôi khi hiển thị không có điểm?** Phiên chỉ có `confirm` hoặc `rating` lưu việc đã làm, điểm là `null`. Một số mục IPA có đáp án và được chấm theo bộ mẫu. File âm thanh dùng để tự nghe lại trên trình duyệt.

**19. Tại sao refresh không mất tiến độ?** Phiên tự học tồn tại trong SQL. `POST /demo/sessions` tiếp tục phiên phù hợp khi yêu cầu resume. Phiên V3 đọc từ URL có ID phiên và gọi `GET /sessions/{id}`. Nháp gõ trước khi gửi có thể tồn tại trong `sessionStorage` của tab.

**20. XP được chống cộng trùng như thế nào?** Academic khóa giao dịch theo Learner, chốt từng mục một lần, kiểm nguồn theo completion key và lưu phiên cùng grant. V3 kiểm lịch sử bài logic và request key. DB có unique index `(LearnerId, SourceKey)` làm rào cuối. [Ledger](DATABASE-DESIGN.md)

**21. Học hai chế độ của cùng bài có được XP hai lần?** Nếu hai chế độ có cùng `CompletionKey`, grant +20 dùng cùng khóa và chỉ có một lần. Hoàn thành lần sau vẫn có kết quả. Phiên luyện câu sai và hoàn thành lượt SRS không phát grant hoàn thành Academic.

**22. SRS xử lý một thẻ đang đến hạn ra sao?** P-05/v1 có bậc 0–6. Quên về 0 và đặt lại sau 10 phút. Khó giảm một bậc, Nhớ tăng một, Dễ tăng hai, giới hạn theo biên. Ba mức nhớ sau cùng có thể tăng +2 XP khi thẻ đến hạn. Server kiểm lại điều kiện lúc nộp. [ReviewSchedule](../../src/EStudy.Domain/Retention/ReviewSchedule.cs)

**23. Streak khi hôm nay chưa học có mất ngay không?** Dashboard đếm lùi từ hôm qua nếu hôm nay chưa có hoạt động. Ngày tính theo UTC+7 và hoạt động có thể đến từ điểm danh hoặc hoàn thành phiên ở cả hai engine.

**24. Tiến độ giáo trình được tính thế nào?** Item khóa nhìn phiên hoàn thành và passed của Learner. Item từ nhìn phiên tự học theo ID nhóm. Hoàn thành đủ thẻ là **Đã học**. Có lượt gốc đạt từ 80% là **Đã đạt**. Đổi giáo trình đổi tập mục đang xem.

**25. Làm bài giao muộn hệ thống xử lý ra sao?** Learner vẫn làm được hoạt động tự học. Khi đọc bài giao, server dùng lần hoàn thành đầu đủ điều kiện sau giao, so với `DueAt` để ra `OnTime` hoặc `Late`. Chưa xong sau hạn là `Overdue`. [Quy tắc giao bài](BUSINESS-RULES.md)

**26. Ẩn khóa và xuất bản bản sửa khác nhau thế nào?** Xuất bản bản sửa đóng publication cũ và mở publication mới. Ghi danh cũ vẫn ghim version được cấp. Ẩn khóa khẩn cấp ghi access block và audit, làm phiên bản biến mất khỏi catalog và chặn mở/tiếp tục học liệu. Kết quả đã chốt còn cho chủ sở hữu đọc theo contract.

## API, trình diễn và kiểm chứng

**27. Làm sao nhận ra API nào dùng trong buổi chấm?** `/demo/*`, `/teacher/demo` và `/admin/demo` phục vụ phần Academic. UI cũng gọi catalog, enrollment, curriculum, session và studio/admin review của V3. Các route V3 còn map được ghi riêng theo nhóm. [Tham chiếu API](API-REFERENCE.md)

**28. Làm sao tái lập dữ liệu trình diễn?** Script chạy SQL local, dùng `seed` áp migration và bổ sung fixture theo ID ổn định. `reset` xác minh Development, host loopback và DB `EStudyM0DemoV62` trước khi xóa/tạo lại. [Hướng dẫn cài đặt](INSTALLATION-GUIDE.md)

**29. Bằng chứng nào chứng minh lưu dữ liệu thật?** `academic_demo_smoke.py` ghi dữ liệu trên SQL qua API và đọc lại bằng `--verify` sau restart. Báo cáo Final Polish còn ghi đối chiếu số lượng/checksum sau seed lặp. Cloud UC-06 kiểm hợp đồng SQL snapshot riêng của V3. [Báo cáo kiểm thử](TEST-REPORT.md)

**30. Các lượt kiểm chứng có chứng minh mọi tính năng sau merge không?** Cloud có run trên merge baseline cho ba workflow ghi trong báo cáo. HTTP, SQL, unit tập trung và Chromium local được gắn với head tương ứng. Phạm vi bao phủ các luồng chấm và một số hồi quy. Full suite, load, toàn bộ upgrade và browser matrix nằm ngoài lần chạy local.

**31. Máy 16 GB chạy được bằng cách nào?** Build backend và frontend theo lượt, giới hạn SQL 3 GiB và hai CPU, chỉ chạy một stack và một trang kiểm thử. Script kiểm RAM, có fixture vừa với demo. Báo cáo Final Polish ghi SQL khoảng 1,31 GiB sau smoke. [Rào RAM](../integration/RESOURCE-LIMITS-16GB.md)

**32. Nếu cần vận hành công khai thì những phần nào chưa có trong phạm vi?** Bản này chạy Development cục bộ, có dữ liệu giả, reset và bảo mật cơ bản để trình diễn. Email thực, kích hoạt Teacher đầy đủ qua UI, tải lớn, giám sát, release production và các dịch vụ thương mại cần phạm vi triển khai và kiểm chứng khác. [Giới hạn](KNOWN-LIMITATIONS.md)
