# UC-22 — Preview bản nháp (Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`.
Branch: `chatgpt/uc22-draft-preview-20261203`.
Trace: [UC-22](../business/use-cases.md#uc-22--preview), BR-011/037, FR-16,
[contract phối hợp UC-07](chatgpt-pr-prompts.md#12--uc-07-chấm-bài-và-uc-22-preview-thật).

## Biên giới và contract đã phối hợp với UC-07

- GET `/api/v1/studio/courses/{versionId}/lessons/{lessonId}/preview?revision={revision}`.
- POST cùng prefix `/exercises/{exerciseId}/submit`: `{revision, answer}` (CSRF).
  Shape theo UC-07 #27: MCQ `{selectedOptionIds: string[]}`, fill-blank `{answers: string[]}`, typing `{text: string}`.
  Chấm theo version pin trên server, không nhận rubric/points từ client.
- Cả GET/POST: 401 không có actor, 403 thiếu grant `content.create`, 404 không phải owner/lesson/exercise không thuộc resource,
  409 stale revision trước state check, 409 `content.not_editable` nếu không phải Draft/ChangesRequested.
  Locked policy là giả định an toàn theo UC-20, chờ đồng thuận. Không bật assignment chưa có policy.
- `ActivityViewEncoder.cs` cung cấp overload `Encode(id, position, blockType, schemaVersion, payloadJson, exerciseId, evaluatorVersion, answerJson, maxPoints, required)` cho pinned SessionActivity UC-06; overload ContentBlock gọi cùng hàm. Không cần tạo ContentBlock giả hoặc encoder thứ hai. Legacy instruction dùng saved text, không đọc content hiện tại.
- ActivityViewDto là allowlist: id, position, type, schemaVersion, exerciseId, evaluatorVersion, text,
  options(id/text), blankCount, maxPoints, required, error; không truyền raw payload, đáp án, rubric, feedback.
  Block lạ/sai schema thành cảnh báo, không gửi raw JSON. Không thay Studio DTO đặc quyền.
- `ActivityRenderer` nhận DTO an toàn + callback submit, không phụ thuộc Studio, đã dùng cho instruction legacy Learner.
  UC-07/06 cần dùng cùng component cho interactive snapshots.
- Tích hợp trực tiếp `ExerciseEvaluator.Evaluate` và unit tests từ [UC-07 #27](https://github.com/lehs-dev/EStudyV3/pull/27)
  tại head `3d944d39603904826c436442d1e65bbf023420f8` bằng merge parent; không fork evaluator.
  Version v1 theo contract UC-07: NFC + collapse whitespace, giữ dấu/case/punctuation, all-or-nothing.
  Đây là policy đề xuất của UC-07, chưa coi P-13 hoặc P-03 đã được owner duyệt.
  Malformed response trả 400, unsupported schema/rubric trả 409, không lộ feedback trước submit.
  Result sau submit chỉ gồm exerciseId, correct, earnedPoints, maxPoints, feedback, simulated=true.
- Reader EF AsNoTracking, không UnitOfWork/SaveChanges, không gọi learning/session/enrollment/XP services.
  Kiểm quyền + revision + status mỗi request; preview đọc snapshot tại thời điểm query, không lock ghi.

## Kiểm chứng và gate

- Unit: `dotnet test tests/EStudy.Application.UnitTests/EStudy.Application.UnitTests.csproj -c Release --filter FullyQualifiedName~DraftPreviewTests`.
  Kiểm projection ba exercise, không lộ cả field lạ trong prompt/options, 403/404/409 hai endpoint use case,
  chấm đúng/sai bằng evaluator thực cho cả ba type, so với evaluator trực tiếp, không mutate revision/status, malformed response.
- CI baseline `verify` gồm build/test/EF + npm build. Workflow `uc22-preview.yml` chạy SQL Server/Mailpit và Chromium với API thật; `tests/uc22_preview.py` kiểm owner/foreign/stale/locked, ChangesRequested, đúng/sai ba exercise, CSRF, raw response allowlist, block lạ và không có bản ghi learning/engagement trên database fresh trước/sau preview. Chromium kiểm tương tác preview, không giả lập Learner interactive.
- Chưa chạy local .NET/SQL/Chromium: môi trường chat không có SDK và không clone được GitHub.
- [UC-07 phản hồi](https://github.com/lehs-dev/EStudyV3/pull/32#issuecomment-7370968074) đồng ý `selectedOptionIds`/`answers`/`text` và reuse ActivityViewDto/ActivityRenderer sau snapshot. UC-22 xác nhận trên #27. Còn thiếu Learner interactive snapshot/submit và parity Chromium hai luồng ba loại; chưa coi P-13/P-03 được owner duyệt. Kiểm CI đúng head cuối; giữ Draft.
- Baseline có lỗi SQL reorder UC-19, fixture UC-03 và malformed UC-20 được ghi trong verification.md; không sửa ngoài scope.
