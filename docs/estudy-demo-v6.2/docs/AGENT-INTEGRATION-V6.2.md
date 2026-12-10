# Agent handoff — tích hợp tự học vào EStudy chính

**Trạng thái:** đặc tả đề xuất dựa trên V6.2, không phải API đã tồn tại. Repo backend EStudy chính chưa được cung cấp; không suy đoán bảng hoặc controller hiện tại. Đọc `V6.2-SELF-STUDY.md` và test trước khi port. Giữ UI V6.1/V6.2, dùng service của dự án chính cho auth, persistence và permission; không copy localStorage làm DB thật.

## 1. Contract cốt lõi đang có trong JS

```ts
type Module = 'Typing'|'Vocabulary'|'Grammar'|'Pronunciation'|'Reading'|'Video';
type ItemType = 'choice'|'text'|'confirm'|'rating';
type SessionStatus = 'InProgress'|'Completed'|'Abandoned';
type Rating = 'Again'|'Hard'|'Good'|'Easy';
interface Activity {
  id: string; completionKey: string; module: Module; title: string;
  level: string|null; mode: string; version: number; items: Item[];
}
interface Item {
  id: string; type: ItemType; prompt: string;
  options?: string[]; correct?: string; accepted?: string[];
  audio?: string; reference?: string; translation?: string;
  explanation?: string; cue?: number; record?: boolean;
  word?: string; back?: string; ipa?: string;
}
interface Answer {
  value: string; correct: boolean|null; earned: number|null;
  assisted: boolean; rating?: Rating; skipped?: boolean; answeredAt: string;
}
interface SessionResult {
  answered: number; totalItems: number; earned: number|null;
  total: number|null; percent: number|null; assisted: number; missedIds: string[];
}
```

Session hiện có `id`, `studentId`, `contextType='SelfStudy'`, `activityId`, `completionKey`, `module`, `mode`, `contentVersion`, `title`, `level`, `items` snapshot, `answers`, `drafts`, `hints`, `index`, `status`, `startedAt`, `updatedAt`, optional `completedAt`, `durationSeconds`, `result`. Timestamps ISO UTC; `due` là date-only theo Asia/Ho_Chi_Minh. `contentVersion=1` là version seed; không hiểu là DB revision có quản trị hoàn chỉnh.

| Module | mode hợp lệ theo UI |
|---|---|
| Typing | copy, listen, translate |
| Vocabulary | flash, meaning, spell, review |
| Grammar | choice, fill |
| Pronunciation | imitate, contrast |
| Reading | read, comprehension, translate |
| Video | dictation, quiz, shadowing, translate |

`Activity.items` trên browser chứa correct/accepted vì prototype offline. **Không trả answer key cho client trong production trước khi cần công bố**. Server phải tự lấy item/version, xác nhận quyền, kiểm input và chấm. Agent không lấy giá trị `earned`, `correct`, `studentId`, `completionKey`, `version`, XP từ client làm nguồn tin cậy. Không gọi AI để chấm điểm khách quan khi đáp án xác định đã có.

## 2. Endpoint đề xuất (tên có thể thích ứng conventions dự án)

