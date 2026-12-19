# EStudy trong trình duyệt

## Ranh giới

Tại 12d79ddf, main.jsx khởi động App.jsx. useSession, useRemote, CourseHub và các workspace cũ phụ thuộc dữ liệu v1. Giữ chế độ demo v1 tách biệt ở điểm ghép App. Dùng lại LandingPage, Trial cục bộ, Brand, điều hướng hash, các thành phần giao diện và CSS nền giấy. Phiên v2 do getSession quyết định. Không chuyển đổi tài khoản demo thành phiên cookie.

## Mở rộng trên host PlatformV2

[Hợp đồng V3](../contracts/EStudy.Api.v3.json) có 29 thao tác bổ sung. `npm run contracts:check` kiểm tra cả khai báo sinh từ V3. Mock hỗ trợ V2 và hai danh sách chủ đề V3 trong trình biên soạn. Xem [kịch bản demo](../docs/DEMO-VONG-DOI-HOC-TAP.md) và `tests/platform-learning.mjs` để chạy trên SQL Server.

- Thiết lập học từ đầu và học tự do dùng `getLearningSetup`, `completeLearningSetup`, `getStudySettings`, `saveStudySettings`. Khi chưa có cấp, A10 trả preferences rỗng và A11 từ chối cập nhật với HTTP 409. Giao diện HTTP dùng V3 để sửa tùy chọn.
- Kiến thức và đánh giá dùng `getMyKnowledge`, `getMyKnowledgeDetail`, `listStudyRecommendations`, `dismissStudyRecommendation`, `getPlanAssessment`. Các liên kết luyện thêm và kiểm tra vẫn mở L01 rồi đọc L02 và gửi L03.
- Studio dùng `listKnowledgeSources`, `listKnowledgeUnits`, `createKnowledgeUnit`, `getDraftKnowledge`, `setDraftKnowledge`. Khi lưu lại nội dung, block cũ bị thay thế và phải gắn lại liên kết.
- Phân quyền dùng `inviteAdmin`, `listAdminInvites`, `revokeAdminInvite`, `acceptAdminInvite`, `getWorkspaceOptions` và `switchWorkspace`. Khi đổi không gian, phát lại cookie, xóa cache giao diện và tải lại các tab.

## Bản đồ màn hình và hợp đồng

Đây là phạm vi tích hợp, không phải kết quả kiểm thử. Mã ngắn tương ứng với x-id trong OpenAPI.

### Phiên, đăng ký, đăng nhập và hồ sơ

A01 `getCsrfToken` · A02 `register` · A03 `login` · A04 `getSession` · A09 `patchProfile` · A05 `logout` · A06 `confirmEmail` · A07 `forgotPassword` · A08 `resetPassword` · A10 `getPreferences` · A11 `patchPreferences` · A12 `startGoogleSignIn` · A13 `finishGoogleSignIn` · A14 `resendConfirmation` · A15 `linkGoogle` · A16 `registerGoogle`

### Lịch, thiết lập, kho bài và xếp hạng

P01 `listTopics` · P02 `listPaths` · P03 `getPath` · P04 `listLessons` · P05 `getDay` · P06 `checkIn` · P07 `createPlan` · P08 `listTasks` · P09 `finishPlan` · P10 `getXp` · P11 `getLeaderboard` · P12 `getPlanningOptions`

### Học và tiến độ

L01 `startAttempt` · L02 `getAttempt` · L03 `actOnAttempt` · L04 `getAttemptAsset` · L05 `listLessonProgress` · L06 `claimStudyDevice` · L07 `transferStudyDevice` · L08 `releaseStudyDevice`

### Danh mục, lớp và thảo luận

C01 `listTeachers` · C02 `getTeacher` · C03 `listClasses` · C04 `getClass` · C05 `enroll` · C06 `listEnrollments` · C07 `leaveClass` · C08 `getClassProgress` · C09 `listComments` · C10 `postComment` · C11 `hideComment` · C12 `editComment` · C13 `deleteComment`

### Tra từ, Oxford và ôn thẻ

