# EStudy · Kế hoạch triển khai vòng đời học tập

**Bản đối chiếu** `codex/api-v2-integration` tại `25f1259c` · 18/12/2026 · PlatformV2 trên SQL Server 2022. Đây là đề xuất triển khai. Các bảng, API và ngưỡng được ghi là mới chưa có trong sản phẩm.

## 1. Tóm tắt để ra quyết định

**Mục tiêu đầu tiên** là để một người học sai một quy tắc khi gõ câu, được gợi ý đúng bài luyện khác vào hôm sau, rồi có thể thấy vì sao gợi ý thay đổi. Người đó vẫn có thể học tự do. Mọi kết quả, quyền truy cập và XP do máy chủ quyết định.

| Thứ tự | Kết quả người dùng nhận được | Điều kiện để chuyển bước |
|---|---|---|
| 1. Gỡ chỗ kẹt | Mở lại lượt học, học từ đầu hoặc không lập lịch, xử lý bài bị gỡ, khôi phục ghi danh và bản nháp | Không còn nhiệm vụ bất khả thi. Bài đầu vẫn 95 XP, cấp 1 |
| 2. Thử trên một chủ đề | Admin gắn kiến thức vào câu hỏi. Learner nhìn thấy điểm cần luyện kèm lý do | Gõ câu → ngữ pháp → dịch dùng cùng quy tắc, không phạt nhầm từ khác |
| 3. Mở rộng | Flashcard, Oxford, video, nghe, đọc và IPA đóng góp đúng loại kết quả | Tách được từng nghĩa, kỹ năng, lịch thẻ và tiến độ chương trình |
| 4. Cá nhân hóa | Lịch cân đối bài mới và ôn tập, có đường đi sau bài cuối | Có thể giải thích, bỏ qua hoặc tắt gợi ý. Không mất lịch cũ |
| 5. Quyền và vận hành | Admin giao việc an toàn, Teacher có thể tự học nếu chính sách mới được duyệt | Không rò quyền, không thể tự duyệt, không mất Admin cuối cùng |

**Cách đọc nhanh.** Xem mục 3 để kiểm tra 10 ngõ cụt, mục 4.1 để hình dung một tuần học và mục 7 để giao việc. Mốc đầu 17–27 ngày công. Mốc trình diễn liên kết kiến thức 30–48 ngày công cộng dồn.

**Ba ranh giới phải giữ**

- Một bài hoàn thành làm tăng tiến độ theo quy tắc của bài. Mức thành thạo cần nhiều lần vận dụng. Cấp tài khoản dựa vào XP. Cả ba không tự nâng CEFR.
- Mỗi người có một hồ sơ chung, theo dõi riêng từng kiến thức và kỹ năng. Một từ có thể có nhiều nghĩa, nhiều thẻ và nhiều lịch ôn. Gợi ý chung có thể nhóm các việc trùng nhau, còn thao tác ôn chỉ đổi đúng thẻ được chọn.
- Sửa lỗi thuộc V2 trước. Với thay đổi hình dạng dữ liệu hoặc quyền, đề xuất hợp đồng song song `/api/v3` cho phần mới. Giữ nguyên 123 operationId, tệp đóng băng, SHA-256 và kiểu sinh của V2. Không tạo ứng dụng hoặc database sản phẩm thứ hai.

## 2. Đối chiếu hiện trạng

Đã kiểm tra [schema nền](EStudy-1.2.sql), [phần HTTP bổ sung](../src/EStudy.Infrastructure/Persistence/Platform/Http.sql), [hợp đồng OpenAPI](../contracts/EStudy.Api.v2.json), [quy tắc K01–K84](../contracts/EStudy.Api.v2.md) và các đường gọi dưới đây. Mốc này dùng `PlatformDbContext`. Migration `InitialSchema` của `StudyDbContext` và các màn hình demo v1 nằm ngoài phạm vi.

| Dữ liệu / luồng | Đã có và nên giữ | Khoảng trống cần xử lý |
|---|---|---|
| Hồ sơ | `app.Profiles/Learners/Teachers`, [PlatformCommand](../src/EStudy.Application/Common/PlatformCommand.cs), [Workspace](../client/src/app/Workspace.tsx) | A04 chặn ở Onboarding. P07 vừa tạo hồ sơ vừa tạo lịch. Các FK ngày học, thẻ và thiết bị cần Learner thật |
| Kho học liệu | `lex.Entries/Senses/Usages/Sounds`, `catalog.Topics/LessonVersions/Blocks/Choices`, [LessonService](../src/EStudy.Application/Catalog/LessonService.cs) | Block có `SenseId`, `SoundId`, `Unit`. Chưa biểu diễn nhiều kiến thức trên một câu, vai trò kiểm tra, quan hệ tiên quyết hay quy tắc ngữ pháp dùng chung |
| Lộ trình | `catalog.Paths/PathGroups/PathItems`, [LearningPathService](../src/EStudy.Application/Catalog/LearningPathService.cs) | Có phiên bản và thứ tự. Thiếu chuẩn đầu ra theo kỹ năng, danh sách nháp cho Admin và cách chọn bài bổ trợ |
| Lịch | [PlanningService](../src/EStudy.Application/Engagement/Planning/PlanningService.cs), [PlanningStore](../src/EStudy.Infrastructure/Engagement/Planning/PlanningStore.cs), [StudyPlan](../src/EStudy.Domain/Engagement/Planning/StudyPlan.cs) | P12 dựa trên khoảng cấp, P07 còn lọc bài khả dụng, đã học và `Cefr > start`. Có thể hiện đích rồi từ chối tạo. Lịch hiện xếp toàn bài theo phút, thứ tự và DayHint |
| Lượt và chấm | `study.Attempts/BlockResults/AttemptActions`, [AttemptService](../src/EStudy.Application/Learning/Attempts/AttemptService.cs), [CompletionPolicy](../src/EStudy.Domain/Learning/Attempts/CompletionPolicy.cs) | Đã ghim version, có kết quả, gợi ý, xem đáp án, số lần thử và biên nhận. Kết quả cả câu chưa cho biết quy tắc nào sai |
| Thẻ cá nhân | `study.Cards/DeckCards/Reviews`, [CardService](../src/EStudy.Application/Retention/Cards/CardService.cs), [V2FlashcardEndpoints](../src/EStudy.Api/Endpoints/V2FlashcardEndpoints.cs), [FlashcardQueries](../src/EStudy.Infrastructure/Retention/Cards/FlashcardQueries.cs) | V10 lấy `FirstSenseAsync`, khóa duy nhất theo Learner + Sense và dùng lại Card giữa bộ. K16/K47 yêu cầu hai cardId, hai lịch và đầy đủ các nghĩa. Đây là chênh lệch thực tế giữa code và contract |
| Oxford | `lex.Imports/ImportRows/Assignments`, [V2VocabularyEndpoints](../src/EStudy.Api/Endpoints/V2VocabularyEndpoints.cs) | M27–M29 đối chiếu và duyệt. V15 tính theo phiên bản, cấp, từ và các bài gắn kèm. Không suy ra mức nhớ từng nghĩa từ số bài hoàn thành |
| XP | `study.StudyDays/XpEvents/LevelThresholds`, [StudyAwards](../src/EStudy.Application/Engagement/Planning/StudyAwards.cs), [XpAward](../src/EStudy.Domain/Engagement/Planning/XpAward.cs) | Giữ một sổ điểm. Không phát thêm XP vì cập nhật hồ sơ, đổi mức, xem gợi ý hay chạy lại dữ liệu |
| Quyền | `app.vRolePermissions`, `app.WorkGroups/AdminGroups`, `classroom.Admissions/Enrollments/ClassReviews` | V2 chỉ có một vai trò. Việc khôi phục người bị loại, duyệt đủ dữ liệu và cấp quyền Admin thứ hai còn thiếu đường thao tác |

