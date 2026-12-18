# EStudy HTTP 2.0.0

- [EStudy.Api.v2.json](EStudy.Api.v2.json) ấn định đường dẫn đầy đủ, method, security, header, schema, HTTP status, mã lỗi và ví dụ. File này ấn định quyền, chuyển trạng thái và tiêu chí nghiệm thu. `x-id` định danh thao tác, `x-decisions` trỏ tới bảng 1–94. S08, M23 và M24 không có endpoint.
- Giữ `/api/v1` và `contracts/EStudy.Api.json` cho client hiện hữu. Không suy ra hành vi v2 từ dữ liệu demo, DTO v1, SQL hay logic cũ. Không gửi `X-EStudy-Account`. Không tự sửa đặc tả hoặc mã băm để khớp với một phía.
- Trước khi sửa hợp đồng phải thống nhất thay đổi ở cả hai phía, ghi phiên bản mới, cập nhật JSON, quy tắc, ví dụ, kiểm thử và mã băm trong cùng thay đổi. Không đổi nghĩa mã đang dùng. Thay đổi phá vỡ tương thích cần major mới.
- Từ repo root chạy `npm ci --prefix client`, `npm --prefix client run contracts:check` và `npm --prefix client run typecheck`. `contracts:v2:generate` trong client sinh lại `schema-v2.d.ts`. Import type `V2Paths`, `V2Operations`, `V2Components` từ `client/src/shared/api/client.ts`. Hàm `api` hiện tại chỉ dành cho v1.
- Trong môi trường Python riêng chạy `python -m pip install openapi-spec-validator==0.9.0 'jsonschema[format]==4.26.0'` rồi `python contracts/verify_v2.py`. Kiểm tra tĩnh và ví dụ không thay thế ca nghiệm thu trên HTTP, SQL Server và trình duyệt.

## Luồng ghép đầu tiên

Dùng `content.application/json.examples.<tên>.value` của request hoặc response theo bước. Các ví dụ ngoài chuỗi này là tình huống độc lập. Giá trị trong mẫu chỉ dùng cho kiểm thử.

1. A01 → A02 `firstLesson` → xác minh liên kết A06 → A03 `firstLesson` nhận nextStep Onboarding. Lấy lại A01 mỗi khi đổi danh tính và A04 để định tuyến.
2. A04 `onboarding` → P12 `options` → P07 gửi `onboarding`, nhận `firstLesson` → A04 `firstLesson` → P05 `firstLesson`. Backend chọn bài đã phát hành. FE không gửi mã lộ trình.
3. P06 `checkIn` → `firstLesson` (+15) → L06 → L01 `firstLesson` → 201 `started` → L02 `firstLesson`.
4. L03 `answer` → `afterAnswer` → L03 `firstLesson` (Complete, stamp mới, khóa mới) → `firstLesson` (+20, +10, +50) → P10 `firstLesson` (95 XP, cấp 1). Phát lại cùng yêu cầu phải giữ nguyên số dư.

## HTTP

- Cùng origin, UTF-8, camelCase, enum phân biệt hoa thường, trả trực tiếp DTO. Từ chối trường lạ trong object đóng. Trường vắng giữ nguyên khi PATCH. Chỉ gửi null khi schema cho phép. `Empty` gửi `{}`. 204 và 302 không có body. `multipart/form-data` gửi File thật, để trình duyệt tạo boundary. Đọc tệp theo đúng MIME và Range đã khai báo.
- ID là chuỗi, giữ nguyên kể cả số 0 đầu của publicCode. Id không vượt Int64 dương. Instant UTC kết thúc bằng Z. Date theo UTC+07 cố định của máy chủ. Khoảng ngày gồm from và loại to. Vị trí media tính bằng mili giây.
- Danh sách mặc định 20, tối đa 100 nếu có limit. Kết hợp điều kiện bằng AND. Trim q, rỗng bỏ lọc hoặc trả 422 khi bắt buộc. Thứ tự ổn định với khóa phụ ID. Cursor gắn với người gọi, bộ lọc và thứ tự, đổi điều kiện thì lấy lại trang đầu. Hết trang trả nextCursor null và danh sách rỗng trả [].
- Cookie phiên HttpOnly, Secure trên HTTPS, SameSite=Lax. A01 phát mã chống CSRF kể cả cho khách. Mọi lệnh ghi yêu cầu X-CSRF-TOKEN. Không ghi token, mật khẩu, mã vào lớp hay cookie vào log, localStorage hoặc URL đích. A06, A08 dùng token một lần có hạn. A07, A14 không để lộ email tồn tại.
- A12, A13 dùng điều hướng trình duyệt. Giao dịch Google có hạn, gắn trình duyệt, tiêu thụ một lần. Xác thực state, nonce và PKCE. Chỉ chuyển về Location nội bộ đã khai báo. Danh tính liên kết → A04. Mới → A16. Email trùng → A03 chứng minh lại đúng tài khoản cũ → A15 → A04. Hủy hoặc hết hạn thì đăng nhập lại.
- Mọi ghi ngoài `/auth/` và hai upload T16, M27 cần Idempotency-Key. Mỗi ý định dùng một UUID. S07 dùng chính khóa này làm clientId của tin nhắn. Kiểm tra lại quyền và phạm vi trước khi phát biên nhận. Cùng người, khóa, method, đường dẫn, query, nội dung và phiên bản thì trả đúng status và kết quả cũ kể cả khi stamp đã đổi. Tái sử dụng khóa với dữ liệu khác trả 409 request.key_conflict. Lưu hiệu ứng và biên nhận trong cùng giao dịch.
- Sau kiểm tra lặp, so expectedStamp với phiên bản tài nguyên. Sai trả 409 resource.changed. DELETE gửi If-Match là stamp trong dấu nháy kép, sai trả 412. Không ghi đè tự động. Giữ nội dung Teacher đang soạn trong phiên để xử lý xung đột. Không giữ bài làm chưa nộp của Learner.
- Phân nhánh lỗi bằng status và code trong application/problem+json. 400 sai cú pháp, 422 vi phạm quy tắc, 401 mất phiên, 403 thiếu quyền, 404 nếu cần giấu tài nguyên riêng. 409 day.changed tải lại P05 và yêu cầu bấm lại. 429 tôn trọng Retry-After. Lỗi mạng khi ghi phải đối chiếu lại trạng thái hoặc thử lại với đúng khóa. Không tự thử lại thao tác dưới danh tính khác.

- Với L01, T02, V10, S03, trả 201 khi tạo mới và 200 khi tiếp tục hoặc trả tài nguyên có sẵn. Giữ nguyên 201 nếu phát lại cùng khóa đã tạo. Khi một thao tác mới đụng bản ghi đã đóng, trả 409 resource.invalid_state nếu không thể thực hiện.
- Chỉ thị `x-study-device=true` yêu cầu quyền học hiện hành trên thiết bị. Với token chuyển máy, 409 learning.device_in_use chứa transferToken, 409 learning.transfer_expired yêu cầu gọi lại L06. Nếu người dùng không đồng ý chuyển, không gọi L07.

## Quyền theo x-access

Mặc định từ chối. Đọc quyền hiện hành trước mỗi thao tác, kể cả khi phát tệp, nối lại SSE hoặc phát lại biên nhận. Phân quyền trên giao diện chỉ để hiển thị. Khi mất quyền dừng media và stream, xóa dữ liệu riêng, làm mới A04 trên các tab. Tài khoản bị khóa chỉ nhận `403 account.suspended` với thông báo chung.

| x-access | Điều kiện |
|---|---|
| public, optional, google | Công khai, công khai kèm trạng thái cá nhân nếu có phiên, hoặc giao dịch đăng ký Google hợp lệ. |
| signed, verified, learner | Phiên hợp lệ, Learner đã xác thực email, hoặc Learner đã xác thực và hoàn tất thiết lập. T02 cần teacher.apply, C05 cần class.join, học cần study.learn. |
| attempt, enrolled | Learner sở hữu lượt và còn quyền với phiên bản, hoặc Learner có ghi danh Active đúng lớp. Lượt lớp còn cần Active đúng lần ghi danh. |
| participant, author, moderator | Học viên Active, Teacher chủ lớp hoặc Admin có quyền liên quan. Viết cần comment.write. Sửa/xóa chỉ tác giả còn quyền. Ẩn cần comment.moderate.own đúng lớp hoặc comment.moderate.all. |
| teacher, owner | Teacher đang hoạt động, thao tác riêng chỉ trên lớp mình. Tạo cần class.create, gửi duyệt cần class.submit.own, quản lý cần class.manage.own. |
| editor, reviewer, publisher | Lớp dùng lesson.edit.own, lesson.publish.own theo chủ lớp hoặc lesson.edit.all, lesson.publish.all theo quyền. Tự học dùng selfstudy.edit, selfstudy.publish. Xem bản soạn cần quyền tương ứng hoặc lesson.read.all. Không trả đáp án bản soạn cho người học. |
| uploader, credential | Giới hạn theo mục đích và quyền biên soạn. Learner xin dạy chỉ tải ảnh Credential của mình. T17, T22 kiểm tra đúng chủ, đúng tài nguyên hoặc người duyệt được cấp quyền. |
| social | Learner hoặc Teacher có social.use. Chỉ Accepted mới mở hội thoại, gửi và nhận tin. |
| admin:&lt;claim&gt; | Admin có admin.access và quyền ghi sau dấu hai chấm. Chỉ cộng các quyền nhóm đang có. M15 xét teacher.manage, class.approve, analytics.read riêng cho từng phần, thiếu quyền trả null. |

