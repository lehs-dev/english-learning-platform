# ERD logical đề xuất (.NET / SQL Server)

Không có database thật. Store V6 là aggregate JSON; `DATA-DICTIONARY.md` phân biệt trường thực hiện và chuẩn hóa đích. Một số ID logic của lesson/block giữ qua phiên bản, SQL cần PK vật lý khác với logical key. Các bảng nối/snapshot có thể chuẩn hóa ở backend; không coi là schema EStudyV3 đã xác minh.

## Identity và quản trị
```mermaid
erDiagram
 USER ||--o{ USER_ROLE : assigned
 ROLE ||--o{ USER_ROLE : assigned
 ROLE ||--o{ ROLE_PERMISSION : grants
 PERMISSION ||--o{ ROLE_PERMISSION : defines
 USER ||--o{ AUDIT_LOG : acts
 USER ||--o{ NOTIFICATION : receives
 USER ||--o{ SITE_CONFIG_VERSION : authors
```

## Course và học liệu
```mermaid
erDiagram
 USER ||--o{ COURSE : owns
 COURSE ||--o{ COURSE_VERSION : revisions
 COURSE_VERSION ||--o{ COURSE_REVIEW : reviewed
 COURSE_VERSION ||--o{ SECTION : contains
 SECTION ||--o{ LESSON : contains
 LESSON ||--o{ CONTENT_BLOCK : contains
 USER o|--o{ RESOURCE : authors
 RESOURCE ||--o{ RESOURCE_VERSION : versions
 RESOURCE_VERSION o|--o{ CONTENT_BLOCK : pinned
 USER ||--o{ ENROLLMENT : student
 COURSE ||--o{ ENROLLMENT : enrols
 ENROLLMENT ||--o{ ENROLLMENT_EVENT : changes
 ENROLLMENT ||--o{ LESSON_PROGRESS : tracks
 ENROLLMENT ||--o| COURSE_COMPLETION : completes
 COURSE_VERSION ||--o{ COURSE_COMPLETION : awarded
 ENROLLMENT o|--o{ LEARNING_SESSION : activity
```

## Assessment, assignment, lịch và hỗ trợ
```mermaid
erDiagram
 USER ||--o{ QUESTION : owns
 USER ||--o{ EXAM : owns
 COURSE o|--o{ EXAM : scope
 EXAM ||--o{ EXAM_QUESTION_SNAPSHOT : contains
 QUESTION o|--o{ EXAM_QUESTION_SNAPSHOT : derived
 EXAM ||--o{ EXAM_ATTEMPT : attempts
 USER ||--o{ EXAM_ATTEMPT : student
 EXAM_ATTEMPT ||--o{ ATTEMPT_ANSWER : records
 EXAM ||--o{ ATTEMPT_ALLOWANCE : grants
 COURSE ||--o{ ASSIGNMENT : assigned
 ASSIGNMENT ||--o{ ASSIGNMENT_RECIPIENT : audience
 ENROLLMENT ||--o{ ASSIGNMENT_RECIPIENT : eligible
 ASSIGNMENT_RECIPIENT ||--o{ SUBMISSION : submits
 LEARNING_SESSION o|--o| SUBMISSION : evidence
 EXAM_ATTEMPT o|--o| SUBMISSION : evidence
 COURSE ||--o{ SCHEDULE_SESSION : schedules
 ENROLLMENT ||--o{ QUESTION_THREAD : asks
 QUESTION_THREAD ||--o{ THREAD_MESSAGE : contains
```

## Giao dịch & ticket
```mermaid
erDiagram
 USER ||--o{ ORDER : purchases
 COURSE ||--o{ ORDER : sold
 COURSE_VERSION ||--o{ ORDER : price_snapshot
 ORDER ||--o{ TRANSACTION : ledger
 ORDER o|--o{ ENROLLMENT_EVENT : grant_or_revoke
 USER ||--o{ SUPPORT_TICKET : reports
 COURSE o|--o{ SUPPORT_TICKET : relates
 ORDER o|--o{ SUPPORT_TICKET : relates
 SUPPORT_TICKET ||--o{ TICKET_EVENT : history
```

Course.publishedVersionId FK phải thuộc Course; Resource.publishedVersionId thuộc Resource; CourseVersion.finalExamId phải thuộc đúng Course. Quan hệ vật lý phụ thuộc lựa chọn schema snapshot cho đề: demo dùng JSON đóng băng, backend có thể tách ExamVersion, QuestionVersion, StimulusVersion và AttemptSkillResult mà vẫn giữ semantics. Không cần các bảng tùy chọn này để chạy V6. ScheduleRule chưa lưu riêng; recurrence sinh các session hữu hạn. Không có bảng doanh thu tổng cứng.
