# UX/UI & assets — EStudy

## Visual direction
Friendly study notebook, soft paper background, restrained module accents, clean typography and original EStudy brand assets. Teacher and Admin workspaces prioritize clarity and workflow density. Initial React uses CSS tokens. The component library remains planned.

| Token | Proposed value / use |
|---|---|
| canvas | #F5F3EA warm paper |
| surface | #FFFDF8 card |
| ink | #263730 body |
| primary | #315E50 actions, white text |
| border | #D9D6CA subtle lines |
| typing | #D4E5F1 |
| vocab | #E5DAF3 |
| grammar | #F2D9C9 |
| success / error | #245640 / #902D25 text with light background + icon/text |
| radius | 8 controls / 16 cards / 20 hero |
| spacing | 4, 8, 12, 16, 24, 32, 40 |
| typography | system sans fallback supporting Vietnamese and IPA; headings 24–40, body 16, caption 12–14 |

Contrast verify with real colors, do not rely on color alone. Keyboard focus visible, no autoplay sound without preference, reduced motion, accessible labels, no placeholder-only forms, mobile stacking, text resizing. Focus Mode hides navigation but retains exit, save, progress, settings.

## Information architecture

Các đường dẫn dưới đây mô tả target. Ở baseline, `App.tsx` đổi workspace theo state và chỉ xử lý trực tiếp một số đường dẫn tài khoản. Mở navigation khi API và luồng tương ứng đã sẵn sàng.

| Workspace | Điều hướng target | Điều kiện hiển thị |
|---|---|---|
| Guest | Landing, catalog, preview/demo, tìm Teacher, hồ sơ Teacher, đăng nhập/đăng ký | Chỉ nội dung đã công khai và hồ sơ Teacher còn hiệu lực. |
| Learner | Home, lộ trình, học qua câu, khóa học của tôi, Teacher, vocabulary, SRS, Grammar, dictionary, progress, daily goal/streak, leaderboard, Settings, Teacher Partnership | Giữ đường tự học độc lập. Áp dụng onboarding trước ghi danh/học. Settings của Learner là nơi nộp Teacher Partnership. |
| Teacher | Dashboard, hồ sơ, khóa học của tôi, Studio, preview, trạng thái duyệt/xuất bản, Learner trong phạm vi, tiến độ/analytics, Settings và bảo mật | Xác nhận account kind và quyền hiện hành trên API. Quyền đọc tiến độ cần quan hệ học tập theo từng Enrollment. |
| Admin | Dashboard, role/permission/user, Teacher Partnership queue, content review, publication, reports, analytics, policy, audit | `admin.access` cùng permission và resource scope theo nghiệp vụ. |

## Ma trận UX/UI và runtime

Cột tham chiếu dùng [hai README và 37 ảnh](../product/reference-analysis.md). Cột runtime mô tả `main` tại `6830f277900c284c5d2427775622402dc45ba171`. Các PR là nơi theo dõi phần đang tích hợp.