### Kết quả đã kiểm tra trên bản hiện tại

Không có container EStudy/SQL Server đang chạy khi kiểm tra. Dùng container SQL Server 2022 tạm của repo và các bản Release có sẵn. Không đọc dữ liệu cá nhân hay đo số dòng của database triển khai.

| Lệnh tại gốc repo | Kết quả |
|---|---|
| `python3 -B tests/sql/check_schema.py` | Qua. Schema nền 46 bảng, 89 FK, 29 trigger, 14 view. Qua các ca hai kết nối cho lớp, ngày học, lộ trình, chủ đề, bạn bè, lượt và thưởng |
| `python3 -B tests/sql/check_schema.py --platform` | Qua khởi tạo, Admin, dịch vụ C# và SQL. Bộ test nền đang xác nhận dùng chung lịch theo nghĩa và một vai trò sau duyệt Teacher. Cần tách rõ ca nền với yêu cầu HTTP mới |
| `python3 -B tests/sql/check_schema.py --http` | Qua Chromium → Vite → PlatformV2 → SQL. Xác nhận bài đầu 95 XP cấp 1, tạo lịch sau khi kết thúc, chống gửi lặp, đổi thiết bị, XP và nhiệm vụ đã ghi. Chạm 123 operationId, 119 thành công, 4 đường Google ở trạng thái chưa cấu hình |

Kết quả trên không chứng minh mọi tổ hợp đều đúng. Ví dụ [bộ HTTP](../tests/sql/check_schema.py) chèn sẵn Admin thứ hai và dữ liệu từ điển. [K44/K45 trong bộ mock](../client/tests/v2.test.mjs) chưa chứng minh SQL thật thay được bài. Các điểm kẹt dưới đây được đối chiếu từ mã và đặc tả, chưa tái hiện riêng từng điểm trên trình duyệt.

## 3. Mười điểm kẹt và cách nghiệm thu

P0 ảnh hưởng quyền học, tính đúng lịch hoặc khả năng quản trị an toàn. P1 có thể làm song song. P2 cần chốt chính sách trước khi đổi hành vi.

| Mã | Tình huống và nguyên nhân | Thay đổi cụ thể | Nghiệm thu bắt buộc |
|---|---|---|---|
| D1 · P0 | Mới bắt đầu, A1 → A2 bỏ qua A1 theo đúng quy ước P12 | Thêm lựa chọn **Bắt đầu từ đầu** trong [Goals](../client/src/features/onboarding/Goals.tsx). Lưu riêng trạng thái chưa đạt A1, xếp từ A1. Không đổi ý nghĩa A1 của V2 | Chọn từ đầu → đích A1 có bài A1 nếu đã phát hành. A2 → B1 cũ vẫn bắt đầu ở B1. Nếu chưa có bài A1, vào học tự do |
| D2 · P0 | Không có đích, đích hết bài hoặc chỉ muốn vào lớp. A04, P07 và [PlatformCommand](../src/EStudy.Application/Common/PlatformCommand.cs) cùng chặn | Tách hoàn tất thiết lập tối thiểu khỏi lập lịch. Sau xác thực, chọn học tự do hoặc theo kế hoạch. Giữ đường dẫn lớp an toàn, quay lại đúng lớp, vẫn qua C05 | Database chưa phát hành lộ trình vẫn tạo được hồ sơ, vào kho, tra từ và xin học lớp. Email chưa xác thực vẫn bị chặn. Có thể lập lịch sau, không tạo hồ sơ thứ hai |
| D3 · P0 | Bài bị gỡ vẫn nằm trong lịch. [V2PlanningEndpoints](../src/EStudy.Api/Endpoints/V2PlanningEndpoints.cs) luôn trả `replacesTaskId=null`, không sinh Exempt | Sửa M06/M07/M18, P05–P09, [Plan](../client/src/features/learner/Plan.tsx) và Today theo mục 5.1 | K44/K45/K76 qua SQL + HTTP. Không mất lịch sử, không cộng XP bài giả. P09 kết thúc được |
| D4 · P0 | Mở cùng bài từ lịch rồi từ kho hoặc đổi chế độ. [Study](../client/src/features/self-study/Study.tsx) gửi lại cùng yêu cầu 409 | Dùng L05 lọc lessonId → L02 kiểm tra đúng lượt Active/Paused → **Tiếp tục**, **Bắt đầu lại** có xác nhận, **Quay lại**. L01 đã nhận restart và expectedStamp | Tiếp tục đúng task, mode, version và con trỏ. Đổi sang task khác phải xác nhận. Stamp cũ tải lại, không hủy lượt của tab kia. Phân biệt lỗi thiết bị L06–L08. Không lưu phần chưa nộp |
| D5 · P1 | Hết bài hoặc đạt C2. P09 → P07 đã hoạt động nếu còn mục tiêu hợp lệ, thiếu đường duy trì khi hết đích | Sau P09 hiển thị tổng kết, ôn điểm yếu, kiểm tra theo chuẩn đầu ra, chọn đích hợp lệ hoặc duy trì. P12 và P07 dùng chung bộ lọc học liệu, kiểm tra lại khi lưu | Người đạt C2 và người học hết bài đều có việc tiếp theo. Không còn tài liệu thì hiện kho khả dụng hoặc thông báo rõ, không tạo lịch trống, không tự tăng CEFR |
| D6 · P1 | Teacher loại nhầm rồi tải lại. [Roster](../client/src/features/teachers/Management.tsx) giữ một bản ghi trong bộ nhớ. T09 chỉ Active, T20 chỉ Pending | Thêm truy vấn danh sách Removed có phân trang, giới hạn chủ lớp, trả stamp của Admission. Dùng lại T10 AllowRejoin → Readmitted và C05 theo chính sách hiện hành | Sau tải lại vẫn mở quyền được cho đúng người. Chưa Active không được học. K82 giữ 2/4 nếu nội dung còn hợp lệ. Tự rời C07 theo K56, không khôi phục |
| D7 · P2 | Learner thành Teacher mất quyền học theo **chủ đích K01** | Trước mắt cảnh báo trước T02/M02, giữ lịch sử. Đề xuất cho phép chuyển không gian học/dạy trong bản quyền mới, triển khai riêng ở mục 5.4 | V2 vẫn qua K01. Bản mới kiểm tra hai tab, đình chỉ, thiết bị, bảng xếp hạng và chống tự ghi danh vào lớp mình |
| D8 · P0 | [Bootstrap](../src/EStudy.Application/Identity/Profiles/AccountService.cs) từ chối nếu đã có Admin. [GroupService](../src/EStudy.Application/Identity/Profiles/GroupService.cs) chỉ gán cho Admin khác | Thêm mời Admin theo email, xác minh, gán nhóm tối thiểu, audit và chống mất người quản trị cuối. M19 chỉ tạo Teacher. Giữ cấm tự đổi nhóm M22 | Từ DB sạch tạo được Admin thứ hai không cần chèn SQL. Không có lúc nào Admin mới được toàn quyền ngoài ý muốn. Hai người đồng thời gỡ quyền vẫn còn người quản trị |
| D9 · P1 | Admin rời trang sau M08 phải nhớ ID, khóa và stamp để thao tác M09 | Bổ sung danh sách, chi tiết và sửa nháp có kiểm tra phiên bản trong [Publishing](../client/src/features/staff/Publishing.tsx). Hỗ trợ tìm chủ đề theo quyền biên tập vì P01 giới hạn Learner | Đăng nhập lại hoặc đổi người xuất bản vẫn tìm được nháp. Sửa đồng thời bị báo xung đột. Phát hành không đổi lộ trình đã ghim |
| D10 · P1 | M03 trả vòng duyệt thiếu hồ sơ lớp. T19/T14 không thay thế hồ sơ, có lớp chưa có bài | Bổ sung chi tiết vòng duyệt cho [Administration](../client/src/features/staff/Administration.tsx) gồm giáo viên, tên, mô tả, chủ đề, cấp, chính sách, số bài, lịch sử và thay đổi. Xem trước nội dung theo quyền | K02/K84, lớp trống vẫn duyệt khởi tạo được. Xác minh vòng hiện hành và phiên bản lớp trước M04. Thay đổi giữa chừng phải xem lại. Không lộ mã vào lớp, email hay tài liệu riêng |

