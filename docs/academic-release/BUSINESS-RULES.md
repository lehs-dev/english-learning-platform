# Quy tắc nghiệp vụ hiện hành

Các mã `BR` dùng trong bộ Academic Release. Quyết định ngày 11/12/2026 xác lập hai hình thức học. Tự học dùng học liệu EStudy. Học cùng Teacher dùng bài giảng và tài liệu trong khóa của giảng viên. Tiến độ của hai hình thức được ghi riêng, XP dùng chung ledger. [Yêu cầu](SRS.md) · [API](API-REFERENCE.md)

## Tài khoản, phân quyền và truy cập

| Quy tắc | Áp dụng |
| --- | --- |
| BR-01 · Danh tính | API lấy ID từ cookie Identity và truy vấn actor hiện hành. Nhóm `/demo`, `/teacher/demo` và `/admin/demo` yêu cầu đúng `AccountKind`. `/admin/demo` còn yêu cầu `AdminAccess`. Khi gửi `X-EStudy-Account` tới các nhóm này, giá trị phải khớp cookie. Một số lệnh V3 còn kiểm `expectedAccountId` trong JSON |
| BR-02 · Đăng ký và đăng nhập | Đăng ký Academic chỉ dùng email `@estudy.test`, tên 2–40 ký tự và mật khẩu xác nhận khớp. Identity yêu cầu email duy nhất và mật khẩu từ 8 ký tự gồm chữ hoa, chữ thường, số, ký tự đặc biệt. Tài khoản mới là Learner, có email xác nhận mô phỏng. Đăng nhập từ chối khi sai cổng, bị khóa hoặc trạng thái chưa `Active`. Cookie demo không lưu thường trú và hết hạn sau 8 giờ |
| BR-03 · Quyền Teacher | `AcademicTeacher` cấp `Permissions.Create`. Studio yêu cầu quyền và phạm vi soạn. Sửa/xóa Academic draft và roster thuộc tác giả phiên bản. Giao bài dựa trên ghi danh `Active` thuộc khóa của Teacher. Thu quyền soạn vẫn cho phép Teacher vào workspace, roster và giao bài theo phạm vi |
| BR-04 · Quản lý demo | Admin có thể đình chỉ/mở khóa tài khoản Learner hoặc Teacher kèm lý do và revision. Cấp/thu `AcademicTeacher` cần `AssignRoles`, chỉ áp dụng tài khoản loại Teacher. Đổi trạng thái/quyền cập nhật security stamp. Quyết định hồ sơ ứng tuyển chỉ áp dụng hồ sơ `Pending` và đúng revision. Từ chối cần lý do |
| BR-05 · Biên đọc học liệu | Catalog và preview công khai giới hạn phiên bản `Published` có cửa sổ mở và chưa có access block. Danh sách giảng viên chỉ gồm Teacher không bị đình chỉ có khóa thuộc tập đó. Yêu cầu đọc phiên và kết quả dùng quyền sở hữu server. Seed Academic chỉ cho host SQL loopback và đúng tên DB. API Academic còn chặn kết nối HTTP từ địa chỉ ngoài loopback |

Nguồn. [Đăng nhập và đăng ký](../../src/EStudy.Infrastructure/AcademicDemo/AcademicAccounts.cs) · [Bộ lọc API](../../src/EStudy.Api/AcademicEndpoints.cs) · [Middleware](../../src/EStudy.Api/Program.cs) · [Các thao tác staff](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStaff.cs)

## Phiên tự học và điểm

