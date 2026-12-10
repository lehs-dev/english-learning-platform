# Workflows / Event Storming

Các transition dưới đây mô tả target theo [BR/AUTH](rules.md) và [authorization](authorization.md). Xem [trạng thái runtime](../delivery/uc-status.md) theo UC.

## Content lifecycle

```mermaid
stateDiagram-v2
 [*] --> Draft
 Draft --> InReview: submit and open review round
 InReview --> ChangesRequested: return with reason
 ChangesRequested --> InReview: resubmit and open new round
 InReview --> Approved: approve current round and revision
 Approved --> Published: independently publish
```

Published snapshot bất biến. Clone giữ logical course/lesson identity theo objective rule, cấp physical IDs mới và tạo Draft riêng. Active publication là phân phối tách khỏi nội dung version. Ordinary supersession chuyển active publication atomically và giữ version cũ cho enrollment hiện tại. Emergency takedown dùng access-block state, chặn access và learning mutations theo BR-016, giữ results/history và cần resolution riêng. Version revision là concurrency token và client gửi expected revision. Return ghi reason vào closed review round, resubmit lưu round mới.

## Learning lifecycle

```mermaid
stateDiagram-v2
 [*] --> Active: start if enrollment and version allow
 Active --> Paused: explicit pause or idle deadline
 Paused --> Active: explicit resume and reset activity anchor
 Active --> Completed: all required activities satisfied
 Active --> Abandoned: explicit abandon
 Paused --> Abandoned: explicit abandon
```

Mỗi enrollment + lesson có tối đa một Active/Paused session. Start/retry có intent tương thích có thể trả session đang mở. Cùng request key và fingerprint dùng replay policy, khác payload trả 409. Current authorization, version access và idle guard áp dụng trước kết quả tương ứng. Session snapshot pin mode/settings, cursor, activity, evaluator/scoring và threshold. Replay không làm mới active time. Retake là session mới sau explicit abandon hoặc terminal state và giữ history cũ.

Study/Practice trả feedback theo attempt, Test chỉ ACK trước Complete. Required instruction cần acknowledge, scored activity bắt buộc cần final result. Completed giữ kết quả bất biến và độc lập Passed. Xem [mode và scoring contract](rules.md#learning-modes-evaluator-và-scoring).

## Moderation lifecycle

```mermaid
stateDiagram-v2
 [*] --> Open: intake and request key
 Open --> Assigned: assign a scoped moderator
 Assigned --> Assigned: investigate or reassign with audit
 Assigned --> Resolved: authorized assignee resolves
 Assigned --> Dismissed: authorized assignee dismisses
```

Scope áp dụng trước queue count/filter/page và kiểm lại ở mỗi mutation. Terminal outcome bất biến. Emergency unpublish đi qua use case riêng với grant, reason và audit riêng. Xem [BR-048–052](rules.md#governance).

## Event storming table (target)

| Actor / command | Aggregate | Fact | Reaction/read model |
|---|---|---|---|
| Guest Register | Account | UserRegistered | Xác minh email và Learner account |
| Learner FinishOnboarding | LearningProfile | OnboardingCompleted | Daily plan |
| Admin ApproveTeacherPartnership | TeacherApplication | TeacherAccountProvisioned | In-app notification của Learner gốc |
| Learner ActivateTeacher | TeacherAccount | TeacherAccountActivated | Teacher sign-in eligible |
| Teacher CreateCourse | Course | CourseCreated | Studio list |
| Teacher SubmitForReview | CourseVersion | ContentSubmitted | Admin review round queue |
| Admin RequestChanges | ReviewRound | ChangesRequested | Teacher xem reason |
| Admin Approve | ReviewRound | ContentApproved | Ready to publish |
| Admin Publish | Publication | CoursePublished | Public catalog |
| Learner Enroll | Enrollment | LearnerEnrolled | Progress init |
| Learner SubmitAnswer | LearningSession | AnswerSubmitted | Mode-specific response, analytics source |
| Learner CompleteLesson | LearningSession | LessonCompleted | Result, progress và consumers của committed fact |
| Learner RateRecall | LearnerVocabulary | VocabularyReviewed | Review queue và due XP eligibility |
| Learner AchieveGoal | DailyActivity | DailyGoalReached | First-goal XP eligibility |
| Admin GrantRole | RoleAssignment | RoleGranted | Audit và authorization invalidation |
| Admin ResolveReport | ModerationReport | ReportResolved | Governance log |

Tên fact trong bảng mô tả nghiệp vụ. Durability và publish contract theo consumer thực tế. Các projections dùng committed facts, không dựa vào lời gọi client.

## Transaction policy

Completion commit result, version-scoped progress và unique completion fact trước success. Các consumers của XP/daily goal/vocabulary dùng committed facts và source keys idempotent. Nếu cùng transaction, xử lý failure nguyên tử. Nếu asynchronous projection, ghi trạng thái pending thích hợp và có reconciliation. SRS commit schedule và review log atomically. Outbox chỉ thêm khi cần durable external work, với bounded retries, dead-letter và consumer dedup. External effects chạy sau commit.

Security mutations serialize cùng current authority, post-state và audit. Partnership approval commit decision, separate account, in-app notification và audit cùng transaction. Activation consume grant cùng password setup và state change. Publication switch/activation policy commit dữ liệu và audit atomically.

## Edge cases

- Return thiếu reason, self-review/publish và stale revision đều fail closed theo scope và state.
- Offline retry dùng original key. Fingerprint khác trả 409. DB failure giữ kết quả cũ và không trả success.
- Timezone và goal update có hiệu lực study day kế tiếp. SRS due tính theo UTC server.
- AI runtime hoãn M0–M7. Xem [thiết kế tương lai](../architecture/database/policies-rollout.md#54-ai--deferred-architecture-only-approved).