**Vấn đề bổ sung F1 · P0 trước khi mở rộng flashcard**. Hai bộ thẻ có thể tác động lịch của nhau trên SQL hiện tại. Sửa trước khi tính gợi ý từ V12, chi tiết tại mục 5.3.

## 4. Thiết kế hồ sơ kiến thức

### 4.1. Ví dụ xuyên suốt một tuần

Ví dụ biên tập giả định cho chủ đề Daily routines. Câu “She goes to work by bus every day” có nhiều từ, nhưng ở đây Admin chỉ muốn kiểm tra **chia động từ hiện tại đơn với chủ ngữ ngôi ba số ít**.

| Thời điểm | Người học làm gì | Máy chủ ghi gì và gợi ý gì |
|---|---|---|
| Ngày 1 | Gõ “She go to work by bus every day” và nộp | Nếu quy tắc đối chiếu đã được duyệt xác định chỉ sai `go → goes`, ghi một lỗi vận dụng. Không hạ mức nhớ `bus`, không kết luận phát âm sai. Nhiều lỗi không tách được thì chỉ ghi sai cả câu |
| Ngày 1 | Xem giải thích rồi sửa đúng | Lưu dấu đã dùng trợ giúp. Không biến câu sửa thành một lần nhớ độc lập |
| Ngày 2 | Chọn đúng “My father drinks coffee” | Ghi bằng chứng nhận biết. Gợi ý một câu tự viết với động từ khác, vì nhận biết và vận dụng là hai kỹ năng |
| Ngày 4 | Dịch độc lập “Cô ấy đi bộ đến trường” sang tiếng Anh | Chỉ chấm mục tiêu khi đáp án được chấp nhận thực sự dùng cấu trúc đó. Có thể chuyển sang củng cố. Không đánh dấu xong cả chủ đề |
| Ngày 7 | Viết đúng câu mới trong ngữ cảnh khác | Nếu đủ số lần, ngày và ngữ cảnh theo chính sách, giãn ôn. Nếu chỉ xem video thì vẫn chưa có bằng chứng tự viết |

**Chứng minh hệ thống biết phân biệt lỗi.** Cùng bài, nhập `She goes to work by buus every day` không được tính là sai ngữ pháp. Nếu thiếu bộ quy tắc chẩn đoán đáng tin, gợi ý luyện lại câu, không gán nguyên nhân. Bản thử nghiệm dùng mẫu lỗi do biên tập viên khai báo, không cần AI.

### 4.2. Mô hình dữ liệu đề xuất

Tên dưới đây là đề xuất logic. Ưu tiên bổ sung vào các schema hiện hữu. Dùng khóa ngoại thật, mã ổn định, thời gian UTC và ngày học từ StudyCalendar. Chỉ thêm bảng khi có luồng đọc, ghi và kiểm thử đi kèm.

| Đối tượng mới | Khóa, trường và điều kiện quan trọng | Lý do |
|---|---|---|
| `catalog.KnowledgeUnits` | Id, Code duy nhất, Kind, Label, State, SenseId hoặc SoundId, Stamp. FK tới `lex.Senses` và `lex.Sounds`, unique có điều kiện theo loại. Quy tắc ngữ pháp, cụm từ có mã và mô tả biên tập | Giữ nghĩa và âm gốc. Không ghép các từ chỉ vì trùng chính tả. Không sao chép cả từ điển |
| `catalog.KnowledgePrerequisites` | PK (UnitId, PrerequisiteId), chặn tự trỏ, kiểm tra chu trình khi lưu và xuất bản dưới khóa danh mục | Tránh đề xuất bài nâng cao thiếu nền tảng. Không biến mọi liên kết thành điều kiện bắt buộc |
| `catalog.BlockKnowledge` | FK (BlockId, VersionId) → Blocks, UnitId, Mode, Skill, Relation, RuleCode. Duy nhất theo block + mode + unit + skill. Relation là mục tiêu, bổ trợ hoặc chỉ xuất hiện | Một block có nhiều kiến thức. Bản đầu chỉ cho một mục tiêu chấm chính mỗi mode nếu không tách được lỗi. Không gửi quy tắc đáp án xuống client |
| `catalog.PathOutcomes` | PathId, GroupId, UnitId, Skill, Required, TargetStage. FK ghim đúng nhóm và phiên bản đường học | Phục vụ báo cáo chuẩn đầu ra. Không viết lại điều kiện hoàn thành P09 |
| `study.KnowledgeEvidence` | Id, LearnerId, UnitId, Skill, AttemptId + VersionId + BlockId **hoặc** ReviewId, Outcome, Assistance, OccurredAt, StudyDate, PolicyVersion. FK tới nguồn, kiểm tra đúng chủ. Hai unique index có điều kiện theo nguồn + unit + skill | Mỗi nguồn chỉ đóng góp một lần cho mỗi cặp kiến thức và kỹ năng. Không lưu thêm câu trả lời, thao tác gõ, bản thu, đáp án hoặc dữ liệu của người khác |
| `study.KnowledgeStates` | PK (LearnerId, UnitId, Skill), Stage, LastIndependentAt, DistinctDays, NextReviewAt, PolicyVersion, Stamp. Index (LearnerId, NextReviewAt) | Bảng tổng hợp có thể tính lại từ bằng chứng. Không tạo khi chưa có dữ liệu, giao diện ghi “Chưa đủ dữ liệu” |
| `study.Recommendations` | LearnerId, StudyDate, vị trí, UnitId, Skill, LessonId hoặc CardId, Mode, ReasonCode, EstimatedMinutes, State, PolicyVersion. Chống lặp theo ngày và mục tiêu | Hàng đợi gợi ý độc lập với `study.Tasks`. Cho phép bỏ qua. Không trở thành điều kiện nhận +50 |
| `study.Assessments` và liên kết lượt | LearnerId, PathId, mốc, phiên bản tiêu chí, trạng thái, thời điểm, liên kết các attempt Test đã hoàn tất và kết luận theo từng kỹ năng | Cho phép kiểm tra cuối chặng, thi lại bằng đề khác và xem căn cứ. Chỉ thêm khi đã biên soạn đủ đề |

