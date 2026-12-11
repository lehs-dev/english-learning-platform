# Tham chiếu API tại baseline

Cổng Vite phục vụ `http://localhost:5173` và proxy `/api`, `/health` tới API `http://127.0.0.1:5080`. Bên dưới ghi route tương đối với `/api/v1`, ngoại trừ `/health/live` và OpenAPI. `{id}` có kiểu GUID khi handler khai báo `:guid`. Query ghi riêng với JSON body. Tên thuộc tính JSON dùng camelCase. `?` sau tên trường biểu thị trường tùy chọn hoặc nullable theo contract. [Vite config](../../client/vite.config.ts) · [Program.cs](../../src/EStudy.Api/Program.cs) · [AcademicEndpoints.cs](../../src/EStudy.Api/AcademicEndpoints.cs)

GET công khai ghi **Public**. **L** là Learner đủ điều kiện với dữ liệu của mình, **T** là Teacher đúng phạm vi, **A** là Admin với quyền của thao tác. Một số API V3 kiểm thêm permission, trạng thái, MFA hoặc cấu hình trong use case. Trước POST, GET `/auth/csrf` để nhận `{token}` cùng cookie và gửi `X-CSRF-TOKEN`. Auth dùng cookie, không truyền role/điểm trong body. `X-EStudy-Account` ở nhóm Academic và các `expectedAccountId` ở command V3 là điều kiện phát hiện yêu cầu cũ.

Các lỗi chung gồm `400` khi CSRF/body sai, `401` thiếu phiên, `403` thiếu quyền, `404` tài nguyên ngoài phạm vi hoặc không tồn tại, `409` lệch revision, dữ liệu hoặc trạng thái đã đổi, `429` do rate limit. `UseCaseException` được trả dưới dạng Problem Details với `title`, `status`, `code` và chi tiết khi có. `204` không có body. `200` là mặc định cho DTO trong các bảng sau.

## Backend và xác thực được UI sử dụng

| Method / route | Quyền | Request | Response và lỗi |
| --- | --- | --- | --- |
| `GET /health/live` | Public local | — | Health check của process API. Kiểm catalog riêng để xác minh truy vấn SQL |
| `GET /openapi/{documentName}.json` | Public local | Ví dụ `v1` từ `MapOpenApi()` | Tài liệu OpenAPI, hữu ích cho hợp đồng runtime |
| `GET /auth/csrf` | Public | — | `{token}` và cookie CSRF, `no-store` |
| `POST /auth/demo-register` | Public | `name`, `email`, `password`, `confirmPassword` | `204`. `400 academic.invalid` hoặc `academic.identity` khi dữ liệu đăng ký bị từ chối, `429` giới hạn đăng ký |
| `POST /auth/demo-login` | Public | `email`, `password`, `portal` là `web` hoặc `admin` trong UI | `204` và cookie. `401 academic.invalid_credentials`, `429` giới hạn login |
| `GET /auth/demo-account` | Public | Cookie nếu đã đăng nhập | `{id,email,name,kind}` hoặc `204` cho Guest |
| `POST /auth/logout` | Đã đăng nhập | UI gửi `{}` | `204`, thoát Identity và thu hồi MFA session hiện tại nếu có |

## Academic Demo · dữ liệu màn hình

Nhóm này được map khi cấu hình trỏ tới `EStudyM0DemoV62` trên SQL loopback và API ở Development. Bảng auth bên trên có ba route `/auth/demo-*` cùng thuộc nhóm Academic.

