# EStudy 1.2 · Mô hình nghiệp vụ

Tài liệu này mô tả nghiệp vụ được triển khai trong Domain và Application của EStudy 1.2. [Lược đồ SQL Server](EStudy-1.2.sql) khởi tạo dữ liệu mới. [Hướng dẫn triển khai](README-1.2.md) liên kết từng nhóm với mã C#, ánh xạ EF và các ca kiểm thử SQL Server. Hành vi trình duyệt và HTTP mô tả yêu cầu cho phần tích hợp tiếp theo.

## 1. Tài khoản và không gian làm việc

**Mỗi tài khoản có đúng một vai trò.** Một người chuyển từ Learner sang Teacher giữ nguyên `UserId`, email và thông tin đăng nhập. Sau khi được duyệt, họ mất quyền vào toàn bộ không gian Learner, kể cả từ tab cũ. Không tạo tài khoản thứ hai, không có nút chuyển vai trò. Admin là tài khoản quản trị riêng.

```mermaid
stateDiagram-v2
    [*] --> Learner
    Learner --> Pending: Nộp hồ sơ giảng viên
    Pending --> Rejected: Admin từ chối và ghi lý do
    Rejected --> Pending: Nộp lại
    Pending --> Teaching: Admin duyệt
    Teaching --> Suspended: Đình chỉ giảng dạy
    Suspended --> Teaching: Khôi phục
    state "Learner · đang xét hồ sơ" as Pending
    state "Learner · hồ sơ bị từ chối" as Rejected
    state "Teacher · đang hoạt động" as Teaching
    state "Teacher · bị đình chỉ" as Suspended
```

| Trạng thái | Quyền hiện hành |
|---|---|
| Learner chưa nộp, đang chờ hoặc bị từ chối | Học, ghi danh, lập kế hoạch, ôn từ và dùng tính năng bạn bè theo điều kiện tương ứng. |
| Teacher đang hoạt động | Soạn và quản lý lớp của mình, xử lý nội dung, quản lý học viên trong phạm vi lớp. |
| Teacher bị đình chỉ | Ẩn lớp và chặn nghiệp vụ giảng viên. Không tự trở về Learner. Giữ dữ liệu lớp, ghi danh và kết quả học viên. |
| Admin | Duyệt hồ sơ giảng viên, duyệt khởi tạo lớp, quản lý nội dung, kiểm duyệt và điều chỉnh XP trong phạm vi quyền. |
| Tài khoản Suspended hoặc Closed | Chặn quyền của tài khoản dù hồ sơ nghiệp vụ còn tồn tại. |

**Duyệt giảng viên.** Application xác thực Admin đang hoạt động có `teacher.manage`, khác ứng viên. Khóa tài khoản và đơn theo một thứ tự thống nhất, kiểm tra `Stamp`, trạng thái Pending và tình trạng tài khoản. Ghi quyết định trong một giao dịch. Khi duyệt, SQL đồng bộ `Profiles.AccountKind`, vai trò Identity, dấu xác thực và nhật ký quyết định. Bất kỳ lỗi nào cũng phải khôi phục trạng thái trước khi duyệt.

**Hiệu lực với phiên cũ.** Mỗi lệnh đọc hoặc ghi có bảo vệ phải xác minh lại quyền hiện tại. Đổi `SecurityStamp` giúp vô hiệu hóa phiên cũ. Không chờ đến chu kỳ kiểm tra cookie mới chặn quyền. Khi nối HTTP, client phải xóa dữ liệu Learner trong bộ nhớ, chuyển đến đăng nhập lại và chỉ hiện không gian Teacher sau xác thực. Dòng `app.Learners` còn lại cho phép truy vết lịch sử. API không dùng sự tồn tại của dòng đó làm căn cứ cấp quyền. Chỉ tính người còn quyền học trong danh sách học viên đang hoạt động và bảng xếp hạng. Khi xếp hạng, kết hợp `vAccountLevels` với `vActiveLearners` và `InRanking=1`.

## 2. Khởi tạo lớp và quản lý nội dung

```mermaid
flowchart LR
    D[Lớp nháp] -->|Teacher gửi| P[Chờ Admin duyệt]
    P -->|Trả về kèm lý do| R[Cần chỉnh sửa]
    R -->|Gửi lại| P
    P -->|Duyệt khởi tạo| C[Đã duyệt, đóng đăng ký]
    C -->|Mở| O[Nhận học viên]
    O -->|Đóng| C
    C --> L[Được phát hành bài]
    O --> L
    L --> V[Bản bài đang phát hành]
    V -->|Sửa qua bản nháp mới| L
```

