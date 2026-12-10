# Sơ đồ tuần tự nghiệp vụ

Route dưới đây tương đối với `/api/v1`. Ngoài sơ đồ đăng ký, bước lấy CSRF được lược khỏi các POST để dễ đọc. Helper frontend lấy token kèm cookie trước mỗi lệnh ghi. `academic.*`, `learning.*` và `engagement.*` là schema SQL. [Tham chiếu API](API-REFERENCE.md) · [Use Cases](USE-CASES.md)

## 1. Đăng ký và đăng nhập · UC-02

```mermaid
sequenceDiagram
    actor G as Guest
    participant UI as App / Auth
    participant API as AcademicEndpoints
    participant AC as AcademicAccounts / Identity
    participant DB as SQL Server
    G->>UI: Đăng ký email giả và mật khẩu
    UI->>API: GET /auth/csrf
    API-->>UI: Token và cookie CSRF
    UI->>API: POST /auth/demo-register với CSRF
    API->>AC: RegisterAsync
    AC->>DB: Tạo AspNetUsers với hash, AccountStates và academic.Learners
    AC-->>UI: 204
    UI->>API: GET /auth/csrf
    UI->>API: POST /auth/demo-login với portal web hoặc admin
    API->>AC: LoginAsync kiểm mật khẩu, trạng thái và cổng
    AC->>DB: Đọc Identity và AccountStates
    alt Hợp lệ
        API-->>UI: 204 và cookie Identity
        UI->>API: GET /auth/demo-account
        API-->>UI: id, name, email, kind
        UI-->>G: Mở workspace đúng vai trò
    else Bị từ chối
        API-->>UI: 401 academic.invalid_credentials
    end
```

Email demo được đánh dấu xác nhận trong transaction đăng ký. Cổng Admin dùng tài khoản seed.

## 2. Hoàn thành onboarding · UC-03

```mermaid
sequenceDiagram
    actor L as Learner
    participant UI as Learner / Onboarding61
    participant API as AcademicEndpoints
    participant S as AcademicStudy
    participant DB as SQL Server
    UI->>API: GET /demo/home
    API-->>UI: preferences.onboarded = false
    loop Sáu bước thiết lập
        L->>UI: Chọn giá trị và chuyển bước
        UI->>UI: Lưu nháp localStorage theo tài khoản
    end
    L->>UI: Bắt đầu học
    UI->>API: POST /demo/profile
    API->>S: SavePreferencesAsync từ actor cookie
    S->>DB: Transaction lưu Academic profile và LearningProfiles
    API-->>UI: 204
    UI->>UI: Xóa nháp đã gửi
    UI->>API: GET /demo/home
    API-->>UI: Hồ sơ và kế hoạch ngày
```

## 3. Bắt đầu phiên tự học · UC-05

```mermaid
sequenceDiagram
    actor L as Learner
    participant UI as Runner
    participant API as AcademicEndpoints
    participant S as AcademicStudy
    participant C as AcademicCatalog / nguồn SQL
    participant DB as SQL Server
    L->>UI: Chọn chế độ và Bắt đầu luyện
    UI->>API: POST /demo/sessions
    API->>S: StartAsync(actor, activityId, mode, intent...)
    S->>DB: Transaction, lock Learner, kiểm hồ sơ và phiên gần nhất
    alt Có phiên khớp và resume được phép
        S-->>API: Projection phiên đang học
    else Tạo phiên
        S->>C: Tải học liệu đã cấu hình hoặc dựng nhóm từ khả dụng
        C-->>S: Snapshot activity và item
        S->>DB: INSERT academic.Sessions và commit
        S-->>API: Projection của phiên mới
    end
    API-->>UI: 200 với session, items, index
```

## 4. Nộp đáp án, chấm điểm và cộng XP · UC-05