| Method / route | Quyền | Request | Response và lỗi đáng chú ý |
| --- | --- | --- | --- |
| `GET /catalog/demo-site` | Public | — | `{announcement}` |
| `GET /catalog/demo-teachers` | Public | — | `[{id,name,courses:[{id,title,level}]}]` |
| `GET /demo/home` | L | — | `preferences`, `xp`, `streak`, `day`, `done`, `saved`, `srs`, `customSets`, `dictionaryHistory`, `dailyPlan`, `todayDone`, `history`, `calculatedAt`, `durationSeconds`, `weeklyActivity`, `moduleProgress`, `dueWords`, `curriculum`, `sessions`. Route dùng được trước onboarding để tải profile |
| `GET /demo/dictionary` | L | Query `q?` | Mảng từ authored có `id,en,vi,ipa,level` và metadata khi có. UI tải danh mục rồi lọc trong giao diện |
| `GET /demo/curriculum-vocabulary/{groupId}` | L | ID nhóm trong giáo trình đang chọn | `{id,title,level,words}`. `404 academic.not_found` nếu nhóm không khả dụng, `400` nếu nhóm vượt giới hạn |
| `GET /demo/assignments` | L | — | Mảng bài giao của Learner gồm `id,courseVersionId,authorId,learnerId,title,instructions,activityId,assignedAt,dueAt,course,status,percent,completedOnTime` |
| `POST /demo/profile` | L | `name`, `level`, `targetLevel`, `goal`, `certificate`, `accent`, `minutes`, `privacy`, `onboarded` | `204`. Server đặt `onboarded=true` khi hợp lệ. `400` nếu input sai |
| `POST /demo/check-in` | L | UI gửi `{}` | `204`. `403 academic.onboarding_required` khi hồ sơ chưa hoàn tất |
| `POST /demo/bank` | L | `saved?` mảng từ, `customSets?` mảng `{id,name,words}`, `dictionaryHistory?` mảng từ | `204`. `400 academic.invalid` nếu từ/bộ/giới hạn sai |
| `POST /demo/sessions` | L | `activityId`, `mode`, `intent?`, `resume?`, `retrySessionId?`, `wordIds?` | Projection phiên mới hoặc phiên khớp. `403` chưa thiết lập, `404` thiếu dữ liệu học hoặc nguồn retry, `400` chế độ sai |
| `POST /demo/sessions/{id}` | L | `action`, `itemId?`, `value?`, `skip`, `index?`. Action `draft`, `hint`, `answer`, `move`, `abandon` hoặc `finish` | `{session,changed,xpGranted}`. `400` khi thao tác bất hợp lệ, `404` phiên ngoài phạm vi, `409` khi thay đổi đồng thời từ EF. Replay đã lưu trả `changed=false` |
| `GET /teacher/demo` | T | — | `roster`, `assignments`, `assignmentOptions`, `completedAssignments`, `learnerCount`, `enrollmentStatuses`, `levels`, `assignmentStatuses`, `assignmentCompleted`, `scoredSessions`, `averageScore`, `recentActivity`, `canCreateCourses`, `courseCount`, `publishedCourseCount` |
| `POST /teacher/demo/assignments` | T theo khóa, ghi danh `Active` | `courseVersionId`, `learnerId`, `title`, `instructions`, `activityId`, `dueAt`, `requestId` | `204`. `400` dữ liệu/hạn sai, `404` sai phạm vi, `409 academic.assignment_request_conflict` |
| `POST /teacher/demo/profile` | T | `name` | `204`. `400` tên không hợp lệ |
| `POST /teacher/demo/courses/{id}` | T có `Create`, tác giả | `revision`, `action`, `title?`, `summary?`, `objective?`, `lessonId?`, `blockId?`, `prompt?`, `answer?`. Action `edit-course`, `delete-course`, `delete-lesson`, `delete-exercise`, `edit-exercise` | `204`. `403 access.denied`, `404` khóa ngoài phạm vi, `409 academic.course_changed` hoặc `400` khi action sai |
| `GET /admin/demo` | A có `AdminAccess` | — | `accounts`, `applications`, `courseRows`, `enrollmentRows`, `courses`, `published`, `pending`, `accountKinds`, `courseStatuses`, `applicationStatuses`, `enrollments`, `studySessions`, `courseSessions`, `moduleUsage`, `recentActivity`, `results`, `announcement` |
| `POST /admin/demo/users/{id}/suspension` | A có `AdminAccess` | `revision`, `suspend`, `reason` | `204`. `400` đối với Admin đích, `404` thiếu tài khoản, `409` với xung đột dữ liệu |
| `POST /admin/demo/users/{id}/role` | A có `AdminAccess`, `AssignRoles` | `canCreateCourses` | `204`. `400` thiếu lựa chọn, `404` nếu đích không phải Teacher |
| `POST /admin/demo/applications/{id}` | A có `AdminAccess` | `revision`, `approve`, `reason?` | `204`. `400` thiếu lý do từ chối, `404` thiếu hồ sơ, `409 academic.application_changed` |
| `POST /admin/demo/announcement` | A có `AdminAccess` | `announcement` | `204`. `400` nếu sai giới hạn, `404` nếu chưa có hàng site seed |

Projection phiên tự học trả `id`, `activityId`, `completionKey`, `module`, `mode`, `title`, `level`, `intent`, `index`, `status`, `startedAt`, `completedAt`, `durationSeconds`, `isRetry`, `result`, `answers`, `drafts`, `hints`, `items`. `result` gồm `answered`, `totalItems`, `earned`, `total`, `percent`, `assisted`, `missedIds`. `earned/total/percent` có thể là `null`, kể cả khi đã hoàn thành một phiên toàn mục tự xác nhận. [Projection](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.cs)

## API V3 được V6.2 gọi