| Endpoint | Request chính | Response / điều kiện |
|---|---|---|
| GET /api/study/catalog?module=&level=&topic=&q=&page= | filter, paging | items, count; chỉ published; không gửi đáp án |
| GET /api/study/activities/{id}?mode= | id, mode | metadata + availability; 404 nếu thiếu học liệu |
| POST /api/study/sessions | activityId, mode, resume, idempotencyKey | tạo hoặc tiếp tục phiên của principal; snapshot immutable |
| GET /api/study/sessions/{id} | session ID | state của phiên thuộc Student; item public và đáp án của mục đã chấm |
| PUT /api/study/sessions/{id}/draft | itemId, value | chỉ InProgress, item chưa submit |
| POST /api/study/sessions/{id}/hint | itemId | đánh dấu assisted; trả hỗ trợ phù hợp mode |
| POST /api/study/sessions/{id}/answers | itemId, value, skip | server grade; idempotent theo sessionId+itemId, trả explanation và result tạm |
| PATCH /api/study/sessions/{id}/position | index | index trong range, InProgress |
| POST /api/study/sessions/{id}/complete | idempotencyKey | đủ item, result + progress/XP trong cùng transaction, gọi lại không tạo double event |
| POST /api/study/sessions/{id}/abandon | reason optional | chỉ InProgress → Abandoned |
| POST /api/study/sessions/{id}/retry-missed | idempotencyKey | phiên mới, snapshot chỉ item earned!=1 đã có điểm; kế thừa completionKey để tránh farm XP |
| GET /api/study/history?module=&status=&page= | filter | own history, aggregate; phân biệt mode, null score |
| GET /api/dictionary?q= | query, paging | rank exact/form/prefix/meaning/collocation; no-match + suggestions |
| GET /api/dictionary/{wordId} | stable ID | senses, IPA by accent, examples, collocations, forms, source/version |
| GET /api/me/words?dueOnly=true | query | saved + SRS state |
| PUT/DELETE /api/me/words/{wordId} | word ID | save/unsave idempotent, quyết định retention SRS |
| POST /api/me/words/{wordId}/review | sessionId,itemId,rating | cùng transaction với ghi rating, chỉ một lần/mục |
| POST/PATCH/DELETE /api/me/word-sets[/{id}] | name / id | own sets, tên unique, deletion không xóa lịch ôn |
| PUT/DELETE /api/me/word-sets/{id}/words/{wordId} | IDs | own membership, unique |
| GET/DELETE /api/me/dictionary-history | paging | riêng tư, có quyền xóa |
| GET /api/study/media/{id}/manifest | id | source đã cấp phép, duration, cue/track metadata; không tự tải video ngoài |

Error convention đề xuất: 400 validation/mode/type sai; 401 chưa auth; 403 principal không có quyền; 404 nội dung/phiên không tồn tại hoặc không thuộc principal nếu muốn tránh enumeration; 409 state conflict; 422 thiếu điều kiện hoàn thành. API cần check permission phía server cho mọi request. `draft` giới hạn 2.000 ký tự theo model demo; validate body length, xóa dữ liệu nhạy cảm khỏi logs. Nếu chọn STT/AI feedback ở sprint sau, dùng explicit consent, timeout, chi phí, privacy policy; không đưa vendor key vào client.

## 3. Data model SQL đề xuất (logical, không thay schema dự án)

| Entity | PK / quan hệ / constraints |
|---|---|
| StudyContent | ContentId UUID PK; Module enum; Status; currentVersionId; level/topic; title; source/license metadata |
| StudyContentVersion | VersionId PK; ContentId FK; VersionNo unique per content; immutable published payload; authoredAt |
| StudyItem | ItemId PK; VersionId FK; ordinal unique per version; type; prompt; options/accepted JSON hoặc bảng con; explanation; mediaCueId optional |
| StudyActivity | ActivityId PK; ContentVersionId FK; mode; CompletionKey; stable mapped lesson ID |
| StudySession | SessionId PK; StudentId FK; ActivityId/VersionId; Mode; ContextType; Status; index; startedAt, updatedAt, completedAt; snapshot; nullable result; optimistic concurrency token |
| StudyAnswer | PK(SessionId,ItemId); AnswerValue; IsCorrect nullable; Earned nullable; Assisted; Skipped; Rating nullable; AnsweredAt; unique để chống double submit |
| StudyDraft / StudyHint | PK(SessionId,ItemId); value / timestamp; xóa draft sau submit, hint immutable |
| StudyCompletion | unique(StudentId,CompletionKey); FirstCompletedAt; SessionId; XP event idempotency |
| Word | WordId PK; headword; language; normalized key; source; status/version |
| WordSense, WordForm, WordExample | WordId FK; SenseId PK; pos, meaning, example, collocation, IPA UK/US; normalized lookup index |
| StudentWord | PK(StudentId,WordId); SavedAt; Stage 0..6; DueDate; LastReviewedAt; LastRating; ReviewCount |
| WordReviewEvent | unique(SessionId,ItemId); StudentId+WordId FK; Rating; before/after stage/due |
| WordSet, WordSetItem | SetId PK; StudentId FK; normalizedName unique/student; PK(SetId,WordId) |
| DictionaryLookup | StudentId FK; WordId FK; lookedAt; retention/clear policy |
| StudyMedia, StudyCue, StudyTrack | MediaId PK; path/asset URI; duration; source/license; CueId + start/end milliseconds; language tracks; ordered intervals within duration |