```mermaid
sequenceDiagram
    actor L as Learner
    participant UI as Runner
    participant API as AcademicEndpoints
    participant S as AcademicStudy
    participant DB as SQL Server
    loop Từng câu hoặc mục
        L->>UI: Kiểm tra đáp án hoặc tự xác nhận
        UI->>API: POST /demo/sessions/{id} action=answer
        API->>S: UpdateAsync theo actor và id
        S->>DB: Lock và đọc snapshot thuộc Learner
        S->>S: Chấm item, tính hiệu lực gợi ý, ghi answer
        S->>DB: Lưu Payload phiên
        API-->>UI: session, changed, xpGranted
    end
    L->>UI: Tiếp tục sau mục cuối
    UI->>API: POST /demo/sessions/{id} action=finish
    API->>S: Kiểm đủ mục, tính kết quả và khóa nguồn XP
    alt Hoàn thành và đủ điều kiện nhận lần đầu
        S->>DB: Cập nhật phiên và INSERT engagement.XpLedger cùng transaction
    else Đã nhận thưởng hoặc không đủ điều kiện
        S->>DB: Lưu kết quả nếu đây là lần chốt đầu
    end
    API-->>UI: Kết quả cuối, xpGranted là 20 hoặc 0
    UI->>API: GET /demo/home
```

Nếu gửi lại cùng đáp án hoặc nộp vào phiên đã kết thúc, server phản hồi trạng thái hiện tại với `changed=false`. Trong `Test`, kết quả có điểm được ẩn cho đến khi hoàn thành.

## 5. Ôn từ bằng SRS · UC-07

```mermaid
sequenceDiagram
    actor L as Learner
    participant UI as Từ vựng / Runner
    participant API as AcademicEndpoints
    participant S as AcademicStudy / ReviewSchedule
    participant DB as SQL Server
    UI->>API: GET /demo/home
    API-->>UI: saved, srs, dueWords, calculatedAt
    UI->>API: POST /demo/sessions với tu-vung/review, mode review, wordIds
    API->>S: Kiểm tập từ đến hạn, tạo snapshot hoặc tiếp tục
    L->>UI: Lật thẻ và tự đánh giá
    UI->>API: POST /demo/sessions/{id} action=answer với rating
    API->>S: Recheck DueAt trước khi áp dụng P-05/v1
    alt Thẻ vẫn hợp lệ
        S->>DB: Lưu lịch kho từ, answer và grant +2 nếu đủ điều kiện
        API-->>UI: 200 điểm null cho thẻ
    else Thẻ đã ôn hoặc bỏ lưu
        API-->>UI: 400 academic.invalid
    end
    UI->>API: POST /demo/sessions/{id} action=finish khi đủ mục
    API-->>UI: Kết quả tự xác nhận, không cộng thêm XP
```

## 6. Hoàn thành nhóm từ giáo trình · UC-08

```mermaid
sequenceDiagram
    actor L as Learner
    participant UI as CurriculumPanel / Runner
    participant V3 as CurriculumUseCases / SqlCurriculumStore
    participant S as AcademicStudy
    participant DB as SQL Server
    L->>UI: Chọn giáo trình
    UI->>V3: POST /curriculum-enrollments
    V3->>DB: Lưu lựa chọn phiên bản đang hoạt động
    UI->>V3: GET /curricula/{versionId}/chapters/{chapterId}/items/{itemId}/launch
    V3-->>UI: target.vocabularyGroupId
    UI->>S: GET /demo/curriculum-vocabulary/{groupId}
    S->>DB: Kiểm nhóm thuộc lựa chọn, đọc từ SQL
    UI->>S: POST /demo/sessions với tu-vung/giao-trinh-{groupId}
    S->>DB: Ghim snapshot của nhóm
    loop Từng mục từ
        UI->>S: POST /demo/sessions/{id} action=answer
    end
    UI->>S: POST /demo/sessions/{id} action=finish
    S->>DB: Lưu hoàn thành, cấp XP nếu chưa có nguồn nhóm
    UI->>V3: GET /curricula/{versionId}
    V3->>DB: Đọc phiên nhóm từ đã hoàn thành
    V3-->>UI: isCompleted và hasPassed
```

## 7. Ghi danh và học khóa V3 · UC-09, UC-10