Quyền xác định bởi Backend. Các quyền bổ sung cho v2 gồm social.use cho Teacher và các claim accounts.manage, roles.manage, analytics.read theo nhóm Admin. Nội dung chưa cấp quyền không được xuất hiện trong kết quả, lỗi, cache hoặc sự kiện.

## Bất biến

### Lịch và XP

- Chỉ chọn mức hiện tại, mức đích và số phút mỗi ngày từ danh sách hệ thống cung cấp. Không yêu cầu người học tự tính ngày kết thúc, chọn giáo trình hay lập thời khóa biểu.
- P12 trả mức đầu vào, mức đích và các mốc ban đầu 30, 60, 120 phút. Admin có thể đổi mốc qua M26. Không ép đổi kế hoạch đã lập. Mức đầu vào được xem là đã đạt, A2 → B1 bắt đầu từ B1. Máy chủ chọn bản lộ trình đã phát hành, cộng thời lượng các bài còn cần và xếp theo thứ tự. Nếu bài tiếp theo làm vượt định mức thì chuyển cả bài sang ngày mới. Bài dài hơn định mức được xếp riêng. Số ngày lấy theo lịch thực tế.
- Nếu không có lộ trình phù hợp, trả `422 planning.no_matching_path`, giữ dữ liệu đã nhập và kế hoạch đang có. Không ghi dở hồ sơ hoặc báo đã hoàn tất thiết lập. Khi đổi mục tiêu, giữ lịch hôm nay, kết quả và các bài đã học trước. Chỉ xếp lại phần còn cần từ ngày mai.

Mỗi ngày của một người chỉ thuộc một lịch tự học. Nhiều lộ trình nội dung có thể dùng chung một bài. Việc xem lộ trình thứ hai không tạo thêm lịch. Học với Teacher không sử dụng số phút dự kiến, không tạo nhiệm vụ và không thay đổi lịch. Lịch thay thế có `state=Scheduled`, hiệu lực từ ngày mai. Tối đa một bản Active và một bản Scheduled cho mỗi người. Đổi tiếp trong hôm nay chỉ thay bản Scheduled. Dùng giao dịch để chống hai lịch cùng có hiệu lực.

**Hết lộ trình.** Khi mọi nhiệm vụ còn hiệu lực đều xong, hiển thị hoàn tất. P09 xác nhận kết thúc, không cho đánh dấu hộ các nhiệm vụ còn thiếu, không đổi CEFR, không xóa lịch đã hoàn thành trước. Trả `nextStep=Learn` cho Learner đã thiết lập. Người học tự quyết định có lập kế hoạch mới hay tiếp tục học tự do. Khi đổi kế hoạch, giữ bài quá hạn tại lịch gốc, không xếp trùng. P05 vẫn phải lấy các nhiệm vụ đã làm trước thuộc hôm nay, không chỉ dựa trên kế hoạch Active.

**Quy tắc chính.** Điểm danh là điều kiện của thưởng lịch. Thưởng bài, thưởng hoàn hảo và ôn thẻ được xét riêng. Ngày tính theo UTC+07:00 của máy chủ, kể cả khi thiết bị ở nước ngoài.

| Khoản | XP | Điều kiện | Giới hạn |
|---|---:|---|---|
| `CheckIn` | +15 | Bấm điểm danh, kể cả sau khi đã kết thúc lộ trình. Chỉ thao tác này tăng chuỗi. | Một lần mỗi người mỗi ngày. |
| `Lesson` | +20 | Hoàn thành hợp lệ bài tự học lần đầu, kể cả ngoài lịch, học bù hay học vượt. | Một lần cho mỗi `userId + lessonId`. Đổi phiên bản, lộ trình hoặc chế độ không tạo thưởng mới. |
| `DailyPlan` | +50 | Đã điểm danh **và** lịch của ngày đó còn ít nhất một nhiệm vụ phải học sau khi trừ việc miễn, hủy hoặc đã bị thay. Tất cả nhiệm vụ còn lại đều hoàn thành. | Một lần mỗi người mỗi ngày. Không ứng trước, không truy lĩnh ngày đã nghỉ. |
| `Perfect` | +10 | Bài tự học có câu chấm điểm, làm đúng toàn bộ ngay lần đầu. | Một lần cho mỗi người và bài đủ điều kiện. |
| `DueReview` | +2 | Ôn một thẻ cá nhân đến hạn, ghi nhận đánh giá và xếp lịch mới thành công. | Một lần cho mỗi kỳ đến hạn của từng thẻ. |
| Bài mẫu và nội dung lớp | 0 | Kể cả hoàn thành hoặc trả lời đúng hết. | Không ghi XP, không tăng chuỗi hoặc làm thay nhiệm vụ tự học. |

**Thưởng phụ.** Với `Perfect`, xét lượt học chính hoàn thành đầu tiên có ít nhất một câu được chấm, toàn bộ câu cần chấm đều đúng ở lần nộp đầu và không dùng Reveal. Lượt đầu đã nhận `Lesson` mà thiếu điều kiện thì học lại không mở lại quyền nhận `Perfect`. Bài chỉ đọc, xem thẻ đơn thuần, tự xác nhận mà không có câu chấm và luyện lại câu sai không nhận thưởng hoàn hảo. Với `DueReview`, máy chủ xét `dueAt` trước khi đổi lịch. Thẻ chưa có hạn, chưa tới hạn hoặc đang tạm dừng không có thưởng. Tính cả thẻ quá hạn chưa ôn và cả bốn mức tự đánh giá. Mỗi kỳ dùng khóa `cardId + dueAt` cũ.

Kế hoạch là lịch gợi ý. Không giới hạn số bài hoặc số ngày có thể học trong một buổi. Không bắt học xong ngày trước, không tự hủy việc quá hạn. Có thể hoàn thành toàn bộ kế hoạch sớm. Học bù không cấp 50 XP hoàn tất lịch cho ngày đã qua.

Khi tự mở một bài, không cần chọn nhiệm vụ. Hoàn thành bài trùng lịch hôm nay thì tính cho lịch hôm nay. Nếu mở đích danh một bài học bù hoặc học vượt, chỉ tính đúng nhiệm vụ đã chọn. Một lượt chính không được đánh dấu xong hai ngày. Khớp theo `lessonId` khi `countsForStudy=true`, kể cả khi chọn chế độ hợp lệ khác cách được gợi ý.

**L03 chạy trong một giao dịch.**

1. Kiểm tra người học, thiết bị, phiên bản, quyền truy cập và yêu cầu gửi lặp. Chỉ lượt chính đủ điều kiện được chuyển thành `Completed` để tính tiến độ tự học.
2. Nếu có `studyTaskId` từ L01, kiểm tra đúng chủ, đúng bài và nhiệm vụ còn hợp lệ. Nếu bỏ trống, tìm nhiệm vụ chưa xong của bài này trong **ngày hoàn thành UTC+07:00**. Ưu tiên `sortNo` rồi `studyTaskId`. Không tự ghép ngày khác. Nếu không khớp, vẫn xử lý thưởng bài.
3. Xét `Lesson` và `Perfect` theo người và bài trên lượt chính đủ điều kiện. Lượt không còn thưởng bài vẫn có thể hoàn thành nhiệm vụ. Lượt đã dùng cho nhiệm vụ hay XP không được chuyển khỏi Completed.
4. Nếu vừa khớp nhiệm vụ hôm nay, chỉ ghi `DailyPlan` khi đã có điểm danh cùng ngày, số nhiệm vụ cần làm lớn hơn 0 và đã hoàn tất toàn bộ. Nếu chưa có điểm danh, P06 sẽ xét lại. Dùng khóa theo người và ngày cho cả P06, L03 và việc miễn nhiệm vụ. Trả `completedTaskId`, `grants` và `xpAwarded` thực tế.
5. Bài lớp, luyện lại câu sai ở `Practice` và lượt chỉ đọc thay bài dịch không tham gia phép ghép hoặc xét XP. Học lại trọn vẹn trong lượt `Study` khác vẫn có thể hoàn thành nhiệm vụ.

Mỗi khoản thưởng có khóa chống trùng nghiệp vụ độc lập với Idempotency-Key. P06, L03 và miễn nhiệm vụ cùng khóa người và ngày. Kiểm tra ngày máy chủ trong giao dịch. Trả xpAwarded bằng tổng grants mới của lệnh. UI loại hiệu ứng lặp theo ID. M14 ghi một khoản âm đối ứng đúng một khoản gốc, giữ lịch sử. Cấp tài khoản bằng `1 + floor(totalXp / 200)`. Không thưởng lại do đảo điểm. Xếp hạng theo tổng kỳ sau điều chỉnh, người bằng điểm đồng hạng.

### Phiên học

Kiểm tra theo tài khoản cho toàn bộ hoạt động học chính thức. Không lấy quy tắc “mỗi bài có một lượt đang mở” thay cho quy tắc thiết bị. Người dùng vẫn có thể xem nội dung công khai trên máy khác.

Cùng máy có thể học hai bài khác nhau ở hai tab. Máy thứ hai chỉ được học sau khi người dùng xác nhận chuyển hoặc sau 120 giây máy cũ mất liên lạc. Chuyển ngay không phải chờ. Không chuyển phần gõ dở.

