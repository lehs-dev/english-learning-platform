# Baseline & Changelog — EStudy Demo V6.0

## Nguồn và cách đọc
Đọc trực tiếp ZIP V5.1, README, SCOPE-MAPPING, main/Workspace/V5, content/baseData, ContentManager, CourseSchedule/scheduleModel, v5Model, TypingStudio, Landing51, GuidedTour và các tests. Bản sao tài liệu gốc nằm ở `docs/README-V5.1.md`, `docs/SCOPE-MAPPING-V5.1.md`. SCOPE-MAPPING là tài liệu đối chiếu do bản V5.1 cung cấp, **chưa được xác minh trực tiếp với hồ sơ đăng ký Nhóm 7 hoặc EStudyV3**. Không có repo backend/SQL trong ZIP.

| Nguồn V5.1 | Khảo sát | V6.0 / quyết định |
|---|---|---|
| package.json, index.html | React 18/Vite 5, SPA hash, admin pathname | Keep; bump 6.0.0, title. Không thêm dependency. |
| main.jsx: App, Auth, Home, Friends, Roadmap, Settings | Login/email, 11 sidebar, nhiều công cụ tự học, legacy course hub | Modify auth với userId qua adapter email, hub/course/exam/task/payment route thay bằng `v6/learner.jsx`. Giữ các route và component tự học, sửa link Roadmap assessment. |
| Workspace.jsx: TeacherWorkspace, CourseEditor, Admin | Teacher/owner email, CRUD course, review, assignment legacy, Admin cố định | Modify: `v6/teacher.jsx`, `courses.jsx`, `assignments.jsx`, `admin.jsx`. Code cũ còn lưu để tham chiếu, không mount portal cũ. |
| V5.jsx: QuestionBank, ExamStudio, Assessment, CourseAccess, Checkout, CourseFinal, AdminAccounts, Reports | 5 mục đích đề, order/enroll/attempt riêng, Final theo loại, một admin | Modify: `v6/assessment.jsx`, service + snapshot đề/lượt, order ledger, entitlement, role động. Keep Activity, Community, AvatarEditor, VideoLesson, PronunciationPractice, VocabReview (self-study). |
| ContentManager.jsx, content.js, baseData.js, data.js | CMS draft/publish cả site lẫn kho; self-study data hình mảng, không ID ổn định | Merge: CMS site; CMS module collection; kho Resource/ResourceVersion và kho danh mục legacy (`v6/legacy.jsx`, tái dùng Catalog). `getContent()` projection từ bản collection Published. Giữ dữ liệu gốc; không tuyên bố đã migration từng item legacy thành Resource. |
| CourseSchedule.jsx, scheduleModel.js | Lặp tuần không giới hạn; học viên chỉ link khi ghi danh | Modify: session cụ thể có thời hạn, overlap, đổi/hủy/bù; hỗ trợ lặp hữu hạn. Không lưu ScheduleRule riêng ở frontend. |
| TypingStudio.jsx | Luyện câu copy/dịch/nghe; kết quả callback | Keep engine; context khóa/bài giao callback riêng. Sửa điều kiện finish để tránh bỏ qua câu chưa làm. |
| Landing51.jsx, GuidedTour.jsx, CSS | Landing pastel, tour, public courses | Keep landing & Learner/Typing tour. Catalogue từ V6, nút chi tiết thật. Teacher/Admin mới có hướng dẫn demo dashboard (không dùng lại selector tour cũ). |
| tests/v5-model.test.mjs, schedule-model.test.mjs | 16 unit test model cũ | Keep; thực chạy lại đạt. Thêm tests/v6-service.test.mjs. |
| V5.1 đã bỏ gia sư 1:1 | Không booking | OutOfScope: giữ quyết định; không livestream, gateway, AI đánh giá, chứng chỉ, payout, production security. |