**Admin duyệt khởi tạo lớp một lần.** Giáo viên có thể soạn trước. Sau khi lớp đã được duyệt, giáo viên tự phát hành bài mà không phải gửi Admin duyệt từng bài hoặc từng lần sửa. Thay đổi nội dung không tạo vòng duyệt lớp mới.

| Lệnh | Điều kiện và kết quả |
|---|---|
| `TeachingClass.Create` | Teacher đang hoạt động là chủ lớp. Lớp mới có Gate Closed, trạng thái hiệu lực Draft. |
| `SubmitForReview` | Chủ lớp có `class.submit.own`. Chỉ nhận Draft hoặc Returned. Khóa lớp, từ chối nếu đã Pending. Hạ cờ vòng Returned, ghi xuống DB rồi thêm vòng Pending số tiếp theo trong cùng giao dịch. |
| `Approve` hoặc `ReturnForRevision` | Admin có `class.approve`, khác chủ lớp. Xác minh đúng lớp, vòng hiện hành và Stamp. Trả về cần lý do. Giữ quyết định và số vòng đã chốt. |
| `OpenEnrollment` hoặc `CloseEnrollment` | Chủ lớp đã duyệt điều khiển đăng ký. Closed cho học viên đang ghi danh tiếp tục học. Hidden, Archived và đình chỉ chặn truy cập học tập. |
| `Enrollment.Join` hoặc `Leave` | Mỗi cặp lớp và Learner có một quan hệ. Chỉ cho vào lớp Open. Sau khi rời hoặc bị loại, chặn đọc tệp, học tiếp và nộp bài. Trường hợp Removed cần chủ lớp cho phép trước khi vào lại. |
| `LessonComment.Reply` hoặc `Hide` | Người xem hợp lệ trao đổi trong đúng bài. Chủ lớp và Admin có quyền kiểm duyệt theo phạm vi. Khi ẩn, giữ mạch trả lời. |

`TeachingClass` bảo vệ vòng duyệt hiện hành. Truy vấn lịch sử đọc các vòng cũ riêng. `Enrollment` quản lý một học viên trong lớp, tránh tải toàn bộ danh sách khi một người ghi danh. `vClassState` biểu diễn trạng thái hiệu lực. Kiểm tra quyền trên từng tài nguyên vẫn thuộc Application.

### Quyền trên bài học

| Người thao tác | Phạm vi | Hành động |
|---|---|---|
| Teacher | Lớp mình sở hữu, hồ sơ đang hoạt động | Tạo bài, chỉnh bản nháp, sắp xếp, phát hành hoặc ngừng phát hành trong lớp đã duyệt. Không tự bỏ quyết định ẩn của Admin. |
| Admin | Mọi lớp, kể cả lớp cần kiểm duyệt | Xem nội dung và bản nháp, sửa qua bản mới, phát hành thay khi lớp đã duyệt và hiệu lực Open hoặc Closed, ẩn bài hoặc lớp, chặn phiên bản vi phạm và kiểm duyệt bình luận. Ghi người thao tác, đối tượng, lý do và thời điểm. |
| Admin biên soạn | Kho tự học | Dùng `selfstudy.edit` và `selfstudy.publish`. Chỉ đưa bài tự học vào lộ trình. |
| Learner | Bài tự học hợp lệ hoặc bài thuộc lớp đã ghi danh | Xem bản được phép, học và nhận phản hồi. Bài làm của người khác nằm ngoài phạm vi quyền này. |

Quyền xem quản trị dùng truy vấn riêng có xác thực. `vAvailableLessons` chỉ liệt kê nội dung có thể mở để học. Admin có thể xử lý nội dung bị ẩn mà không cần ghi danh vào lớp.

**Phát hành.** `Lesson` giữ mã ổn định, loại bài, lớp và vị trí. `LessonVersion` giữ nội dung, đáp án, chủ đề và quy tắc hoàn thành. Chỉ sửa bản Draft. Mỗi bài có tối đa một Draft và một Live. Bài tự học cần ít nhất một khối bắt buộc. Bài lớp cần ít nhất một khối, có thể bỏ qua tất cả. Mỗi câu trắc nghiệm cần từ hai lựa chọn và đúng một đáp án đúng. Kiểm tra tệp và nguồn nội dung trước khi phát hành. Khóa bài, kiểm tra lại quyền và phiên bản dữ liệu, chuyển bản Live cũ sang Retired, ghi xuống DB, phát hành bản mới, ghi nhật ký rồi commit. Lỗi giữa chừng trả lại bản cũ.

**Tệp của lớp.** Khi adapter đã xác nhận tải lên thành công, giáo viên có thể hoàn tất tệp Pending của mình. Một tệp Blocked không thể tự chuyển lại Ready.