- **BR-06 · Snapshot và tiếp tục.** `ActivityId` và `Mode` chọn học liệu server. `Intent` nhận `Study`, `Practice`, `Test`, mặc định `Study`. `StartAsync` tìm trong 150 phiên cập nhật gần nhất của Learner, tiếp tục phiên `InProgress` cùng hoạt động, chế độ và hình thức khi `resume` khác `false`. Phiên mới chứa snapshot mục, lựa chọn và đáp án tham chiếu. Phiên ôn sai lấy mục không đạt trong phiên hoàn thành của chính Learner.
- **BR-07 · Chấm có điểm.** `choice` so khớp lựa chọn trong snapshot. `text` so với danh sách đáp án sau khi chuẩn hóa Unicode, chữ thường, khoảng trắng, dấu nháy và dấu `. ! ?` cuối câu. Đúng và không dùng hỗ trợ được 1 điểm. Sai, bỏ qua hoặc dùng hỗ trợ được 0. `percent` tính trên tất cả mục chấm được và làm tròn đến số nguyên, trường hợp giữa hai số làm tròn ra xa 0. Danh sách câu sai có thể gồm câu đúng nhờ hỗ trợ.
- **BR-08 · Chấm tự xác nhận.** `confirm` cần `confirmed`, còn `rating` cần giá trị enum hợp lệ. Nếu cả phiên chỉ có các mục dạng đó, `earned`, `total`, `percent` đều `null`. `Test` bị chặn đối với `copy` hoặc phiên toàn mục tự xác nhận/đánh giá. Khi `Test` đang chạy, projection ẩn điểm hiệu lực, đáp án và phản hồi chấm của các mục có điểm. `hint` chỉ áp dụng cho mục `text` chưa nộp ngoài `Test`.
- **BR-09 · Chốt phiên.** `finish` chỉ khi số mục đã xử lý bằng tổng mục. Một mục có tối đa một `answer` đã lưu trên phiên tự học. Gửi lại mục hoặc thao tác trên phiên đã chốt trả `changed=false`, `xpGranted=0`. `abandon` chuyển sang `Abandoned`. Việc ghi dùng transaction và SQL application lock theo Learner.

Nguồn. [AcademicStudy](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.cs) · [Catalog](../../src/EStudy.Infrastructure/AcademicDemo/AcademicCatalog.cs)

## Khóa học Teacher và ghi danh

- **BR-10 · Ghim phiên bản.** Ghi danh mới cần phiên bản công bố đang hoạt động và không bị chặn. Unique `(UserId, CourseVersionId)` chặn ghi danh trùng. Ghi danh hiện có giữ phiên bản khi công bố phiên bản mới theo supersession thông thường. Chặn khẩn cấp là một cơ chế riêng.
- **BR-11 · Học và hoàn thành.** Phiên mới trong khóa Teacher mở ở chế độ Học, có snapshot và có thể tạm dừng thủ công. Learner có thể học bài kế tiếp hoặc hoàn thành bài với mọi mức điểm, kể cả chưa nộp trắc nghiệm. Khi đã nộp, kết quả hoàn thành lấy lượt hợp lệ mới nhất và để trống `passed`. Phiên V3 đã tồn tại tiếp tục dùng snapshot, quy tắc làm bài và kết quả đã lưu của phiên đó.
- **BR-12 · Nộp và làm lại.** Chọn đúng một phương án trên mỗi câu rồi nộp cả bộ. Server đối chiếu đáp án trong snapshot, mỗi câu đúng một điểm. Sau khi nộp, Learner thấy số câu đúng, điểm và đáp án. Có thể làm lại không giới hạn và đọc lại các lượt sau khi hoàn thành bài. Revision và request key giữ một kết quả khi gửi lại cùng lệnh.
- **BR-25 · Tài nguyên trong bài.** Teacher sắp thứ tự bài học trong khóa và các khối trong bài. Video, audio và một bộ trắc nghiệm là các tài nguyên tùy chọn. Thảo luận gắn với bài học.
- **BR-26 · Ngân hàng và tái sử dụng.** Mỗi Teacher soạn, sửa, tìm và lưu trữ câu hỏi của mình. Câu hỏi mới gồm văn bản, đúng bốn lựa chọn khác nhau A–D và duy nhất một đáp án đúng. Studio chọn, bỏ và sắp thứ tự câu hỏi của bộ trắc nghiệm. Mốc khoảng 20 câu là gợi ý biên soạn. Giới hạn kỹ thuật hiện hành là 100 câu, tương ứng sức chứa điểm của một khối. Sửa/lưu trữ câu hỏi gốc giữ bản sao đã ghim. Teacher có thể chủ động cập nhật câu hỏi trong bản nháp.

Nguồn. [Ghi danh](../../src/EStudy.Application/Learning/EnrollmentUseCases.cs) · [Phiên khóa](../../src/EStudy.Application/Learning/SessionUseCases.cs) · [Chốt phiên](../../src/EStudy.Application/Learning/SessionUseCases.Completion.cs) · [Domain Session](../../src/EStudy.Domain/Learning/Session.cs)

## XP và streak