Dùng FK ghép đến `Attempts(Id,LearnerId,VersionId)` và `BlockResults(AttemptId,BlockId)`, kiểm tra cùng phiên bản với mapping. Với Review, kiểm tra quyền sở hữu qua card và ràng buộc liên kết nguồn tương đương. Khi đổi nghĩa quan trọng, tạo mã mới và ngừng dùng mã cũ. Sửa nội dung hoặc ánh xạ đã phát hành qua bản nháp mới. Không gán ngược mapping hiện hành cho lượt cũ.

### 4.3. Khi nào được ghi bằng chứng

| Phân hệ / sự kiện | Có thể ghi nhận | Không suy diễn |
|---|---|---|
| Gõ câu, ViEn, EnVi | Tự viết, chính tả, dịch theo chiều và mục tiêu được gắn | Gõ sai tạm thời trước khi nộp, lỗi tất cả từ trong câu |
| Dictation | Nghe rồi viết khi audio hợp lệ. Có thể là lỗi nghe hoặc chính tả | Không phân loại chắc chắn lỗi nghe chỉ từ một lỗi chữ |
| Ngữ pháp, quiz video, quiz từ vựng | Nhận biết đúng mục tiêu của câu hỏi. Câu không trả lời không sinh bằng chứng | Xem hết video hoặc bấm hoàn thành không chứng minh hiểu |
| Flashcards, Deep, V12 | Xem thẻ là tiếp cận. Tự đánh giá là tín hiệu riêng. Bài kiểm tra độc lập có thể xác nhận khả năng nhớ | Tự đánh giá “Dễ” không chứng minh nhớ từng nghĩa |
| Tra từ, đọc báo, nghe IPA, Shadowing | Có thể gợi ý học thêm ngay trong giao diện. Không thu thập lịch sử tra cứu riêng trong bản đầu | Không chấm phát âm, không gửi bản thu. Không suy ra kỹ năng nói từ điểm nghe |
| Practice, luyện câu sai, Test | Practice dùng để gợi ý ôn, không nâng thành thạo bằng lặp câu. Test chỉ cập nhật sau khi nộp hoàn tất | Không lộ gợi ý, mục tiêu cần kiểm tra, đáp án hay thay đổi hồ sơ trong Test đang diễn ra |
| Bài lớp, Guest | Tách khỏi hồ sơ tự học ở giai đoạn này | Không thay đổi quyền xem, nhiệm vụ, XP hoặc đưa dữ liệu lớp riêng vào gợi ý |

**Chính sách thử nghiệm, chưa phải chuẩn năng lực.** Chưa học → Đã tiếp cận → Đang học → Củng cố → Thành thạo → Ôn duy trì. Một câu sai chỉ gợi ý luyện nhẹ. Hai nguồn độc lập sai cùng mục tiêu thì ưu tiên ôn. Thử yêu cầu ba lần đúng không hỗ trợ, ít nhất hai ngày và hai ngữ cảnh cho một kỹ năng trước khi ghi thành thạo. Câu trùng ở hai lộ trình vẫn là một ngữ cảnh. Khi quên, rút ngắn kỳ ôn và quay lại củng cố, không xóa thành tích. Chạy thử các khoảng 1, 3, 7, 14 ngày, lưu phiên bản quy tắc. Hiệu chỉnh bằng kết quả trả lời độc lập lần sau. Chưa đủ mẫu thì không hiển thị phần trăm.

### 4.4. Đường ghi và chống đếm trùng

1. Admin dùng T12/T13 và phần biên tập bổ sung để gắn mục tiêu trên bản nháp. T14 xem trước, T15 kiểm tra mã còn hiệu lực, chế độ hợp lệ, nguồn âm thanh và liên kết. Chặn sửa mapping của bản Live. Với bài cũ chưa có mapping, cho học và ghi XP bình thường.
2. Trong [AttemptService.ApplyOnceAsync](../src/EStudy.Application/Learning/Attempts/AttemptService.cs), giữ kiểm tra quyền, thiết bị, replay và stamp. Không thêm request cho từng ký tự. Dùng kết quả đã chấm, TryCount, HintUsed và Revealed. `Complete` lần đầu mới chốt bằng chứng của lượt tự học. Nếu nhiều lần thử mà không đủ dữ kiện xác định lỗi ban đầu, ghi “đã hỗ trợ” thay vì đoán.
3. Giữ thứ tự lưu Attempt đã hoàn thành → nhiệm vụ và XP đủ điều kiện → bằng chứng và trạng thái → biên nhận → commit. V12 ghi sau khi có ReviewId trong cùng giao dịch. Dùng transaction hiện hữu của PlatformCommand, không mở kết nối ghi độc lập. Bất kỳ lỗi ghi bắt buộc nào đều rollback. Gợi ý và báo cáo có thể tính sau, không giữ khóa khi tìm bài.
4. Cùng Idempotency-Key và dữ liệu thì trả biên nhận cũ sau kiểm tra quyền. Đổi payload trả 409. Hai khóa khác nhau cùng Complete không ghi trùng. Khóa nghiệp vụ theo Learner và unique index theo nguồn vẫn bảo vệ khi chạy lại. Cập nhật các unit theo thứ tự ID cố định.
5. Tính lại trạng thái từ sổ bằng chứng theo thời điểm và ID ổn định trong bảng tạm, so sánh rồi đổi phiên bản. Không phát lại hành động, không cấp XP, không sửa ngày học. Khi chính sách gặp lỗi, tắt gợi ý, giữ lịch và sổ bằng chứng.

## 5. Thay đổi nghiệp vụ và SQL có rủi ro cao

### 5.1. D3 · Bài bị gỡ giữa kế hoạch

**Vướng mắc vật lý.** `UQ_Tasks_01` giữ duy nhất vị trí và `UQ_Tasks_02` giữ duy nhất bài trong ngày theo plan, kể cả sau hủy. `FK_Tasks_03/04` buộc bài thuộc nhóm của đường học đã ghim. `TR_Tasks_RequireCompletedAttempt` giữ ngày, bài, kết quả và dữ liệu đã dùng thưởng. Chỉ thêm một cột thay thế sẽ chưa đủ.