**Thu hồi tệp.** Giữ mã asset để truy vết. Kiểm tra lại trạng thái khi mở lượt, khi phát tệp và khi nhận bài. Tra từ độc lập dùng `vReadyAudio` cho âm mẫu tùy chọn. Khi tệp bị thu hồi, vẫn có thể hiển thị nghĩa từ. Bài có vấn đề trong `vPublishIssues` phải dừng phát nội dung liên quan.

## 3. Lộ trình, phiên bản và lượt học

| Định danh | Thời điểm cố định | Quy tắc |
|---|---|---|
| PathKey | Tạo họ lộ trình | Dùng lại khi tạo bản tiếp theo, tăng VersionNo. |
| PathId | Lập kế hoạch | Chọn bản Live. Mốc PublishedAt khóa cấu trúc kể cả khi Hidden hoặc Archived. Bản mới không đổi thứ tự bài trong kế hoạch cũ. |
| LessonId | Tạo bài | Một bài tự học có thể thuộc nhiều lộ trình. Một bài lớp có ClassId, vị trí và có thể có chương. Không đổi phạm vi bài khi đã tạo. |
| VersionId | Bắt đầu từng lượt | Chọn bản Live lúc mở. Tiếp tục chấm bản đã mở nếu chuyển sang Retired và vẫn có quyền. |
| AttemptId | Bắt đầu hoặc học lại | Một học viên chỉ có một lượt Active hoặc Paused trên cùng bài. Mỗi lần học lại có kết quả riêng. |

Ví dụ, Linh và Minh cùng học theo lộ trình 7. Linh mở bài 42 ở bản 101. Admin phát hành lộ trình 8 và bản bài 102. Linh tiếp tục bản 101 đã Retired. Minh chưa mở bài 42 nên nhận bản 102 dù vẫn theo lộ trình 7. Nếu bản 101 bị Blocked, dừng truy cập. Khi mở lại trên bản hợp lệ, đóng lượt cũ thành Abandoned có EndedAt và lý do trước khi tạo lượt mới. Giữ kết quả cũ. Nếu chỉ tạm mất quyền, không tự xóa hoặc đóng lượt.

### Học với giảng viên

Trong lớp đã duyệt, học viên đang ghi danh có thể chọn bất kỳ chương, bài khả dụng và khối nội dung nào, kể cả khi lớp đóng đăng ký. `SortNo` chỉ quyết định thứ tự hiển thị. Mỗi lần mở, đọc, tiếp tục, phát tệp, gửi bình luận hoặc ghi kết quả đều phải kiểm tra lại quyền hiện hành. Chặn truy cập khi rời lớp, bị loại, giáo viên bị đình chỉ, lớp hoặc bài bị ẩn hay lưu trữ, phiên bản hoặc tệp bị chặn.

Một `LessonVersion` của lớp dùng `Manual`. Mỗi video, văn bản, tệp âm thanh và câu trắc nghiệm là một khối. Ví dụ, học viên có thể đi thẳng từ video đầu tới câu hỏi cuối, quay lại đọc tài liệu hoặc tua video. `Navigate` chỉ lưu vị trí. Mở phần cuối vẫn giữ lượt học ở trạng thái Active. Nút **Hoàn thành** ở cuối bài gửi `Complete`, kể cả khi chưa có kết quả nào. Không xét số giây, vị trí phát, số câu đã làm hoặc điểm. Những khối bỏ qua vẫn chưa hoàn thành.

Học viên có thể trả lời sai, xem phản hồi, giải thích và làm lại. Phản hồi từng câu phục vụ tự kiểm tra. Bài lớp không có điểm tổng kết, xếp hạng hay XP. Tiến độ lớp bằng số bài khả dụng có ít nhất một lượt chính đã xác nhận chia cho tổng số bài khả dụng. Lớp chưa có bài hiển thị 0%. Học lại và ôn câu sai không làm tăng số bài.

### Chế độ và chấm bài

`StudyModePolicy` chuẩn hóa yêu cầu `Standard` trước khi lưu lượt. Mỗi lượt giữ nguyên chế độ và phiên bản.

| Module | Chế độ | Mặc định |
|---|---|---|
| Typing | Typing, Dictation, Shadowing | Typing |
| Vocab | Flashcards, Deep, Quiz | Flashcards khi có thẻ, còn lại cần Quiz |
| Grammar | Standard, Quiz | Standard |
| Pronounce | ListenSpeak, Shadowing | ListenSpeak |
| Sentence | EnVi, ViEn | ViEn |
| Passage, News | Read, EnVi, ViEn | ViEn khi có câu dịch bắt buộc, còn lại Read |
| Video | Standard, Quiz | Standard |
| Class | Standard | Standard |