## Store inventory (kiểm từ code)
| Key | Module / dữ liệu V5.1 | V6 |
|---|---|---|
| `aio-demo` | phiên người học/Teacher | giữ cấu trúc cũ để UI tự học; kiểm lại account V6 khi store đổi; actor ID tra email duy nhất |
| `aio-profile-v4:<email>` | XP, streak, level, SRS, saved words, sets, video cá nhân, cài đặt | giữ nguyên; không migrate thành relational session; email là key legacy, không FK nghiệp vụ mới |
| `aio-registered`, `aio-admin-users` | đăng ký, hồ sơ, trạng thái | không nhập lại credentials/user ID cũ; account seed V6 riêng, register mới vào V6; allUsers adapter cho Community |
| `aio-admin` (sessionStorage) | phiên Admin cố định | bỏ mount; `estudy-v6-admin` giữ actor ID demo |
| `aio-cms-v4`, `aio-cms-draft-v4` | site và học liệu | đọc fallback Published cũ; draft cũ không nhập; V6 CMS/legacyCollection có version riêng |
| `aio-courses-v4`, `aio-assignments-v4`, `aio-results-v4`, `aio-audit-v4` | course, bài giao, kết quả, log | khóa/bài giao/log mới chuyển V6 seed; giữ `aio-results-v4` cho tự học. Không nhập lịch sử khóa/bài giao V5.1 vào V6. |
| `aio-enroll-v5`, `aio-orders-v5`, `aio-bank-v5`, `aio-exams-v5`, `aio-attempts-v5` | đăng ký, đơn, ngân hàng, đề, lần làm | không migrate, seed mới trong V6; không tự xóa keys cũ; kết quả V5 riêng chỉ còn ở tính năng activity legacy |
| `estudy-course-schedules-v51` | lịch tuần | thay bằng `sessions` cụ thể trong V6, không chuyển lịch vô hạn |
| `aio-workspace-profile:<actor>` | hồ sơ Teacher/Admin | thay profile chung từ V6 User, không nhập ảnh cũ |
| `aio-tour:v4:<scope>:<account>` | trạng thái tour | giữ cho Learner/Typing |
| `aio-friends-v5` | quan hệ bạn bè | giữ Community (key xác định tại V5.jsx) |
| `estudy-v6-state` | mới | aggregate schemaVersion 6; một commit localStorage cho lệnh nhiều entity; storage + aio-change |

## Các quyết định khác yêu cầu đầy đủ
- Phiên bản khóa là snapshot lồng Sections/Lessons/Blocks, ID logic ổn định; ràng buộc nghiêm hơn: khóa đã ghi danh không sửa **bất kỳ nội dung bài bắt buộc** (kể cả typo), không giảm/tăng sĩ số, đổi giá/ngày/quyền lợi/Final; thêm bài tùy chọn hoặc clone. Clone bỏ PracticeRef và Final; phải chọn đề/lịch mới. Không copy enrollment/order/submission.
- Question và Exam không có entity version riêng: câu được snapshot lúc lưu đề, đề được snapshot khi start; đề từng có lượt/bài giao/được ghim không sửa nội dung, clone thay thế. Stimulus inline text/TTS, chưa kho stimulus riêng. Không có admin retire độc lập.
- Dùng `sessionId`/`requestId` chống nộp trùng; client gửi điểm Typing qua callback, service kiểm range/dataset/context nhưng chưa thể kiểm xác thực câu trả lời như server. Không mô phỏng chống sửa localStorage.
- Resource V6 pin version; kho legacy dùng version theo cả danh mục và tên/từ cũ, không pin từng item; yêu cầu ba quyền CREATE/UPDATE/ARCHIVE cho sửa aggregate legacy để tránh lách quyền. Kho chung V6 công khai qua tab riêng, không tự thêm tất cả vào module SRS cũ.
- Lịch lặp sinh sessions; không lưu rule và không sửa một nhóm rule. Meeting URL chỉ projection UI; hoàn thành buổi không là điểm danh. Không tự nhắc khi browser tắt.
- Tất cả date-time form hiển thị UTC+7; seed tương đối thời gian reset. Một store chỉ đảm bảo tính nhất quán trong một lần ghi đồng bộ, không xử lý race thật nhiều tab.
- Hồ sơ tự học legacy còn dùng email; session login front giữ cấu trúc cũ. Tạo tài khoản mới/reset V6 không dùng dữ liệu thật. Không migrate credentials/đơn/điểm V5.1; reset chỉ V6.
- Độ phủ UI chưa xác nhận runtime do thiếu npm dependencies, Chromium chặn localhost. Xem `TEST-RESULTS.md` và `GAPS.md`.
