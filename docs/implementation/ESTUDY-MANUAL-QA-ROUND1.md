# EStudy · Hotfix Guest và Learner đợt 1

Ngày 11/12/2026 (UTC+7). PR #101 đã merge tại `6f2a7dc`. Nhánh `fix/manual-qa-round1` bắt đầu từ `origin/main` đã fetch. Đối chiếu toàn văn báo cáo Muse `ESTUDY-QA-DOT1-REPORT.md`, Issues #79–#100, checklist vòng 3 và BR-13–BR-16. [PR #101](https://github.com/lehs-dev/english-learning-platform/pull/101) · [Issue tracker](ESTUDY-ISSUE-TRACKER.md) · [Checklist vòng 3](ESTUDY-ROUND3-ACCEPTANCE.md) · [Business rules](../academic-release/BUSINESS-RULES.md)

## Đối chiếu phát hiện Muse

ID QA dùng riêng cho từng phát hiện. B5 và B6 có hai nghĩa theo mức ưu tiên của báo cáo Muse. Hàng P3-20 được tách thành các phát hiện độc lập.

| ID | Muse | Trạng thái | Nguyên nhân, thay đổi và kiểm chứng |
| --- | --- | --- | --- |
| QA-01 | B1 · G03 | FIXED — VERIFIED | Bộ lọc gửi đúng slug nhưng fixture thiếu tag. Seed bản v2 và nối số lượng từ SQL. [Seed](../../src/EStudy.Infrastructure/AcademicDemo/AcademicBootstrap.ManualQa.cs#L16) · [Danh mục](../../client/src/academic-courses.jsx#L22) |
| QA-02 | B2 · G02 | FIXED — VERIFIED | Bỏ phép chia dư ở câu cuối. Bài thử kết thúc sau 5 câu với tổng đúng, sai, bỏ qua, nút chơi lại và đăng ký. [Trial](../../client/src/Landing51.jsx#L8) |
| QA-03 | B3 · G05 | EXPECTED BEHAVIOR | Phản hồi HTTP 204 giống nhau cho email hợp lệ mới và đã dùng là cơ chế chống dò email. Giao diện nay dùng thông báo tiếp nhận trung tính. [Account](../../src/EStudy.Infrastructure/AcademicDemo/AcademicAccounts.cs#L18) · [Auth](../../client/src/main.jsx#L176) |
| QA-04 | B4 · G02 | FIXED — VERIFIED | Phản hồi sai trước đây che hint. Hint độc lập, báo số từ và ký tự đầu. [Trial](../../client/src/Landing51.jsx#L56) |
| QA-05 | B5/P1 · L01/L03/L04/L06/L07/L09 | FIXED — NEEDS MANUAL RETEST | Danh sách voice rỗng hoặc đến chậm, giới hạn chờ ngắn và lỗi phát chung. Chờ voice tiếng Anh, công bố locale thực tế, thử lại, fallback WAV. Nghe chép/phân biệt từ khóa đầu vào đến khi âm thanh phát xong. [Speech](../../client/src/study/speech.js#L5) · [Runner](../../client/src/study/Runner.jsx#L34) |
| QA-06 | B6/P1 · L06/L08 | FIXED — NEEDS MANUAL RETEST | `getUserMedia` pending giữ nút ở trạng thái bận. Recorder có timeout, hủy, timer ghi, phát lại và đóng stream đến muộn. Bản ghi chỉ tồn tại trong câu mở. [Recorder](../../client/src/study/Recorder.jsx#L16) |
| QA-07 | C1 · L11/L12 | FIXED — VERIFIED | Hai bài mẫu có bản công bố v3 dùng trắc nghiệm A–D. HTTP đã kiểm điểm từng lượt, làm lại và hoàn thành khi bỏ qua trắc nghiệm. Lượt typing và nội dung bản cũ vẫn đọc theo bản ghim. [Seed](../../src/EStudy.Infrastructure/AcademicDemo/AcademicBootstrap.ManualQa.cs) · [UI](../../client/src/shared/ActivityRenderer.tsx) |
| QA-08 | C2 · L13 | FIXED — VERIFIED | Xác nhận native ngoài DOM gây khó thao tác với Muse. Thay modal có hủy, trạng thái đang gỡ, lỗi mạng và revision cũ. API giữ xác thực chủ sở hữu và gỡ mềm. [Modal](../../client/src/CourseDiscussion.jsx#L74) · [API](../../src/EStudy.Infrastructure/AcademicDemo/AcademicDiscussions.cs#L78) |
| QA-09 | B5/P2 · G02 | FIXED — VERIFIED | Trial dùng cùng chuẩn hóa và đối chiếu từ của Runner. Từ thiếu có chỉ dấu, đáp án đầy đủ xuất hiện khi trả lời đúng. [Trial](../../client/src/Landing51.jsx#L29) |
| QA-10 | B6/P2 · G03 | FIXED — VERIFIED | Hai khóa du lịch khác trình độ và học phí. Cả hai bản hiện hành có tag `travel`. Thẻ danh mục hiện trình độ và giá để phân biệt. [Seed](../../src/EStudy.Infrastructure/AcademicDemo/AcademicBootstrap.ManualQa.cs#L22) |
| QA-11 | B7 · G04/L10 | FEATURE GAP — DEFERRED | Thanh toán #100 chưa triển khai. Học phí và chặn ghi danh miễn phí là hành vi đã duyệt. [Phạm vi thanh toán](PAYMENT-OPTIONS.md) |
| QA-12 | B8 · G01 | FIXED — VERIFIED | CTA nêu rõ hành động đăng nhập bằng tài khoản dùng thử. Endpoint chọn ID Learner fixture cố định và vẫn đi qua Identity. [Landing](../../client/src/Landing51.jsx#L88) · [Trial login](../../src/EStudy.Infrastructure/AcademicDemo/AcademicAccounts.cs#L80) |
| QA-13 | L05-XP | EXPECTED BEHAVIOR | Trắc nghiệm và điền từ của cùng chủ đề Ngữ pháp dùng chung CompletionKey. Màn kết quả lấy XP từ ledger theo phiên và giải thích khi đã nhận trước. Xem phần đối chiếu XP ở dưới. [Lịch sử SQL](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.History.cs#L44) |
| QA-14 | L07/P2 | FIXED — NEEDS MANUAL RETEST | Giữ rubric đối chiếu tham chiếu, giải thích trước khi làm và bổ sung một bản biên soạn cho đoạn đầu của bài C2. [Học liệu C2](../../client/src/study/catalog.js#L178) · [Runner](../../client/src/study/Runner.jsx#L149) |
| QA-15 | L08/P2 | FIXED — VERIFIED | Chế độ Xem video giữ phụ đề/lời thoại. Nghe chép dùng âm thanh theo đoạn, tắt phụ đề và lời thoại. Test giữ chế độ cho đến khi hoàn thành hoặc hủy. Hỗ trợ Study/Practice hiện đáp án từng câu và câu đó nhận 0 điểm. [Video](../../client/src/study/StudyPages.jsx#L58) · [Projection](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.cs#L589) |
| QA-16 | C3 · L17 | FIXED — VERIFIED | UI giải thích +20 bài, +10 hoàn hảo và +50 chương khi cùng đủ điều kiện. Hai hệ tiến độ độc lập theo BR-15 và phạm vi đợt này. [Ledger](../../src/EStudy.Infrastructure/Persistence/LessonCompletionStore.cs#L40) · [Kết quả](../../client/src/app/CompletionResult.tsx#L17) |
| QA-17 | C4 · L06/L15 | FIXED — NEEDS MANUAL RETEST | Accent dùng hồ sơ chung. Sau khi cập nhật từ Phát âm, thông báo nêu phạm vi toàn hệ thống. [Phát âm](../../client/src/study/StudyPages.jsx#L53) |
| QA-18 | C5 · L15 | FIXED — VERIFIED | Cài đặt cho sửa trực tiếp trình độ, mục tiêu, giọng đọc, thời lượng và chia sẻ. Gửi revision của form, giữ nguyên trường hồ sơ khác. [Cài đặt](../../client/src/main.jsx#L554) |
| QA-19 | P3-01 · G04 | FEATURE GAP — DEFERRED | Avatar Teacher là tùy chọn. Hồ sơ mẫu lặp tiểu sử hoặc thiếu chuyên môn cần biên soạn mới. |
| QA-20 | P3-02 · G04 | FEATURE GAP — DEFERRED | Lời giới thiệu, mục tiêu và độ dài khóa mẫu thuộc phần biên soạn. Seed đợt này tập trung vào dạng bài và metadata. |
| QA-21a | P3-03 | FIXED — VERIFIED | Trial có khoảng trắng sau “Chính xác!”. [Landing](../../client/src/Landing51.jsx#L56) |
| QA-21b | P3-03 | FIXED | Việt hóa phần giới thiệu về cách ôn tập và bỏ nhãn “bản đồ án” ở đầu landing. [Nội dung](../../client/src/authored.js) |
| QA-22 | P3-04a · B12 | FIXED — VERIFIED | Có tổng kết quả SQL và xóa toàn bộ lọc về trang 1. Số dữ liệu dưới kích thước trang vẫn chỉ có một trang. [Danh mục](../../client/src/academic-courses.jsx#L84) |
| QA-23 | P3-04b | TOOLING LIMITATION | Muse không đổi được viewport. Modal đăng ký cuộn tới trường xác nhận mật khẩu ở kiểm thử 390 px. |
| QA-24 | P3-05 | FEATURE GAP — DEFERRED | IPA A1/C2 và cụm từ còn thiếu trong nguồn biên soạn. |
| QA-25 | P3-06 | NEEDS PRODUCT DECISION | Một số nghĩa dùng cách giải thích ngắn bằng tiếng Việt. Chọn chuẩn biên soạn trước khi thay hàng loạt. |
| QA-26 | P3-07 · L03 | EXPECTED BEHAVIOR | +20 một lần theo CompletionKey, độc lập với độ chính xác. BR-13. |
| QA-27 | P3-08 | FIXED — VERIFIED | Hiện nhãn “Ôn câu sai” trong lịch sử module và tổng hợp khi phiên có cờ retry. [Study history](../../client/src/study/StudyHistory.jsx#L37) |
| QA-28 | P3-09 | EXPECTED BEHAVIOR | Chế độ Gõ lại hiển thị sẵn câu. Chỉ có Học và Luyện tập theo phạm vi đã duyệt. |
| QA-29 | P3-10 | EXPECTED BEHAVIOR | Phiên gắn với hoạt động, mode và intent. Runner thêm thông báo có phiên ở lựa chọn khác để quay về tiếp tục. [Runner](../../client/src/study/Runner.jsx#L149) |
| QA-30 | P3-11 | FEATURE GAP — DEFERRED | Ví dụ hiện có trong phiên và từ điển. Danh sách ngắn ưu tiên lướt và tìm. |
| QA-31 | P3-12 | FEATURE GAP — DEFERRED | Kho chủ đề ngữ pháp C1/C2 cần học liệu biên soạn. |
| QA-32 | P3-13 | FIXED — VERIFIED | Hiện lịch sử cùng chủ đề và mode ngay trên kết quả Runner. [Runner](../../client/src/study/Runner.jsx#L155) |
| QA-33 | P3-14 | FEATURE GAP — DEFERRED | Tốc độ phát là lựa chọn trong phiên. Chưa lưu qua reload. |
| QA-34 | P3-15 · L07 | FIXED — VERIFIED | Tách từ bằng loại ký tự Unicode letter/mark, giữ nháy và nối nội từ để tra đúng cả “café”. [Bài đọc](../../client/src/study/StudyPages.jsx#L56) |
| QA-35 | P3-16 · L08 | FEATURE GAP — DEFERRED | Video minh họa có nguồn và lời thoại của nhóm, một số mục danh mục chưa có media. |
| QA-36 | P3-17 · L09 | EXPECTED BEHAVIOR | Drawer từ điển đã có “Tra gần đây” khi xóa ô truy vấn. Cần nhắc kiểm lại thao tác thay vì bổ sung kho lịch sử thứ hai. [Từ điển](../../client/src/OwlAssistant.jsx#L22) |
| QA-37 | P3-18 | FEATURE GAP — DEFERRED | Hai nghĩa danh từ của “book” gần nhau. Chờ biên tập theo nguồn học liệu. |
| QA-38 | P3-19 · L16 | FIXED — VERIFIED | Mở chi tiết phiên từ lịch sử tổng hợp. API truy vấn ID và Learner, giữ phân trang SQL và phạm vi truy cập. [Lịch sử](../../client/src/main.jsx#L541) · [API](../../src/EStudy.Api/AcademicEndpoints.cs#L85) |
| QA-39 | P3-20a · L17 | EXPECTED BEHAVIOR | Đồng điểm có thể đồng hạng như đã quyết định. |
| QA-40 | P3-20b · L02 | EXPECTED BEHAVIOR | Bí danh giữ quyền riêng tư. Dễ đọc hơn là đề xuất trình bày. |
| QA-41 | P3-20c · L10 | FIXED — NEEDS MANUAL RETEST | Hiện thông báo sau khi API xác nhận ghi danh. [Chi tiết khóa](../../client/src/academic-courses.jsx#L157) |
| QA-42 | P3-20d | FIXED — NEEDS MANUAL RETEST | Sidebar dùng route `#/hoat-dong`. Route cũ vẫn điều hướng được. [Điều hướng](../../client/src/main.jsx#L388) |
| QA-43 | P3-20e | FIXED — VERIFIED | Đưa công tắc vào mục Giao diện. Chromium 390 px kiểm bật/tắt và xác nhận nhãn nằm trên một dòng. [Cài đặt](../../client/src/main.jsx) |
| QA-44 | P3-20f · G06 | TOOLING LIMITATION | Nút chuyển form đã dùng `type="button"` trong baseline. Ca Chromium bấm đúng nút trong dialog, mở Đăng ký và ghi nhận 0 POST login. [Auth](../../client/src/main.jsx#L270) |
| QA-45 | L11 nháp | FIXED — VERIFIED | Khôi phục đáp án chưa gửi theo tài khoản, phiên và bài tập trong cùng tab. Báo điểm và tiến độ vẫn đọc từ SQL. [Editor](../../client/src/shared/ActivityRenderer.tsx#L36) |
| QA-46 | L16 ôn SRS | FIXED — VERIFIED | Lịch sử tổng hợp có nhãn ôn từ và mở chi tiết phiên đã hoàn tất. Có link về Ôn từ đến hạn và phản hồi khi phát sinh +2 XP. [Lịch sử](../../client/src/main.jsx#L525) |
| QA-47 | L18/QA Muse 2 | TOOLING LIMITATION | Credential service Muse không nhận diện form localhost. Báo cáo trước đã xác minh đăng nhập lại bằng QA Muse 3. |
| QA-48 | Onboarding bước 5 | TOOLING LIMITATION | Muse đã xác minh thông báo quyền riêng tư hiển thị đầy đủ sau khi đọc lại trích xuất. |
| QA-49 | Nhận xét chuẩn hóa và lịch ôn | EXPECTED BEHAVIOR | Cách chấm chấp nhận biến thể định dạng theo rubric. Bỏ lưu rồi lưu lại có thể tiếp tục lịch SRS cũ. |

Các ca Muse ghi *NOT TESTED* gồm nút điều hướng riêng, bài được giao, upload avatar, media trong khóa mẫu, thao tác trên bình luận người khác, video Dịch và thiết bị âm thanh. Trao quyền và luồng tài nguyên Teacher/Admin đã có bằng chứng vòng 3. Checklist bên dưới tập trung vào phần thay đổi ở đợt này.

## Đối chiếu ledger của Muse

Truy vấn chỉ đọc trên volume demo đã có dữ liệu xác nhận hai phiên của QA Muse 2 cùng CompletionKey `ngu-phap/a1-to-be`. Trắc nghiệm Study lúc 15:19:46 UTC+7 nhận +20 XP. Điền từ Test lúc 15:20:27 UTC+7 nhận 0 XP vì khóa hoàn thành đã có grant. Cả hai tài khoản QA Muse 2 và QA Muse 3 có đúng một khoản +20 bài, +10 hoàn hảo và +50 chương. Ba bình luận mở đầu bằng `[QA MUSE]` vẫn còn. Công thức và streak giữ theo BR-13–BR-16.

Khi mở chi tiết một phiên SRS, lịch sử dùng review log đã lưu để đọc khoản `DueReview` từ ledger dùng chung. Regression xác nhận +2 XP cho lượt `Good` đến hạn và hiển thị mức nhớ của phiên. [Ledger](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.History.cs#L45)

## Học liệu, seed và dữ liệu cũ

Khoá dùng cùng bảng taxonomy `Topics` và quan hệ theo CourseVersionId. Các slug `listening`, `speaking`, `reading`, `writing` thuộc nhóm kỹ năng. `grammar`, `vocabulary`, `pronunciation`, `travel` thuộc nhóm chủ đề. Studio phân biệt hai nhóm và cùng áp dụng giới hạn 3 tag. Catalog lọc các điều kiện kết hợp trong SQL trước đếm/phân trang và loại ghi danh theo CourseId.

Seed Development chỉ supersede bản v1 đang hoạt động của các fixture có đúng ID khóa, version, tác giả và chưa có bản khác. Bản v2 có physical ID mới, logical ID bài/chương được giữ để đọc tiến độ và áp dụng điều kiện XP đúng. Seed tạo bản giáo trình mới để tham chiếu các bản hoạt động. Ghi danh, rubric, lời giải, điểm và các chọn giáo trình trước đó vẫn ghim vào bản cũ. Dữ liệu ba bình luận `[QA MUSE]` không bị gỡ trong lượt này. Dừng API trước khi áp dụng `bash scripts/academic-demo.sh seed`. Sau đó chạy `bash scripts/academic-demo.sh api` và `npm --prefix client run preview` với bản Release đã build. [Runbook](../integration/ACADEMIC-DEMO-RUNBOOK.md)

### Cập nhật phạm vi ngày 11/12/2026

Seed phát hành v3 riêng cho hai khóa mẫu Muse đã kiểm, `Ngữ pháp A1 nền tảng` và `Giao tiếp tiếng Anh hằng ngày`. Mỗi bài dùng ba câu bốn lựa chọn từ ngân hàng của Teacher mẫu. Seed chỉ nâng bản v2 đúng ID của fixture đang công bố. Các bản curriculum v1/v2, ghi danh, bình luận, điểm và lời giải đã ghim vẫn đọc được. Bản giáo trình mới trỏ tới hai bài v3 cho Learner chọn sau. Học liệu typing cũ ở các khóa khác tiếp tục dùng như dữ liệu tương thích. [Quy tắc nghiệp vụ](../academic-release/BUSINESS-RULES.md)

## Audio và thiết bị

Tệp WAV dùng văn bản mẫu do EStudy biên soạn, tổng hợp offline bằng eSpeak NG 1.52.0, `en-gb`, 148 từ/phút. Âm “live” dạng động từ trong clip một từ dùng âm eSpeak `[[lIv]]`. bài phân biệt phát “I live.” và “I leave.” để giọng hệ thống có ngữ cảnh. Không có clip IPA đứng riêng. Phạm vi chính xác gồm mẫu onboarding, câu A1, ví dụ `to be`, đoạn đọc A1, vài từ tra cứu và cụm /iː/–/ɪ/. Các mục khác cần giọng tiếng Anh của hệ điều hành. Video dùng media gói kèm riêng. [Danh sách WAV](../../client/src/study/speech-clips.json) · [eSpeak NG](https://github.com/espeak-ng/espeak-ng)

Trên máy bảo vệ, mở bằng localhost hoặc HTTPS, cho phép micro và cài giọng Anh-Anh / Anh-Mỹ trong dịch vụ tổng hợp giọng của hệ điều hành. Trên Linux kiểm tra Speech Dispatcher hoặc trình điều khiển giọng tương ứng của bản phân phối. Khởi động lại trình duyệt sau khi thêm voice và kiểm tra `speechSynthesis.getVoices().map(({lang,name})=>({lang,name}))`. Bấm Nghe thử để thấy locale thực tế. Nếu cần chứng minh âm thanh vật lý, nghe bằng loa hoặc tai nghe và thu lại một câu qua micro của máy.

## Kiểm chứng và commit

Bảng dưới ghi bằng chứng của các commit Hotfix ban đầu, trước khi quyết định sản phẩm chuyển hai học liệu mẫu sang trắc nghiệm.

| Nhóm | Commit | Kết quả |
| --- | --- | --- |
| Audio, Recorder, video, lịch sử và XP tự học | `615f5f4`, `de9c052`, `7843070` | Chromium không có voice hệ thống (`[]`). Các ca Chromium mô phỏng kiểm được voice ưu tiên tải chậm, voice thay thế, mã `audio-hardware`, thiếu voice, timeout/hủy quyền micro, stream đến muộn và thu hai lần. WAV được tải từ app và phát hết clip trong trình duyệt. |
| Học liệu, danh mục và bản ghim | `c34da78` | HTTP và SQL kiểm trước/sau seed, bộ lọc kết hợp và loại ghi danh theo CourseId. Bài v1 lưu kết quả 100% với câu đầy đủ rồi đọc lại nguyên vẹn. Bài v2 từ chối `are`, chấm đúng `is`, giữ +20/+10/+50 theo ledger. |
| Modal bình luận | `8b48983` | Chromium kiểm hủy, lỗi mạng rồi thử lại, gỡ root/reply và trạng thái đã lưu. HTTP kiểm sai chủ 404, revision cũ 409 và giữ reply khi gỡ root. |
| Trial, đăng ký và hồ sơ | `304d0f5` | Chromium kiểm trial 5/5, gợi ý sau sai, bỏ qua câu cuối, đăng ký trên 390 px và xóa lọc. HTTP kiểm phản hồi đăng ký trùng 204, mật khẩu cũ dùng được, tài khoản dùng thử chỉ truy cập dữ liệu của mình, revision hồ sơ, Daily Plan và tiến độ. |
| Bộ regression tập trung | `062254f` | HTTP, SQL và Chromium dùng tài khoản thử và volume riêng. |

- Build API Release và Vite production đã qua. Arch SDK dùng `-p:UseAppHost=false`. Runtime kiểm thử là ASP.NET Core 10.0.16. Build API còn warning CS9107 đã có trong `AccountKindIdentity.cs`.
- `ExerciseEvaluatorTests` đạt 41/41 với `tests/demo-light.runsettings`. `npm run test:reference` đạt cả 5 tệp kiểm thử tham chiếu. Lượt này chạy các ca tập trung theo giới hạn 16 GB.
- SQL Server 2022 chạy trong project riêng `estudy-qa-round1`, giới hạn container 3 GiB, SQL process 2048 MB. Khởi tạo DB trên volume riêng bằng ảnh baseline Docker có sẵn, xác minh hợp đồng v1 qua API, sau đó chạy seed hotfix và khởi động lại trên cùng DB. Không reset DB hoặc xóa volume.
- [HTTP tập trung](../../tests/academic_demo_manual_qa.py) qua đủ 9 nhóm kiểm tra, gồm tài khoản Teacher/Admin và thử truy cập trái vai trò. SQL đối chiếu 0 email trùng, đúng một bản Ngữ pháp A1 v1 và một bản v2. Migration hiện hành là `20261210164122_AddAdminRecordProvenance` và đợt này không thêm DDL.
- [Lịch sử SQL](../../tests/academic_demo_history.py) kiểm 152 phiên và phạm vi chủ sở hữu. Trang 8 tổng hợp, trang 38 theo hoạt động và chi tiết theo ID đều mở được bản ghi nằm ngoài 150 phiên gần nhất.
- [Chromium](../../tests/academic_demo_manual_qa.cjs) dùng một trang, Guest 390 px và Learner 1280 px. Ca Test video kiểm phụ đề/lời thoại sau reload, hỗ trợ Study nhận 0 điểm và tra nguyên từ “café”. Kiểm tra tách từ cũng qua chữ có dấu tổ hợp, dấu nháy và dấu nối. Có ca UI chấm `are` sai, `is` đúng, hiển thị +20/+10/+50 XP, mở chi tiết khóa và ôn SRS từ lịch sử tổng hợp.
- Kiểm tra 31 WAV PCM có tín hiệu và khớp manifest. Chất lượng giọng ở máy bảo vệ, hộp xin quyền micro của hệ điều hành và âm thanh thu/phát trên thiết bị vật lý còn chờ nghiệm thu. Issue #97 vẫn mở.

Chạy hồi quy HTTP bằng `python tests/academic_demo_manual_qa.py before <evidence.json>` trên baseline, rồi `python tests/academic_demo_manual_qa.py after <evidence.json>` sau seed hotfix. Bộ Chromium chạy bằng `node tests/academic_demo_manual_qa.cjs` với Playwright đã cài. Các tài khoản demo mẫu là `student@estudy.test`, `demo@estudy.test`, `teacher@estudy.test` và `admin@estudy.test`, mật khẩu tương ứng trong `.env.example` hoặc cấu hình demo cục bộ.

### Hồi quy theo quyết định ngày 11/12/2026

- Build API Release và Vite production đạt. API còn cảnh báo CS9107 vốn có trong `AccountKindIdentity.cs`.
- `SessionUseCaseTests` đạt 35/35 theo `tests/demo-light.runsettings`, gồm hai ca mới về phiên không tự tạm dừng vì nhàn rỗi, hoàn thành với 0 điểm hoặc chưa nộp, và giữ ba lượt sau khi hoàn thành.
- HTTP qua đủ 10 nhóm kiểm tra trên SQL Server 2022, project QA `estudy-qa-course-quiz` giới hạn 3 GiB và SQL memory 2048 MB. Lưu kết quả typing 100% từ baseline, áp migration `AllowUnclassifiedCourseScores` rồi seed lại. Kết quả, đáp án tham chiếu, XP và ghi danh cũ khớp bằng chứng. Hai khóa mới dùng các bản v3. Ca Learner xác minh Quiz 2/3 rồi 3/3, lịch sử và hoàn thành bài chào hỏi dù chưa nộp Quiz. Ca Teacher xác minh bốn lựa chọn, ngân hàng riêng, từ chối media cấp câu, lưu trữ, chặn bộ thứ hai và đổi thứ tự giữ rubric đã ghim. [HTTP](../../tests/academic_demo_manual_qa.py)
- Chromium một trang chạy Guest 390 px và Learner 1280 px, kiểm lại mobile cho công tắc chế độ tối. Ca DOT1 kiểm nháp Quiz sau reload, nộp và làm lại, đáp án, XP, thảo luận gỡ mềm, Test tự học, lịch sử SRS và hồ sơ. WAV phát được. Chromium không có voice hệ điều hành và ca mic dùng stream giả lập. [Chromium DOT1](../../tests/academic_demo_manual_qa.cjs)
- Chromium Course Studio tạo câu hỏi, sửa và tìm kiếm. Teacher chọn, sắp thứ tự, lưu và xem trước bài có MP4/MP3. Admin phân công, duyệt và xuất bản. Learner ghi danh, phát media, nộp Quiz, hoàn thành và thảo luận. Teacher đọc tiến độ và báo cáo, Admin xử lý báo cáo bình luận và đọc audit. [Chromium Studio](../../tests/academic_demo_studio.cjs)
- Sau khi khởi động lại API, đọc lại từ SQL kết quả typing cũ và Quiz 2/2 vừa tạo trong Chromium. HTTP xác nhận giữ điểm, đáp án tham chiếu và lượt nộp, đồng thời kiểm hợp đồng câu hỏi văn bản.
- Áp migration từ đầu và seed hai lần trên volume riêng `estudy-qa-course-quiz-fresh`. Truy vấn SQL xác nhận đúng sáu câu ngân hàng của fixture, hai phiên bản khóa v3 đã công bố và migration hiện hành.

### Lời giải Quiz Teacher ngày 11/12/2026

- Build API Release và Vite production qua Compose. API còn cảnh báo CS9107 có sẵn. Cập nhật hai dịch vụ ứng dụng trên volume SQL demo hiện có. Migration vẫn là `20261211120137_AllowUnclassifiedCourseScores`.
- [Chromium Studio](../../tests/academic_demo_studio.cjs) qua luồng Teacher soạn, Admin công bố và Learner ghi danh. Teacher tạo, sửa và xóa lời giải. Sửa câu gốc và đổi thứ tự trong Quiz vẫn giữ lời giải đã ghim. Learner nộp 1/2, tải lại thấy lời giải, làm lại đạt 2/2 và mở lại kết quả đã lưu. Chuỗi giao bài, báo cáo và nhật ký cũng qua.
- HTTP kiểm giới hạn 2.000 ký tự, cắt khoảng trắng, giữ dữ liệu khi client cũ bỏ qua trường và xóa được bằng `null`. Bài mẫu **Ôn động từ to be** đạt 4/5 trong lượt thử, trả đủ năm lời giải sau khi nộp. Sau restart API, kết quả đọc lại khớp. SQL xác nhận một phiên bản công bố, một bản ghi công bố và năm lời giải trùng ngân hàng. Chromium 390 px mở đủ năm lời giải trong kết quả sau restart. [Kịch bản mở bài mẫu](../integration/ACADEMIC-DEMO-RUNBOOK.md#kịch-bản-chấm)

### Giao diện Học cùng giáo viên ngày 11/12/2026

- Chỉnh danh mục, khóa đã ghi danh, giảng viên, bài được giao, chi tiết khóa và màn học Learner theo hướng sổ tay pastel. Minh họa dùng ImageGen với mô tả sổ tay giấy cắt, thẻ học xanh sage và vàng đất, tai nghe tím nhạt trên nền trong suốt. [WebP](../../client/public/media/course-hub-stationery.webp)
- Build Vite production qua Compose. Chromium 1280 px kiểm lọc học phí, tìm kiếm, xóa bộ lọc, danh sách khóa đã ghi danh, giảng viên, nhiệm vụ và trang chi tiết. Mở Quiz hai cột, nộp 4/5, hoàn thành rồi tải lại để đọc năm lời giải. SQL của lượt thử ghi `Completed`, 4/5 điểm và năm lời giải trong dữ liệu phiên.
- Kiểm tra chế độ tối trên desktop, thao tác mở bộ lọc và đọc kết quả ở 390 px. Trang xem trước Guest vẫn mở được cùng nút đăng nhập. Lượt thử dùng API và SQL demo đang chạy.

### Bỏ học phí khỏi bản Academic ngày 11/12/2026

- Bỏ giá, bộ lọc học phí và trường cấu hình học phí khỏi giao diện. Learner dùng một nút **Ghi danh** cho các khóa đủ quyền. Bản Academic xử lý trường và tham số giá cũ như dữ liệu tương thích.
- Build API và Vite qua Compose. `EnrollmentUseCaseTests` đạt 14/14. HTTP kiểm bộ lọc cũ theo giá cho cùng kết quả danh mục và tạo/sửa khóa vẫn lưu metadata khi client cũ gửi trường giá.
- Chromium 1280 px ghi danh khóa **Tiếng Anh khi đi du lịch** A1, tải lại và mở bài **Hỏi đường**. SQL xác nhận một ghi danh `Active` và một phiên học trên cùng bản khóa từng lưu giá. Kiểm tra màn tạo/sửa khóa Teacher, trang xem trước Guest và bốn bộ lọc trên mobile 390 px.

## Checklist cho Muse

1. Guest trả lời sai rồi mở Gợi ý. Hoàn tất 5 câu, sau đó chơi lại và bỏ qua câu cuối. Thử nút Đăng ký trong modal Login ở 390 px.
2. Khám phá lọc lần lượt bốn kỹ năng, lọc Du lịch với A2/Miễn phí/Tìm kiếm/Giảng viên rồi xóa lọc. Kiểm tra số lượng và khóa đã ghi danh.
3. Ghi danh mới vào Ngữ pháp A1, chọn `are` ở câu đầu, nộp rồi làm lại với `is`. Kiểm tra điểm, đáp án và cả hai lượt trong lịch sử. Mở bài chào hỏi và hoàn thành dù chưa nộp trắc nghiệm. Mở lại một kết quả typing từ ghi danh cũ.
4. Tạo bình luận và reply bằng tài khoản thử, thử Hủy rồi Gỡ. Tải lại và kiểm tra cấu trúc. Dùng đúng tài khoản sở hữu hoặc chức năng moderation được cấp quyền cho ba bình luận cũ.
5. Nghe mẫu UK/US, thử máy thiếu voice, bài nghe chép và phân biệt âm. Từ chối rồi cấp quyền micro, thu/dừng/nghe lại và chuyển câu. Ghi kết quả **thiết bị vật lý** riêng với mô phỏng trình duyệt.
6. Xem Video có phụ đề, chuyển Nghe chép/Test, tải lại và kiểm phụ đề/lời thoại. Thử câu có hỗ trợ trong Study để kiểm 0 điểm. Sửa hồ sơ và mở lại Daily Plan, lịch sử và SRS.