V01 `searchDictionary` · V02 `listIrregularVerbs` · V03 `listAffixes` · V04 `getAffixWords` · V05 `listSounds` · V06 `getDictionaryAudio` · V07 `listDecks` · V08 `createDeck` · V09 `listCards` · V10 `saveCard` · V11 `removeCard` · V12 `reviewCard` · V13 `pauseCard` · V14 `getWord` · V15 `getVocabularyProgress`

### Hồ sơ giảng viên, lớp và biên soạn

T01 `getTeacherApplication` · T02 `submitTeacherApplication` · T03 `listManagedClasses` · T04 `createClass` · T05 `patchClass` · T06 `submitClass` · T07 `setClassGate` · T08 `addSection` · T09 `listClassLearners` · T10 `decideEnrollment` · T11 `createLesson` · T19 `listStudioLessons` · T12 `createDraft` · T13 `replaceDraft` · T14 `previewDraft` · T15 `publishLesson` · T16 `uploadAsset` · T17 `getAssetStatus` · T18 `getTeacherDashboard` · T20 `listEnrollmentRequests` · T21 `issueClassCode` · T22 `getCredentialImage`

### Quản trị và phát hành

M01 `listTeacherApplications` · M02 `decideTeacher` · M03 `listClassReviews` · M04 `decideClassReview` · M05 `setClassVisibility` · M06 `setLessonVisibility` · M07 `blockVersion` · M08 `createPathVersion` · M09 `publishPath` · M10 `listAccounts` · M11 `changeAccountState` · M12 `getPermissions` · M13 `listAuditEntries` · M14 `reverseXp` · M15 `getAdminDashboard` · M16 `createTopic` · M17 `moveTopic` · M18 `blockAsset` · M19 `createTeacher` · M20 `createPermissionGroup` · M21 `updatePermissionGroup` · M22 `setAdminGroups` · M25 `getPlanningSettings` · M26 `setPlanningSettings` · M27 `importVocabulary` · M28 `getVocabularyImport` · M29 `decideVocabularyRow`

### Bạn bè, chat và thông báo

S01 `findPerson` · S02 `listFriendships` · S03 `requestFriendship` · S04 `changeFriendship` · S05 `listConversations` · S06 `listMessages` · S07 `sendMessage` · S09 `listNotifications` · S10 `readNotification` · S11 `subscribeEvents`

## Chạy bản v2

Từ thư mục `client/`, dùng `npm ci` rồi chọn một trong hai chế độ.

| Lệnh | Nguồn dữ liệu |
| --- | --- |
| `npm run dev:mock` | Vite khởi động middleware HTTP trong `scripts/mock/`. Dữ liệu nằm trong bộ nhớ của tiến trình. Khởi động lại để đặt lại các tài khoản, thư xác nhận, lớp và lịch mẫu. |
| `npm run dev` | Mặc định gọi `/api/v2` cùng origin. Vite chuyển tiếp `/api` và `/health` đến `http://127.0.0.1:5080`. Nếu backend tắt, giao diện báo lỗi và cho thử lại. |
| `npm run build` | Tạo `dist/`. Máy chủ triển khai cần phục vụ SPA và chuyển tiếp API, cookie, Range và SSE cùng origin. Giữ các đường dẫn nhận liên kết email và kết quả đăng nhập Google ở phía SPA. |

Để dùng v2, bỏ biến `VITE_API_VERSION=1` nếu đang bật bản demo cũ. Không cần sửa component. Địa chỉ mặc định khi phát triển là `http://localhost:5173/`. Nếu cổng đang bận, thêm `-- --port 5193` vào lệnh chạy Vite. Chỉ dùng mock cục bộ với dữ liệu thử.

### Phạm vi HTTP PlatformV2