1. Thêm `ReplacesTaskId`, `Resolution` (Replaced, Exempt, PlanChanged), lý do và thời điểm. Dùng `CancelledAt` cho việc không còn phải làm. Thêm FK tự tham chiếu, một kế nhiệm trực tiếp cho mỗi việc. Kiểm tra cùng người, plan, ngày, vị trí, việc cũ đã bị thay và chưa hoàn thành. Không sửa LessonId của hàng cũ. Có thể thay nhiều lần, không tạo vòng.
2. Chuyển hai ràng buộc duy nhất thành unique index có điều kiện `CancelledAt IS NULL`. Giữ FK đến plan và nhóm. [Mock](../client/scripts/mock/calendar.mjs) tìm cả ngoài lộ trình. Đề xuất thêm `OriginalLessonId` và điền từ LessonId cũ. Chuyển FK_Tasks_04 sang (GroupId, OriginalLessonId) để ghim nguồn. Thêm FK LessonId thực học tới catalog.Lessons, giữ khóa ghép của FK_Attempts_Task. Việc gốc phải có hai ID bằng nhau. Việc thay kế thừa nguồn gốc, kiểm tra là bài tự học hợp lệ và không đổi nhóm gốc. Có thể chọn bài ngoài đường học mà không sửa PathItems.
3. M06 ẩn bài, M07 chặn phiên bản, M18 chặn tài sản đều phải kiểm tra lại khả năng học. Còn phiên bản Live hợp lệ thì giữ việc và tải lại đúng bản. Nếu đã mất quyền học, chọn cùng cấp, kỹ năng, chủ đề, gần số phút nhất, phá hòa bằng ID. Không trùng bài đã có trong ngày hoặc chọn tài liệu đang bị chặn. Thiếu ứng viên thì miễn ngay.
4. Đọc trước tập người bị ảnh hưởng. Trong một giao dịch lấy khóa theo thứ tự thống nhất với lượt học, từng người học theo ID tăng dần trước khóa tài nguyên liên quan. Không lấy khóa lesson rồi quay lại chờ learner. Kiểm tra lại tập người, quyền và phiên bản dưới khóa, có thay đổi thì rollback và thử lại toàn lệnh có giới hạn. Kiểm tra khóa phạm vi SQL để cả P07 đồng thời không chèn sót việc. Đo khóa và thời gian với bài đông người, không tách thành tiến trình chạy sau làm sai K45.
5. Cập nhật `TasksAsync/ProgressAsync/PendingTaskAsync/HasPendingAsync`, `PlanProgress`, `vDailyProgress`, kiểm tra trigger XP và P05/P08/P09. Giữ bản ghi cũ để truy vết, P08 trả lineage và Exempt, tổng trước phân trang loại cả việc miễn và hủy. Lượt đã ghim việc cũ không được tự gắn sang việc mới. Giữ kế hoạch Live, việc đã hoàn thành, thời điểm và XP hiện có.
6. Tính lại thưởng ngày hiện tại trong cùng giao dịch qua StudyAwards. Đã điểm danh và 1/2 xong, việc còn lại được miễn → +50 đúng một lần. Chưa điểm danh → chờ P06. Miễn hết → chỉ +15 khi điểm danh. Không thưởng bù ngày quá khứ. Khi phát hành lại bài cũ, không hồi sinh nhiệm vụ đã miễn.

### 5.2. D1, D2, D5 · Vào học, đổi lịch và sau bài cuối

- **Tách dữ liệu.** Giữ `app.Learners` làm định danh người học, thời gian, sở thích và thiết lập tối thiểu. Đề xuất cho phép bộ trường mục tiêu và phút rỗng ở trạng thái tự do, có CHECK theo trạng thái và ràng buộc Domain đồng nhất. Thêm `EntryKind` (Unknown, Beginner, Assessed hoặc SelfReported), `StudyMode` (Free, Guided, Maintenance). Vị trí bắt đầu của plan mới có thể là Beginner, chưa có StartLevel CEFR. Không dùng 0 như một cấp CEFR, không gán giả A1. Giữ `catalog.Paths` và cấp bài trong A1–C2.
- **Tương thích.** Chuyển mô hình đọc/ghi sang kiểu nullable trước khi bật ghi mới. A10 cho phép preferences rỗng trước khi lập kế hoạch. P05 cho phép plan rỗng. Khi có đối tượng Preferences hoặc Plan, các trường cấp độ tương ứng của V2 bắt buộc có giá trị A1–C2. Dùng API mới để đọc, sửa hồ sơ chưa có cấp hoặc lịch từ đầu. Không trả null vào trường bắt buộc của V2. Client mới dùng trọn luồng hồ sơ/lịch mới cho trạng thái đó, chặn client cũ không tương thích bằng cơ chế phiên bản đã thống nhất. Nếu chưa triển khai được, chỉ mở lại đường xem công khai trước. Giữ K22, email và quyền `class.join`.
- **Xếp lịch.** Dùng cùng truy vấn kiểm tra mục tiêu ở bước xem và lưu. Chế độ Beginner đưa A1 vào tập bài. Đích đã hết bài chuyển sang củng cố. Với mục tiêu A1 → B1 qua hai đường A1 → A2 và A2 → B1, có thể đề xuất hai chặng rồi xác nhận từng chặng. Lưu đích dài hạn tách khỏi GoalLevel của chặng hiện hành. Vẫn chỉ có một plan Active trỏ một PathId. Nếu chưa có chặng liền mạch, hiển thị đích khả dụng gần nhất và cho tự do, không hứa phủ tới B1.
- **Hôm nay.** Bản đầu chỉ gợi ý trong số phút còn trống. Lịch 30 phút đã có 25 phút bắt buộc thì đề xuất tối đa 5 phút. Không tự nhồi thêm. Giai đoạn sau có thể cho xem trước lịch mới 5 phút ôn, 15 phút học mới, 10 phút vận dụng. Chỉ áp dụng tỉ lệ khi lập hoặc xác nhận đổi lịch. Không cắt bài dài, giữ DayHint, bài quá ngân sách đứng riêng.
- **Bảo toàn.** Đổi kế hoạch chỉ hủy việc tương lai chưa học, giữ hôm nay, quá hạn, đã học trước và lượt ghim theo K08/K13. Luôn phân biệt việc bắt buộc với gợi ý. Học từ kho chỉ đối chiếu đúng việc hợp lệ hôm nay theo quy tắc cũ. Luyện thêm chủ động dùng Practice nếu tương thích, không cấp lại XP hoặc hoàn thành thay nhiệm vụ.
- **Sau bài cuối.** P09 kết thúc plan khi hết việc hợp lệ. Hiển thị mục tiêu còn yếu theo kỹ năng và mời làm bài Test có đề phù hợp. Chỉ kết luận trong phạm vi kỹ năng có bằng chứng. Chưa đủ bài thì báo chưa đủ dữ liệu và cho ôn. Chọn chặng tiếp theo, tự do hoặc duy trì mà không tự sửa mục tiêu. Trở lại sau nhiều ngày, cho ôn trước, không dồn mọi bài trễ vào hôm nay.

### 5.3. F1 · Dung hòa lịch thẻ với hồ sơ chung

| Cấp dữ liệu | Ví dụ từ “set” | Tác động khi ôn |
|---|---|---|
| WordId | Một mục từ trong từ điển, nhiều SenseId | V10/V14 hiển thị toàn bộ nghĩa của mục đó, không tự thêm họ từ |
| CardId | Bộ công việc và bộ cá nhân mỗi bộ một thẻ | V12 chỉ thay đổi Stage, DueAt và Review của thẻ được chọn. V13 tạm dừng độc lập |
| UnitId + Skill | Một nghĩa cụ thể, kỹ năng dùng trong câu | Được cập nhật từ câu có mapping rõ. Tự chấm cả mục từ chỉ là tín hiệu cấp từ, không nâng từng nghĩa |
| PathId + Level + WordId | Một từ có mặt ở nhiều chủ đề Oxford | V15 giữ cách đếm của phiên bản, không tự sửa lịch thẻ |

- Thêm FK WordId cho thẻ từ điển, định danh một thẻ đang dùng trên mỗi bộ và từ. Có thể mở rộng `DeckCards` bằng WordId, unique (DeckId, WordId) có điều kiện và unique CardId cho thẻ từ điển sau chuyển đổi. Ràng buộc WordId khớp chủ thẻ và liên kết. Bỏ giới hạn một thẻ theo Learner + Sense **sau** khi mô hình mới bảo đảm duy nhất. Giữ thẻ tự nhập riêng.
- Thay FirstSenseAsync bằng truy vấn mục từ và toàn bộ nghĩa Live. V09–V13 truy cập đúng thẻ trong bộ. Với thẻ đa nghĩa chưa rõ nghĩa được ôn, chỉ dùng kết quả cho hàng đợi thẻ, không ghi bằng chứng ngữ nghĩa. Bản sau có thể định danh mục tiêu ôn cụ thể.
- Với thẻ cũ liên kết nhiều bộ, giữ ID gốc ở liên kết đầu theo AddedAt, DeckId. Tạo thẻ riêng cho liên kết khác, sao chép Stage, DueAt, LastReviewedAt, trạng thái tạm dừng và lưu ánh xạ di trú. Không nhân bản Reviews, XP hoặc biên nhận. Giao diện tải lại ID và stamp sau chuyển đổi. Kiểm tra lại K16/K47–K49 với hai kết nối.
- Gỡ bộ cuối có xác nhận dưới khóa và kiểm tra lại các bộ còn lại. Ngừng lịch riêng, tôn trọng lịch sử bắt buộc để đối soát XP. Không tạo lại thẻ từ hàng đợi gợi ý. Không thay đổi kết quả Oxford hay dữ liệu của bộ khác.

