# EStudy 1.2 · Mô hình C#, khởi tạo và kiểm thử

[SQL Server 2022](EStudy-1.2.sql) · [Mô hình nghiệp vụ](EStudy-Domain-Model.md) · [Kiến trúc](architecture.md) · [Kiểm thử SQL](../tests/sql/)

**Phạm vi hiện tại** gồm Domain, các dịch vụ Application, ASP.NET Core Identity và ánh xạ EF Core trên database 1.2. [AddPlatform](../src/EStudy.Infrastructure/PlatformRegistration.cs) đăng ký các dịch vụ theo từng scope. Hai lệnh Development của host dùng cấu hình này để khởi tạo schema và Admin. Bộ kiểm thử tích hợp gọi các dịch vụ thật qua DI và SQL Server.

**Demo hiện tại** vẫn chạy riêng. Các route HTTP và màn hình hiện có vẫn dùng `StudyDbContext` cùng migration `InitialSchema`. Không trỏ demo vào database 1.2. Hai cấu hình có cùng kiểu người dùng Identity và phải được đăng ký riêng. Đồ án khởi tạo mới, không nhập dữ liệu từ database cũ.

## Quyết định đã chốt

| Chủ đề | Quy tắc 1.2 |
|---|---|
| Cấu trúc | Có thể thay đổi số bảng theo nghiệp vụ. Lược đồ hiện có 46 bảng, 89 khóa ngoại, 29 trigger và 14 view. |
| Tài khoản | Mỗi tài khoản có một vai trò. Khi Admin duyệt giảng viên, cùng UserId chuyển từ Learner sang Teacher và mất không gian Learner. Không cấp lại quyền học khi đình chỉ giảng viên. |
| Lớp | Admin duyệt khởi tạo lớp. Chủ lớp tự phát hành bài sau khi lớp được duyệt. Admin có thể xem, sửa qua bản mới, phát hành thay, ẩn hoặc chặn nội dung. |
| Học và XP | Một ngày học theo múi giờ đã chốt, một nguồn điểm danh, một sổ điểm. Thưởng ngày khi đã điểm danh và hoàn tất toàn bộ nhiệm vụ tự học hợp lệ, ít nhất một việc. Giữ lịch sử và hỗ trợ hoàn điểm. |
| Dữ liệu | Dựng database mới cho đồ án. Tài khoản và học liệu kiểm thử do từng kịch bản tạo. Không viết bước nhập hay nâng cấp từ 86 bảng hiện tại. |