Hai tab cùng trình duyệt dùng chung phiên thiết bị do máy chủ nhận diện. Trước khi học, gọi L06 để nhận hoặc gia hạn quyền. Gia hạn mỗi 30 giây khi đang học. Hết hạn tính từ lần máy chủ nhận tín hiệu gần nhất. Không theo dõi thời lượng hoàn thành bài. Kiểm tra phiên hiện hành khi mở bài, đọc, ghi, ôn thẻ và phát tệp. Khi không còn tab nào học thì có thể gọi L08 để giải phóng sớm. Hai trình duyệt tách biệt trên cùng máy có thể không chia sẻ phiên. Nhận diện theo hồ sơ trình duyệt thay vì theo phần cứng.

1. Nếu có máy khác đang học, L06 trả `409 learning.device_in_use` kèm `transferToken:string` ở cấp ngoài cùng của phản hồi lỗi, dùng một lần và ràng buộc với phiên đang chiếm quyền. Hiện “Chuyển sang máy này?”. Hủy thì không tác động máy cũ.
2. Xác nhận gọi L07. Thu hồi quyền cũ và cấp quyền mới trong một giao dịch. Nếu phiên đích đã đổi, trả `409 learning.transfer_expired` và đọc lại trạng thái qua L06. Không tự chuyển ngược lại trên máy cũ.
3. Phát `AccessChanged` qua S11 đến máy cũ. Máy chủ chặn mọi thao tác học tiếp từ phiên đã mất quyền dù máy cũ chưa nhận sự kiện. Máy mới dùng L01–L02 tiếp tục từ phần đã nộp. Phiên đăng nhập và quyền học là hai trạng thái riêng.

### Bài học

Với gõ câu, bỏ qua khác biệt chữ hoa, chữ thường và dấu chấm. Giữ dấu nháy trong từ rút gọn. Không tự bỏ các dấu câu khác. Khi nộp câu gõ sai, cho xem ngay đáp án mẫu của câu đó. Với bài dịch, máy chủ chỉ chấp nhận đáp án mẫu hoặc phương án khác đã soạn đúng chiều. Không suy diễn đúng theo nghĩa, không dùng AI, không cho người học tự đánh dấu đúng.

Backend trả các chế độ thực sự dùng được theo bài, không chỉ dựa vào tên module. Frontend gửi mã đã chọn hoặc `Standard` để máy chủ chọn mặc định. Phản hồi trả lại mã thực tế của lượt.

| Nội dung | Chế độ có thể trả | Điều kiện chính |
|---|---|---|
| Gõ câu · Typing | Typing, Dictation, Shadowing | Gõ từ, mảnh câu hoặc câu. Nghe chép và nhại cần audio từng câu. |
| Từ vựng · Vocab | Flashcards, Deep, Quiz | Có thẻ cho hai chế độ đầu. Quiz cần câu hỏi hợp lệ. |
| Ngữ pháp · Grammar | Standard, Quiz | Có thể duyệt theo trình độ hoặc nhóm cốt lõi. |
| Phát âm · Pronounce | ListenSpeak, Shadowing | Có âm mẫu UK hoặc US. Thu và phát lại tiếng người học ở trình duyệt. Không cần micro để nghe mẫu, không có điểm phát âm. |
| Câu · Sentence | ViEn, EnVi | ViEn nhận tiếng Anh, EnVi nhận tiếng Việt. |
| Đoạn văn, báo · Passage, News | Read, EnVi, ViEn | Read xem bản dịch từng câu hoặc song song trong báo. Nếu bài yêu cầu dịch, chỉ đọc không thay bài dịch, không nhận XP hay hoàn tất nhiệm vụ đó. |
| Video tự học · Video | Standard, Quiz | `Manual`, cho tự xác nhận và bỏ qua trắc nghiệm. Lượt học chính hợp lệ vẫn có XP và có thể khớp lịch. |
| Lớp · Class | Standard | Hoàn thành bằng xác nhận Manual. |

| Quy tắc | Áp dụng | Điều kiện mở nút Hoàn thành |
|---|---|---|
| `AllRequired` | Gõ, nghe chép, dịch và trắc nghiệm bắt buộc | Đã nộp mọi câu bắt buộc, kể cả câu trả lời sai. Không kiểm tra điểm tối thiểu. |
| `CardsOrQuiz` | Bài từ vựng | Đã xem đủ các thẻ khác nhau hoặc đã nộp đủ câu trắc nghiệm của bài. Nhánh không có nội dung không tự đạt. |
| `Manual` | Lý thuyết thuần túy, bài chỉ đọc, nghe âm mẫu, video tự học, lớp | Người học bấm xác nhận, không cần theo dõi số phút. Với lớp, nút nằm ở phần cuối và có thể chuyển thẳng tới đó. |

`canComplete` chỉ báo có thể thực hiện ngay. Hoàn thành luôn qua L03 với `Complete`. `countsForStudy` quyết định lượt đó có thể tính cho lịch và thưởng tự học. Với bài có yêu cầu dịch, chế độ chỉ đọc là luyện tập. Khi có câu chấm, máy chủ chấm theo phiên bản đã ghim. Test chỉ trả đáp án khi đã nộp bài kiểm tra. Gõ sai trong chế độ học trả ngay lời giải của câu đã nộp.

- **Chỉ lưu phần đã nộp.** Nút **Nộp câu** gửi `Answer`, nút **Hoàn thành** gửi `Complete`. L03 chỉ nhận nội dung người dùng đã gửi rõ ràng. Ký tự đang gõ chỉ có trong bộ nhớ giao diện. Không lưu nháp vào máy chủ, cơ sở dữ liệu trình duyệt hay hàng đợi gửi nền. Khi hết phiên chỉ khôi phục dữ liệu đã được máy chủ xác nhận. Quy tắc này áp dụng cho bài làm, tách khỏi bản soạn của Teacher.
- **Ví dụ.** Đã nộp 3 câu, đang gõ câu 4 khi hết phiên. L02 trả ba kết quả và đưa người học về câu 4 trống. Mất phản hồi khi nộp thì kiểm tra trạng thái máy chủ trước khi gửi lại.
- **Báo song ngữ.** Với `News + Read`, L02 trả các khối câu được ghép cặp `textEn` và `textVi` theo `blockId, sortNo`. Hai kiểu hiển thị dùng cùng dữ liệu. Đổi cách xem không tạo lượt khác. Trong lượt dịch, không gửi bản đích khi đó là đáp án chưa được phép xem. Vào chế độ chỉ đọc không tự hoàn thành nhiệm vụ dịch.
- **Phát âm.** Có thể cấp quyền micro để thu và nghe lại cục bộ. Không gọi T16, không gửi dữ liệu hay URL bản thu qua L03. Nếu từ chối quyền, vẫn nghe âm mẫu. Không lấy bản thu làm điều kiện nhận XP. Chỉ được phát âm mẫu sử dụng tệp Audio Ready.
- Luyện lại câu sai tạo lượt Practice tham chiếu lượt gốc, giữ chế độ và chiều dịch, không cấp lại XP hoặc hoàn thành nhiệm vụ thay lượt chính.
- Frontend không gửi điểm, cờ đúng sai, số XP, ngày nhận thưởng, vai trò người gọi hay xác nhận đủ điều kiện. Backend trả các hành động còn được phép và kết quả đã lưu.

Lộ trình đã công bố giữ nguyên danh sách nhóm và thứ tự bài. Sửa cấu trúc tạo phiên bản mới cùng `pathKey`. Kế hoạch chọn `pathId`. Lượt học mới ghim `versionId` tại thời điểm mở từng bài. Một bài tự học có thể nằm ở nhiều lộ trình.

Bản nháp được sửa. Bản Live cấp lượt mới. Bản Retired chỉ phục vụ lượt đã ghim nếu còn quyền. Blocked chặn cả lượt đang mở và tệp liên quan. Nếu có bản thay thế thì mở lượt mới, giữ lịch sử cũ. Tạm mất quyền không tự xóa lượt đang học. Chủ đề không được tạo vòng cha con. Tệp tra từ và IPA phải là Audio ở trạng thái Ready. Nếu thiếu âm mẫu tùy chọn, kết quả tra từ vẫn có nghĩa, nút nghe không khả dụng.

**Thay nhiệm vụ bị gỡ.** Câu 32 chọn đổi bài. Trong cùng giao dịch, thay nhiệm vụ chưa xong bằng nhiệm vụ mới cùng ngày và vị trí, có mã mới và `replacesTaskId` trỏ đến mã cũ. Ưu tiên cùng cấp độ, kỹ năng, chủ đề và số phút gần nhất. Không chọn bài đang bị chặn hoặc bài khác đã có cùng ngày. Giữ nguyên cấu trúc lộ trình Live. Không sửa lượt, XP và nhiệm vụ đã hoàn thành. Từ chối việc gắn lượt cũ vào bài thay thế.