### 5.4. D6–D10 · Lớp và tài khoản

- **D6** dùng [AdmissionService](../src/EStudy.Application/Classroom/AdmissionService.cs) và [V2EnrollmentEndpoints](../src/EStudy.Api/Endpoints/V2EnrollmentEndpoints.cs). Phân biệt stamp của Admission với Enrollment. T10 cho phép nộp lại, không cấp quyền ngay. Hiển thị lịch sử thao tác theo quyền lớp.
- **D8** sửa trigger `app.InitialAdminGroup` trước khi có luồng mời. Hiện trigger tự gán nhóm 1 cho mọi Admin mới. Chỉ bootstrap đầu tiên nhận quyền gốc trong giao dịch khởi tạo. Thiết kế `app.AdminInvitations` lưu mã băm dùng một lần, hạn, người mời, nhóm, người nhận và audit. Xác minh email, kiểm tra lại quyền khi chấp nhận. Không biến tài khoản khác thành Admin chỉ vì trùng email. Khóa chung giao dịch M11/M20–M22 và chấp nhận lời mời, bảo đảm còn ít nhất một Admin hoạt động có đồng thời quyền truy cập, quản lý tài khoản và nhóm.
- **D9 và D10** phân biệt người biên tập `selfstudy.edit` và người xuất bản `selfstudy.publish`. Vòng duyệt lớp theo `class.approve`. Ghim ảnh chụp các trường cần duyệt tại T06 hoặc lưu phiên bản hồ sơ, đối chiếu lúc M04, tránh duyệt bản đã thay đổi. Không bắt buộc có bài trước khi lớp được duyệt.
- **D7 là thay đổi chính sách riêng.** Đề xuất giữ tài khoản Admin độc lập. Với Learner/Teacher, phân biệt vai trò có quyền và không gian đang hoạt động. Cần thiết kế lại `AccountKind`, Identity roles, `TR_AspNetUserRoles_MatchProfile`, `TR_Profiles_OneRole`, `TR_Teachers_ProtectDecision`, `TR_Learners_ProtectProfile`, `vActiveLearners`, `vRolePermissions`, A04, PlatformCommand và Workspace. Kiểm tra truy vấn còn lọc AccountKind trực tiếp. Chuyển vai trò phải đổi phiên, thu hồi lease cũ, xóa cache theo người và vai trò, cập nhật các tab. Không cộng hai bộ quyền. Đình chỉ dạy dừng quyền dạy, khóa tài khoản chặn cả hai. Chỉ bật khi đã chốt cách xử lý người từng chuyển vai, tự ghi danh, bảng xếp hạng và lịch học cũ. Không tự cấp lại quyền hàng loạt.

## 6. Giao diện, API và trách nhiệm từng tầng

Các tên ở cột thứ ba là **operationId dự kiến** của hợp đồng bổ sung. Chỉ thêm khi V2 không diễn đạt được. Mỗi PR chốt schema, lỗi, quyền, ví dụ và kiểm thử tương thích trước khi sinh kiểu. Không dùng trường mở rộng ngầm trong JSON V2. Giữ bộ xác minh V2 độc lập và bổ sung trình sinh kiểu, kiểm tra schema, mã lỗi và phiên bản riêng cho phần mới.

| Luồng | Tái sử dụng V2 | API dự kiến | Giao diện |
|---|---|---|---|
| Từ đầu, tự do, theo lịch | A04, A10–A11, P05, P07, P12, C05 cho hồ sơ tương thích | `getLearningSetup`, `completeLearningSetup`, `previewStudyPlan`, `chooseStudyPlan`, `getLearningDay` cho trạng thái mới | Workspace, Goals, Today, Plan. Luôn có lối thoát khi không có bài |
| Tiếp tục lượt, sửa nhiệm vụ | L01–L08, P05–P10, M06/M07/M18 | Không cần API mới cho D3/D4 | Study, Device, Library, Plan. Hiển thị rõ nội dung bị thay và lý do |
| Kiến thức và học liệu | T12–T15, T19, M08/M09, V01/V05/V14 | `listKnowledgeUnits`, `saveKnowledgeUnit`, `getDraftKnowledge`, `replaceDraftKnowledge`, `checkKnowledgeCoverage` | Studio cho quyền biên tập tự học, Publishing cho đầu ra chặng. Lọc bài chưa gắn mục tiêu, báo quan hệ vòng |
| Hồ sơ và gợi ý | L03, V12 là nguồn ghi. V15 chỉ cho tiến độ Oxford | `getMyKnowledge`, `getMyKnowledgeDetail`, `listStudyRecommendations`, `dismissStudyRecommendation` | Trang Kiến thức của tôi, Today, Notebook, kết quả Study. Hiển thị kỹ năng, lý do, thời điểm ôn, nút luyện và bỏ qua |
| Thẻ và từ vựng | V07–V15, M27–M29 | Không đổi V10 để sửa K16/K47. Nếu cần chỉ định từng nghĩa, thiết kế lệnh riêng | SaveWord, StudyCard, VocabularyPath, màn hình bộ cá nhân. Phân biệt “đã hoàn thành Oxford” với “đến hạn ôn” |
| Đánh giá cuối chặng | L01–L03 với Test hợp lệ, P09 | `startAssessment`, `getAssessmentResult`, `getNextStudyOptions` | Tổng kết chặng, kế hoạch củng cố theo lỗ hổng. Hiển thị phần chưa thể đánh giá |
| Khôi phục ghi danh, nháp, duyệt lớp | T09/T10/T20, C05/C08, M03/M04, M08/M09 | `listRemovedLearners`, `listPathDrafts`, `getPathDraft`, `updatePathDraft`, `listEditorialTopics`, `getClassReviewDetail` | Management, Administration, Publishing. Có trạng thái tải, trống, từ chối quyền, xung đột và tải lại |
| Quản trị và đổi không gian | M10–M13, M20–M22, T02/M02 | `inviteAdmin`, `acceptAdminInvite`, `revokeAdminInvite`. Sau quyết định riêng mới thêm `listMyWorkspaces`, `switchWorkspace` | Administration, avatar và Workspace. Ẩn thao tác trái quyền ở UI, vẫn xác thực lại phía máy chủ |