- Dictation và Shadowing của Typing cần audio cho từng câu. Quiz cần câu hỏi với lựa chọn hợp lệ. EnVi nhận tiếng Việt, ViEn nhận tiếng Anh. Danh sách `AcceptedJson` chứa các cách trả lời bằng tiếng Anh, chỉ dùng khi đích là tiếng Anh.
- Read cho phép đọc và ghi tiến độ mà không nhập bản dịch. Nếu bài có câu dịch bắt buộc, lượt đọc chỉ dùng để luyện, không thay bài dịch, không hoàn thành nhiệm vụ và không nhận XP.
- Bài tự học dùng `AllRequired`. Máy chủ chấm trên bản đã ghim và kiểm tra tất cả khối bắt buộc. Xem đáp án loại quyền nhận Perfect. Test cần nội dung chấm được và khóa gợi ý, đáp án cùng việc sửa câu đã nộp trong khi làm.
- `RetryOfId` mở Practice cho các câu đã trả lời sai trên bản còn Live. Giữ chế độ và chiều dịch gốc, không cộng XP hoặc hoàn thành thay nhiệm vụ.
- `BlockResults` lưu kết quả thực tế. `AttemptActions` giữ lệnh và biên nhận. Sau khi kiểm tra lại quyền, gửi trùng mã và nội dung trả biên nhận cũ. Cùng mã khác nội dung gây xung đột. Hai lệnh hoàn thành chỉ chốt một lần.

## 4. Ngày học, nhiệm vụ và XP

**Kế hoạch cá nhân** dùng ngân sách phút, thứ tự và DayHint để đề xuất lịch. Một bài dài hơn ngân sách được xếp riêng, bài trùng được xếp sang ngày khác. Học viên được học bù, học dồn và học vượt tùy ý. Không có hạn mức thực học hoặc điều kiện phải hoàn tất ngày trước.

| Trường | Ý nghĩa |
|---|---|
| StudyDate | Ngày dự kiến của nhiệm vụ, giữ nguyên sau khi học |
| CompletedAttemptId | Một lượt tự học chính đã hoàn thành, cùng người và bài, chỉ gắn được với một nhiệm vụ |
| CompletedAt | Thời điểm UTC lấy từ EndedAt của lượt đó. CompletedOn là ngày địa phương theo khoảng UTC đã chốt |

Khi mở từ kế hoạch, gửi `StudyTaskId` để ghim đúng nhiệm vụ. Học tự do chỉ tự khớp với việc còn thiếu của hôm nay tại lúc hoàn thành. Không hủy việc quá hạn. Đổi kế hoạch giữ việc hôm nay, quá hạn và việc tương lai đã hoàn tất, chỉ hủy việc tương lai còn thiếu. Lượt đã ghim vào việc bị hủy không chuyển sang việc khác. Có thể kết thúc kế hoạch ngay khi hoàn thành mọi việc chưa hủy.

**Điểm danh** chỉ diễn ra theo yêu cầu trong ngày địa phương hiện tại, một lần mỗi ngày. Múi giờ và khoảng UTC được chốt tới hết ngày. Streak đếm ngày điểm danh liên tiếp tới hôm nay, hoặc tới hôm qua khi hôm nay chưa điểm danh. Mở bài, học bù và học vượt đều không tự điểm danh.

| Khoản XP | Điểm | Điều kiện |
|---|---:|---|
| Lesson | +20 | Lần hoàn thành đủ điều kiện đầu tiên của một LessonId, kể cả khi bài có mặt trong nhiều lộ trình. |
| Perfect | +10 | Lần đầu đạt điểm tối đa trên bài có chấm điểm và chưa xem đáp án. So sánh điểm gốc trước khi làm tròn. |
| DueReview | +2 | Ôn thẻ đến hạn với kết quả khác Again, một lần cho mỗi ReviewId. |
| Daily | +15 | Đã điểm danh, có ít nhất một nhiệm vụ tự học chưa hủy, tất cả việc theo lịch hôm nay đã xong, kể cả việc làm sớm, và chưa thưởng ngày đó. |
| Reversal | Đối dấu khoản gốc | Admin có quyền hoàn toàn bộ khoản gốc một lần, kèm mã yêu cầu và lý do. Giữ nguyên sự kiện gốc, ghi khoản hoàn vào ngày gốc và lưu thời điểm điều chỉnh. |