| Luồng | Tham chiếu | EStudy target | Runtime baseline và điều kiện mở |
|---|---|---|---|
| Guest landing, catalog, preview, auth | Demo câu, CTA và giới thiệu phương pháp | Landing riêng, catalog theo CEFR/topic, demo giới hạn, auth | Có hero cơ bản, catalog tìm theo tên/level với preview danh sách bài và auth modal. Topic filter ở [#43](https://github.com/lehs-dev/EStudyV3/pull/43). Demo tương tác cần renderer và dữ liệu hợp lệ. |
| Onboarding và Settings | Wizard, mục tiêu, trình độ, accent | UC-03, sáu bước, timezone và privacy | Có wizard và Settings. Placement Test đang là extension. [UC-03](../delivery/uc03-learning-profile.md) |
| Learner Home, lộ trình và Enrollment | Sidebar, today plan, roadmap, continue | Home tập trung bước kế tiếp, chia rõ tự học và có Teacher | Candidate có Home riêng với phiên học đang mở, số từ đến hạn, lộ trình đã ghim và tiến độ. Daily Plan và Teacher-guided còn phần tích hợp. [Learner Home](../delivery/learner-home.md) |
| Học qua câu, vòng đời phiên và kết quả | Một activity, cursor, thời gian, hint, feedback, phục hồi | Renderer theo type, chính sách theo mode, kết quả và progress | Baseline khởi tạo session và hiển thị instruction. Chờ snapshot và engine [#45](https://github.com/lehs-dev/EStudyV3/pull/45), [#39](https://github.com/lehs-dev/EStudyV3/pull/39), [#27](https://github.com/lehs-dev/EStudyV3/pull/27), [#36](https://github.com/lehs-dev/EStudyV3/pull/36), [#40](https://github.com/lehs-dev/EStudyV3/pull/40). |
| Vocabulary, SRS và dictionary | Flashcard, nghĩa, IPA, ví dụ, recall, tra cứu | Kho từ cá nhân, queue đến hạn và dictionary có quyền | SRS policy ở baseline chưa có flow UI/API/persistence. Chờ kho từ, SRS và nguồn từ điển [#48](https://github.com/lehs-dev/EStudyV3/pull/48), [#33](https://github.com/lehs-dev/EStudyV3/pull/33), [#41](https://github.com/lehs-dev/EStudyV3/pull/41). |
| Grammar, IPA và video | Lý thuyết, quiz, luyện âm, video | Grammar bằng Instruction và bài tập hiện có. IPA cần nguồn cấp quyền, video theo ưu tiên | Có block authoring dùng chung. Chưa có navigation Grammar/IPA/video. Media và video ở [#24](https://github.com/lehs-dev/EStudyV3/pull/24), [#47](https://github.com/lehs-dev/EStudyV3/pull/47). |
| Progress, thói quen và thành tích | Today plan, mục tiêu, streak, check-in, XP, leaderboard | Progress từ facts đã commit, daily goal, streak, check-in và leaderboard | Baseline có Settings cho mục tiêu và thời lượng. Chờ progress, engagement ledger và privacy [#40](https://github.com/lehs-dev/EStudyV3/pull/40), [#38](https://github.com/lehs-dev/EStudyV3/pull/38), [#37](https://github.com/lehs-dev/EStudyV3/pull/37). |
| Teacher discovery và guided enrollment | Yêu cầu EStudy | Hồ sơ công khai hợp lệ, khóa học, đăng ký có Teacher, tiến độ trong scope | Chưa có runtime cho hồ sơ hoặc quan hệ guided. [ADR-0002](../architecture/decisions/0002-teacher-guided-learning.md) |
| Teacher Partnership và Studio | Yêu cầu EStudy | Account Teacher riêng, hồ sơ hợp tác, authoring, preview, review status, versioning | Có Creator Studio legacy và xem nhanh nội dung. Partnership và preview/versioning ở [#21](https://github.com/lehs-dev/EStudyV3/pull/21), [#32](https://github.com/lehs-dev/EStudyV3/pull/32), [#25](https://github.com/lehs-dev/EStudyV3/pull/25). |
| Teacher analytics và tiến độ Learner | Yêu cầu EStudy | Analytics tổng hợp UC-25 và trang Learner trong scope guided | Chưa mount analytics. [#35](https://github.com/lehs-dev/EStudyV3/pull/35) chuẩn bị aggregate. Tiến độ theo cá nhân cần policy riêng trong [ADR-0002](../architecture/decisions/0002-teacher-guided-learning.md). |
| Admin và hỗ trợ vận hành | Yêu cầu EStudy | Review queue, role/user, MFA, Partnership, publication, reports, analytics, policy, audit | Có review và publish starter. Chờ RBAC/MFA, review rounds, queue và governance [#20](https://github.com/lehs-dev/EStudyV3/pull/20), [#22](https://github.com/lehs-dev/EStudyV3/pull/22), [#31](https://github.com/lehs-dev/EStudyV3/pull/31), [#44](https://github.com/lehs-dev/EStudyV3/pull/44), [#42](https://github.com/lehs-dev/EStudyV3/pull/42), [#23](https://github.com/lehs-dev/EStudyV3/pull/23), [#19 (Issue)](https://github.com/lehs-dev/EStudyV3/issues/19). |

## Key screen specifications

| Screen | Layout | States / action |
|---|---|---|
| Onboarding | Stepper sáu bước và bước xác nhận | CEFR, goal, accent, thời lượng/timezone, privacy, review. |
| Learner dashboard | Sidebar và hành động học hữu ích tiếp theo | New/returning, empty, loading, error, offline. |
| Catalog | Search, lọc level/topic và course cards | Preview, enroll, no results, publication không còn khả dụng. |
| Teacher profile và guided enrollment | Hồ sơ đã duyệt, danh sách khóa và bước xác nhận chia sẻ dữ liệu | Guest xem hồ sơ công khai, Learner hoàn tất onboarding để đăng ký. Hiển thị hết quyền ghi danh, quan hệ đã có và dữ liệu cần tải lại. |
| Focus session | Header chứa progress/cursor/thời gian/exit/settings, một activity chính, footer phản hồi và chuyển bước | Input theo type, feedback/hint/reveal theo mode, audio khi được cấp quyền, pause/resume, bàn phím, offline/error/retry và completion summary. |
| SRS | Card prompt, reveal, rating buttons, due count | No due, rating pending, error, done. |
| Studio | Cây nội dung, block editor, thuộc tính và nhóm hành động save/preview/submit | Draft, invalid fields, dirty, read-only InReview, stale 409. |
| Admin review | Bộ lọc, danh sách, snapshot nội dung, review note và quyết định | Permission-gated controls, reason bắt buộc, refresh khi conflict. |
| Roles | Bảng role, permission checklist, grantable scope và audit | Xác nhận privilege edit, phản hồi last-admin invariant, refresh khi stale. |

### Navigation và dữ liệu

Chỉ render module khi luồng thật đã release. Mỗi vertical slice cần API contract, trạng thái empty/loading/error/retry, tương tác bàn phím và kiểm chứng trên mobile/tablet/desktop. Giữ thay đổi trong feature slice khi các PR khác đang tích hợp vào `App.tsx`. Dùng cookie và CSRF theo same-origin API. Hủy hoặc bỏ qua phản hồi cũ khi logout, đổi account hay mất scope, đồng thời xóa dữ liệu private trong UI. [API contract](../architecture/api-contract.md)

### Wireframes (text)
Learner: `[sidebar] [today goal / streak] [continue lesson] [due review] [catalog cards]`.
Focus: `[exit | lesson | progress | settings] [prompt / audio] [answer] [feedback / next]`.
Studio: `[tree] [editable ordered blocks] [properties] [preview / submit]`.
Admin: `[nav] [filters / queue] [selected snapshot] [reason / decision]`.

## Assets inventory
Original logo/wordmark/favicon SVG; original mascot and module/topic illustration optional SVG/WebP; icon set consistent license; backgrounds CSS/paper texture; pronunciation audio MP3/Opus per accent and source; video captions WebVTT; gamification icons; sound effects optional/mute. Record license/author/checksum/source per media. No AIO assets copied; starter no external artwork, uses text and CSS. Media uploader target checks MIME/bytes/quarantine; no executable HTML, safe rich text sanitizer.

### UC-01/02 Auth Modal

Đăng nhập/Đăng ký dùng chung native dialog (overlay catalog/workspace), tab switch, X/Escape, focus trap và focus restore, responsive đến 320px, modal scroll khi thiếu chiều cao. Khi mở trong catalog không reset filter/preview; login refresh actor. Forgot Password và Resend Confirmation là mode trong cùng modal. Direct /login, /register, /forgot-password, /resend-confirmation mở modal trên workspace; /confirm-email và /reset-password là standalone route từ email, token đọc từ fragment rồi xóa khỏi URL, không persistent storage. Password visibility, password rule feedback, Remember Me default off, status/error accessible. Không fake Google/Apple/Turnstile/legal links; không copy AIO branding/assets.

UC-02 review: Login pending thuộc Workspace; X/Escape vẫn đóng modal, thông báo pending bên ngoài, mở lại hoặc chuyển tab không cho submit thêm đến khi login và /auth/me hoàn tất. Không coi đóng modal là cancel login. Logout 401 chuyển về Guest như 204; xóa dữ liệu riêng tư cũ và quyền, không cho response GET cũ khôi phục chúng. Lỗi logout khác vẫn giữ session và báo lỗi.

### UC-03 mandatory onboarding

Six steps CEFR, goal, accent, minutes/timezone, privacy, review. Không bỏ qua yêu cầu hoàn tất trước khi ghi danh/học; vẫn được rời wizard để khám phá catalog/preview hoặc logout. CEFR no preselection; “Tôi chưa biết trình độ của mình” explains future Placement Test. Preset/custom goal, 15 min default, browser timezone editable, normalize alias bằng Intl; không ánh xạ duy nhất thì yêu cầu chọn, không tự fallback, no accent preference default, ShowName default + alias. Settings edits same fields. No localStorage; account/revision mismatch prompts reload; clear on logout/401 and ignore late profile responses. Guest và Learner chưa onboarding vẫn xem catalog/preview; click Đăng ký học mở wizard, sau khi lưu phải click ghi danh lại. Options 401 xóa session, lỗi khác cho retry; legacy management preserved.

## Design system và UI acceptance Phase 2

Ảnh 16–25 cho thấy sidebar hẹp, vùng thao tác chính rộng, panel theo cặp và primary CTA gần mục tiêu. Ảnh 26–36 cho thấy lại bố cục banner + nhóm cards/list + rail theo tác vụ. Ảnh chụp có zoom khác nhau. Giá trị dưới là thông số đề xuất của EStudy. Dùng tokens đang có, nhận diện và asset gốc. [Visual evidence](../product/reference-analysis.md#đối-chiếu-ảnh-và-hành-vi)

| Nhóm | Design contract đề xuất |
|---|---|
| Guest | Header đơn giản và hero có demo bên cạnh khi đủ chỗ. Max content khoảng 72rem, padding thích ứng 16–32px, CTA chính rõ. Auth dialog giữ vị trí scroll kết quả catalog. |
| Learner | Desktop sidebar khoảng 16rem, main max 90rem, main/rail cỡ 2:1 khi đủ chiều rộng. Thẻ module dùng pastel nhẹ, short titles và trạng thái bằng nhãn/icon. Home ưu tiên next action và due/plan thật. |
| Teacher và Admin | Toolbar, tables và detail rails đọc dày hơn Learner, dùng chung color/spacing/focus. Current workspace và actor hiển thị rõ, actions theo capability. Success/pending/denied có chữ. |
| Focused learning | Center pane với header exit/lesson/progress/settings, body một activity hoặc outline + main, footer feedback/next. Nút thiết yếu không bị che khi bàn phím mobile mở. Audio có labels, explicit playback và fallback. |
| Controls | Primary `#315E50` trên surface ấm, neutral secondary, danger `#902D25`, focus outline rõ, lỗi validation cạnh field. Text 16px, body line-height khoảng 1.5, control vùng chạm ít nhất 44px khi có thể. Text 4.5:1 và UI states 3:1 theo WCAG AA áp dụng. |
| Shared primitives | Module/Course/Lesson/Teacher cards, FilterBar, pagination/tabs, empty/error/skeleton, dialog và table/audit timeline. Tại học dùng AudioPlayer, Flashcard, shared ExerciseRenderer, SessionProgress, FeedbackPanel, ResultSummary. Giữ reuse theo lát cắt và code thực tế. |

Dùng [screen inventory và routes](route-map.md) để lấy entry, authority, data và interaction states. Refactor trước các auth aliases/cookie/CSRF adapters và shell route boundary, sau đó một luồng API-backed module → lesson. Mỗi lần chỉ một tập screens chuyển khỏi state-only `App.tsx`. Giữ behavior hiện hữu, run E2E complete theo scope và clear client state khi actor/permission thay đổi. Route switch có focus vào heading và document title riêng.

| Kiểm chứng UI | Kỳ vọng |
|---|---|
| 390 px · mobile | Drawer tối ưu bàn phím, danh sách/thẻ stack, primary CTA trong viewport, dialog scroll và close, tránh tràn ngang khi nhập/sửa. |
| 768 px · tablet | Panel stack hoặc rail thu gọn khi chiều đọc thiếu, keyboard/zoom, labels và sticky header không che focus. |
| 1280/1440 px · desktop | Sidebar active/focus, main/rail hierarchy, filters và sort stable, progress feedback và dense Admin tables dễ đọc. |
| State, privacy và điều hướng | Actual API 401/403/404/409/429, no-store/private clear, slow/error/empty/retry, Back/Forward và route refresh. Focus/dialog dismiss không tự mutate. |
| Screenshot acceptance | Playwright ghi viewport, route, EStudy SHA, source mode mock/API thật và fixture seed. Dùng ảnh baseline EStudy cho visual regression, so hierarchy/placement và interaction ở mức pattern với reference. |

[Ma trận E2E-23–25](../testing/acceptance-test-plan.md#phase-2-e2e-14-25) · [API proposal](../architecture/api-contract.md#phase-2-api-gap-inventory)

Đã xem ảnh Catalog từ fixture Wave 0 ở 390×900 và 1280×900. Mobile xếp bộ lọc và thẻ khóa theo một cột, Playwright xác nhận không tràn ngang. Desktop có rail điều hướng và bố cục hero trước bộ lọc. Kết quả tiếp tục nằm dưới vùng nhìn đầu. Bộ ảnh hiện xác nhận nền tảng Catalog và kích thước trên, còn sidebar đa module, panel Daily Plan và focused lesson cần ảnh riêng khi runtime tương ứng sẵn sàng. [Ảnh Chromium trên API thật](https://github.com/lehs-dev/EStudyV3/actions/runs/47129863393/artifacts/15733903808)