- **Domain** giữ quy tắc đánh giá, điều kiện hoàn thành, chuyển mức, quyền và trạng thái nhiệm vụ. **Application** điều phối ca sử dụng, quyền, thứ tự khóa, ghi dữ liệu và rollback. **Infrastructure** sở hữu SQL Server, ánh xạ EF, truy vấn và Identity. **Api** ánh xạ HTTP, chỉ ghép Infrastructure trong Program hoặc Hosting. Mỗi type cấp cao nhất một tệp C#.
- **Frontend** giữ `client/index.html → src/main.jsx → app/`. Mở rộng `features/learner`, `self-study`, `onboarding`, `teachers`, `staff`. Thành phần tái sử dụng và client sinh kiểu trong `shared/`. Không ghi dữ liệu giả, tính điểm hoặc kết luận hoàn thành trên FE. Mọi API mới dùng đúng cookie, CSRF, phân trang, stamp, idempotency và phân quyền như luồng tương ứng.
- **Quyền riêng tư** chỉ chủ tài khoản xem hồ sơ cá nhân. Không cho Teacher thấy điểm yếu tự học. Admin mặc định xem độ phủ học liệu và số liệu tổng hợp, không đọc câu trả lời cá nhân. Không cache liên tài khoản. Thiết lập thời hạn lưu và cách xóa dữ liệu dẫn xuất trước mở rộng.

### Quy tắc chọn bài gợi ý

1. Loại bài thiếu quyền, bị ẩn hoặc chặn, thiếu tài sản bắt buộc, chưa đạt tiên quyết, khác kỹ năng cần luyện hay không hỗ trợ mode. Kiểm tra lại lúc mở. Không dùng tài liệu lớp làm bài tự học.
2. Ưu tiên điểm yếu lặp lại và việc đến hạn. Khi hòa, chọn ngữ cảnh chưa gặp, mức phù hợp và thời lượng gần ngân sách còn lại, sau đó theo ID ổn định. Nếu không còn ứng viên, mời xem giải thích hoặc ôn thẻ phù hợp. Không tạo câu hỏi giả.
3. Hợp nhất gợi ý trùng mục tiêu trong ngày, hiển thị lý do dễ hiểu. Nếu có thẻ đến hạn trong hai bộ, cho chọn thẻ và ghi rõ thẻ còn lại vẫn đến hạn. Không tự hạ cấp, tự lưu từ vào bộ, tạo nghĩa vụ hoặc cộng XP khi người học bỏ qua.
4. Mỗi chặng có báo cáo số mục tiêu bắt buộc có bài giảng, có bài kiểm tra, có ngữ cảnh thứ hai và có bài thay thế. Đề nghị thử trên một chủ đề, ba quy tắc và khoảng mười nghĩa từ trước khi nhập diện rộng. Đây là quy mô chuẩn bị thử nghiệm, không phải số lượng có sẵn.

## 7. Kế hoạch giao việc theo PR

Ước lượng cho một người có thể làm cả FE, BE và SQL, tính cả kiểm thử kỹ thuật. Khoảng này phục vụ sắp xếp, chưa tính chờ duyệt, biên soạn toàn bộ giáo trình, thu âm, hiệu chỉnh sư phạm hay đưa lên production. Mỗi dòng là một gói có thể tách tiếp thành PR nhỏ theo schema, dịch vụ, giao diện và kiểm thử.

| Gói | Phụ thuộc | Việc phải giao và điều kiện xong | Ngày công |
|---|---|---|---:|
| 01 · Chốt dữ liệu | — | Ghi quyết định về version, K16, phạm vi thay bài và quyền. Viết ca tái hiện D3/D4/F1 trên HTTP thật, lập báo cáo tiền kiểm SQL và đường nâng cấp | 2–3 |
| 02 · Lượt học D4 | 01 | Sửa Study, phân biệt thiết bị và lượt, kiểm thử từ lịch, kho, câu sai, hai tab, mất phản hồi và back | 1–2 |
| 03 · Nhiệm vụ D3 | 01 | Migration lịch, truy vấn và trigger, xử lý M06/M07/M18 cùng giao dịch, UI, K44/K45/K76 và tranh chấp với Complete/P06/P07 | 5–8 |
| 04 · Vào học D1/D2 | 01 | Hồ sơ và contract mới, chọn từ đầu hoặc tự do, đối chiếu P12/P07, mở lại link lớp, đổi sang lịch sau. Kiểm thử chưa có bài, đích hết bài, C2 | 5–8 |
| 05 · Flashcard F1 | 01 | Tách thẻ, chuyển lịch có sẵn, đọc đủ nghĩa, V10–V13 và K16/K47–K49 với hai tab và hai bộ | 4–6 |
| 06 · Lớp D6/D10 | 01 | Danh sách Removed và trang chi tiết vòng duyệt. Tách hai PR giao diện. Kiểm tra K02/K56/K82/K84 cùng quyền chéo lớp | 3–5 |
| 07 · Biên tập D9 | 01 | Tìm, mở, sửa nháp và xem trước, kiểm tra quyền và đối chiếu stamp, giữ lộ trình đã phát hành | 3–5 |
| 08 · Admin D8 | 01 | Sửa bootstrap và trigger, lời mời một lần, nhóm tối thiểu, bảo vệ Admin cuối và audit. Thử từ DB sạch, bỏ phụ thuộc Admin chèn sẵn cho ca này | 4–6 |
| 09 · Liên kết học liệu | 01, giao diện 07 | Danh mục, tiên quyết, mapping có phiên bản, quy tắc lỗi, kiểm tra khi xuất bản. Biên soạn mẫu Daily routines, đảm bảo có bài thay thế | 5–8 |
| 10 · Hồ sơ thử nghiệm | 02, 09 | Ghi bằng chứng, trạng thái, tính lại, trang cá nhân và liên kết luyện tiếp cho gõ câu → quiz ngữ pháp → dịch. Kiểm thử lỗi `go/goes` và `buus` | 5–8 |
| 11 · Liên kết các phần còn lại | 05, 10 | Thẻ, Oxford, từ điển, nghe, đọc, IPA và video theo bảng 4.3. Không ghi nhận sai từ lượt chỉ xem hoặc tự chấm | 4–7 |
| 12 · Lịch thích ứng | 03, 04, 10, 11 | Gợi ý có giải thích, kiểm tra khả dụng, giới hạn thời gian, bỏ qua, xem trước kế hoạch ngày mai, duy trì khi quay lại | 5–8 |
| 13 · Đánh giá D5 | 09, 10, 12 | Đề kiểm tra có phiên bản, điều kiện đủ mẫu, tổng kết, luyện bù, chọn chặng tiếp hoặc duy trì. Không tự nâng CEFR | 4–7 |
| 14 · Hai không gian D7 | 04, 06, 08 và quyết định sản phẩm | Tách quyền, chuyển phiên, kiểm tra toàn bộ truy vấn, lịch sử và phòng tự duyệt. Phát hành độc lập, không chặn tự học | 7–12 |

**Các mốc có thể dùng thử**

- Mốc A gồm 01–05, khoảng **17–27 ngày công**. Người mới có đường vào học, không kẹt bài giữa chừng, lịch và thẻ đúng.
- Mốc B thêm 07, 09, 10, khoảng **30–48 ngày công cộng dồn**. Có thể trình diễn trọn ví dụ một tuần bằng đồng hồ kiểm thử và bài thật đã biên tập. Nên xem kết quả ở đây trước khi mở rộng.
- Gói 06 và 08 có thể giao cho người khác ngay sau 01. Nếu làm tuần tự hết 01–13, dự kiến **50–81 ngày công**. Gói 14 cộng thêm **7–12 ngày** khi được duyệt. Ước lượng lại sau 01 và mốc B dựa trên độ lớn dữ liệu và thời gian biên tập thực tế.

## 8. Chuyển dữ liệu, phát hành và quay lui

[README](../README.md) hiện mô tả cài Platform trên database trống. Script 1.2 từ chối database đã có dữ liệu. Không chạy lại lệnh init trên bản đang dùng, không sửa migration của demo v1.