| Method / route | Quyền | Request | Response và lỗi đáng chú ý |
| --- | --- | --- | --- |
| `GET /catalog` | Public | Query `level?`, `q?`, `topic?`, `page?` | `CatalogPage` có `items,total,page,pageSize,totalPages`. `400` bộ lọc sai. UI dùng tên/trình độ và trang |
| `GET /catalog/{id}` | Public | ID phiên bản, query `topic?` | `CoursePreview` gồm thông tin khóa và tên bài. `404 content.not_found` nếu không công khai |
| `GET /enrollments` | L | — | Mảng `EnrollmentDto` của tài khoản |
| `GET /enrollments/{courseVersionId}` | L | ID phiên bản | `{accountId,enrollment}`. `enrollment` là `null` nếu chưa ghi danh |
| `POST /enrollments` | L | `courseVersionId`, `expectedAccountId?` | `EnrollmentDto`. `404` thiếu công bố, `409 learning.account_changed` nếu tài khoản đổi |
| `GET /progress/{id}/lessons` | L | ID ghi danh, query `page`, `pageSize` | Trang tiến độ bài gồm `lessonId,isCompleted` và dữ liệu tiến độ. `404` ngoài phạm vi |
| `POST /sessions` | L | `enrollmentId`, `lessonId`, `mode`, `requestKey`, `forceNew` | `SessionDto`, có revision/snapshot/phần hoạt động. `400` input sai, `404` quyền truy cập bài, `409` xung đột phiên hoặc request key |
| `GET /sessions/{id}` | L | ID phiên | `SessionDto`. `404` ngoài quyền sở hữu, có thể chặn học liệu khi khóa bị ẩn |
| `POST /sessions/{id}/pause` | L | `revision` | `SessionDto` tạm dừng, `409` revision/trạng thái |
| `POST /sessions/{id}/resume` | L | `revision` | `SessionDto` đang hoạt động, `409` revision/trạng thái |
| `POST /sessions/{id}/answers` | L | `exerciseId`, `revision`, `requestKey`, `answer` theo evaluator | `AnswerResultDto`. `400` dạng đáp án sai, `404` mục không có trong snapshot, `409` phiên cũ hoặc không được nộp lại |
| `POST /sessions/{id}/exercises/{exerciseId}/hint` | L | `revision`, `requestKey` | `AssistanceResultDto` với nội dung gợi ý, `409` nếu chế độ/trạng thái không cho phép |
| `POST /sessions/{id}/exercises/{exerciseId}/reveal` | L | `revision`, `requestKey` | `AssistanceResultDto` với đáp án hiển thị. Ảnh hưởng điểm hiệu lực |
| `POST /sessions/{id}/instructions/{blockId}/acknowledge` | L | `revision`, `requestKey` | `SessionDto`. `404` block ngoài snapshot, `409` revision/trạng thái |
| `POST /sessions/{id}/complete` | L | `revision`, `requestKey` | `CompletionResultDto`. Phiên Teacher mới trả `isCourseLesson=true`, `passed=null` và lịch sử `quizAttempts` khi Learner có quyền xem đáp án. `409` nếu còn mục cũ bắt buộc hoặc trạng thái đã đổi |
| `GET /sessions/{id}/result` | L | ID phiên | `CompletionResultDto`. `404 learning.result_not_found` nếu chưa chốt. Một kết quả thuộc khóa bị chặn có thể được trả với feedback đã lược |
| `GET /sessions/{sessionId}/video/{blockId}` | L, phiên có block video | ID phiên và block | `VideoPlaybackDto` mô tả khả dụng và metadata. `404` ngoài phạm vi. Gọi có điều kiện qua `SessionVideo` |
| `GET /sessions/{sessionId}/video/{blockId}/{slot}` | L, phiên có block video | Slot `content` hoặc `captions` | Binary đúng MIME. Video WebM hỗ trợ Range. Trả `404` ngoài phạm vi hoặc tài sản không khả dụng |
| `GET /leaderboard` | L | Query `period?`, `page?`. UI dùng `all-time` | Bảng xếp hạng và dữ liệu `you` từ XP Ledger |
| `GET /curricula` | L | Query `level?`, `page?` | `CurriculumPage` gồm `items`, `hasMore`, `selection`, `accountId` |
| `GET /curricula/{versionId}` | L | ID giáo trình, query `chapter?` | `CurriculumDetail` gồm `version`, `chapters`, `nextItemId`, `selection`, `selectedChapterId`, `canSelect` và `accountId`. `404` không thấy, `409` vượt giới hạn chi tiết |
| `GET /curricula/{versionId}/chapters/{chapterId}/items/{itemId}/launch` | L | ID version, chapter và item | `{accountId,target}` với đích dạng bài khóa hoặc nhóm từ, và `enrollmentId?`. `404` nếu không nằm trong lựa chọn đang hoạt động hoặc đích không khả dụng |
| `POST /curriculum-enrollments` | L | `versionId`, `expectedAccountId`, `expectedSelectionId?` | `{accountId,selection}`. `404` nếu version không chọn được, `409` nếu đổi tài khoản/lựa chọn |
| `GET /teacher-applications/me` | L đủ điều kiện ứng tuyển | — | `TeacherApplicationView` gồm `accountId`, `application` có thể `null` |
| `POST /teacher-applications/me` | L đủ điều kiện ứng tuyển | `expectedAccountId`, `requestId`, `previousApplicationId?`, `previousRevision?`, `fullName`, `bio`, `teachingExperience`, `motivation`, `qualificationSummary` | `TeacherApplicationView`. `403` không đủ điều kiện, `400` form sai, `409` trạng thái cũ hoặc hồ sơ đang chờ |

`EnrollmentDto` gồm `id,courseVersionId,courseId,title,level,status,enrolledAt`. `SessionDto` chứa `id`, thông tin enrollment/bài, mode/status/cursor/revision, ngưỡng, thời gian và hoạt động, lần trả lời gần nhất khi được phép. `CompletionResultDto` có `sessionId,enrollmentId,courseVersionId,lessonId,lessonTitle,mode,status,completedAt,effectivePassThreshold,earnedPoints,maxPoints,scorePercent,passed,finalAttempts,perfect`. [UI khóa và giáo trình](../../client/src/academic-courses.jsx) · [Media endpoints](../../src/EStudy.Api/MediaEndpoints.cs) · [V3 kết quả](../../src/EStudy.Application/Learning/SessionUseCases.Completion.cs)

Phiên mới của khóa do tài khoản Teacher sở hữu dùng `Study`, kể cả khi client cũ gửi mode khác. `snapshotVersion=2` lưu quy tắc của phiên học khóa mới. `modeSettings` rỗng và Learner có thể nộp lại. Quiz nhận `answer.selectedOptionIds` với một ID cho mỗi câu. API trả số câu đúng qua `earnedPoints`, tổng qua `maxPoints` và đáp án qua `quizReview` sau nộp. Các phiên đã mở từ trước tiếp tục theo mode và snapshot cũ. [Xử lý phiên và lượt nộp](../../src/EStudy.Application/Learning/SessionUseCases.cs)