Nếu không có bài thay phù hợp, miễn ngay nhiệm vụ chưa xong bằng `timing=Exempt`. Loại khỏi mẫu số tiến độ và điều kiện thưởng ngày, không tạo lượt học hay XP bài giả. Nếu việc miễn làm cho lịch hôm nay đủ điều kiện nhận +50 và đã điểm danh thì Backend tự xét thưởng trong giao dịch thay đổi lịch. Nếu chưa điểm danh, xét tại P06. Nếu tất cả đều được miễn, hôm đó chỉ được +15 khi điểm danh. Việc miễn không phát sinh thưởng cho ngày quá khứ và không gỡ thưởng đã cấp hợp lệ. Không có bước chờ Admin xếp lại.

Văn bản Document dùng CommonMark, xuống dòng LF, không nhận HTML thô, ảnh nhúng, script hoặc iframe. Render có lọc, liên kết chỉ http/https. Video dùng assetId do T16 trả về. Kiểm tra loại và trạng thái khi lưu, xuất bản và đọc.

### Lớp

Học viên đã ghi danh hợp lệ có thể mở bài cuối trước, đi tới bất kỳ phần nào, tua video, bỏ qua tài liệu hoặc bài trắc nghiệm, bình luận và quay lại. Không kiểm tra bài liền trước. Thứ tự chỉ để sắp xếp. Mỗi bài có nhiều phần. Tài liệu chữ, video và trắc nghiệm có thể xen kẽ.

- `Navigate` chỉ lưu vị trí. Mở phần cuối không tự hoàn thành. Ở phần cuối, nút **Hoàn thành** gửi `Complete`. Máy chủ chấp nhận cả khi chưa có kết quả từng phần. Không tạo kết quả giả, không tính giây xem hoặc yêu cầu điểm đạt.
- Câu hỏi có phản hồi đúng sai, có thể luyện lại. Không chấm điểm tổng kết lớp, không cộng XP bài, XP hoàn hảo, XP chương hay XP ngày, không điểm danh và không làm thay nhiệm vụ tự học.
- Ví dụ lớp có 4 bài khả dụng. Học viên mở bài 4, bỏ qua mọi phần rồi xác nhận. Kết quả là 1/4 bài, 25%, 0 XP. Quay lại và hoàn thành bài 4 lần nữa vẫn là 1/4. Khi chưa có bài, hiển thị 0%.
- Tiến độ lớp tính theo mã bài khác nhau đã xác nhận trong số các bài khả dụng. Hiển thị bài và phần gần nhất riêng với số bài đã xong. Nút **Tiếp tục** đưa về vị trí gần nhất, không ép học theo thứ tự.

Admin duyệt việc khởi tạo lớp một lần. Mỗi lần gửi lại tạo vòng mới, giữ quyết định cũ và chỉ có một vòng hiện hành. Duyệt thành công đưa lớp về trạng thái đóng đăng ký. Teacher có thể tự phát hành bài trong lớp đã duyệt.

| Tình huống | Ghi danh mới | Người đã ghi danh |
|---|---|---|
| Nháp, chờ duyệt, trả về sửa | Không | Chưa phát hành lớp |
| Đã duyệt và mở đăng ký | Theo chính sách gia nhập | Xem mọi bài khả dụng, bình luận, mở media |
| Đã duyệt và đóng đăng ký | Không | Tiếp tục học và trao đổi |
| Lớp bị ẩn, lưu trữ hoặc Teacher bị đình chỉ | Không | Chặn cả liên kết cũ, không xóa tiến độ |
| Đã rời lớp hoặc bị loại | Theo chính sách gia nhập lại | Không tiếp tục học bằng tab cũ |

Chính sách vào lớp do Teacher chọn theo từng lớp. Điều kiện mở đăng ký của lớp và việc chấp nhận từng người là hai quyết định riêng. Vòng duyệt khởi tạo của Admin không thay thế vòng duyệt người học của Teacher.

| `joinMode` | Hành động của học viên | Phản hồi C05 và quyền |
|---|---|---|
| `Direct` | Bấm ghi danh | 201 Active. Học ngay. |
| `Code` | Nhập mã do Teacher cung cấp | Mã đúng trả 201 Active. Mã sai trả 422, không tạo quyền. Không để lộ mã trong danh mục công khai. |
| `Approval` | Gửi yêu cầu | 202 Pending. Teacher xem danh sách qua T20 và xử lý bằng T10. Chỉ Active mới được học, xem media hoặc bình luận. |

T09 chỉ trả tên, ảnh, tiến độ bài và thời điểm học gần nhất trong chính lớp Teacher quản lý, cùng mã kỹ thuật cần cho thao tác. Nếu chưa học, thời điểm là null. Không trả câu trả lời trắc nghiệm hay lịch sử học ngoài lớp.

**Rời lớp và cập nhật bài là hai trường hợp khác nhau.**

| Sự kiện | Hành vi giao diện | Ràng buộc máy chủ |
|---|---|---|
| Học viên bấm rời lớp | Hiện “Rời lớp sẽ xóa tiến độ học của bạn trong lớp này. Nếu tham gia lại, bạn sẽ học từ đầu.” Hai nút **Ở lại** và **Rời lớp và xóa tiến độ**. | Hủy thì không gửi lệnh. C07 cần xác nhận rõ, đúng phiên ghi danh và đúng stamp. |
| Xác nhận rời | Dừng phát, xóa các màn hình và dữ liệu riêng của lớp khỏi bộ nhớ đệm. | Kết thúc lần ghi danh, xóa tiến độ và vị trí tiếp tục trong lớp, thu hồi các lượt học cũ. Không cho phép lấy lại bằng URL, biên nhận hoặc tab cũ. Lịch sử duyệt, bình luận, XP và việc tự học nằm ngoài thao tác xóa tiến độ. |
| Tham gia lại sau khi tự rời | Áp dụng Direct, Code hoặc Approval hiện hành. Khi Active bắt đầu từ 0%. | Lần ghi danh mới có `enrollmentId` mới. C08, L05 và T09 chỉ dùng tiến độ của lần đó. Yêu cầu cũ không được làm thay đổi lần mới. |
| Teacher phát hành phiên bản mới của bài đã hoàn thành | Hiện **Có bản mới**, giữ tiến độ. | `hasNewVersion=true` đến khi học viên mở đúng bản Live mới qua L01. Lưu `lastOpenedVersionId` và tắt nhãn ngay. Không bắt bấm hoàn thành lại. Xem danh sách hoặc mở bản cũ không làm mất nhãn. |

Việc học viên tự rời lớp khác với bị ẩn lớp, bị đình chỉ hoặc chuyển sang Teacher. Các sự kiện đó không kích hoạt lệnh xóa tiến độ của C07.

Nếu Teacher dùng T10 Remove, khóa quyền truy cập ngay và giữ tiến độ. AllowRejoin chỉ cho phép ghi danh lại. Khi lần ghi danh mới chuyển Active, khôi phục kết quả của các bài còn khả dụng từ lần bị loại. Không cho phép dùng lại phiên cũ. Nếu học viên tự rời qua C07 thì xóa tiến độ và không khôi phục trong những lần sau.

### Từ điển, Oxford và thông báo

V01 tìm theo cả hai chiều. V14 gộp nhãn cấp, từ loại, IPA và âm UK/US, dạng biến đổi, nghĩa tóm tắt, giải thích, từng nghĩa theo từ loại, ví dụ song ngữ, đồng nghĩa, trái nghĩa, họ từ và cụm kết hợp. V10 lưu wordId cho toàn bộ mục từ. V11 phải kiểm tra thẻ cuối cùng dưới khóa người và từ. Chỉ gửi confirmLastCard=true sau khi người dùng đồng ý.

Giao diện dùng số đã phát hành theo từng phiên bản. Tên bộ Oxford 3000 hay Oxford 5000 không ấn định mẫu số. Cột A là STT, B là nhãn nguồn, C là IPA US, D là từ loại, E là cấp, F là nghĩa Việt, G–H là cặp ví dụ, I là ghi chú biên tập. Tệp không có cột chủ đề, nhãn thuộc Oxford 3000, IPA UK hoặc tệp âm thanh. Cần biên tập bổ sung trước khi phát hành các phần đó. Không suy ra Oxford 3000 bằng cách lấy 3.000 dòng đầu hoặc cắt theo CEFR.

Với từng `pathId` đã phát hành, mỗi cặp `level + wordId` đã duyệt tính một lần trong cấp đó dù có nhiều nghĩa hoặc chủ đề. `wordCount` toàn bộ đếm các `wordId` khác nhau trên toàn phiên bản. Khi báo tiến độ cấp dùng đúng tập mục của cấp, tử số chỉ đếm những mục thuộc tập này đã hoàn thành theo bài gắn kèm. Ở toàn bộ, một từ có nhiều cấp chỉ tính hoàn thành khi đủ các mục bắt buộc của từ trong phiên bản đó. Có thể dùng V15 để lấy chi tiết. Số từ tách riêng `lessonCount` và số thẻ cá nhân. Ví dụ, học xong danh từ “book” A1 đánh dấu xong mọi chủ đề A1 chứa cùng từ, nhưng chưa hoàn tất động từ “book” A2. Tiến độ toàn bộ vẫn là 0/1 từ cho tới khi hoàn tất cả hai cấp.

Nhập danh sách Oxford 3000 riêng qua M27 và đối chiếu với bộ 5000. Hệ thống gợi ý chủ đề qua M28. Admin kiểm tra liên kết từ, từ loại, cấp và chủ đề qua M29. Chỉ đưa mục đã duyệt vào bản phát hành M09. Kết quả học bộ Oxford không tự thay đổi lịch ôn thẻ cá nhân. Khi ôn V12, người học tự đánh giá Quên, Khó, Nhớ hoặc Dễ.