Lesson và Perfect thuộc ngày hoàn thành thực tế. Daily chỉ xét ngày hiện tại theo lịch, kể cả khi kế hoạch đã kết thúc. Không cấp bù hay ứng trước. Hoàn điểm giữ khóa chống thưởng trùng. Không có thưởng riêng cho streak.

**Ví dụ.** Thứ Hai, Linh hoàn tất ba bài tự học mới của thứ Hai, Ba và Tư, được 60 XP bài học. Nếu đã điểm danh, Linh nhận thêm 15 XP cho thứ Hai. Điểm danh thứ Ba đem lại 15 XP mà không cần học lại. Nếu bỏ điểm danh thứ Tư, học bù vào thứ Năm không khôi phục streak hoặc XP ngày thứ Tư.

```mermaid
sequenceDiagram
    participant API
    participant A as Application
    participant D as Domain
    participant S as SQL Server
    API->>A: Hoàn thành lượt tự học hoặc điểm danh
    A->>S: Mở giao dịch, khóa học viên và xác minh quyền
    A->>S: Đọc biên nhận, phiên bản, trạng thái và nhiệm vụ
    alt Hoàn thành lượt đủ điều kiện
        A->>D: Chấm bản đã ghim
        A->>S: Ghi Completed trước khi gắn việc, ghi XP bài đủ điều kiện
    else Điểm danh
        A->>S: Ghi CheckedInAt lần đầu
    end
    A->>S: Đọc lại tiến độ của cùng ngày
    A->>D: DailyXpPolicy xét điểm danh, số việc, thưởng đã ghi
    A->>S: Ghi khoản đủ điều kiện, biên nhận và commit
    A-->>API: Trả kết quả đã lưu
```

Khi chưa đủ phần bắt buộc, chỉ lưu tiến độ. Cả hai đường ghi giữ cùng khóa học viên trước khi tìm hoặc tạo ngày học. Mọi lỗi khi ghi phải rollback cả giao dịch. Khi gặp deadlock, chỉ thử lại toàn bộ lệnh có mã yêu cầu. Truy vấn lại kết quả đã commit trước khi trả lời một yêu cầu trùng.

## 5. Phạm vi dữ liệu và trách nhiệm

| Nhóm | Đối tượng quyết định | Các bảng |
|---|---|---|
| Identity | Tài khoản, hồ sơ, quyết định giảng viên | 7 bảng dbo.AspNet*, app.Profiles, Learners, Teachers, AuditEvents |
| Classroom | TeachingClass, Enrollment, LessonComment | classroom.Classes, ClassReviews, Sections, Enrollments, Comments |
| Content | Lesson, LessonVersion, Topic, Asset | catalog.Lessons, LessonVersions, Blocks, Choices, VersionTopics, Topics, Assets |
| Content | LearningPathVersion | catalog.Paths, PathGroups, PathItems |
| Learning và SelfStudy | LearningAttempt và bộ chấm theo hoạt động | study.Attempts, BlockResults, AttemptActions |
| Engagement | StudyPlan, StudyTask, StudyDay, XpAward | study.Plans, Tasks, StudyDays, XpEvents, LevelThresholds |
| Retention | DictionaryEntry, SpeechSound, Affix | lex.Entries, Senses, Usages, Affixes, EntryAffixes, Sounds |
| Retention | Deck, ReviewCard | study.Decks, Cards, DeckCards, Reviews |
| Social | Friendship, DirectMessage | social.Friendships, Messages |

**Từ vựng.** Mỗi người có một lịch ôn cho mỗi SenseId. Hai nghĩa cùng cách viết có hai lịch độc lập. Một thẻ có thể nằm trong nhiều bộ cùng chủ. Bỏ thẻ khỏi một bộ vẫn giữ các liên kết khác và lịch ôn. Ghi thay đổi lịch và lịch sử ôn trong cùng giao dịch.

**Bạn bè.** Xếp cặp theo thứ tự GUID của SQL Server. Chỉ người học còn hoạt động trong cặp Accepted được trao đổi. Sau khi hủy bạn, chặn cả gửi và cập nhật ReadAt. Dữ liệu lịch sử vẫn còn. API xác minh người gọi là thành viên của cuộc trò chuyện.

**Ranh giới mã nguồn.** Domain giữ bất biến, chuyển trạng thái, chấm và xét thưởng. Application điều phối quyền, thứ tự khóa, phiên bản dữ liệu và commit. Infrastructure ánh xạ EF, thực thi khóa, SQL, Identity và media. API xác thực người gọi và chuyển đổi hợp đồng HTTP. Các trigger kiểm tra tính toàn vẹn của dữ liệu lưu, không thể chứng minh người gọi chính là ID được truyền vào.