| Ngân hàng câu hỏi Teacher | Dữ liệu |
| --- | --- |
| `GET /teacher/demo/questions` | Tìm theo `q`, lọc `archived`, phân trang `page` trong ngân hàng của Teacher hiện tại |
| `POST /teacher/demo/questions[/{id}]` | `prompt,options,correctIndex,revision`. `options` có đúng bốn chuỗi khác nhau. `correctIndex` là 0–3. Cần revision để sửa |
| `POST /teacher/demo/questions/{id}/archive` | `revision`. Lưu trữ mềm, các Quiz đã ghim vẫn đọc được |
| `POST /teacher/demo/courses/{versionId}/lessons/{lessonId}/quiz[/{blockId}]` | `title,revision,questionIds` theo thứ tự và `refreshQuestionIds` tùy chọn khi sửa. Thêm bộ thứ hai vào cùng bài trả `409` |

### Studio và kiểm duyệt được UI gọi

| Method / route | Quyền | Request | Response và lỗi đáng chú ý |
| --- | --- | --- | --- |
| `GET /studio/courses` | T có `Create` | — | `CourseDto[]` thuộc tác giả |
| `POST /studio/courses` | T có `Create` | `title`, `level`, `summary?`, `objective?`, `topics?` | `CourseDto` `Draft`. `400` dữ liệu sai |
| `POST /studio/courses/{id}/clone` | T có `Create`, phạm vi soạn | `revision` | `201 CourseDto` bản sửa. `409` nếu revision hoặc trạng thái không hợp lệ |
| `POST /studio/courses/{id}/lessons` | T có `Create`, phạm vi soạn | `revision`, `title`, `instruction`, `sectionId?` | `CourseDto` có bài mới |
| `POST /studio/courses/{id}/lessons/{lessonId}/edit` | T có `Create`, phạm vi soạn | `revision`, `title`, `instruction` | `CourseDto` cập nhật |
| `POST /studio/courses/{id}/lessons/{lessonId}/exercises` | T có `Create`, phạm vi soạn | `revision`, `type`, `prompt`, `answer`, `feedback?`, `maxPoints?`, `required?`, `hint?`. UI dùng `typing`, `{prompt}` và `{expected}` | `CourseDto` có bài tập mới. `400 content.invalid_exercise` hoặc lỗi input tương ứng |
| `POST /studio/courses/{id}/submit` | T có `Create`, phạm vi soạn | `revision` | `CourseDto` `InReview`. `409` revision/lượt duyệt hoặc nội dung chưa sẵn sàng |
| `GET /admin/courses/queue` | A có `Review` | Query `status?`, `page?`, `pageSize?` | `AdminReviewQueuePage` với `items,total,page,pageSize,totalPages`. `400` status/trang sai |
| `GET /admin/courses/{id}/review-detail` | A có `Review` | Query `revision`, `requestId?` | `{item,content,reviewerId,activePublicationVersionId}`. `400` thiếu request ID khi cần, `404` sai hồ sơ, `409` revision cũ |
| `POST /admin/courses/{id}/approve` | A có `Approve` | `revision`, `reviewRequestId?` | `CourseDto` `Approved`. `409` sai lượt duyệt, revision, trạng thái hoặc tự duyệt |
| `POST /admin/courses/{id}/return` | A có `Review` | `revision`, `note`, `reviewRequestId?` | `CourseDto` `ChangesRequested`. `409` xung đột hoặc trạng thái sai |
| `POST /admin/courses/{id}/publish` | A có `Publish` | `revision`, `reviewRequestId?`, `expectedActiveVersionId?` | `CourseDto` `Published`. `409 content.publication_changed` nếu kỳ vọng khác active version |
| `GET /admin/courses/published` | A có `Unpublish` | Query `page?` | `PublishedVersionPage` gồm các phiên bản có trạng thái `Published` và cờ `isBlocked`, phân trang |
| `POST /admin/courses/{id}/takedown` | A có `Unpublish` | `expectedAccountId`, `revision`, `reason`, `requestKey` | `TakedownResult` `{courseVersionId,blockedAt}`. `400` input sai, `409` cạnh tranh, revision hoặc yêu cầu lặp không khớp |

`CourseDto` có `id,courseId,title,level,status,revision,reviewNote,lessons,summary,objective,topics,sections,versionNumber,basedOnVersionId,passThresholdOverride`. `id` là ID phiên bản trong các thao tác Studio và Admin. Việc chỉnh/xóa nháp qua `/teacher/demo/courses/{id}` dùng response `204`. [UI staff](../../client/src/academic-staff.jsx) · [DTO khóa](../../src/EStudy.Application/Content/CourseUseCases.cs) · [Hàng chờ](../../src/EStudy.Application/Content/AdminReviewQueue.cs)

## API V3 legacy còn map

Các bảng sau là kê khai route đang định tuyến theo source. Các route này phục vụ hợp đồng V3, test riêng hoặc thiết lập có điều kiện. DTO được ghi theo tên trong handler nếu có nhiều trường. Quyền thật còn do use case/store kiểm tra. Lỗi CSRF, authorization và tài nguyên ngoài phạm vi áp dụng như quy ước đầu tài liệu.

### Identity, onboarding, MFA và hợp tác Teacher