Gửi tin qua S07, nhận qua luồng SSE S11 sau khi lưu thành công. Giao diện đối chiếu theo `messageId` và `clientId` để tin trả qua HTTP và SSE chỉ xuất hiện một lần. Khi hủy bạn hoặc chặn, gửi `ConversationHidden` để đóng màn hình chat và xóa bản đệm. Không để thông báo cũ tiết lộ nội dung cuộc trò chuyện đã ẩn. Khi kết nối lại, tải S05, S06 nếu còn quyền và S09 để bù sự kiện thiếu. Không có sự kiện xác nhận đã đọc tin nhắn. Thông báo chỉ xuất hiện trong web. Hết phiên thì đóng luồng.

S11 dùng UTF-8, mỗi khung kết thúc bằng dòng trống. id bằng eventId, event bằng kind, data là JSON của LiveEvent. Last-Event-ID là mốc loại trừ. Loại trùng theo eventId và kiểm tra quyền trước khi phát lại. Phân biệt readAt của thông báo với trạng thái đọc tin nhắn.

## Quyết định sản phẩm

| ID | Yêu cầu |
|---|---|
| 1 | Ưu tiên luồng đăng ký, chọn mục tiêu, tự học một bài và nhận XP. |
| 2 | Khách được xem giới thiệu, tìm lớp, tìm giảng viên, tra từ và học thử bài mẫu. |
| 3 | Bài mẫu đơn giản, viết sẵn ở Frontend, chỉ để trải nghiệm. |
| 4 | Đăng nhập bằng email và mật khẩu hoặc Google. |
| 5 | Xác thực email ngay khi tạo tài khoản, trước khi học. |
| 6 | Tất cả đều miễn phí. |
| 7 | Người học tự chọn trình độ hiện tại. |
| 8 | Hoàn tất thiết lập lần đầu mới được học chính thức. |
| 9 | Chỉ chọn trình độ hiện tại, trình độ mục tiêu và một mốc thời gian mỗi ngày, ví dụ 30, 60 hoặc 120 phút. |
| 10 | Đổi mục tiêu vẫn giữ kết quả và lịch hôm nay. |
| 11 | Bấm điểm danh tăng chuỗi và nhận ngay **15 XP**. |
| 12 | Hoàn thành bài tự học lần đầu nhận **20 XP**. Hoàn thành lịch và điểm danh đúng ngày nhận thêm **50 XP**. |
| 13 | Gõ câu bỏ qua hoa thường và dấu chấm nhưng phải có dấu nháy trong `I'm`. |
| 14 | Bản dịch chỉ đúng khi khớp một đáp án đã soạn. |
| 15 | Một tài khoản chỉ học trên một thiết bị tại mỗi thời điểm. |
| 16 | Teacher chọn riêng cho từng lớp cách tham gia. |
| 17 | Teacher thấy tên, ảnh, tiến độ bài và lần học gần nhất của học viên trong lớp mình. |
| 18 | Learner được duyệt chuyển hẳn sang Teacher. |
| 19 | Tìm bạn được bằng tên định danh tự chọn như `@linh` hoặc mã số hệ thống cấp. |
| 20 | Cả hai mã tìm bạn được giữ nguyên. Đổi tên hiển thị không đổi mã. |
| 21 | Nếu email Google trùng tài khoản sẵn có, phải xác minh được tài khoản cũ rồi mới liên kết. |
| 22 | Khôi phục mật khẩu bằng liên kết gửi qua email. |
| 23 | Tài khoản bị khóa chỉ thấy thông báo chung như “Tài khoản bị khóa vì vi phạm chính sách.” Không công khai lý do cụ thể. |
| 24 | Chỉ giữ dữ liệu đã nộp. Bỏ phần gõ dở khi hết phiên, không tự lưu hay khôi phục bản nháp bài làm. |
| 25 | Mỗi người có một kế hoạch tự học chia ngày. Vẫn được học tự do và tự sắp xếp việc học với Teacher. |
| 26 | Tự mở đúng A, B, C, D của hôm nay vẫn hoàn thành lịch. Các bài lần đầu nhận 20 XP mỗi bài. Hoàn tất lịch và điểm danh trong ngày cộng riêng 50 XP. |
| 27 | Chỉ thưởng 20 XP lần đầu cho mỗi bài tự học. Học lại không cộng lại khoản Lesson. Xét Perfect riêng theo câu 62. |
| 28 | Bỏ một ngày điểm danh thì đứt chuỗi. Lần bấm kế tiếp bắt đầu lại từ 1. |
| 29 | Luôn theo UTC+07:00 dù người dùng ở đâu. |
| 30 | Chỉ xếp hạng tuần và tháng. Tổng XP cá nhân vẫn phục vụ cấp tài khoản. |
| 31 | Tài khoản mới mặc định hiện trên bảng xếp hạng, có thể tắt. |
| 32 | Thay bài bị gỡ bằng bài phù hợp cùng ngày. Nếu không có bài thay, miễn theo câu 75. Giữ kết quả đã hoàn tất. |
| 33 | Gõ sai thì hiển thị đáp án ngay sau khi nộp câu. |
| 34 | Thu âm và nghe lại ngay trên máy. Không tải bản thu lên, không chấm phát âm. |
| 35 | Tra Anh → Việt và Việt → Anh. |
| 36 | Lưu cả từ với mọi từ loại và nghĩa. |
| 37 | Cùng một từ trong hai bộ có **hai lịch ôn riêng**. Ôn `set` trong “Đi làm” không đổi lịch ở “Thi B1”. |
| 38 | Bỏ khỏi bộ cuối cùng phải hỏi xác nhận trước khi xóa thẻ. Hủy thì giữ nguyên. |
| 39 | Oxford 3000 và Oxford 5000 là tên bộ. Hiển thị số từ thực tế theo từng cấp của phiên bản đã duyệt. |
| 40 | Báo song ngữ cho đổi giữa bấm từng câu để xem dịch và hai cột song song. |
| 41 | Video tự học cho tự xác nhận hoàn thành như bài lớp. Không đo thời gian xem, không buộc làm hết câu hỏi. Video tự học vẫn theo quy tắc XP tự học. |
| 42 | Learner nộp học vấn, giới thiệu và ảnh bằng cấp để xin dạy. Admin cũng có thể tạo Teacher trực tiếp. |
| 43 | Teacher tải tệp video từ máy, không dán liên kết video bên ngoài. |
| 44 | Teacher viết tài liệu ngay trong trình soạn thảo trên web, có thao tác định dạng như Word hoặc Markdown. |
| 45 | Cảnh báo mất tiến độ trước khi rời lớp. Nếu xác nhận rời, sau này ghi danh lại phải học từ đầu. |
| 46 | Khi Teacher cập nhật bài đã hoàn thành, giữ trạng thái đã xong và báo có bản mới. |
| 47 | Tác giả sửa, xóa bình luận của mình. Teacher quản lý lớp và Admin có quyền được ẩn bình luận. |
| 48 | Trang Teacher có lớp, câu hỏi chưa trả lời, số học viên và tiến độ. |
| 49 | Phân quyền Admin theo nhóm công việc. |
| 50 | Người có quyền xuất bản được tự phát hành học liệu tự học. Không bắt buộc người duyệt thứ hai. |
| 51 | Trang Admin có hồ sơ chờ duyệt, lớp chờ duyệt và thống kê học tập theo quyền. |
| 52 | Tin nhắn riêng chỉ gồm chữ và emoji. |
| 53 | Hủy kết bạn thì ẩn hội thoại. Khi hai bên kết bạn lại mới hiện lịch sử cũ. |
| 54 | Không hiện trạng thái đã đọc tin nhắn cho người gửi. |
| 55 | Khi đang mở chat, tin mới xuất hiện ngay. |
| 56 | Báo duyệt lớp, trả lời, kết bạn và tin nhắn. |
| 57 | Chỉ báo trong web. Email xác thực và khôi phục mật khẩu thuộc luồng tài khoản riêng. |
| 58 | Khi chặn thì ẩn cuộc trò chuyện. Bỏ chặn chưa khôi phục quan hệ bạn bè. |
| 59 | Hoàn thành đủ lịch nhưng chưa điểm danh chỉ được XP bài và thưởng phụ đủ điều kiện. Điểm danh trong cùng ngày mới mở khoản 50 XP. |
| 60 | Học hết thứ Sáu từ thứ Tư thì đến thứ Sáu bấm điểm danh nhận 15 + 50. Không ứng trước, không cấp bù khi nghỉ. |
| 61 | Hết lộ trình, ngày không có bài trong lịch vẫn nhận 15 XP cho lần điểm danh đầu tiên. Vẫn được tự học và ôn thẻ. |
| 62 | Giữ cả thưởng làm đúng hết lần đầu +10 và ôn thẻ đến hạn +2. Lớp học luôn 0 XP. |
| 63 | Khởi đầu cấp 1. Mỗi 200 XP tăng một cấp tài khoản. Không tự thay đổi trình độ tiếng Anh. |
| 64 | Tuần bắt đầu lúc 00:00 thứ Hai, tháng từ ngày 1, cùng dùng UTC+07:00. |
| 65 | Nộp đủ 10 câu gõ, sai 3 vẫn đủ điều kiện hoàn thành. Có thể tự luyện lại 3 câu sai. |
| 66 | Trắc nghiệm tự học và bài dịch chỉ cần nộp đủ. Không có ngưỡng điểm tối thiểu. |
| 67 | Đã nộp 3 câu rồi hết phiên khi gõ câu 4 thì quay lại câu 4. Giữ kết quả 3 câu đã nộp. |
| 68 | Bài thuần lý thuyết, chỉ đọc báo hoặc nghe âm mẫu cho tự xác nhận hoàn thành, không đo thời gian. |
| 69 | Hoàn thành bài từ vựng khi xem đủ thẻ hoặc nộp đủ trắc nghiệm. Không buộc làm cả hai. |
| 70 | Cùng mã bài, chế độ học hợp lệ khác vẫn tính cho lịch. Chỉ đọc thay bài bắt buộc dịch không được tính. |
| 71 | Mức hiện tại coi như đã đạt. Từ A2 đến B1 bắt đầu học B1. Nếu qua nhiều cấp, xếp lần lượt các cấp sau mức hiện tại đến hết đích. |
| 72 | Mốc ban đầu là 30, 60, 120 phút mỗi ngày. Admin điều chỉnh được danh sách. |
| 73 | Không chia đôi bài. Đã xếp 25/30 phút thì bài 10 phút chuyển sang ngày sau. Bài dài hơn cả định mức được xếp riêng một ngày. |
| 74 | Đổi mục tiêu giữ bài quá hạn ở ngày cũ để học bù. Không xếp lại chính các bài ấy trong lịch mới. |
| 75 | Bài bị gỡ được thay nếu có bài phù hợp. Nếu không tìm được thì miễn ngay, xét thưởng trên phần còn lại. Lịch rỗng áp dụng câu 61. |
| 76 | Xong lộ trình thì báo hoàn tất và mời tự chọn mục tiêu tiếp. Không tự đổi trình độ, vẫn vào học và điểm danh được. |
| 77 | Chọn tên tìm bạn cố định ngay khi đăng ký, kể cả đăng ký Google. Không thêm bước này vào ba lựa chọn học. |
| 78 | Người mới có email đã được Google xác minh không cần xác minh email EStudy lần nữa. Trùng tài khoản vẫn phải xác minh chủ tài khoản cũ. |
| 79 | Máy mới hỏi xác nhận chuyển. Chỉ khi đồng ý mới dừng quyền học ở máy cũ và mở ở máy mới. |
| 80 | Sau 2 phút mất kết nối, quyền học trên máy cũ tự hết hạn. Nếu chủ tài khoản xác nhận chuyển thì không phải đợi. |
| 81 | Cùng một máy được mở hai tab học hai bài khác nhau. Vẫn chống ghi đè trên cùng bài. |
| 82 | Chuyển hẳn sang Teacher vẫn dùng được Bạn bè và nhắn tin, giữ quan hệ và lịch sử hợp lệ. Không giữ quyền học của Learner. |
| 83 | Học xong danh từ “book” ở A1 vẫn cần học động từ “book” ở A2. |
| 84 | Toàn bộ đếm “book” một từ. Chỉ xong từ đó khi hoàn thành các mục cần học ở mọi cấp liên quan trong cùng phiên bản. |
| 85 | Cùng một từ trong hai chủ đề cùng cấp thì học xong một nơi, cả hai cùng hiện đã học. |
| 86 | Nhập danh sách Oxford 3000 riêng, đối chiếu với Oxford 5000. Không suy ra bằng số dòng hay cấp độ. |
| 87 | Hệ thống gợi ý chủ đề, Admin kiểm tra và duyệt trước khi hiển thị. |
| 88 | Sau mỗi thẻ cá nhân, người học chọn Quên, Khó, Nhớ hoặc Dễ để xếp lịch ôn tiếp theo. |
| 89 | Teacher loại rồi cho phép vào lại thì học viên được giữ tiến độ khi ghi danh lại thành công. Chỉ tự rời lớp mới xóa tiến độ. |
| 90 | Bài đã hoàn thành có bản mới thì giữ tiến độ và hiện nhãn. Mở bản mới sẽ tắt nhãn, không cần bấm hoàn thành lại. |
| 91 | Chỉ bình luận gốc được học viên đánh dấu “Đặt câu hỏi” và chưa có phản hồi của Teacher mới vào danh sách cần trả lời. |
| 92 | Một học viên học hai lớp của cùng Teacher được đếm một người trên tổng quan và một người ở từng lớp. |
| 93 | Tiến độ lớp là trung bình phần trăm hoàn thành của các học viên đang tham gia. |
| 94 | Admin xem thống kê từ đầu tháng đến hết hôm nay. Hàng đợi duyệt lấy mọi yêu cầu đang chờ, không lọc theo kỳ thống kê. |