Không tự thêm bảng nếu dự án có entity tương đương. Có thể dùng existing Lesson/Question/Attempt với discriminator context; bắt buộc phân biệt SelfStudy/Course/Assignment/Exam để tránh cấp quyền hoặc credit nhầm. Nên transaction cho complete + XP event và review + rating event; khóa unique/rowversion để chặn cạnh tranh nhiều tab. Truy vấn và authorization scope theo studentId từ identity server, không tin email URL.

## 4. Mapping migration và những điều Agent không được giả định

- `estudy-v6-state` vẫn là aggregate nghiệp vụ khóa học V6, không được sửa schema tự học vào đó. `estudy-selfstudy-v62` là session riêng. `aio-profile-v4:<email>` lưu hồ sơ cũ; self-study dùng `saved`, `srs`, `customSets`, `dictionaryHistory` theo email trong demo. `done`, XP, activity legacy được cập nhật bởi bridge cũ. Không coi legacy rows là DB truth.
- Nhập nội dung từ `catalog.js`, giữ IDs seed nếu đã map; từ cũ có id suy ra từ headword, bài CMS có title/index adapter. Khi chuyển DB cấp stable IDs và bảng ánh xạ; không merge duplicate bằng title. Nếu dữ liệu đã xuất bản ở CMS, ưu tiên phiên bản hiện tại thay vì ghi đè seed.
- `finishSession` không đủ đảm bảo production transaction. Cần chuyển grading, version snapshot, SRS và XP sang service backend. Không biến `percent=null` thành 100% hoặc 0 điểm thi. Không dùng mode copy/shadowing làm chứng nhận CEFR.
- Đừng tích hợp `MediaRecorder` thành API upload mặc định; demo chỉ tạo object URL tại client và giải phóng khi unmount. Đừng tự lấy transcript, scrape hoặc tải video ngoài. Media mẫu là clip tổng hợp nội bộ, không phải người thật.
- Giữ URL alias nếu còn tài liệu cũ; xác minh actual routes ở repo chính. `getContent()` cung cấp bản xuất bản, không render nháp. Phải xây workflow biên tập version đầy đủ cho pack/cue và câu hỏi gắn bài, hiện chưa có.

## 5. Trình tự port khuyến nghị

1. Đọc repo thật, tìm auth + course/lesson + question/attempt + vocabulary models. Lập mapping ID/entity, review constraints với chủ dự án. Không sửa UI trước khi xác định hợp đồng dữ liệu.
2. Port model thuần và ST01–ST14; viết server tests tương đương bằng test framework hiện có. Tách Activity projection public khỏi answer key. Giữ trạng thái và mode như trên.
3. Tạo catalog/version repository và migration seed. Nối danh mục -> start/resume -> answer/feedback -> complete, xác minh ownership/idempotency; chỉ sau đó chuyển Runner sang API.
4. Tích hợp SRS + word sets + dictionary; đảm bảo một rating event chỉ đổi lịch ôn một lần. Thử reload, hai tab và khóa tài khoản giữa phiên.
5. Tích hợp media/recording và đọc hiểu; kiểm tra thiết bị, codec, accessibility, consent. Nếu AI scoring được duyệt, thêm adapter tùy chọn, không đổi null score khi không có dịch vụ.
6. Chạy acceptance toàn bộ theo bảng SS01–SS12, test V6 cũ, onboarding và role guard. Ghi rõ phần chưa chạy thay vì báo pass chung.
