# UC-08 — Scoring độc lập và completion contract (Draft)

Base SHA: `6830f277900c284c5d2427775622402dc45ba171`. Branch: `feat/uc08-completion-scoring`.
Nguồn: [UC-08](../business/use-cases.md#uc-08--hoàn-thành-bài), BR-022–029, [P-01/P-03](../architecture/database/policies-rollout.md), [dictionary](../architecture/database/dictionary.md).
Không phải runtime UC-08 hoàn chỉnh. Không sửa migration/model snapshot của UC-06/07/09 đang làm song song.

## Phạm vi hiện tại

- `CompletionScoring.Calculate` là pure domain policy; input là projection nội bộ của **một** session snapshot đã pin và submission do server chấm, không nhận từ client. Không query exercise của version mới. Kiểm tra membership, uniqueness, cap, threshold. Chọn attempt có server AttemptNumber lớn nhất trong các accepted final; sai nhưng hợp lệ (0 điểm) vẫn đủ điều kiện. Optional exercise không bắt buộc và không cộng vào tử/mẫu. Required max=0 vẫn cần final. Instruction hiện không scored; ack/hint/reveal chưa duyệt, không tự thêm.
- Tổng điểm decimal; so sánh earned * 100 >= max * pinned threshold trước làm tròn. ScorePercent chỉ để hiển thị/report, 6 chữ số, midpoint ToEven (giả định kỹ thuật cần xác nhận nếu có chuẩn rounding khác). Max=0: ScorePercent và Passed null. Domain calculation thành công không đồng nghĩa persisted Completed.
- Client CompletionResult chỉ nhận kết quả server đã commit, phân biệt Đã hoàn thành / Chưa đạt / Không có điểm đánh giá; chưa mount khi chưa có HTTP contract. Không dùng score hiển thị để suy ra Passed.

## Contract đề nghị phối hợp UC-06/07/09/13/15 (chưa được các phiên khác xác nhận)

- UC-06/07: full snapshot ordered activities (version/lesson/exercise IDs, Required, MaxPoints, evaluator/schema version). Submit do server cấp AttemptNumber duy nhất theo session+exercise; accepted final có điểm trong cap, immutable. Pending/rejected không đáp ứng required. UC-08 cần đọc snapshot + submissions cùng consistency boundary; không suy luận từ cursor hoặc UI. Input rỗng chỉ hợp lệ nếu snapshot thực sự không có required exercise; legacy thiếu snapshot phải được nhận diện, không complete nhầm.
- UC-09: Complete chỉ từ Active hợp lệ; dùng cùng server clock/idle deadline, pause/resume và Revision concurrency token như submit; không ngầm resume hoặc bypass idle. Completion replay sau terminal phải trả persisted result không evaluate lại. Abandoned không được complete. Không sửa terminal result. Exact lifecycle cần chốt với UC-09.
- HTTP dự kiến `POST /api/v1/sessions/{id}/complete`, CSRF + Learner/ownership/onboarding; request key theo BR-029, expected revision dùng để kiểm tra ghi mới, không làm replay cùng request lỗi stale; cùng key khác business payload -> 409. Không lấy điểm, owner, duration, threshold từ request. Thiếu required -> 409; foreign -> 404. DTO đề nghị sessionId/enrollmentId/courseVersionId/lessonId/completedAt/effectivePassThreshold/earnedPoints/maxPoints/scorePercent/passed/status. Trả persisted DTO cả replay. Cần chốt contract key/fingerprint và revision với UC-07/09 trước khi expose endpoint.
- UC-13: LessonProgress PK (EnrollmentId, LessonId), CourseVersionId khớp pinned enrollment; IsCompleted=true dù Passed=false/null, HasPassed = ever passed, BestScore=max các nonnull ScorePercent, FirstCompletedAt bất biến, LastSessionId theo thứ tự completion đã commit; UpdatedAt và revision. Không ghi khi thiếu required. Read model phân quyền learner, history theo version, không ghi đè score phiên cũ.
- UC-15/SRS: durable completion fact một bản ghi duy nhất theo SessionId (fact ID có thể dùng SessionId), cùng transaction với result/progress. Payload đề nghị sessionId/enrollmentId/learnerId/courseVersionId/lessonId/completedAt/earnedPoints/maxPoints/scorePercent/passed. Không cấp XP trực tiếp từ scorer, không reward check-in, không suy luận perfect từ percent đã round; downstream dedup theo fact ID và ledger business key, logical lesson identity phải có thật trước thưởng xuyên version. SRS chỉ dùng evidence có thật theo policy đã duyệt. Consumer cần xác nhận schema; chưa tạo bảng/event dispatcher khi chưa thống nhất.
- Persistence: một transaction owner, serialize complete/submit/lifecycle qua Session Revision + concurrency/lock theo thống nhất; unique result/fact theo SessionId; progress unique theo enrollment/lesson và conflict xử lý cả concurrent retake khác session. Khi conflict clear tracked state và đọc winner đã commit trước replay; không trả success trước commit. Failure ghi progress hoặc fact phải rollback cả session/result. Migration phối hợp một owner, không hand-edit generated snapshot.

## Verification / acceptance matrix

| Case | Evidence hiện tại |
|---|---|
| Thiếu required; wrong hợp lệ; latest correct→wrong; pending mới hơn; optional; weighted | xUnit CompletionScoringTests |
| 79.9999999% display 80 nhưng fail; exact 80 pass; max 0 null; threshold pin | xUnit CompletionScoringTests |
| Snapshot invalid (foreign, duplicate, cap, threshold) | xUnit CompletionScoringTests |
| Fail vẫn persisted Completed; concurrent same/different key; replay; 1 fact | Chưa có runtime SQL/HTTP |
| Rollback progress/fact failure; foreign deny; historical version giữ kết quả | Chưa có runtime SQL/HTTP |
| E2E enroll/start → answer → complete → progress/reload | Chưa có submit/lifecycle tích hợp |

Focused command: `dotnet test tests/EStudy.Domain.UnitTests/EStudy.Domain.UnitTests.csproj -c Release --filter FullyQualifiedName~CompletionScoringTests`.
CI existing verify workflow chạy restore/build/test, EF pending migration check, npm ci/build. Local environment không có dotnet/docker, git clone không DNS; chưa chạy focused/full/E2E tại thời điểm ghi. Chờ kết quả Actions trên head thực tế; xanh scoring độc lập không đủ Ready. FR-07 vẫn Planned.