## Nghiệm thu

Các ca dưới đây là tiêu chí cho mock và API thật. Mặc định không có Perfect hoặc DueReview trừ khi ca nêu riêng.

### Quyền và lớp học

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K01 | Learner mở hai tab. Admin duyệt hồ sơ dạy. | Cả hai tab mất quyền học cũ. Đăng nhập lại giữ nguyên tài khoản, UserId và lịch sử, chỉ có quyền Teacher theo phân quyền hiện hành. |
| K02 | T06 → M04 trả sửa → T06 → M04 duyệt. | Giữ hai vòng, chỉ vòng cuối hiện hành. Duyệt lại vòng cũ thất bại. Chưa mở đăng ký. |
| K03 | Mở lớp Direct, ghi danh, rồi Teacher đóng ghi danh. | Người cũ học và trao đổi được. Người mới không ghi danh được khi đóng. |
| K04 | L01 mở bài cuối trước. L04 tải video, C09 và C10 trao đổi. | Mọi thao tác đều được phép dù chưa hoàn thành bài đầu. |
| K05 | Navigate đến cuối, bỏ qua video, văn bản và quiz. Bấm Complete hai lần. | Trước khi bấm vẫn Active. Sau khi bấm chỉ tính một bài. Không tạo kết quả giả, điểm, XP hay điểm danh. |
| K06 | C07 rời lớp, sau đó mở lại URL media, gửi bình luận, nộp bài, gửi lại lệnh thành công trước đó. | Đều bị chặn khi đã mất quyền. Không trả biên nhận chứa dữ liệu riêng. Không khôi phục tiến độ đã xóa khi ghi danh lại. Lịch sử tự học không bị tác động. |
| K07 | Phát hành bài 102 khi một người đang học bản 101. Sau đó chặn 101. | Lượt cũ dùng 101 khi Retired, lượt mới dùng 102. Khi Blocked thì ngừng cấp tài liệu của 101. |

### Lịch học, dữ liệu và phiên học

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K08 | Học bù bài hôm qua từ lịch, cùng bài cũng có hôm nay. | Đúng task được hoàn thành, giữ ngày gốc. Một bài tự học mới nhận 20 XP vào ngày học thực tế. Không nhận bù 50 XP của hôm qua. Không tự đánh dấu task còn lại. |
| K09 | Học hôm nay và hai ngày tiếp theo trong một tối, mỗi ngày có một bài mới. | Chưa điểm danh nhận 60 XP. Điểm danh hôm nay thêm 65 XP. Không ứng trước hai khoản của ngày tương lai. |
| K10 | Một thiết bị gửi đồng thời lệnh điểm danh lần đầu và lệnh hoàn tất bài mới cuối cùng hôm nay. | Phát sinh đúng một khoản 15, một khoản 20 và một khoản 50. Tổng tăng 85 XP kể cả khi thử lại. |
| K11 | Mất phản hồi Complete rồi gửi lại cùng khóa. Sau đó thay dữ liệu, giữ khóa. | Trùng hoàn toàn trả kết quả cũ sau khi kiểm tra quyền. Khác dữ liệu trả 409. Không cộng hai lần. |
| K12 | Máy A đang học. Máy B cùng tài khoản mở bài, hủy chuyển rồi thử xác nhận. | Ban đầu B nhận 409. Hủy giữ A. Xác nhận chuyển thành công thì A dừng ngay, B có quyền và chỉ thấy phần đã nộp. |
| K13 | Đổi lịch sau khi làm trước một bài. | Giữ việc hôm nay, quá hạn và bài đã làm sớm. Chỉ hủy việc tương lai chưa làm. Không chuyển một lượt đã ghim sang nhiệm vụ khác. |
| K14 | Đọc bài có yêu cầu dịch. Mở lượt Test khác có câu chấm điểm rồi xin xem đáp án. | Read cho đọc, không thay nhiệm vụ dịch. Không tiết lộ đáp án trong Test đang làm. |
| K15 | Mở Dictation khi thiếu audio hoặc dùng Quiz cho bài lớp. | Không đề xuất chế độ thiếu dữ liệu. Nếu yêu cầu trực tiếp, trả lỗi xác định, không tạo lượt dở. |
| K16 | Cùng từ `set` trong hai bộ, ôn thẻ bộ 7 rồi gửi lặp cùng khóa. | Chỉ thẻ bộ 7 đổi lịch đúng một lần. Bộ 8 vẫn đến hạn. Có hai cardId và một wordId. |
| K17 | Thử gửi và đọc tin trước khi chấp nhận, sau khi đồng ý, hủy bạn, chặn rồi bỏ chặn. | Chỉ có quyền khi Accepted. Gửi lặp không tạo tin mới. Hủy kết bạn hoặc chặn đều ẩn hội thoại. Bỏ chặn vẫn ẩn. Kết bạn lại thì hiện lịch sử. |
| K18 | Đang mở màn hình lúc 23 giờ 59 UTC+07:00 và bấm điểm danh sau nửa đêm. | Ngày cũ không được cộng. Nếu expectedDate đã cũ, yêu cầu tải lại ngày và xác nhận. |
| K19 | Mở bảng xếp hạng, xem công khai và đọc kết quả tra từ. | Không lộ email hoặc dữ liệu ẩn. Audio bị chặn không cho nghe. Nghĩa từ vẫn đọc được nếu mục từ còn công khai. |
| K20 | Thử ID `9007199254740993` qua đường dẫn, JSON và giao diện. | Không đổi chữ số. Chuỗi giữ nguyên qua mọi lớp. |

