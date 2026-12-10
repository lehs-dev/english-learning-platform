# Route map V6.1

React hash router giữ nguyên pathname `/` cho Guest/Student/Teacher và `/admin` cho Admin. Hash trong bảng tính từ `#`. Mọi route doanh nghiệp đang mount là component V6, code portal/checkout cũ chỉ tham chiếu. Không phải REST endpoint.

| Route | Actor | Component / trạng thái | Mapping cũ |
|---|---|---|---|
| `/`, `/landing` | Guest | Landing51; trial gõ câu không ghi XP; login/register | giữ |
| `/` | Student | Home, CourseCards projection V6 | giữ |
| `/chao-mung` | Student mới hoặc tự mở lại từ Cài đặt | Onboarding61; guard first-login theo account ID, draft local | nâng cấp |
| `/go-cau/*` | Student | Typing/TypingStudio, XP self-study | giữ |
| `/tu-vung/*` | Student | Vocabulary, SRS; mở OwlAssistant để tra từ | giữ |
| `/tu-dien?q=<word>` | Student | Alias về `/` và mở Drawer tra từ của Cú EStudy; không còn màn độc lập | thay thế |
| `/ngu-phap/*`, `/phat-am/*` | Student | Grammar, IPA | giữ |
| `/luyen-dich-thuat/*`, `/video/*` | Student | Translation, Videos | giữ |
| `/lo-trinh/*` | Student | Roadmap; link kiểm tra vào engine V6 | giữ/adapter |
| `/ban-be`, `/@*` | Student | Friends, Community | giữ |
| `/giao-vien?tab=teachers` | Guest/Student | TeacherDirectory | mặc định hub |
| `/giao-vien?tab=courses&teacher=<userId>` | Guest/Student | Catalog | filter ID, không email; link directory mới |
| `/giao-vien?tab=library` | Guest/Student | SharedLibrary, free | mới |
| `/giao-vien?tab=mine` | Student | enrollment own (kể cả revoked) | giữ |
| `/khoa-hoc` | Guest/Student | Catalog | alias cũ |
| `/khoa-hoc/<courseId>` | Guest/Student | CourseDetail; published hoặc own history | giữ |
| `/khoa-hoc/<courseId>/<logicalLessonId>` | Student active + canLearn | CourseLesson; 403/404 | route cũ giữ cấu trúc, một số lesson ID seed khác |
| `/giao-vien?tab=practice`, `/danh-gia`, `/danh-gia/<examId>` | Student | LearnerExams; own attempts | alias |
| `/giao-vien?tab=tasks`, `/bai-duoc-giao`, `/bai-duoc-giao/<recipientId>` | Student | LearnerAssignments; own recipient history | alias, ID mới |
| `/giao-vien?tab=schedule` | Student | Schedules Student | giữ |
| `/giao-vien?tab=qa`, `tickets`, `notifications` | Student | Threads, Tickets, Notifications | mới |
| `/thanh-toan`, `/thanh-toan/<orderId>`, `/cai-dat?tab=payments` | Student | OrderList own | alias |
| `/hoat-dong`, `/cai-dat?tab=activity` | Student | Activity legacy self-study | giữ; V6 exam history ở practice |
| `/cai-dat?tab=profile` | Student | Settings, tên cập nhật User V6 | giữ |
| `/phap-ly/*` | Student | Legal CMS | giữ |
| `/teacher?tab=<id>` | Teacher active | TeacherStudio; route learner khi Teacher login được đưa vào studio | thay workspace cũ |
| `/admin#/ <id>` (không có khoảng trắng) | Admin active | AdminPortal; menu và route guard theo permission | portal riêng |

Teacher tabs: `overview`, `courses`, `resources`, `bank`, `exams`, `students`, `assignments`, `schedule`, `qa`, `reports`, `notifications`, `profile`.

Admin tabs: `overview`, `users`, `accounts`, `roles`, `resources`, `cms`, `review`, `courses`, `enrollments`, `schedule`, `results`, `orders`, `tickets`, `reports`, `audit`, `profile`. Ví dụ `http://localhost:5173/admin#/orders`. Permission xem chi tiết ở `PERMISSION-MATRIX.md`. Không có route CRUD lẻ cho mỗi modal; CRUD dùng action repository.

Legacy course deep link `/khoa-hoc/paid-a2/office`, `/khoa-hoc/daily/daily-1` không migrate lesson ID, báo 404. Xem khóa tại `/khoa-hoc/paid-a2`, `/khoa-hoc/daily`. Với localStorage cũ dùng origin riêng/seed mới. Không đánh đồng route legacy và dữ liệu nghiệp vụ đã chuyển đổi.

## Bổ sung V6.2 (self-study)

| Entry hash | Nội dung |
|---|---|
| `#/go-cau`, `#/go-cau/<packId>`, `#/go-cau/<packId>/<lessonId>` | Danh mục, bộ và bài gõ; ví dụ `#/go-cau/van-phong/bai-1` |
| `#/tu-vung`, `#/tu-vung?tab=cua-toi`, `#/tu-vung/chu-de-travel`, `#/tu-vung/review` | Danh mục, bộ cá nhân, SRS |
| `#/ngu-phap`, `#/ngu-phap/a1-articles` | Chủ điểm và bài thực hành |
| `#/phat-am`, `#/phat-am/i-long` | Bảng âm và luyện âm |
| `#/luyen-dich-thuat`, `#/luyen-dich-thuat/tung-cau`, `#/luyen-dich-thuat/bai-doc/a-change-at-work` | Đọc hiểu, dịch theo bộ câu, bài đọc |
| `#/video`, `#/video?tab=cua-toi`, `#/video/at-the-cafe-estudy` | Catalogue, link cá nhân và clip nội bộ |
| `#/tu-dien?q=book` | Alias cũ mở drawer cú; không có mục sidebar riêng |
| `#/lo-trinh` | Tiến độ bộ câu theo level; không phải tiến độ hoàn thành chứng chỉ |

Tất cả module yêu cầu Student active và onboarding xong; mode/phiên là state nội bộ. Đổi trang và quay lại cùng bài + mode sẽ tìm phiên chưa hoàn thành theo tài khoản. URL legacy thiếu ID học liệu hiển thị empty state. Chi tiết nghiệp vụ mới xem `V6.2-SELF-STUDY.md`.