| Quy tắc | Điều kiện và cách chống trùng |
| --- | --- |
| BR-13 · XP tự học | `SelfStudyCompleted` +20 cho lần hoàn thành đầu của `CompletionKey` theo Learner, kể cả hoạt động tự xác nhận đủ điều kiện. Các chế độ dùng cùng khóa nghiệp vụ không cộng lại. Ôn câu sai, kết thúc phiên SRS và bộ cá nhân `tu-vung/set-*` không nhận grant hoàn thành |
| BR-14 · XP SRS | `SelfStudyReview` +2 ở lần đánh giá thẻ đang đến hạn nếu là `Hard`, `Good` hoặc `Easy`. Nguồn là cặp ID phiên và ID mục từ. Đánh giá `Again` không cộng. Điều kiện đến hạn tính lại lúc nộp |
| BR-15 · XP khóa học | V3 ghi +20 lần đầu hoàn thành theo ID bài logic, +10 cho lần hoàn hảo đủ điều kiện đầu tiên và có thể +50 khi vừa hoàn thành tất cả bài của chương logic có thành phần ổn định. Một số grant V3 khác như `DailyGoal` và `DueReview` có nguồn riêng. Ledger dùng unique `(LearnerId, SourceKey)` cùng CHECK kết hợp loại, giá trị và nguồn FK. UI trang chủ và bảng xếp hạng toàn thời gian cùng đọc ledger |
| BR-16 · Ngày và chuỗi | `/demo/check-in` ghi ngày UTC+7 duy nhất và giữ tối đa 366 ngày đã điểm danh. Streak lấy hợp các ngày điểm danh và ngày hoàn thành phiên của hai engine, đếm lùi liên tiếp từ hôm nay nếu có hoạt động, nếu không từ hôm qua. Thời lượng dashboard là từ lúc mở tới lúc hoàn thành, quy về ngày hoàn thành. Điểm danh Academic không tạo grant XP |
| BR-17 · Kế hoạch ngày | Sinh từ catalog theo CEFR và số phút trong hồ sơ. Giữ bài gợi ý đã làm trong ngày, trừ thời lượng ước tính rồi điền bài chưa hoàn thành phù hợp phần còn lại. Dữ liệu của `DailyPlans` V3 thuộc API riêng |

Nguồn. [XP grant](../../src/EStudy.Domain/Engagement/XpGrant.cs) · [V3 hoàn thành](../../src/EStudy.Infrastructure/Persistence/LessonCompletionStore.cs) · [Mapping ledger](../../src/EStudy.Infrastructure/Persistence/XpLedgerMapping.cs) · [Dashboard Academic](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.cs)

## SRS và giáo trình

**BR-18 · Lịch P-05/v1.** Khi lưu từ authored, thẻ bắt đầu ở bậc 0 và đến hạn ngay. `dueAt <= now` là đủ điều kiện vào lượt ôn. Phiên Academic kiểm từ thuộc kho và tập từ đến hạn khi tạo mới, rồi kiểm lần nữa khi đánh giá. Các khoảng theo bậc mới 0–6 lần lượt là 1, 3, 7, 14, 30, 60, 90 ngày. Lịch lưu bằng `DateTimeOffset` và trình bày giờ Việt Nam.

| Nút | Giá trị | Bậc mới | Lịch lại |
| --- | --- | --- | --- |
| Quên · 10 phút | `Again` | 0 | `now + 10 phút` |
| Khó | `Hard` | `max(0, stage − 1)` | Số ngày của bậc mới |
| Nhớ | `Good` | `min(6, stage + 1)` | Số ngày của bậc mới |
| Dễ | `Easy` | `min(6, stage + 2)` | Số ngày của bậc mới |

**BR-19 · Kho và bộ từ.** Kho Academic chứa ID từ của catalog cùng bậc/hạn trong `academic.Learners.Payload`. API nhận từ tiếng Anh và ánh xạ sang ID server, giới hạn 100 từ mỗi danh sách, 20 bộ và 20 mục lịch sử tra. Bộ từ có ID GUID, tên duy nhất sau chuẩn hóa và chỉ giữ từ đang lưu. V3 có kho và review log quan hệ riêng, dùng cùng phép tính lịch.