| Method / route | Quyền | Request | Response và lỗi |
| --- | --- | --- | --- |
| `POST /auth/register` | Public | `email,password,confirmPassword,displayName` | `204`, workflow xác nhận email V3. `400` dữ liệu sai, `429` |
| `POST /auth/confirm-email` | Public | `userId,token` | `204`, `400` token không hợp lệ, `429` |
| `POST /auth/resend-confirmation` | Public | `email` | `204`, `429` giới hạn gửi |
| `POST /auth/login` | Public | `email,password,rememberMe?` | `204` và cookie, `401` hoặc `429` |
| `POST /auth/teacher-login` | Public | `username,password` | `204` và cookie Teacher V3, `401` hoặc `429` |
| `POST /auth/forgot-password` | Public | `email` | `204`, `429` giới hạn gửi |
| `POST /auth/reset-password` | Public | `userId,token,newPassword,confirmPassword` | `204`, lỗi validation/token hoặc `429` |
| `GET /auth/me` | Đã đăng nhập | — | `{id,permissions,accountKind}`, `401 identity.invalid_session` |
| `GET /profile/options` | L | — | `ProfileOptions` |
| `GET /profile/me` | L | — | `ProfileView`, chứa `accountId` và profile có thể `null` |
| `POST /profile/me` | L | `LearningProfileInput` gồm account kỳ vọng, level, goal, accent, thời lượng, timezone và tên hiển thị leaderboard theo contract | `ProfileView`, `400` input sai, `409` account thay đổi |
| `GET /admin/mfa` | A theo quyền MFA | — | `AdminMfaStatus` |
| `POST /admin/mfa/challenge` | A | `AdminMfaStartInput` gồm `operation,password?,expectedAccountId` | `AdminMfaChallengeView`, validation hoặc quyền ngoài phạm vi |
| `POST /admin/mfa/verify` | A | `AdminMfaVerifyInput`, challenge, mã, phương thức và account kỳ vọng | `AdminMfaVerified`, mã/challenge sai bị từ chối |
| `GET /admin/mfa/workspace` | A | — | `AdminMfaStatus` khi qua proof workspace |
| `GET /admin/mfa/sensitive-check` | A | — | `AdminMfaStatus` khi qua kiểm nhạy cảm |
| `GET /admin/teacher-applications` | A có quyền xét và điều kiện governance | Query `page?` | `TeacherApplicationQueuePage` |
| `GET /admin/teacher-applications/{id}` | A có quyền xét và điều kiện governance | ID hồ sơ | `TeacherApplicationDetail`, `404` ngoài tập chờ duyệt |
| `POST /admin/teacher-applications/{id}/approve` | A có quyền xét | `TeacherDecisionInput` gồm `expectedAccountId,expectedRevision,requestId,reason?` | `TeacherDecisionReceiptView`, `409` hồ sơ đã đổi |
| `POST /admin/teacher-applications/{id}/reject` | A có quyền xét | `TeacherDecisionInput` có lý do từ chối | `TeacherDecisionReceiptView`, lỗi validation hoặc xung đột |
| `GET /teacher/partnership` | Learner liên kết | — | `TeacherPartnershipView` với notices, trạng thái và grant nếu có |
| `POST /teacher/activate` | Learner sở hữu grant | `TeacherActivationInput` gồm `expectedAccountId,grantId,requestId,learnerPassword,newPassword,confirmPassword` | `TeacherActivationView`. Lỗi mật khẩu, grant/trạng thái hoặc `429` |
| `GET /teacher/workspace` | T | — | `TeacherWorkspaceView` |
| `POST /teacher/recovery-email/start` | T | `expectedAccountId,email,password` | `204`, lỗi điều kiện xác nhận hoặc `429` |
| `POST /teacher/recovery-email/confirm` | T | `expectedAccountId,email,token` | `204`, lỗi xác nhận hoặc `429` |
| `GET /admin/roles` | A có `ManageRoles` | Query `page?` | Danh sách vai trò phân trang từ `RoleInventoryUseCases` |

Nguồn. [Program.cs](../../src/EStudy.Api/Program.cs) · [Teacher partnership](../../src/EStudy.Application/Identity/TeacherPartnership.cs) · [Admin MFA DTO](../../src/EStudy.Application/Identity/AdminMfaUseCases.cs)

### Tiến độ, kho từ, kế hoạch và Studio V3