Host kiểm tra tên, phương thức HTTP và đường dẫn của 123 operationId khi khởi động. Chạy [PlatformV2 với SQL Server](../README.md#chạy-http-v2-trên-platformdbcontext) để dùng `npm run dev`. Tài khoản và dữ liệu mẫu của mock chỉ có trong `dev:mock`.

Trên database mới, Admin tạo và phát hành bài trong Studio, tạo lộ trình loại Level chứa bài đó rồi phát hành lộ trình. Khi chưa có đích hợp lệ, màn hình lập lịch sẽ báo chưa có lộ trình. Máy chủ chọn nhiệm vụ, chấm câu đã nộp, xác nhận hoàn thành và ghi XP trong giao dịch. Khi thử lại cùng lệnh, giữ nguyên `Idempotency-Key` và nội dung. Đổi dữ liệu với khóa cũ sẽ nhận 409. Phiên học đang hoạt động cần được chuyển khi đổi thiết bị.

- `python3 -B tests/sql/check_schema.py --http` chạy Chromium qua Vite, API thật, SMTP cục bộ và SQL Server tạm. Kịch bản dùng giao diện để đăng ký, xác nhận, đăng nhập, lập lịch, mở bài, gõ câu, nộp bài và xem 95 XP cấp 1. Các thao tác song song, quản trị, giáo viên, lớp, từ vựng và tin nhắn dùng thêm HTTP trực tiếp trong các phiên tách biệt. Kết thúc bằng truy vấn kiểm tra sổ XP và nhiệm vụ đã lưu.
- Kiểm tra độ phủ đếm mỗi operationId đã nhận phản hồi mong đợi. Bộ kiểm tra yêu cầu phản hồi thành công cho 119 thao tác ngoài Google, gồm cả gán nhóm cho Admin khác và đọc âm thanh từ điển. Bốn thao tác Google được kiểm tra khi chưa cấu hình hoặc không có giao dịch hợp lệ. Có thêm các ca từ chối khi Admin tự đổi nhóm và khi tệp từ điển không tồn tại. Việc gọi đủ route chưa chứng minh mọi nhánh thành công hay mọi tổ hợp quyền. Kiểm tra JSON dùng schema đóng băng. Tệp, chuyển hướng và SSE có kiểm tra riêng.
- V3 `reviewVocabularySource` phân loại các dòng Pending thành `Ready` và `NeedsReview`. Hai số đếm và `reviewStamp` áp dụng cho toàn bộ kết quả theo từ khóa và cấp, trước khi phân trang. Tổng đã duyệt và từ chối tính trên cả đợt. `approveVocabularyBatch` nhận `topicId`, `q`, `level` và `expectedStamp` từ bản xem trước. Chỉ người có cả `selfstudy.edit` và `selfstudy.publish` được xác nhận. Nếu danh sách đủ điều kiện đã đổi, tải lại sau HTTP 409. Dùng lại cùng Idempotency-Key và nội dung để nhận lại kết quả khi mất phản hồi.
- Nhập Oxford qua M27 đọc sheet đầu của XLSX, dùng cột B cho từ, D cho từ loại và E cho cấp. Cần mục từ đã phát hành và chủ đề do Admin xác nhận trước khi đưa vào lộ trình. Việc nhập chỉ phục vụ đối chiếu, không tự tạo từ điển, IPA hoặc audio. Tệp media được kiểm tra cục bộ, giới hạn 28.000.000 byte và lưu trong SQL Server phát triển. Bản thu của người học ở trong trình duyệt.
- Google tắt mặc định. Chỉ bật khi đã có `Google__ClientId`, `Google__ClientSecret` phía API, `Email__PublicOrigin` dùng HTTPS và callback `/api/v2/auth/google/callback` đã đăng ký. Khi biên dịch giao diện cho môi trường đã cấu hình, đặt `VITE_GOOGLE_SIGN_IN=true`. Nếu hủy hoặc lỗi ở nhà cung cấp, `/auth/error` mở lại hộp đăng nhập với hướng dẫn thử lại.
- Để thử OAuth cục bộ, tạo Web client với callback `https://localhost:5187/api/v2/auth/google/callback`. Đặt JSON tải về trong `.env.google.local` ở gốc repo, giới hạn đọc cho chủ tệp. Chạy `dotnet dev-certs https --trust`, build Release cho API, đặt `ConnectionStrings__PlatformDb` trỏ đến SQL thử và các biến Email như khi chạy PlatformV2. Chạy `npm run dev:google` trong client. Lệnh mở Vite HTTPS trên localhost:5187, API 127.0.0.1:5098, chỉ truyền thông tin Web client cho tiến trình API. Không đưa secret vào VITE, log hoặc Git.

### Xem giao diện

Trên trang khách, `#/login`, `#/register` và `#/forgot` mở popup ngay trên nội dung đang xem. Esc hoặc nút đóng trở về trang gốc. Đường dẫn mở trực tiếp dùng trang chủ làm nền. Form đăng nhập bằng email dùng A03.

Nút Google mặc định hiển thị **Sắp có**. Khi dịch vụ ngoài đã được cấu hình, đặt `VITE_GOOGLE_SIGN_IN=true` rồi khởi động lại Vite hoặc build lại để bật liên kết A12. Biến này chỉ điều khiển giao diện. Không đưa thông tin bí mật vào biến Vite. Vẫn giữ các tuyến chuyển hướng Google và kiểm thử hợp đồng của A12, A13, A15 và A16.

Vào `#/login` với một trong ba tài khoản dưới đây. Mật khẩu dùng riêng cho mock là `Example-Only-42!`. Để kiểm tra nhiều người cùng lúc, dùng các hồ sơ trình duyệt riêng vì các tab cùng hồ sơ dùng chung cookie.

| Vai trò | Tài khoản | Màn hình và đường dẫn chính |
| --- | --- | --- |
| Khách | Chưa đăng nhập | Trang chủ và bài thử cục bộ `#/`, lớp `#/khoa-hoc`, giảng viên `#/giao-vien`, từ điển `#/dictionary`, đăng ký, xác minh email, đăng nhập, tùy chọn Google chờ cấu hình và khôi phục mật khẩu. |
| Học viên | `learner@example.test` | Kế hoạch hôm nay, điểm danh, `#/schedule`, `#/xp`, `#/ranking`, `#/goals`, `#/paths`, `#/lessons`, `#/progress`, `#/study/{lessonId}`, `#/attempt/{attemptId}`. |
| Tự học | Như trên | Gõ câu `#/typing`, từ vựng `#/vocabulary`, Oxford `#/oxford`, bộ từ `#/decks`, ôn cách quãng `#/review`, ngữ pháp `#/grammar`, từ điển, động từ bất quy tắc, phụ tố, phát âm `#/sounds`, đọc, dịch và báo song ngữ `#/reading`, video `#/videos`. |
| Lớp và cộng đồng | Theo quyền từng người | Học với giáo viên `#/khoa-hoc`, danh sách giáo viên `#/giao-vien`, lớp đã ghi danh `#/enrolled`, hỏi đáp `#/comments/{classId}/{lessonId}`, tiến độ và bạn bè `#/friends`, trò chuyện `#/chat`, thông báo `#/notifications`. Mở avatar → Cài đặt `#/profile` → Đăng ký dạy `#/apply`. |
| Giảng viên | `teacher@example.test` | Tổng quan lớp và câu hỏi, quản lý lớp `#/manage`, tạo lớp `#/manage/new`, lọc học viên và duyệt ghi danh `#/students`, thảo luận `#/questions`, chỉnh chương `#/manage/{classId}/edit`, biên soạn Markdown, video, trắc nghiệm và xuất bản `#/manage/{classId}/studio`. |
| Quản trị | `admin@example.test` | Tổng quan và lọc ngày theo quyền, tài khoản `#/accounts`, nhóm quyền `#/roles`, giảng viên `#/teachers`, duyệt lớp `#/approvals`, bài theo lớp `#/classroom`, học liệu `#/editor`, lộ trình `#/publish`, duyệt Oxford `#/imports`, chủ đề và lịch, kiểm duyệt, nhật ký. |

### Nội dung và luồng học

- P01–P04 trả các lộ trình và bài đã phát hành. Gõ câu có năm cấp A1–C1 và 20 chủ đề mẫu. Từng lộ trình liên kết bài gõ câu, từ và mảnh câu, ngữ pháp liên quan và bài ứng dụng. Chế độ nghe chép cần âm mẫu cho từng phần. Ngữ pháp có sáu cấp A1–C2 và 51 nội dung dùng chung trong 14 nhóm cốt lõi.
- Bộ mẫu Oxford 3000 có 20 từ trải từ A1 đến B2. Phần mở rộng Oxford 5000 có 13 từ trải từ B2 đến C1. Đây là dữ liệu minh họa cho giao diện. P03 cho biết số từ của từng cấp và phiên bản. V15 trả mục từ theo cấp và chủ đề, có thể trùng chủ đề. V10 lưu từ vào bộ riêng, V12 trả ngày ôn tiếp theo. Khi lưu từ thẻ đang học, giao diện đối chiếu mã nghĩa với V14 trước khi dùng mã từ.
- V02–V05 có 235 động từ bất quy tắc, 26 tiền tố, 46 hậu tố và hai bảng luyện phát âm gồm 50 mục Anh–Anh, 46 mục Anh–Mỹ tính cả âm cuối. P04 cho phép lọc video theo trình độ, chủ đề và độ khó. Nút dịch ngẫu nhiên chọn trong các bài dịch câu Việt → Anh phù hợp với bộ lọc. L01 mở từ phần đầu hoặc vị trí được khôi phục của bài đó.
- Bài trong lớp cho phép chuyển phần tự do. Theo L02–L03, người học bấm **Hoàn thành** ở phần cuối. Màn hình không theo dõi thời lượng lớp. Lịch, chuỗi điểm danh, XP và cấp tài khoản lấy từ API.
- Sau khi gửi lớp, thông báo duyệt giúp cập nhật trạng thái trên trang tổng quan lớp và danh sách của giảng viên. Lớp được duyệt ở trạng thái đóng đăng ký cho tới khi giảng viên mở. M15 dùng ngày kết thúc loại trừ. Các hồ sơ chờ duyệt không phụ thuộc bộ lọc ngày.

### Tương tác trong bài

[Xem đối chiếu UI/UX, đầu vào, trạng thái và giới hạn theo operationId](UI-UX-REFERENCE.md).

- Trong bài thử cục bộ, dùng Enter để kiểm tra và đi tiếp, F2 nghe mẫu và F4 bật tắt câu mẫu. Học liệu minh họa ở `features/landing/trialContent.js`, âm tổng hợp meSpeak giọng Anh trong `public/media/trial/`.
- Trong lượt học, Enter nộp câu gõ, phím số chọn đáp án trắc nghiệm, Ctrl+Enter nộp bản dịch nhiều dòng, Space lật thẻ khi có focus. F2 phát lại mẫu. Gõ thử ở Học sâu chỉ dùng để đối chiếu tại chỗ. Lật thẻ có thể dùng V01 và V14 để tra đúng mã nghĩa khi được phép. Lật và gõ thử không tự gửi Progress. Dùng nút ghi nhận thẻ hoặc phần luyện âm khi nội dung yêu cầu. V05 tra hướng dẫn theo mã âm, L04 lấy bản mẫu của lượt. Bản thu chỉ phát lại bằng URL blob cục bộ.
- L02 cung cấp chế độ và nội dung. L03 nhận từng thao tác riêng. Chữ đang gõ chỉ được tô theo mẫu sau khi L02 hoặc L03 trả lời giải được phép xem. Khi sửa, Enter ở nút sửa chọn chỗ khác đầu tiên nếu có thể đối chiếu. Không lưu bản gõ dở. Tra từ và đổi cách đọc không gửi đáp án. Khi kiểm tra, chỉ xem đúng sai sau khi hoàn thành. Chỉ hiện nhiệm vụ tiếp theo theo lịch nếu có bài đang chờ. Trạng thái lớp và quyền hoàn thành tiếp tục theo biên nhận API.

### Chạy đúng bộ ví dụ firstLesson

1. Bắt đầu trên mock mới. Vào `#/register`, nhập tên `Linh`, email `linh@example.test` và mật khẩu mẫu ở trên. Khi đăng ký bằng email hoặc Google, EStudy tạo mã kết bạn từ phần cuối tên hiển thị và tám ký tự ngẫu nhiên. Xem mã trong Bạn bè.
2. Chọn **Mở hộp thư thử nghiệm**, **Mở liên kết EStudy**, **Xác nhận email** rồi đăng nhập. Hộp thư này chỉ có ở chế độ mock.
3. Chọn A2, B1 và 30 phút mỗi ngày. Bấm **Bắt đầu học**, **Điểm danh** và **Học ngay**.
4. Nhập `Where is the station?`, chọn **Nộp câu** rồi **Hoàn thành**. Sổ điểm P10 trả **95 XP, cấp 1**, gồm 15 điểm danh, 20 bài học, 10 hoàn hảo và 50 hoàn tất lịch. Trình duyệt lấy điểm và trạng thái từ phản hồi.

## Phạm vi kiểm thử

Bản đồ trên có 123 operationId của OpenAPI 2.0.0. S08, M23 và M24 không có endpoint. Mã giao diện tham chiếu trực tiếp 122 tên. Khi tính năng Google được bật, A13 `finishGoogleSignIn` được gọi qua chuyển hướng trình duyệt của A12. Mỗi thao tác có ít nhất một giao dịch thành công qua middleware trong `tests/v2.test.mjs`. Kiểm tra này không bảo đảm mọi nhánh lỗi hoặc mọi quyền đều đã được chạy trong trình duyệt.

Chạy trong `client/`. Cài Chromium bằng `npx playwright install chromium` nếu máy chưa có bản tương thích.

```sh
npm ci
npm run contracts:check
npm run architecture:check
npm run format:check
npm run typecheck
npm test
npm run build
npm run test:production
npm run test:browser
```

- Các kiểm tra tĩnh đối chiếu schema, cấu trúc module, định dạng và kiểu. `npm test` gồm kiểm thử Node, với yêu cầu và phản hồi v2 qua mock trong bộ nhớ.
- `tests/browser.mjs` kiểm tra bài thử công khai, điều hướng trong popup, phục hồi focus, chế độ giảm chuyển động, trạng thái Google mặc định, các yêu cầu đúng mẫu firstLesson, CSRF, khóa chống gửi lặp và sổ điểm. `tests/browserWorkspaces.mjs` kiểm tra thêm các vai trò, từ điển và âm thanh, xử lý mất phản hồi, quyền trên hai tab, chuyển thiết bị, xung đột bản soạn, gửi tệp, sắp nhóm bài, chat và SSE.
- `tests/browserLessons.mjs` kiểm tra sửa lỗi bằng bàn phím, không gửi nháp, tra từ, nghe chép, lật thẻ, học sâu, trắc nghiệm từ vựng, ngữ pháp, ẩn đáp án kiểm tra, dịch hai chiều, báo song ngữ và video. `tests/browserShots.mjs` dùng cùng một trạng thái ở hai chiều rộng desktop.
- Chromium chạy ở 1280 × 860 và 390 × 860, thêm 1892 × 944 cho trang khách và các màn học viên. `ESTUDY_SHOTS=1 npm run test:browser` ghi ảnh vào `/tmp/estudy-*.png`. Kiểm thử dùng mic giả và mô phỏng từ chối mic. Dùng cổng 5194 cho Vite thử nghiệm.
- `tests/production.mjs` đọc JavaScript của bản build và chạy Chromium với Vite preview ở cổng 5195. Thử lại sau 503 vẫn yêu cầu A01, không nạp tài khoản hoặc giao diện mock.

### Đối chiếu K01–K84

Các mã sau chỉ dẫn tới nhóm kiểm thử có liên quan. Nhiều kịch bản vẫn cần nghiệm thu một phần với backend. Tên các bài kiểm thử Node ghi mã K tương ứng.

| Kịch bản | Hành vi được kiểm tra bằng mock | Phần kiểm tra thêm trên Chromium |
| --- | --- | --- |
| K01–K07 | Vòng duyệt, quyền lớp, ghi nhận kết quả, mất quyền, phiên bản ghim | Tạo lớp, gửi duyệt, cập nhật trạng thái sau duyệt, đổi quyền trên hai tab, học bài cuối, rời lớp |
| K08–K20 | Lịch, XP, gửi lặp, khóa thiết bị, chế độ học, thẻ, bạn bè, đổi ngày, riêng tư, ID dài | Chuyển máy, không mang câu chưa nộp sang máy khác, ID `9007199254740993` |
| K21–K33 | Xác minh, Google giả lập, lập lịch, điểm danh, chuẩn hóa câu, quyền ghi danh, stamp | Khách dùng thử, firstLesson, xung đột khi soạn trên hai tab |
| K34–K45 | Định danh, token một lần, khóa tài khoản, lượt đã nộp, điều chỉnh lịch và XP | Đăng xuất, mất phản hồi khi ghi và thử lại cùng khóa |
| K46–K52 | Nghĩa từ, bản sao thẻ, giao dịch gỡ, số từ theo phiên bản, đọc và video | Tra động từ và hậu tố, lọc Oxford theo cấp và chủ đề, lưu từ, nghe, ghi cục bộ, từ chối mic, xác nhận gỡ thẻ cuối, dịch câu theo chủ đề và trình độ, hai cột, lọc và hoàn thành video |
| K53–K63 | Hồ sơ dạy, phân quyền, phiên bản, tiến độ lớp, thảo luận, chat và thông báo | Tải ảnh, soạn Markdown, video và trắc nghiệm, duyệt hồ sơ, lọc học viên theo lớp, hỏi đáp, rời lớp rồi vào lại, nối lại SSE với Last-Event-ID và sự kiện lặp |
| K64–K76 | Lệnh đồng thời trong mock, cấp điểm, lịch học trước, ôn thẻ, điểm và điều kiện theo từng chế độ | Xem điểm và câu đã nộp trong firstLesson |
| K77–K84 | Google, thời hạn thiết bị, bạn sau khi đổi vai trò, Oxford, khôi phục quyền lớp, thống kê | Đổi vai trò, giữ quan hệ bạn bè và loại dữ liệu phiên cũ |

### Giới hạn và điểm cần thống nhất khi tích hợp

- A06 `confirmEmail` và A08 `resetPassword` dùng các đường dẫn SPA `/confirm-email#token=…` và `/reset-password#token=…`. Ứng dụng đọc token rồi xóa khỏi thanh địa chỉ. Đặt `Email__PublicOrigin` đúng với địa chỉ giao diện. A12, A13, A15 và A16 dùng chuyển hướng và danh tính giả lập trong mock.
- P01 `listTopics` giới hạn ở Learner. Khi T04 `createClass`, T05 `patchClass` hoặc M08 `createPathVersion` cần chủ đề, người quản lý nhập mã. P04 `listLessons` thiếu ảnh bìa, nên trang video dùng minh họa EStudy. L04 `getAttemptAsset` chỉ được dùng trong lượt học hợp lệ. Không có API tạo bài bằng AI, dán YouTube hoặc thi nâng cấp như trong ảnh tham khảo.
- V3 `listRemovedLearners` bổ sung danh sách người bị loại có phân trang. T10 khôi phục quyền ghi danh sau tải lại trang.
- V3 `getClassReviewDetail` bổ sung hồ sơ lớp cho M03. Với quyền duyệt và ẩn lớp, M05 lấy stamp từ hồ sơ V3 theo mã lớp và yêu cầu kiểm tra lại khi lớp thay đổi. M14 cần mã khoản điểm.
- V3 `listTeacherTopics` cung cấp tên chủ đề cho giảng viên tạo hoặc sửa lớp. `listVocabularyImports` trả về 20 đợt nhập gần nhất cùng số dòng đang chờ, yêu cầu quyền `selfstudy.edit`. Mẫu thử ở [EStudy-tu-vung.xlsx](public/samples/EStudy-tu-vung.xlsx).
- V3 `listPathDrafts` và `listEditorialTopics` cho phép quản trị tìm, sửa và xuất bản lại từ bản nháp. M22 vẫn cần cả `accounts.manage` và `roles.manage`.
- Việc hiển thị 20 chủ đề mỗi cấp với 15–100 từ mỗi chủ đề hoặc 1.975 từ mở rộng cần nội dung đã biên tập và phát hành. Giao diện không tự suy diễn tư cách thành viên Oxford từ số dòng hoặc cấp độ. Dữ liệu từ điển chỉ hiển thị phiên âm, ví dụ, họ từ và cụm từ khi có dữ liệu tương ứng.
- M27–M29 kiểm tra tệp XLSX mẫu. Dữ liệu từ vựng và bài tập trong mock phục vụ kiểm thử, không đại diện toàn bộ kho Oxford hoặc thư viện video. Âm thanh mẫu được tổng hợp cục bộ trong middleware phát triển.
- Bộ HTTP chạy trên một tiến trình API và một SQL Server tạm. Bộ tự động không đăng nhập Google thật. Chưa kiểm tra nhà cung cấp SMTP bên ngoài, nhiều tiến trình API, trình duyệt khác Chromium hoặc micro trên điện thoại thật. Kiểm tra kích thước, nhãn và vai trò trong Chromium chưa bao quát hết việc dùng bàn phím và trình đọc màn hình.
