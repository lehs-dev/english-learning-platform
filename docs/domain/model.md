# Strategic & Tactical Domain Model

## Context map
Core: Content Authoring (upstream published snapshot) → Learning & Assessment → Knowledge Retention. Supporting: Catalog & Discovery reads publication; Engagement consumes valid learning events; Governance owns reports/review policy; Generic: Identity & Access, Media. Learner, Teacher và Admin dùng workspace riêng. Creator thuộc baseline M0. Dùng chung solution và DB, với hợp đồng rõ giữa các module.

| Aggregate root (target) | Entity/VO | Commands / invariants |
|---|---|---|
| Course | CourseId, ownership | CreateVersion, AssignContributor; stable logical identity |
| CourseVersion | Section, Lesson, ContentBlock, Exercise; Title, Level | Add/reorder, Submit, Approve, Return, Publish; no self review/illegal edits |
| Publication | VersionId | Switch, Unpublish; one active version |
| Enrollment | UserId, CourseVersionId | Enroll, Withdraw, Complete. Ghi danh duy nhất theo Learner và version, giữ CourseVersion đã pin. |
| LearningSession | Submission, Score, Accuracy, Settings | Start, Submit, Pause, Resume, Complete; no terminal mutation, idempotency |
| LearnerVocabulary | ReviewSchedule, RecallRating | RecordReview, Suspend; unique entry per learner |
| ExperienceAccount | XpTransaction, ExperiencePoints | Award, Reverse; ledger/source uniqueness |
| LearningStreak | StudyDay | RecordDay, Reset; timezone policy |
| Role | PermissionCode | Grant/Revoke with delegation invariants; last admin cross aggregate |
| ModerationReport | ReviewNote | Assign, Resolve, Dismiss; reason/audit |

Trên main `6830f277`, CourseVersion dùng logical CourseId, Number=1 và root Revision. Section, Lesson, ContentBlock và Exercise đã lưu ở SQL Server. Đọc và ghi ở trong aggregate với private state. Separate Course identity và publication lifecycle đầy đủ là target. ReviewSchedule là policy thuần trên main, phía #48/#33 mở rộng bank và review log. Identity dùng ASP.NET Core Identity và current DB grants. [Runtime status](../delivery/uc-status.md)

```mermaid
erDiagram
 USER ||--o{ USER_ROLE : has
 ROLE ||--o{ USER_ROLE : grants
 ROLE ||--o{ ROLE_PERMISSION : contains
 USER ||--o{ COURSE : creates
 COURSE ||--o{ COURSE_VERSION : versions
 COURSE_VERSION ||--o{ SECTION : contains
 SECTION ||--o{ LESSON : contains
 LESSON ||--o{ CONTENT_BLOCK : contains
 CONTENT_BLOCK ||--o| EXERCISE : defines
 COURSE_VERSION ||--o{ ENROLLMENT : pins
 USER ||--o{ ENROLLMENT : enrolls
 ENROLLMENT ||--o{ LEARNING_SESSION : starts
 LESSON ||--o{ LEARNING_SESSION : practices
 LEARNING_SESSION ||--o{ ANSWER_SUBMISSION : records
 EXERCISE ||--o{ ANSWER_SUBMISSION : answers
 USER ||--o{ LEARNER_VOCABULARY : owns
 VOCABULARY_ENTRY ||--o{ LEARNER_VOCABULARY : references
 LEARNER_VOCABULARY ||--o{ REVIEW_LOG : records
 USER ||--o{ XP_TRANSACTION : earns
 COURSE_VERSION ||--o{ REVIEW_REQUEST : undergoes
```

## Teacher-guided learning (đề xuất)

Catalog khám phá Public Teacher Profile và Teacher Offering được phép hiển thị từ tài khoản Teacher active. Offering gắn Teacher với logical Course trong phạm vi được cấp. Guided enrollment dùng lại Enrollment và pin CourseVersion. Learning Relationship lưu sự chấp thuận và trạng thái quan hệ gia sư cho Enrollment. Teacher đọc projection tối thiểu với điều kiện đồng thời có quyền hiện hành và quan hệ đang hợp lệ. Học qua Teacher dùng chung LearningSession, evaluator và Progress.

Teacher Partnership là luồng Identity cấp một Teacher account riêng. Course ownership, Admin assignment và review provenance là các quan hệ phục vụ authoring và governance. Authority Teacher xem tiến độ cá nhân phát sinh từ Learning Relationship và permission theo scope đã duyệt. Các entity guided dưới đây là mô hình logic đề xuất, với quyết định dữ liệu và lifecycle cần review trước migration. [ADR-0002](../architecture/decisions/0002-teacher-guided-learning.md)

```mermaid
erDiagram
 TEACHER_ACCOUNT ||--o| PUBLIC_TEACHER_PROFILE : publishes
 TEACHER_ACCOUNT ||--o{ TEACHER_OFFERING : guides
 COURSE ||--o{ TEACHER_OFFERING : offers
 TEACHER_OFFERING ||--o{ LEARNING_RELATIONSHIP : records
 ENROLLMENT ||--o{ LEARNING_RELATIONSHIP : scopes
 COURSE_VERSION ||--o{ ENROLLMENT : pins
 ENROLLMENT ||--o{ LEARNING_SESSION : starts
```

## Ranh giới mở rộng Phase 2

Curriculum và Daily Plan tham chiếu nội dung đã publish. Progress và task state lấy từ committed learning facts. Vocabulary collections nhóm canonical senses và cùng dùng một bank mỗi Learner. Assignment giữ nguồn gốc Learning Relationship và dùng Session/Result hiện có. Assessment pin phiên bản theo purpose. Social và privacy dùng projections có scope riêng khi policy được duyệt. [Domain/ERD impact](../architecture/database/erd.md#9-phase-2-domain-và-schema-impact)

## Exercise engine (target)
Registry per type: authoring schema + public prompt projection + answer schema + deterministic evaluator + feedback + completion rule. Instruction block not scored. MCQ uses option IDs, fill-blank accepted answers, typing normalized text, word ordering sequence IDs; matching, writing, speaking, translation later. AI open-answer assessment thuộc phần kiến trúc hoãn trong M0–M7. Never expose hidden correct answers in GET learning payload. Score denominator required scored exercises; unscored instruction ignored; max=0 means no assessment (Passed nullable). Hint/reveal recorded and scoring policy versioned. Store content JSON schema version + relational keys, validate before publish; no executable creator scripts. Avoid mega Aggregate; if course large split lesson draft editing and validate publication snapshot atomically.