| Method / route | Quyền | Request | Response và lỗi |
| --- | --- | --- | --- |
| `GET /progress` | L | Query `page`, `pageSize` | `ProgressPage<ProgressEnrollmentDto>` |
| `GET /progress/{id}/activity` | L | ID ghi danh, query `page`, `pageSize` | `ProgressPage<ProgressActivityDto>`, `404` ngoài phạm vi |
| `POST /study-day/check-in` | L | `expectedAccountId,expectedDate` | Kết quả ngày học và điểm danh V3, `409` khi đổi account/ngày |
| `GET /daily-plan` | L | Query `date?` | View kế hoạch V3 |
| `POST /daily-plan/materialize` | L | `expectedAccountId,expectedDate,requestId,expectedRevision?` | View kế hoạch V3, lỗi account/ngày/revision |
| `POST /daily-plan/regenerate` | L | Cùng `DailyPlanInput` | View kế hoạch V3 cập nhật hoặc `409` |
| `GET /daily-plan/{planId}/tasks/{taskId}` | L | ID kế hoạch và mục | Đích hoạt động V3, `404` nếu không khả dụng |
| `GET /learner-home` | L | — | View trang chủ V3, ngày học và tiến độ |
| `GET /vocabulary/entries` | L | Query `q?`, `page?` | Trang từ chuẩn của V3 |
| `GET /vocabulary/entries/{entryId}` | L | ID từ | Chi tiết entry, `404` không thấy hoặc không được xem |
| `GET /vocabulary` | L | Query `page?` | Kho từ quan hệ theo tài khoản |
| `POST /vocabulary/{entryId}/add` | L | `expectedAccountId` | Thẻ LearnerVocabulary, lỗi account/precondition |
| `GET /vocabulary/due` | L | Query `page?`, `pageSize?` | Trang thẻ đến hạn của kho V3 |
| `POST /vocabulary/{id}/review` | L | `rating,requestKey,expectedRevision` | Kết quả lịch ôn/log V3, `409` nếu revision/request key không khớp |
| `GET /vocabulary/collections` | L | Query `level?`, `topic?`, `q?`, `page?` | Trang collection |
| `GET /vocabulary/collections/{slug}` | L | Slug collection | Collection và các nhóm |
| `GET /vocabulary/collections/{slug}/groups/{groupId}` | L | Slug, ID nhóm, query `page?` | Trang từ theo nhóm, `404` không khả dụng |
| `GET /dictionary` | L | Query `q?`, `limit?` | Kết quả tra trong kho V3 |
| `GET /dictionary/{id}` | L | ID từ | Chi tiết từ, `404` khi thiếu |
| `POST /studio/courses/{id}/scoring` | T có `Create`, `ConfigureScoring`, đúng phạm vi | `expectedAccountId,revision,passThreshold` với ngưỡng 0–100 hoặc `null` | `CourseDto`, lỗi ngưỡng, quyền hoặc revision |
| `POST /studio/courses/{id}/lessons/{lessonId}/scoring` | T cùng phạm vi | JSON override ngưỡng bài học | `CourseDto` |
| `POST /studio/courses/{id}/sections` | T có `Create`, phạm vi soạn | `revision,title,objective?` | `CourseDto` |
| `POST /studio/courses/{id}/sections/{sectionId}/rename` | T có `Create`, phạm vi soạn | `revision,title,objective?` | `CourseDto` |
| `POST /studio/courses/{id}/sections/reorder` | T có `Create`, phạm vi soạn | `revision,ids` | `CourseDto`, lỗi khi danh sách thiếu, trùng hoặc revision sai |
| `POST /studio/courses/{id}/sections/{sectionId}/lessons/reorder` | T có `Create`, phạm vi soạn | `revision,ids` | `CourseDto`, cùng ràng buộc thứ tự |
| `POST /studio/courses/{id}/lessons/{lessonId}/move` | T có `Create`, phạm vi soạn | `revision,sectionId,position?` | `CourseDto`, `404` thiếu bài/section, `409` xung đột |
| `POST /studio/courses/{id}/lessons/{lessonId}/instruction-blocks` | T có `Create`, phạm vi soạn | `revision,text,requiresAcknowledgment` | `CourseDto`, `400` block không hợp lệ |
| `GET /studio/courses/{id}/lessons/{lessonId}/preview` | T có `Create`, phạm vi soạn | Query `revision` | Preview nội dung bản nháp, `404` ngoài phạm vi, `409` revision sai |
| `POST /studio/courses/{id}/lessons/{lessonId}/preview/exercises/{exerciseId}/submit` | T có `Create`, phạm vi soạn | `revision,answer` | Kết quả chấm thử bản nháp |
| `GET /admin/courses` | A có `Review` | — | `CourseDto[]` chờ duyệt theo hợp đồng V3 cũ |

Nguồn. [Route map](../../src/EStudy.Api/Program.cs) · [Kế hoạch V3](../../src/EStudy.Application/Engagement/DailyPlanUseCases.cs) · [Từ vựng V3](../../src/EStudy.Application/Retention/VocabularyUseCases.cs)

### Governance, phân tích và chính sách điểm V3

| Method / route | Quyền | Request | Response và lỗi |
| --- | --- | --- | --- |
| `GET /admin/governance/roles` | A có quyền governance | Query `page?` | Trang vai trò và quyền |
| `GET /admin/governance/accounts` | A có quyền governance | Query `page?` | Trang tài khoản governance |
| `GET /admin/governance/accounts/{id}` | A có quyền governance | ID tài khoản | Chi tiết tài khoản và membership |
| `POST /admin/governance/accounts/{id}/teacher-activation/reissue` | A có quyền cấp lại | `TeacherReissueInput` gồm `expectedAccountId,expectedRevision,requestId,reason` | `TeacherGrantView`, lỗi trạng thái/phiên |
| `GET /admin/governance/audit` | A có quyền audit | Query `page?` | Trang bản ghi audit |
| `GET /admin/governance/engagement/{id}` | A có quyền moderation | ID Learner, query `page?` | Dữ liệu XP/exclusion theo Learner |
| `POST /admin/governance/engagement/{id}/reverse` | A có quyền moderation | `expectedAccountId,originalGrantId,requestId,reason` | Kết quả đảo grant, `409` khi điều kiện không khớp |
| `POST /admin/governance/engagement/{id}/exclusion` | A có quyền moderation | `expectedAccountId,requestId,expectedEventId?,exclude,reason` | `LeaderboardModeration` view, lỗi account/replay/trạng thái |
| `POST /admin/governance/roles` | A có quyền vai trò | `expectedAccountId,name,permissions,revision?` | Vai trò tạo mới, lỗi tên/quyền |
| `POST /admin/governance/roles/{id}/update` | A có quyền vai trò | Cùng `RoleInput` với `revision` | Vai trò cập nhật, xung đột revision |
| `POST /admin/governance/roles/{id}/archive` | A có quyền vai trò | `expectedAccountId,revision` | Vai trò đã archive, `409` khi không thỏa điều kiện |
| `POST /admin/governance/accounts/{id}/membership` | A có quyền phân vai | `expectedAccountId,roleId,roleRevision,expectedEpoch,assign` | View membership/tài khoản sau cập nhật |
| `POST /admin/governance/accounts/{id}/suspension` | A có quyền đình chỉ | `expectedAccountId,revision,suspend,reason` | View trạng thái tài khoản, `409` nếu stale |
| `GET /admin/analytics` | A có quyền analytics | Query `preset?`, `from?`, `to?` theo cửa sổ UTC | `AdminAnalyticsResult`. `400 analytics.invalid_query` hoặc `analytics.invalid_window` |
| `GET /teacher/analytics/versions` | T có quyền và scope | Query `page?` | `TeacherAnalyticsPage`, `400` query khác contract |
| `GET /teacher/analytics/versions/{id}` | T có quyền và scope | ID, query `year,month` | `TeacherAnalyticsRelease` theo tháng UTC đã đóng |
| `POST /admin/teacher-analytics/seal` | A có quyền seal | `expectedAccountId,courseVersionId,year,month,reason` | `TeacherAnalyticsRelease`, lỗi scope/cửa sổ/validation |
| `GET /admin/scoring-policies` | A có quyền chính sách điểm | Query `page?` | Trang policy, `400 policy.invalid_page` |
| `POST /admin/scoring-policies/drafts` | A có quyền chính sách điểm | `expectedAccountId,policyType,schemaVersion,config:{passThreshold},reason` | Policy draft, lỗi validation |
| `POST /admin/scoring-policies/{id}/{operation}` | A có quyền chính sách điểm | `expectedAccountId,revision,reason`. `edit` thêm `policyType,schemaVersion,config`. `activate` thêm `expectedActiveId,expectedActiveRevision`. `approve` chỉ dùng bộ trường chung | Policy sau transition, `404 policy.not_found` nếu operation sai, `409` khi transition không hợp lệ |

