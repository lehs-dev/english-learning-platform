# UC-14/15 — Thời gian học, mục tiêu và streak

Candidate dùng phân tích E02/P-06 và phần study-day từ PR #38 (`75029cbb2bf9509a37f7fdfb70bd59ca3e06118f`). [Quy tắc đã duyệt](../business/rules.md#xp-daily-goal-và-streak)

- `GET /api/v1/learner-home` trả `studyDay` cho Learner đã onboarding, gồm `date`, `timeZoneId`, `goalMinutes`, `activeSeconds`, `goalReached`, `qualified`, `streakDays` và `checkedInAt`. Request chỉ đọc. Home hiển thị thời gian đã ghi, mục tiêu đã ghim, trạng thái đạt và chuỗi ngày.
- Mỗi Learner có tối đa một bản ghi cho ngày học. Lần quan sát hoặc đổi giờ/mục tiêu đầu tiên ghim timezone, mục tiêu và ranh giới UTC. Profile update áp dụng từ ngày học kế tiếp. Khi đổi sang timezone có ngày địa phương trùng với ngày đã ghim, ngày tiếp theo bắt đầu ở mốc kết thúc đã ghim, mang ngày lịch kế tiếp và kết thúc tại nửa đêm kế tiếp của ngày mang nhãn đó trong timezone mới. Quy tắc chuyển tiếp giữ thứ tự ngày và tránh tạo hai mục tiêu cùng ngày. Ranh giới DST dùng lần nửa đêm đầu tiên nếu lặp, hoặc thời điểm địa phương hợp lệ đầu tiên nếu bị bỏ qua.
- Accept answer, ACK, Hint/Reveal và Complete chốt khoảng từ server activity trước đến lần tương tác đã chấp nhận. Mỗi khoảng bị giới hạn bởi idle guard 120 giây, cắt tại ranh giới ngày và hợp nhất phần trùng giữa các phiên. Start, resume, pause, đọc, poll, replay, lệnh bị từ chối và thời gian giữa các lần ôn không tạo khoảng. Lesson Complete và due Hard/Good/Easy ghi qualifying fact riêng. Streak hiện tại giữ chuỗi kết thúc hôm qua trong lúc hôm nay còn cơ hội qualify.
- Khi tổng khoảng hợp lệ đạt mục tiêu, `DailyGoal` cấp 15 XP một lần qua cùng giao dịch với tương tác. `OccurredAt` lấy thời điểm tương tác server công nhận, còn nguồn tham chiếu ngày được ghim. SQL Server khóa theo Learner cho các writer học tập, ôn từ và thay đổi goal/timezone. Migration `20261204152348_AddLearnerStudyDays` thêm study days, interval union, nguồn XP và khóa ngoài từ ngày tới kết quả/review. Dữ liệu lịch sử có sẵn tiếp tục được đọc qua Progress và XP ledger. Chưa suy diễn active time hoặc streak lịch sử.

## Kiểm chứng

- `dotnet build EStudy.slnx -c Release --no-restore`, `dotnet test EStudy.slnx -c Release --no-build`, `npm run build --prefix client` và `dotnet ef migrations has-pending-model-changes` với tham số từ README. 429 xUnit gồm DST 23/25 giờ, nửa đêm lặp hoặc bị bỏ qua, ngày bị bỏ qua, đổi timezone, overlap, ngưỡng và gap reset.
- `tests/e2e20_grammar.py` qua SQL Server mới, Mailpit, cookie/CSRF và Chromium 390/1280 px. Fixture SQL chỉ đặt các khoảng quan sát trước phép thử và mốc LastActivityAt của hai phiên. Actual ACK chạy race, chốt một khoản +15 XP và một interval union. SQL constraint ép rollback giữ revision, thời gian và XP. GET và replay giữ dữ liệu. Hai ảnh `e02-study-day-*.png` nằm cùng artifact E2E-20.
- `tests/uc11_review.py` xác nhận due review ghi qualifying day và streak, còn early và Again không cấp thêm XP. `tests/e2e17_curriculum.py` đọc thống kê Home theo owner. Dùng các database cô lập và lệnh từ [README](../../README.md#4-kiểm-thử-http-m0).
- Chạy hai lần SQL idempotent từ `AddXpLedger` đến `AddLearnerStudyDays` trên database đã có Profile, Session, Completion, Answer và XP. Count/checksum của năm bảng giữ nguyên, migration history có một bản ghi mới, không backfill ngày. Trên database có Daily Goal, `Down` trả SQL 51072 và giữ cả award lẫn migration.

Section bonus, exact reversal và Daily Plan còn gate riêng. Tác vụ video/recording chưa có tín hiệu activity được duyệt.

## UC-15 — điểm danh độc lập

- `POST /api/v1/study-day/check-in` yêu cầu Learner đã onboarding, CSRF, expectedAccountId và expectedDate từ Home. Ghi timestamp UTC server đầu tiên trong ngày đã ghim dưới cùng transaction lock; retry trong ngày trả cùng fact, ngày/tài khoản không khớp trả 409. Không ghi activity interval, XP, goal hoặc qualifying fact. GET Home không tạo ngày. Migration `20261204170136_AddStudyDayCheckIn` nullable, ràng buộc timestamp trong window UTC, Down từ chối nếu đã có fact.
- `StudyTimeTests` và `tests/e2e20_grammar.py` bổ sung test domain, SQL/HTTP/Chromium actual API. Chờ CI exact head; không đánh dấu release gate hoàn thành.