### Luồng tài khoản và thao tác học

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K21 | Khách xem lớp, tìm Teacher, tra từ, làm bài mẫu rồi đăng ký. | Danh mục và từ điển công khai. Không có yêu cầu tạo lượt, điểm danh, XP hay nhập kết quả từ bài mẫu. |
| K22 | Đăng ký email rồi mở đường dẫn học khi chưa xác thực. Thử lại khi chưa thiết lập. | Lần đầu yêu cầu xác thực, lần sau yêu cầu thiết lập. Chỉ khi hoàn tất cả hai mới tạo lượt. |
| K23 | Đăng nhập Google bằng danh tính mới. | Kiểm tra xác thực email và chuyển đúng bước thiết lập. Nếu trùng email, không tạo tài khoản hoặc cấp quyền dựa vào email trùng. Phải xác minh đúng tài khoản cũ trước khi liên kết. |
| K24 | Chọn A2, B1, 30 phút mỗi ngày. Sau đó thử gửi một mức phút ngoài danh sách. | Hệ thống tự lập lịch và trả tổng phút. Mức không hợp lệ bị từ chối, lịch cũ không thay đổi. |
| K25 | Bấm điểm danh trong ngày chưa có bài, sau đó bấm lại. | Chuỗi chỉ tăng một lần. Tổng điểm tăng đúng 15 XP. Không sinh thưởng hoàn tất lịch rỗng. |
| K26 | Học ba bài mới theo lịch, hai bài mới ngoài lịch, đã điểm danh. | 15 + 5 × 20 + 50 = 165 XP. Học thêm bài lớp không thay đổi tổng. |
| K27 | Câu mẫu `I'm fine.`, thử `i'm fine` và `im fine`. | Câu đầu đúng, câu sau sai do thiếu dấu nháy. Hiển thị ngay `I'm fine.` sau khi nộp sai. |
| K28 | Gửi một bản dịch đúng nghĩa nhưng chưa có trong danh sách, rồi thử bản đã soạn. | Câu đầu không được chấm đúng. Bản đã soạn đúng chiều được chấp nhận. |
| K29 | Thử lớp Code với mã thiếu, sai và đúng. | Chỉ mã đúng mới được Active. Mã không xuất hiện trong danh sách hoặc chi tiết lớp công khai. |
| K30 | Thử lớp Approval khi đang chờ, bị từ chối và được duyệt bằng các tài khoản khác nhau. | Pending và Rejected không đọc bài hay bình luận. Teacher của lớp mới xử lý được yêu cầu, Active mới có quyền học. |
| K31 | Teacher xem người học thuộc hai lớp của hai giảng viên. | Chỉ thấy tên, ảnh, tiến độ và lần học gần nhất trong lớp mình. Không lộ đáp án, email hay hoạt động ở lớp kia. |
| K32 | Bấm hai lần nút hoàn tất thiết lập do phản hồi chậm. | Chỉ một hồ sơ và một lịch được tạo. Cùng khóa, cùng dữ liệu trả lại cùng kết quả. |
| K33 | Thử đồng thời hai chỉnh sửa bản soạn của Teacher có cùng stamp trên hai tab cùng thiết bị. | Chỉ một lệnh sửa thành công. Lệnh còn lại nhận 409 và giao diện giữ nội dung đang nhập. |

### Tài khoản và tính điểm

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K34 | S01 tìm bằng `@linh` và mã số của cùng người. Đổi tên hiển thị, rồi thử đổi cả hai mã. | Trả cùng userId khi tìm theo cả hai cách. Tên hiển thị được đổi. Đổi mã bị từ chối, bạn bè còn nguyên. |
| K35 | A07 yêu cầu khôi phục cho email tồn tại và email không tồn tại. Dùng lại liên kết đã đổi mật khẩu. | Cùng 202. Hộp thư hợp lệ nhận liên kết. Token dùng lần hai bị từ chối. |
| K36 | Admin khóa tài khoản bằng lý do nội bộ. Mở A03, A04 và kết nối cũ. | Người dùng chỉ thấy thông báo khóa chung. Không lộ lý do qua lỗi, luồng tin, bộ nhớ đệm hoặc giao diện. |
| K37 | Nộp câu 1, đang gõ câu 2 thì hết phiên. Đăng nhập lại cùng tài khoản. | Câu đã nộp còn kết quả. Phần đang gõ mất. Không có yêu cầu tự lưu hay dữ liệu nháp bài làm. |
| K38 | Đã tạo lịch, đổi mục tiêu hai lần rồi mở một lớp của Teacher. | Giữ lịch hôm nay, chỉ lịch thay thế cuối có hiệu lực ngày mai. Không tạo kế hoạch riêng cho lớp. |
| K39 | Học mới đủ A–D từ kho, chưa điểm danh, không gửi studyTaskId. | Khớp đủ bốn nhiệm vụ. Tổng 80 XP. Điểm danh cùng ngày thêm 15 + 50 thành 145. Không điểm danh thì hết ngày giữ 80. |
| K40 | A đã được thưởng. Làm lại A ở ngày khác, lộ trình khác hoặc phiên bản mới cùng lessonId. | Không cấp lại 20 XP. Nếu đã điểm danh, A hoàn tất lịch hôm nay và chưa thưởng lịch thì chỉ cấp 50. Một lượt không dùng cho hai nhiệm vụ. |
| K41 | Hoàn thành lại bài A bằng lượt mới và gửi lặp Complete trong hai tab. | Sổ điểm vẫn chỉ có một khoản Lesson của A. Gửi lặp cùng khóa trả biên nhận cũ. Không phát lại hiệu ứng cộng điểm. |
| K42 | Đã điểm danh thứ Hai, học bài thứ Ba nhưng không điểm danh, điểm danh thứ Tư ở máy dùng múi giờ khác. | Chỉ xét UTC+07:00. Chuỗi thứ Tư bắt đầu lại từ 1 và nhận 15 XP. Không khôi phục chuỗi bằng học bù. |
| K43 | Tạo Learner, xem P11 theo tuần, tháng và tổng. Tắt hiển thị rồi kiểm tra từ tài khoản khác. | Mặc định có tên. Chỉ Week và Month hợp lệ. Tắt thì mất khỏi cả hai bảng. P10 giữ nguyên tổng cá nhân. |
| K44 | Gỡ bài đang chờ trong lịch, một học viên khác đã làm xong bài đó. | Giữ kết quả cũ. Người chưa xong nhận bài thay thế cùng ngày và chỉ một việc cần làm. Lượt cũ không thể hoàn thành bài mới. |
| K45 | Hai việc hôm nay, một đã xong, một bị gỡ và không thể thay. | Miễn ngay việc bị gỡ. Nếu đã điểm danh được +50 đúng một lần, nếu chưa thì xét tại P06. Không đợi Admin. |

### Từ điển, ôn tập và tự học

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K46 | Thu âm phát âm, nghe lại rồi từ chối micro. | Không có byte ghi âm gửi lên, không có điểm chấm. Vẫn nghe được âm mẫu hợp lệ dù từ chối micro. |
| K47 | Tìm `set` bằng tiếng Anh, tìm `đặt` bằng tiếng Việt, lưu từ khi đang xem một nghĩa. | Cùng mở được chi tiết có các nhóm nghĩa. V10 nhận wordId. Thẻ ôn chứa mọi nghĩa của từ, không tự thêm họ từ. |
| K48 | Gỡ từ khỏi bộ thứ nhất, sau đó gỡ khỏi bộ cuối. Thử hủy rồi xác nhận. | Lần đầu không ảnh hưởng thẻ còn lại. Lần cuối cần xác nhận, hủy giữ lịch. Sau khi đồng ý, chỉ xóa thẻ và lịch riêng. |
| K49 | Hai tab gỡ cùng một từ ở hai bộ cuối cùng tại cùng thời điểm, không xác nhận. | Chỉ một lệnh được gỡ. Lệnh còn lại trả 409 và cần xác nhận, vẫn còn thẻ. |
| K50 | Xuất bản bộ tên Oxford 5000 có 12 từ được duyệt ở A1, một từ nằm trong hai chủ đề. Sau đó phát hành bản mới có 13 từ A1. | Bản đầu vẫn hiển thị 12 tại A1, bản mới hiển thị 13. Không dùng 5.000, 5.946 hay số dòng từng chủ đề để thay cho số từ đã duyệt. |
| K51 | Đọc báo, chọn hiển thị từng câu rồi đổi sang hai cột. | Cùng cặp câu và cùng lượt. Không ghi thêm kết quả hoặc XP. Không lộ bản dịch khi đang làm bài dịch được chấm. |
| K52 | Mở video tự học mới, bỏ qua trắc nghiệm và bấm hoàn thành. Làm tương tự trong lớp. | Không kiểm tra thời lượng với cả hai. Bài tự học chính được 20 XP nếu chưa từng được thưởng. Bài lớp nhận 0 XP. |