Nguồn. [Governance](../../src/EStudy.Api/GovernanceEndpoints.cs) · [Admin analytics](../../src/EStudy.Api/AdminAnalyticsEndpoints.cs) · [Teacher analytics](../../src/EStudy.Api/TeacherAnalyticsEndpoints.cs) · [Scoring policy](../../src/EStudy.Api/ScoringPolicyEndpoints.cs)

### Hồ sơ, phạm vi và hướng dẫn Teacher V3

| Method / route | Quyền | Request | Response và lỗi |
| --- | --- | --- | --- |
| `GET /catalog/teachers` | Public | Query `search?`, `level?`, `page?` | `TeacherProfilePage<PublicTeacherProfile>`, `400` bộ lọc sai |
| `GET /catalog/teachers/{id}` | Public | ID hồ sơ công khai | `PublicTeacherProfile`, `404` không công khai |
| `GET /teacher/public-profile` | T | — | JSON `TeacherProfileView` hoặc `null` khi chưa có |
| `POST /teacher/public-profile` | T | `TeacherProfileEdit` gồm `expectedAccountId,expectedRevision?,displayName,introduction,specialties,experience,levels` | `TeacherProfileView`, lỗi revision/dữ liệu |
| `POST /teacher/public-profile/submit` | T | `expectedAccountId,expectedRevision` | `TeacherProfileView`, lỗi trạng thái |
| `POST /teacher/public-profile/hide` | T | `expectedAccountId,expectedRevision` | `TeacherProfileView` đã ẩn |
| `GET /admin/teacher-profiles` | A có quyền duyệt hồ sơ public | Query `page?` | `TeacherProfilePage<TeacherProfileView>` |
| `GET /admin/teacher-profiles/{id}` | A có quyền duyệt hồ sơ public | ID hồ sơ | `TeacherProfileView`, `404` ngoài phạm vi |
| `POST /admin/teacher-profiles/{id}/decision` | A có quyền duyệt hồ sơ public | `expectedAccountId,expectedRevision,outcome,reason?` | `TeacherProfileView`, lỗi revision hoặc quyết định sai |
| `GET /admin/teacher-course-scopes` | A có quyền gán scope | Query `teacherId,versionId` | `TeacherCourseScopeView` hoặc `{}` |
| `POST /admin/teacher-course-scopes` | A có quyền gán scope | `TeacherCourseScopeInput` gồm Teacher, anchor version, account/revision kỳ vọng, flag thay đổi và lý do | `TeacherCourseScopeView`, `400 teachers.invalid_assignment` hoặc `409` |
| `GET /teacher/guidance/courses` | T đúng phạm vi | — | `TeacherCourseChoice[]` |
| `GET /catalog/teachers/{id}/offerings` | Public | ID hồ sơ public, query `page?` | `GuidedPage<PublicOffering>` |
| `GET /teacher/guidance/offerings` | T | Query `page?` | `GuidedPage<OfferingView>` |
| `POST /teacher/guidance/offerings` | T | `OfferingInput` gồm `expectedAccountId,courseId,expectedRevision?,open,capacity?` | `OfferingView`, lỗi scope/trạng thái |
| `POST /teacher/guidance/offerings/{id}` | T | Cùng `OfferingInput` theo ID offering | `OfferingView`, `409` revision cũ |
| `GET /teacher/guidance/relationships` | T | Query `page?` | `GuidedPage<GuidedRelationshipView>` |
| `GET /teacher/guidance/relationships/{id}/progress` | T theo relationship | ID relationship, query `page?` | `ScopedTeacherProgress` |
| `POST /teacher/guidance/relationships/{id}/end` | T theo relationship | `expectedAccountId,expectedRevision,reason?` | `GuidedRelationshipView`, lỗi revision/trạng thái |
| `GET /teacher/guidance/relationships/{id}/assignments` | T theo relationship | ID relationship, query `page?` | `GuidedPage<AssignmentView>` của V3 |
| `POST /teacher/guidance/relationships/{id}/assignments` | T theo relationship | `AssignmentInput` V3 có `expectedAccountId,expectedRelationshipRevision,requestId,lessonId,instructions,dueAt?,requirePass` và dữ liệu thay bài nếu có | `AssignmentView`, lỗi eligibility/revision |
| `POST /teacher/guidance/relationships/{id}/assignments/{assignmentId}/cancel` | T theo relationship | `expectedAccountId,expectedRevision,text` | `AssignmentView` đã hủy |
| `POST /teacher/guidance/relationships/{id}/assignments/{assignmentId}/feedback` | T theo relationship | `expectedAccountId,expectedRevision,text` | `AssignmentView` có nhận xét |
| `POST /guided/offerings/{id}/join` | L đủ điều kiện | `GuidedJoinInput` có `expectedAccountId,expectedCourseVersionId,expectedOfferingRevision,requestId,consent,sharingPolicyVersion,alias` và dữ liệu chuyển nếu có | `GuidedJoinReceipt`, lỗi consent/phiên bản/capacity/phạm vi |
| `GET /guided/relationships/{id}/transfer-options` | L theo relationship | ID relationship, query `page?` | `GuidedPage<TransferChoice>` |
| `GET /guided/relationships/{id}/assignments` | L theo relationship | ID relationship, query `page?` | `GuidedPage<AssignmentView>` của V3 |
| `GET /guided/relationships` | L | Query `page?` | `GuidedPage<GuidedRelationshipView>` |
| `POST /guided/relationships/{id}/end` | L theo relationship | `expectedAccountId,expectedRevision,reason?` | `GuidedRelationshipView`, `409` nếu revision/trạng thái đổi |