```mermaid
sequenceDiagram
    actor L as Learner
    participant UI as CourseDetail / CourseSession
    participant API as Program.cs
    participant V3 as EnrollmentUseCases / SessionUseCases
    participant DB as SQL Server
    UI->>API: GET /catalog/{id}
    API-->>UI: CoursePreview
    L->>UI: Ghi danh miễn phí
    UI->>API: POST /enrollments
    API->>V3: EnrollAsync
    V3->>DB: Kiểm publication và lưu Enrollment theo phiên bản
    L->>UI: Mở bài học
    UI->>API: POST /sessions với enrollmentId, lessonId, mode và requestKey
    API->>V3: StartAsync
    V3->>DB: Ghim bài và SessionActivities, lưu phiên
    opt Hướng dẫn yêu cầu xác nhận
        UI->>API: POST /sessions/{id}/instructions/{blockId}/acknowledge
    end
    UI->>API: POST /sessions/{id}/answers với revision và requestKey
    V3->>DB: Lưu AnswerSubmission đã chấm
    UI->>API: POST /sessions/{id}/complete với revision và requestKey
    V3->>DB: Commit kết quả, tiến độ và XP đủ điều kiện
    UI->>API: GET /sessions/{id}/result
    API-->>UI: CompletionResultDto
```

## 8. Teacher tạo khóa và gửi duyệt · UC-11

```mermaid
sequenceDiagram
    actor T as Teacher
    participant UI as StaffPortal / Studio
    participant API as Program.cs
    participant C as CourseUseCases / CourseVersion
    participant DB as SQL Server
    T->>UI: Tạo khóa học
    UI->>API: POST /studio/courses
    API->>C: Kiểm quyền Create và tạo Draft
    C->>DB: Lưu phiên bản và section mặc định
    UI->>API: POST /studio/courses/{id}/lessons
    C->>DB: Lưu bài và hướng dẫn với revision mới
    UI->>API: POST /studio/courses/{id}/lessons/{lessonId}/exercises
    C->>DB: Lưu block và bài tập gõ câu
    T->>UI: Gửi duyệt
    UI->>API: POST /studio/courses/{id}/submit
    API->>C: Kiểm nội dung, trạng thái, quyền, revision
    C->>DB: Tạo ReviewRequest và chuyển InReview
    API-->>UI: CourseDto với trạng thái Chờ duyệt
```

## 9. Admin duyệt và xuất bản · UC-12

```mermaid
sequenceDiagram
    actor A as Admin
    actor G as Guest
    participant UI as React / StaffPortal hoặc Catalog
    participant API as Program.cs
    participant V3 as AdminReviewQueue / CourseUseCases
    participant DB as SQL Server
    A->>UI: Kiểm duyệt khóa và Xem hồ sơ
    UI->>API: GET /admin/courses/queue
    UI->>API: GET /admin/courses/{id}/review-detail với revision và requestId
    API->>V3: Đọc hồ sơ duyệt
    V3->>DB: Đọc phiên bản và lượt duyệt mới nhất
    A->>UI: Duyệt khóa học
    UI->>API: POST /admin/courses/{id}/approve
    V3->>DB: Chốt ReviewRequest và trạng thái Approved
    UI->>API: GET /admin/courses/queue rồi review-detail
    A->>UI: Xuất bản khóa học
    UI->>API: POST /admin/courses/{id}/publish với expectedActiveVersionId
    V3->>DB: Đóng cửa sổ cũ nếu có, tạo Publications mới và ghi audit
    G->>UI: Mở danh mục
    UI->>API: GET /catalog
    API-->>UI: Phiên bản đã xuất bản đang mở
```

## 10. Teacher giao bài và theo dõi kết quả · UC-13

```mermaid
sequenceDiagram
    actor T as Teacher
    actor L as Learner
    participant UI as StaffPortal / CourseHub / Runner
    participant API as AcademicEndpoints
    participant S as AcademicStaff / AcademicStudy
    participant DB as SQL Server
    T->>UI: Chọn Learner, bài tự học và hạn
    UI->>API: POST /teacher/demo/assignments
    API->>S: CreateAssignmentAsync
    S->>DB: Xác minh ghi danh Active và phạm vi Teacher
    S->>DB: INSERT academic.Assignments theo requestId
    L->>UI: Mở Bài được giao
    UI->>API: GET /demo/assignments
    API-->>UI: Bài, hướng dẫn, hạn và trạng thái
    L->>UI: Làm bài tự học
    UI->>API: POST /demo/sessions và POST /demo/sessions/{id}
    S->>DB: Lưu phiên, kết quả và thời điểm chốt
    T->>UI: Xem lại Giao bài hoặc Báo cáo
    UI->>API: GET /teacher/demo
    S->>DB: Đọc assignment, roster và phiên khớp activity key
    API-->>UI: Trạng thái và phần trăm theo lần hoàn thành đầu tiên khớp
```