Lược đồ giữ 46 bảng và 385 cột. `classroom.Sections` tổ chức bài theo chương. `study.Attempts.StudyTaskId` ghim nhiệm vụ khi mở từ kế hoạch. Sổ XP bỏ `SectionKey` và chỉ cấp điểm cho tự học cùng thưởng ngày. Xem [quy tắc XP](EStudy-Domain-Model.md#4-ngày-học-nhiệm-vụ-và-xp).

### Hợp đồng cho màn hình học

| Nhu cầu | Lời gọi Application |
|---|---|
| Lịch, tiến độ, việc bù và học trước | `PlanningService.ProgressAsync(learner, planId, ct)` trả Tasks, Today, Overdue, Upcoming, Early và tổng số, số xong, tỷ lệ. Truyền null để xem mọi kế hoạch. Dùng `FinishAsync` với Stamp khi mọi việc hợp lệ đã xong. |
| Điểm danh | `TodayAsync(learner, checkIn, ct)` trả ngày đã chốt, Streak và khoản vừa thưởng. Chỉ truyền true khi người học bấm điểm danh. |
| Mở bài | `StartAttemptCommand` nhận StudyTaskId tùy chọn. Muốn đổi việc trên cùng bài đang mở, cần Restart với Stamp. `ReadAsync` trả chế độ thực tế, quy tắc hoàn thành, CountsForStudy, EndedAt và các khối theo thứ tự. |
| Học trong lớp | Gửi `Navigate` với BlockId để lưu con trỏ, `Progress` để lưu vị trí video, `Answer` để tự kiểm tra. Hiển thị nút Hoàn thành cuối bài Manual. Chỉ gửi `Complete` khi học viên xác nhận. Mỗi lệnh có RequestKey và ExpectedStamp. |
| Tiến độ lớp | `ClassroomDirectory.ProgressAsync(learner, classId, ct)` trả Lessons theo chương, Total, Completed, Percent và Latest. FirstCompletedAt phân biệt bài đã xong. CursorNo thuộc LastVersionId của LastAttemptId, có thể khác bản đang phát hành. |

## Tìm mã theo luồng

| Nhóm | Domain | Điểm vào Application |
|---|---|---|
| Tài khoản, hồ sơ, duyệt giảng viên, audit | [Identity/Profiles](../src/EStudy.Domain/Identity/Profiles/) | [AccountService](../src/EStudy.Application/Identity/Profiles/AccountService.cs) |
| Lớp, duyệt khởi tạo, ghi danh và bình luận | [Classroom](../src/EStudy.Domain/Classroom/) | [ClassroomService, ClassroomDirectory và LessonCommentService](../src/EStudy.Application/Classroom/) |
| Chủ đề, media, bài, phiên bản và lộ trình | [Catalog](../src/EStudy.Domain/Catalog/) | [CatalogService, LessonService và LearningPathService](../src/EStudy.Application/Catalog/) |
| Phiên học, chấm bài, ôn câu sai và biên nhận | [Learning/Attempts](../src/EStudy.Domain/Learning/Attempts/) | [AttemptService](../src/EStudy.Application/Learning/Attempts/AttemptService.cs) |
| Lập kế hoạch, điểm danh, cấp và hoàn XP | [Engagement/Planning](../src/EStudy.Domain/Engagement/Planning/) | [PlanningService, StudyAwards và XpService](../src/EStudy.Application/Engagement/Planning/) |
| Từ điển, phát âm, bộ thẻ và lịch ôn | [Lexicon](../src/EStudy.Domain/Retention/Lexicon/) và [Cards](../src/EStudy.Domain/Retention/Cards/) | [LexiconService](../src/EStudy.Application/Retention/Lexicon/LexiconService.cs) và [CardService](../src/EStudy.Application/Retention/Cards/CardService.cs) |
| Bạn bè, tin nhắn và xác nhận đã đọc | [Social](../src/EStudy.Domain/Social/) | [SocialService](../src/EStudy.Application/Social/SocialService.cs) |

## Chạy kiểm thử

Cần .NET SDK trong `global.json`, Python 3 và Docker. Chạy từ thư mục gốc.

```bash
dotnet build EStudy.slnx -c Release -m:1
dotnet run --project tests/EStudy.Core.Tests -c Release --no-build
python3 -B tests/sql/check_schema.py
python3 -B tests/sql/check_schema.py --platform
```

- [Core](../tests/EStudy.Core.Tests/PlatformDomainTests.cs) kiểm tra chuyển trạng thái, chấm điểm, ngày đổi giờ mùa hè, lịch ôn và quyền trên hội thoại. [DailyXpPolicyTests](../tests/EStudy.Core.Tests/Engagement/DailyXpPolicyTests.cs) kiểm tra cả hai thứ tự phát sinh thưởng ngày. Bộ này không cần SQL Server.
- Lệnh Python đầu chạy SQL trực tiếp bằng `sqlcmd` trong container không nối mạng. Lệnh có `--platform` chạy hai lệnh host trong database `EStudyCli`, sau đó chạy [bộ tích hợp .NET](../tests/EStudy.Platform.Tests/) trên database `EStudyCheck` riêng. Lần này SQL Server chỉ mở cổng ngẫu nhiên trên `127.0.0.1` để .NET kết nối.
- Mỗi lần chạy tạo một container SQL Server 2022 Developer riêng, sinh mật khẩu ngẫu nhiên, không gắn volume và tự dọn sau khi xong. Docker có thể tải image nếu máy chưa có.
- [SchemaChecks](../tests/EStudy.Platform.Tests/SchemaChecks.cs) đối chiếu hai chiều bảng, cột, kiểu dữ liệu, khả năng nhận NULL, khóa chính, IDENTITY và rowversion. Các ca tích hợp kiểm tra cả lỗi giữa giao dịch, ghi đồng thời bằng hai scope, phiên cũ, phát hành lại, chấm bài, truy cập media, XP, thẻ và bạn bè. Lỗi thử lại biên nhận được mô phỏng bằng trigger. Các ca khóa thật dùng hai kết nối trong bộ SQL.

### Kiểm thử SQL trực tiếp

| Bộ kiểm thử | Điều cần chứng minh |
|---|---|
| [Khởi tạo](../tests/sql/check_schema.py) | SQL gốc chạy được trên SQL Server. Lần chạy lại từ chối database đã có bảng với mã 51002. |
| [Tài khoản](../tests/sql/estudy12-identity.sql) | Email duy nhất, một vai trò, không tự duyệt, từ chối và nộp lại, mất quyền Learner, đình chỉ, khôi phục, rollback cả vai trò và audit. |
| [Lớp và phát hành](../tests/sql/estudy12-class.sql) | Nộp lại đúng vòng, giữ lịch sử, duyệt xong vẫn Closed, Teacher và Admin phát hành, cấm sửa bản đã công bố kể cả lệnh nhiều dòng. |
| [Lượt học](../tests/sql/estudy12-attempt.sql) | Hai người, hai phiên bản, hoàn thành thủ công khi bỏ qua toàn bộ khối, bảo toàn điều kiện tự học, đổi quyền giữa phiên, giữ bản Retired, xử lý Blocked, ôn câu sai và biên nhận. |
| [XP](../tests/sql/estudy12-xp.sql) | Hai thứ tự điểm danh, ngày không có việc, hủy việc, liên kết sai người hoặc bài, dùng lại lượt, thưởng sai ngày, thưởng trùng, đã xem đáp án, từ chối XP lớp, ôn đúng hạn, điều chỉnh âm và lịch sử bất biến. |
| [Danh mục và ôn tập](../tests/sql/estudy12-catalog.sql) | Khóa lộ trình sau phát hành, cây chủ đề, thu hồi audio, gửi tin và một thẻ có chung lịch trong hai bộ. |
| [Hai kết nối](../tests/sql/concurrent/) | Hai giao dịch thực sự chờ khóa. Kiểm tra lại dữ liệu sau khi cả hai kết thúc. |

Bảy tình huống đồng thời gồm gửi cùng một lớp hai lần, điểm danh cùng lúc hoàn thành việc cuối, ẩn lộ trình khi sửa nhóm, hai cập nhật tạo vòng chủ đề, hủy bạn khi gửi tin, gắn nhiệm vụ khi mở lại lượt và ghi thưởng khi bỏ điểm danh. Trình thử quan sát khóa bằng `sys.dm_exec_requests` trong container riêng. Các câu lệnh kiểm thử mô phỏng thứ tự ghi của Application. Kiểm thử HTTP qua hai thiết bị sẽ thực hiện khi đã nối backend.

## Khởi tạo database đồ án

1. Tạo database người dùng trống trên SQL Server 2022 với `nested triggers` mặc định. Đặt `ConnectionStrings__PlatformDb` trỏ tới database này trong môi trường chạy. Không đặt bí mật trong mã nguồn.
2. Dùng lệnh bên dưới hoặc chạy nguyên [EStudy-1.2.sql](EStudy-1.2.sql) bằng SSMS trên database trống. Chỉ chọn một cách. Script tự mở giao dịch, từ chối database đã có bảng và tạo ba vai trò, quyền và ngưỡng cấp 1 ở 0 XP.
3. Đặt `PlatformAdmin__Email` và `PlatformAdmin__Password` trong môi trường rồi chạy lệnh tạo Admin một lần. Tùy chọn `PlatformAdmin__Handle` và `PlatformAdmin__Name` mặc định là `admin` và `Admin`. Lệnh từ chối tạo thêm nếu đã có Admin.

```bash
export DOTNET_ENVIRONMENT=Development
dotnet run --project src/EStudy.Api --no-launch-profile -- --init-platform
dotnet run --project src/EStudy.Api --no-launch-profile -- --bootstrap-platform-admin
```

[PlatformSchema](../src/EStudy.Infrastructure/Persistence/PlatformSchema.cs) chạy đúng tài nguyên SQL được nhúng khi build. Cần build lại sau khi sửa script. Không chạy `EnsureCreated`, `Migrate` hay migration của demo trên database này.

## Hợp đồng giữa ứng dụng và SQL

### Vai trò và quyền

- Mỗi tài khoản sử dụng được cần một `app.Profiles`. Đăng ký công khai luôn tạo Learner. Khởi tạo Admin là thao tác quản trị riêng. Không nhận AccountKind từ biểu mẫu đăng ký.
- Tạo người dùng Identity và hồ sơ trong cùng giao dịch. `TR_Profiles_OneRole` đồng bộ `AspNetUserRoles`. Không gọi thêm `AddToRoleAsync` để gán trùng. Tài khoản chỉ có dòng AspNetUsers chưa có quyền vào ứng dụng.
- Để chuyển vai trò, tạo hồ sơ Teacher Pending cho UserId cũ. Admin cập nhật quyết định đúng Stamp. Trigger đồng bộ vai trò, thay dấu xác thực và ghi `teacher.decision`. Đọc lại hồ sơ sau khi ghi. Không tự sửa bảng liên kết vai trò.
- `vRolePermissions` lấy quyền theo vai trò, bỏ qua claim cá nhân và loại tài khoản không hoạt động. `vActiveLearners` chỉ gồm học viên đã có hồ sơ, đủ quyền. Application vẫn phải kiểm tra người gọi, tài nguyên, trạng thái tài khoản và quyền chi tiết. ID ghi trong cột quyết định không chứng minh danh tính người gọi.

### Giao dịch và thứ tự ghi

| Lệnh | Thứ tự tối thiểu |
|---|---|
| Nộp lại lớp | Khóa lớp, kiểm tra quyền và vòng hiện hành, hạ IsCurrent của vòng Returned, lưu, thêm Pending số tiếp theo, commit. Nếu lỗi, rollback cả hai lần ghi. |
| Phát hành bài hoặc lộ trình | Khóa bài hoặc họ PathKey, kiểm tra Stamp và dữ liệu liên quan. Lưu bản cũ Retired hoặc Archived trước khi bật bản mới Live. Ghi nhật ký và commit cùng lúc. |
| Mở hoặc tiếp tục học | Kiểm tra tài khoản, ghi danh, lớp và nội dung. Dùng `vAvailableLessons` khi mở mới, `vAccessibleAttempts` cho lượt đã ghim. Xác minh quyền khi cấp tệp và chấm bài. |
| Chốt lượt tự học hoặc điểm danh | Khóa học viên trước khi xác định ngày địa phương. Chấm trên bản đã ghim. Lưu Completed trước khi gắn nhiệm vụ và XP. Đọc lại `vDailyProgress` sau khi ghi nhiệm vụ hoặc điểm danh. Kiểm tra thưởng ở cả hai đường. |
| Gửi lại, mất kết nối | Đối chiếu người gọi, RequestKey và hash nội dung. Trả kết quả đã commit nếu trùng hoàn toàn. Cùng mã khác nội dung phải báo xung đột. Thử lại cả giao dịch khi deadlock nếu lệnh có mã chống lặp. |
| Hoàn XP | Xác minh Admin và lý do, thêm Reversal trỏ đúng khoản gốc. Giữ nguyên sự kiện gốc và khóa chống thưởng lại. |

Thống nhất thứ tự khóa giữa các đường ghi có chung tài nguyên. Khi cần khóa nhiều bản ghi cùng loại, dùng thứ tự khóa chính. Mẫu kiểm thử dùng `UPDLOCK, HOLDLOCK` trong giao dịch ngắn. Giữ nguyên tài nguyên khóa đã công bố nếu tái sử dụng luồng cũ.

`vStudyCompletions` lọc lượt chính tự học đủ điều kiện. `vDailyProgress` nhóm theo ngày giao và giữ thời điểm hoàn thành cuối để đối chiếu với AwardedAt. `vAttemptReadiness` cho phép xác nhận bài lớp ngay cả khi không có kết quả. Trigger vẫn kiểm tra trạng thái Active, quyền và phiên bản. Bài lớp lưu biên nhận mà không gọi StudyAwards.

[FlexiblePlanChecks](../tests/EStudy.Platform.Tests/FlexiblePlanChecks.cs) kiểm tra ngày địa phương, kế hoạch và thưởng qua nhiều ngày. [SectionChecks](../tests/EStudy.Platform.Tests/SectionChecks.cs) mở bài cuối trước và gửi hai lệnh Complete qua hai scope. [StudyModeChecks](../tests/EStudy.Platform.Tests/StudyModeChecks.cs) kiểm tra chấm dịch và nghe chép qua SQL, bổ sung cho [ma trận chế độ](../tests/EStudy.Core.Tests/StudyModeTests.cs).

### Ánh xạ và giao dịch

[PlatformDbContext](../src/EStudy.Infrastructure/Persistence/PlatformDbContext.cs) dùng 7 bảng Identity và [ánh xạ](../src/EStudy.Infrastructure/Persistence/Platform/) cho 39 bảng nghiệp vụ. SQL sở hữu khóa ngoại giữa các nhóm, chỉ mục có điều kiện, view và trigger. SQL giữ khóa ghép `Lessons(Id, ClassId)` và liên kết hai chiều giữa nhiệm vụ và lượt học theo đúng người, bài. EF dùng riêng `Id` để có thể theo dõi cả bài tự học. Mapping tắt OUTPUT trực tiếp ở bảng có trigger và dùng `byte[]` cho rowversion.

[PlatformSession](../src/EStudy.Infrastructure/Persistence/Platform/PlatformSession.cs) thực thi khóa theo giao dịch, đọc quyền hiện tại và phân loại lỗi SQL. [PlatformTransaction](../src/EStudy.Infrastructure/Persistence/Platform/PlatformTransaction.cs) giải phóng dữ liệu EF đang theo dõi sau commit hoặc rollback. [ReceiptRetry](../src/EStudy.Application/Common/ReceiptRetry.cs) thử lại cả lệnh tối đa hai lần sau deadlock, chỉ áp dụng cho lệnh có biên nhận. Vi phạm khóa duy nhất không tự động được coi là thành công.

Dịch vụ nhận `actor` từ lớp gọi tin cậy. Khi tích hợp HTTP phải xác minh phiên bằng `AccountService.ResolveAsync` và lấy ID từ phiên, không lấy từ thân request. `PlatformTicket` chứa dấu xác thực dùng nội bộ. Các phương thức liên quan media kiểm tra quyền và trả khóa lưu trữ cho adapter. Chúng không truyền byte tệp hay xác minh nội dung tệp vật lý.

## Phần tích hợp tiếp theo

1. Nối dịch vụ 1.2 vào xác thực HTTP, cookie, API và luồng tải tệp. Kiểm thử phiên cũ trên hai thiết bị. Giữ hợp đồng công khai cho các route tái sử dụng và sinh TypeScript từ OpenAPI.
2. Nối các màn hình trong cây `client/src/features` hiện có. Kiểm tra xóa bộ nhớ Learner khi đổi vai trò và kiểm thử ba vai trò trên trình duyệt.
3. Tạo bộ học liệu và tài khoản demo riêng. Chốt ngưỡng cấp sau cấp 1, nguồn học liệu và phạm vi giữ lại của MFA quản trị, ngân hàng câu hỏi dùng lại, giao bài, phản hồi riêng, sức chứa, giá, ngưỡng đạt, đánh giá khóa học, báo cáo vi phạm, bản quyền media, thống kê thời gian và kiểm duyệt xếp hạng. Chỉ chuyển host mặc định khi đã kiểm tra các luồng này theo phạm vi đồ án.