Nguồn. [Teacher profiles](../../src/EStudy.Api/TeacherProfileEndpoints.cs) · [Course scopes](../../src/EStudy.Api/TeacherCourseScopeEndpoints.cs) · [Guidance](../../src/EStudy.Api/TeacherGuidanceEndpoints.cs) · [Guidance DTO](../../src/EStudy.Application/Learning/TeacherGuidanceUseCases.cs)

### Phản hồi, báo cáo và quản lý media V3

| Method / route | Quyền | Request | Response và lỗi |
| --- | --- | --- | --- |
| `GET /catalog/{versionId}/rating` | Public | ID phiên bản công bố | `RatingAggregate` gồm `count,average`, `404` ngoài catalog |
| `GET /feedback/courses/{versionId}` | L | ID phiên bản | `CourseFeedbackView`, kèm quyền đánh giá |
| `POST /feedback/courses/{versionId}/review` | L đủ điều kiện | `expectedAccountId,requestKey,expectedRevision?,rating,body?` | `OwnCourseReviewDto`, lỗi eligibility/revision hoặc `429` |
| `POST /feedback/courses/{versionId}/report` | L đủ điều kiện | `expectedAccountId,requestKey,reason` | `ReportReceipt`, `429` giới hạn nhận báo cáo |
| `POST /feedback/relationships/{id}/dispute` | L của relationship | `expectedAccountId,requestKey,reason` | `ReportReceipt`, `429` hoặc ngoài phạm vi |
| `GET /feedback/reports` | L | Query `page?` | `OwnReports` |
| `POST /teacher/feedback/relationships/{id}/dispute` | T của relationship | `expectedAccountId,requestKey,reason` | `ReportReceipt`, `429` hoặc ngoài phạm vi |
| `GET /teacher/feedback/reports` | T | Query `page?` | `OwnReports` |
| `GET /admin/reports` | Admin/moderator có quyền và scope | Query `page?`, `stage?` | `ModerationPage` |
| `GET /admin/reports/{id}` | Admin/moderator có quyền và scope | ID report | `ModerationDetail`, `404` ngoài phạm vi |
| `POST /admin/reports/{id}/decision` | Admin/moderator có quyền quyết định | `ModerationInput` có expected account/revision, request key, action, reason, outcome, assignee và remediation khi dùng | `ModerationItem`, `409` nếu trạng thái/revision không khớp |
| `GET /studio/media/enabled` | Actor xác thực | — | `{enabled}` theo quyền soạn và cấu hình media |
| `POST /studio/media` | T có quyền soạn/upload | Query `expectedAccountId,requestId`, body binary và `Content-Type` | `MediaAssetView`. `413` kích thước, `415` MIME, `503` cấu hình policy thiếu |
| `POST /studio/media/{id}/scan` | T có quyền và sở hữu | `expectedAccountId,revision` | `MediaAssetView`, `409` trạng thái/revision |
| `GET /studio/media/{id}/content` | T có quyền và sở hữu | ID asset | Binary theo MIME, `404` ngoài phạm vi |
| `POST /studio/courses/{versionId}/video/{blockId}` | T có quyền, scope nháp | `expectedAccountId,revision,videoAssetId,captionsAssetId,transcriptAssetId` | `CourseDto` với attachment, `409` version khóa hoặc asset chưa sẵn sàng |
| `POST /admin/media/{id}/quarantine` | A có quyền media | `expectedAccountId,revision,reason` | `MediaAssetView`, lỗi lý do/revision hoặc quyền |
| `GET /admin/courses/{versionId}/video/{blockId}/{slot}` | A có quyền đọc nội dung duyệt | Slot `content`, `captions` hoặc `transcript` | Binary, `404` ngoài phạm vi hoặc không khả dụng |

Clip MP4 và VTT của module tự học đi từ `client/public/media` qua Vite. Các route media V3 trên phục vụ học liệu riêng tư do V3 quản lý. [Feedback](../../src/EStudy.Api/CourseFeedbackEndpoints.cs) · [Media](../../src/EStudy.Api/MediaEndpoints.cs) · [Đọc asset](../../src/EStudy.Infrastructure/Persistence/StudyMediaStore.cs)