### Giảng viên, quản trị và trao đổi

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K53 | Gửi hồ sơ dạy thiếu ảnh, ảnh của người khác rồi ảnh hợp lệ. Thử xem ảnh từ trang công khai. | Chỉ hồ sơ đủ học vấn, giới thiệu và ảnh đúng chủ đã Ready được gửi. Khách không lấy được ảnh hoặc mã tệp bằng cấp. |
| K54 | Admin có quyền tạo trực tiếp Teacher bằng email mới. Admin không có quyền thử thao tác đó. | Luồng tạo trực tiếp không bắt có đơn Learner. Người không được cấp quyền không thể tạo. |
| K55 | Teacher soạn phần lý thuyết có tiêu đề, danh sách, chữ đậm, kèm video từ máy. Thử dán URL thay video. | Xem trước được định dạng, sau khi xuất bản hiển thị đúng nội dung. Video chỉ dùng tệp Ready có quyền. Không nhận URL thay tệp. |
| K56 | Đã xong 2/4 bài. Bấm rời lớp rồi hủy, sau đó xác nhận rời và ghi danh lại. | Hủy vẫn 2/4. Sau khi tham gia lại là 0/4, không có vị trí tiếp tục hoặc lần học cũ. Teacher cũng thấy tiến độ mới. |
| K57 | Đã hoàn thành bài 1. Teacher phát hành bản mới. | Vẫn đã xong. Xem danh sách còn nhãn. Mở đúng bản mới tắt nhãn ngay, không cần hoàn thành lại, không phát XP. |
| K58 | Tác giả sửa, xóa bình luận. Bạn học thử sửa. Teacher lớp khác và Admin thử ẩn. | Chỉ tác giả được sửa, xóa. Chỉ Teacher của lớp hoặc Admin được phân quyền mới ẩn được. Không lộ nội dung đã ẩn hoặc xóa qua nhánh trả lời. |
| K59 | Xem T18 với một học viên học hai lớp, một câu hỏi chưa phản hồi và một lớp trống. | Có số liệu lớp, số học viên, tiến độ và câu hỏi. Tổng học viên không đếm trùng. Lớp trống có tiến độ 0%. |
| K60 | Admin được gán nhóm chỉ soạn bài, sau đó được thêm nhóm xuất bản. | Lúc đầu không xuất bản được. Sau khi thêm nhóm có thể xuất bản chính bài của mình. Vẫn không tự có quyền duyệt lớp. |
| K61 | M15 với Admin có đủ quyền và Admin chỉ xem thống kê. | Có đủ hai hàng đợi duyệt và số liệu học tập theo quyền. Nơi không đủ quyền không lộ số lượng hoặc dữ liệu cá nhân. |
| K62 | Đang mở chat, gửi chữ và emoji rồi mất kết nối và nối lại. Thử đính ảnh. | Tin xuất hiện ngay, không lặp. Không cho gửi ảnh. Người gửi không thấy thời điểm đã đọc hoặc sự kiện đã xem. |
| K63 | Có kết quả duyệt lớp, trả lời, kết bạn và tin nhắn. Mở thông báo rồi hủy kết bạn. | Chỉ thông báo trong web. Đánh dấu đã xem chỉ ảnh hưởng người nhận. Hội thoại và thông báo không để lộ tin cũ khi quan hệ mất hiệu lực. |

### Hoàn thành đồng thời

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K64 | Đã điểm danh. Cùng tài khoản kết thúc hai bài cuối của một ngày đồng thời trên hai tab. | Mỗi bài mới được 20 XP đúng một lần. Chỉ một khoản DailyPlan 50 XP. Không mất hoặc nhân đôi thưởng ngày. |

### Kiểm tra các quyết định bổ sung

| Mã | Thao tác | Kết quả quan sát được |
|---|---|---|
| K65 | Học hết lịch thứ Sáu từ thứ Tư. Thứ Sáu bấm điểm danh hai lần. | Thứ Tư nhận thưởng bài đủ điều kiện. Thứ Sáu chỉ thêm 65 XP một lần, kể cả kế hoạch đã Finished. |
| K66 | Cùng lịch K65 nhưng nghỉ thứ Sáu và điểm danh thứ Bảy không có lịch. | Chỉ nhận 15 XP, chuỗi bắt đầu lại từ 1, không trả bù thứ Sáu. |
| K67 | Bài tự học mới, làm đúng toàn bộ lần đầu, chưa điểm danh. Thử làm lại. | Lần đầu +30, học lại không thêm Lesson hoặc Perfect. |
| K68 | Thẻ có hạn đã tới, ôn một lần rồi gửi lặp. Ôn một thẻ chưa tới hạn. | Cấp +2 đúng một lần cho kỳ đến hạn, thẻ sớm không cấp. Kiểm tra Again, Hard, Good và Easy trên các thẻ khác nhau. |
| K69 | Xem cấp ở 0, 199, 200, 399 và 400 XP. Chuyển tuần. | Lần lượt 1, 1, 2, 2 và 3. Đổi tuần lúc 00:00 thứ Hai UTC+7 chỉ đổi kỳ xếp hạng, không giảm cấp. |
| K70 | Nộp 10 câu, sai 3 câu. Thử với gõ, trắc nghiệm tự học và dịch. | Đủ điều kiện hoàn thành, đúng sai vẫn phản ánh kết quả. Không có Perfect. Thiếu một câu bắt buộc thì chưa thể hoàn thành. |
| K71 | Thử bài chỉ có lý thuyết, báo chỉ đọc và nghe âm mẫu. | Bấm hoàn thành ngay, không có yêu cầu thời lượng, ghi âm hoặc điểm đạt. |
| K72 | Bài có 20 thẻ và trắc nghiệm. Xem 19 thẻ, lặp thẻ 19, sau đó xem đủ hoặc làm đủ trắc nghiệm. | Xem lặp không làm tăng số thẻ khác nhau. Mỗi nhánh hoàn chỉnh đều đủ điều kiện, không cấp thưởng đôi. |
| K73 | Lịch gợi ý nghe chép, người học gõ cùng bài theo nghĩa Việt. | Nếu là chế độ học chính hợp lệ thì khớp lịch. Đọc thay nhiệm vụ dịch vẫn không khớp. |
| K74 | A2 → B1, chọn 30 phút, bài dài 25, 10 và 35 phút. | Bắt đầu B1, ba ngày lần lượt 25, 10 và 35 phút. Đổi mốc cấu hình không làm mất lịch đang có. |
| K75 | Đổi mục tiêu khi còn bài quá hạn, sau đó học xong toàn bộ. | Giữ bài quá hạn ở ngày cũ, không xếp trùng. Không tự nâng trình độ hay buộc thiết lập lại. |
| K76 | Mọi nhiệm vụ hôm nay đều bị miễn. | Điểm danh +15. Không cấp thưởng lịch rỗng hoặc XP bài giả. |
| K77 | Tạo tài khoản Google mới có email đã xác minh. | Chọn tên tìm bạn khi đăng ký, không nhận thêm yêu cầu xác thực email, thiết lập vẫn chỉ có ba lựa chọn. |
| K78 | Hai tab cùng máy mở hai bài. Mất kết nối máy đó, máy khác xin học sau 119 rồi 120 giây. | Hai tab hợp lệ. Trước 120 giây cần xác nhận chuyển. Khi hết hạn được học, máy cũ không tự giành lại quyền. |
| K79 | Learner trở thành Teacher khi đang có bạn và có hội thoại. | Phiên mới vẫn có bạn, đọc và gửi được với quan hệ Accepted. Không vào học với quyền Learner. |
| K80 | “book” xuất hiện trong hai chủ đề A1 và một mục A2. | Xong A1 cập nhật cả hai chủ đề A1, A2 chưa xong. Toàn bộ hiển thị 0/1 rồi 1/1 sau khi xong cả hai cấp. |
| K81 | Nhập danh sách Oxford 3000, đối chiếu với 5000, thử phát hành chủ đề gợi ý chưa duyệt. | Không tự nhận 3.000 dòng đầu. Chỉ hiển thị mục đã được Admin duyệt và phát hành. |
| K82 | Học viên đã xong 2/4 bài, bị loại, sau đó được phép và ghi danh lại. | Mất quyền khi bị loại. Khi Active lại, nếu nội dung không đổi thì giữ 2/4. Tự rời vẫn theo K56. |
| K83 | Lớp có hai học viên đang học đạt 25% và 75%. Một bình luận thường, một câu hỏi chưa trả lời. | Tiến độ lớp 50%. Chỉ câu có đánh dấu mới vào T18. Teacher trả lời thì còn 0 câu chờ. |
| K84 | Admin mở M15 ngày 18/12, vẫn có đơn chờ từ tháng trước. | Thống kê từ 01/12 đến hết 18/12 theo UTC+7. Đơn cũ còn chờ vẫn nằm trong hàng đợi. |