| Bước | Thực hiện trên bản sao trước | Điều kiện dừng |
|---|---|---|
| 1. Kiểm kê | Nhận diện DB nền so với DB có Http.sql, phiên bản và checksum. Đếm người, vai trò, quyền thực tế, thẻ dùng nhiều bộ, số nghĩa mỗi từ, nhiệm vụ không còn bài, lượt mở và nháp chưa phát hành. Ghi tổng XP theo người và loại | Sai schema, thiếu sao lưu có thể phục hồi hoặc không phân biệt được nguồn dữ liệu |
| 2. Mở rộng | Thêm bộ script nâng cấp Platform đánh số, lưu phiên bản và checksum. Đường cài mới và đường nâng cấp phải tạo cùng schema đích. Thêm bảng, cột nullable và chỉ mục trước. Dùng cờ riêng cho lịch, thẻ, hồ sơ, gợi ý và quyền | Mất FK, đổi ID hiện có, dựng mới và nâng cấp lệch schema, không chạy lại an toàn |
| 3. Chuyển có kiểm soát | Theo lô có mốc tiếp tục. Tách thẻ theo mục 5.3. Giữ trạng thái lịch cũ, lập danh sách việc mồ côi để sửa theo quy tắc D3. Không suy luận người dùng cũ là Beginner. Bỏ qua dữ liệu bị khóa khi thao tác vi phạm trigger, lập báo cáo xử lý riêng | Chênh XP, mất liên kết bộ thẻ, đổi thời hạn ôn ngoài dự kiến, thay chủ tài khoản hoặc cấp quyền ngoài ý muốn |
| 4. Khởi tạo kiến thức | Dùng SenseId/SoundId chắc chắn để đề xuất ánh xạ cho biên tập. Không suy ra lỗi hoặc mức thành thạo từ điểm tổng. Mặc định chỉ tính bằng chứng kể từ khi có mapping đã duyệt đúng phiên bản | Có kết quả gán nhầm phiên bản, bài lớp, dữ liệu Test chưa kết thúc, hoặc lần chạy thứ hai tạo thêm bằng chứng |
| 5. Chạy song song có giới hạn | Ban đầu chỉ tính thử và so sánh, chưa đổi lịch. Bật cho nhóm thử nghiệm, sau đó mở gợi ý. Chuyển đọc/ghi thẻ dưới cửa sổ bảo trì ngắn hoặc khóa ghi có kiểm soát. Không chạy hai bộ cấp điểm | Ghi trùng, không thể kết thúc lịch hợp lệ, sai quyền, tăng bất thường xung đột hoặc thời gian khóa |
| 6. Quay lui | Tắt gợi ý và quay về lịch chuẩn trước. Giữ cấu trúc mở rộng và mã đọc tương thích. Sau khi hai thẻ đã có lịch khác nhau, không gộp tự động. Sửa tiến bằng script có kiểm thử hoặc phục hồi bản sao đã diễn tập kèm đối soát ghi mới | Không hạ schema nếu có nguy cơ mất lịch ôn, lịch sử, dữ liệu mới hoặc thay đổi quyền |

Cần đo thực tế trên bản sao và kiểm tra lại các bảng có trigger trước khi chốt thời gian bảo trì. Riêng D3, đối soát XP của **ca chuyển dữ liệu** khác với thưởng hợp lệ phát sinh khi nghiệp vụ miễn việc chạy thật. Mọi khoản điểm phát sinh hợp lệ phải truy được về ngày, nguyên nhân và biên nhận.

## 9. Kế hoạch kiểm thử và điều kiện phát hành

| Tầng | Ca kiểm thử bắt buộc |
|---|---|
| Domain / Application | Cùng câu sai một phần, nhiều lỗi, đáp án tương đương, gợi ý, sửa sau xem đáp án, Practice, chỉ đọc, thiếu audio, không đủ bằng chứng, qua ranh giới ngày và hết giáo trình |
| SQL Server | Tạo sạch và nâng từ snapshot có dữ liệu, chạy lại, mất kết nối giữa chừng, so sánh trước/sau. Hai kết nối cùng hoàn thành và điểm danh, gỡ bài khi đang nộp, nhiều người cùng lịch, xóa hai thẻ cuối, duyệt lại vòng cũ, hạ quyền hai Admin |
| API và bảo mật | 123 thao tác V2, kiểm tra hợp đồng mới riêng. Khóa gửi lặp, đổi payload, stamp cũ, hết quyền, đổi máy, replay sau mất quyền. Không trả đáp án qua báo cáo, gợi ý hoặc cache Test. Từ chối truy cập hồ sơ người khác |
| Chromium + API thật | Từ đầu → lập lịch → gõ sai → sửa → luyện ngữ pháp → dịch → xem hồ sơ → ôn đúng ngày. Học tự do → vào lớp → lập lịch. Xác nhận D1–D10, F1 sau tải lại và chuyển tab. Chụp 1892×944, 1280×860, 390×860, kiểm tra bàn phím và trạng thái trống/lỗi |
| Đối soát sản phẩm | Bài đầu đủ điều kiện vẫn 15 + 20 + 10 + 50 = 95 XP, cấp 1. K10 là 85 khi không có thưởng hoàn hảo. Bài lớp và luyện câu sai không phát XP tự học. Đếm lại hồ sơ hoặc tắt gợi ý không thay đổi XP, hạn thẻ, lịch và CEFR |
| Thử nghiệm học liệu | So sánh tỷ lệ trả lời đúng độc lập sau một tuần, gợi ý bị bỏ qua, số mục tiêu không có bài phù hợp và số lịch bị kẹt. Đánh giá mẫu lỗi gán nhầm cùng người biên tập trước khi tăng phạm vi |

**Lệnh dành cho các PR sau khi sửa code**, ngoài các cổng CI trong [README](../README.md). Các lệnh dưới đây là checklist, xem mục 2 để biết chính xác phần đã chạy trong lần đối chiếu này.

```bash
python3 scripts/check-architecture.py
python3 -m unittest discover -s tests/architecture -v
dotnet build EStudy.slnx -c Release -p:OpenApiGenerateDocumentsOnBuild=true
dotnet run --project tests/EStudy.Core.Tests -c Release --no-build
npm --prefix client ci
npm --prefix client run contracts:check
npm --prefix client run architecture:check
npm --prefix client run format:check
npm --prefix client run typecheck
npm --prefix client test
npm --prefix client run build
npm --prefix client run test:production
npm --prefix client run test:browser
python3 -B tests/sql/check_schema.py
python3 -B tests/sql/check_schema.py --platform --http
```

Bổ sung kiểm thử mới vào [tests/sql](../tests/sql/), [EStudy.Platform.Tests](../tests/EStudy.Platform.Tests/), [platform-learning.mjs](../client/tests/platform-learning.mjs) và [browserLessons.mjs](../client/tests/browserLessons.mjs). Dùng dữ liệu kiểm thử riêng, đồng hồ kiểm soát được và hai kết nối thật cho tranh chấp. Không đổi kỳ vọng để hợp thức hóa sai lệch giữa mock, SQL và hợp đồng.

**Quyết định trước khi viết migration** gồm phạm vi tìm bài thay thế ngoài lộ trình, cách hỗ trợ client cũ khi hồ sơ chưa có cấp, và nguyên tắc quản trị lời mời. Chuyển hai vai trò cần quyết định riêng trước gói 14. Có thể bắt đầu ngay bằng ca tái hiện, kiểm kê và sửa màn hình xung đột lượt học.