**BR-20 · Giáo trình.** Learner chỉ có một lựa chọn giáo trình mở. Khi đổi phải khớp account/selection hiện tại. Mục phiên bản đã chọn có thể trỏ vào bài khóa hoặc nhóm từ thuộc collection đã công bố. API Academic chỉ tạo nhóm đúng mục của giáo trình đang chọn. Chế độ `flash`, `meaning`, `spell` dùng cùng ID `tu-vung/giao-trinh-{groupId}`. Hoàn thành nhóm với đủ mục ghi **Đã học**. Một phiên gốc của nhóm có điểm từ 80% ghi **Đã đạt**. Bài khóa lấy cờ từ kết quả V3 theo ghi danh. Chuyển giáo trình đổi tập mục hiển thị, lịch sử phiên vẫn tồn tại.

Nguồn. [ReviewSchedule](../../src/EStudy.Domain/Retention/ReviewSchedule.cs) · [Phiên và kho Academic](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.cs) · [Nhóm từ giáo trình](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.Curriculum.cs) · [Truy vấn giáo trình](../../src/EStudy.Infrastructure/Persistence/SqlCurriculumStore.cs)

## Giao bài và vòng đời khóa

- **BR-21 · Giao bài.** Teacher chọn Learner ghi danh `Active` theo đúng phiên bản sở hữu, nội dung từ khóa hoặc danh sách tự học, tiêu đề 1–120 và hướng dẫn 1–1.200 ký tự. Hạn và ngưỡng tùy chọn dùng cho báo cáo nhiệm vụ. Quyền học và tiến độ khóa độc lập với kết quả nhiệm vụ. UI dùng giờ Việt Nam, lưu hạn UTC. Retry cùng ID và nội dung giống nhau giữ nguyên nhiệm vụ. Dùng lại ID với dữ liệu khác trả `409`.
- **BR-22 · Kết quả bài giao.** Đối chiếu theo Learner và khóa hoạt động tự học, chỉ lấy phiên gốc. So `CompletedAt` hoặc `UpdatedAt` của phiên với `AssignedAt` của bài giao. Lấy lần hoàn thành sớm nhất khớp yêu cầu. Hoàn thành trước hoặc bằng hạn là `OnTime`, sau hạn là `Late`. Nếu chưa có hoàn thành, quá hạn là `Overdue`, còn hạn và có phiên đang làm là `InProgress`, còn lại là `Pending`. Mở một bài giao dẫn đến bài tự học và kết quả được suy ra khi đọc.
- **BR-23 · Trạng thái duyệt.** `Draft` hoặc `ChangesRequested` sửa được. **Gửi duyệt** kiểm nội dung từng bài và tạo `ReviewRequest` mới, chuyển `InReview`. Admin duyệt sang `Approved` hoặc trả `ChangesRequested` có ghi chú. Quyền, revision, round hiện hành và tính độc lập của người quyết định được kiểm phía server.
- **BR-24 · Xuất bản và ẩn.** Xuất bản yêu cầu `Approved`, đúng review request và đúng kỳ vọng về phiên bản đang công bố. Ghi `PublicationWindow` mở, đóng cửa sổ cũ nếu thay thế, cùng transaction. Takedown ghi access block và audit. Catalog loại phiên bản có block khỏi kết quả. Bảng Admin có thể hiển thị `Unlisted` cho phiên bản `Published` không còn công khai. Chủ sở hữu có thể đọc kết quả hoàn thành ở khóa bị chặn, với feedback học liệu bị lược đi.

Nguồn. [Giao bài và trạng thái](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStaff.cs) · [Quy trình khóa](../../src/EStudy.Domain/Content/CourseVersion.cs) · [Xuất bản](../../src/EStudy.Application/Content/CourseUseCases.cs) · [Gỡ công bố](../../src/EStudy.Application/Content/CourseVersionAccess.cs)

## Học liệu tự học từ cổng Admin

**BR-27 · Trách nhiệm Admin.** Phạm vi sản phẩm gồm tạo và quản lý trực tiếp học liệu do EStudy cung cấp. Cổng hiện có duyệt khóa Teacher, quản trị tài khoản và quyền, thống kê, báo cáo và nhật ký. Tab Nội dung website chỉ sửa thông báo. Cổng còn thiếu danh sách biên soạn, thao tác tạo/sửa/lưu trữ và quy trình công bố cho bài tự học, kho từ, tài nguyên và giáo trình. Các module hiện lấy học liệu từ catalog EStudy, fixture SQL và nội dung đi kèm frontend. [Cổng Admin](../../client/src/academic-staff.jsx) · [API Academic](../../src/EStudy.Api/AcademicEndpoints.cs) · [Catalog tự học](../../src/EStudy.Infrastructure/AcademicDemo/AcademicCatalog.cs)
