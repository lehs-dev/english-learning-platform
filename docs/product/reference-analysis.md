# AIO English — phân tích tham chiếu Phase 2

Đã đọc toàn bộ `Phantichweb/README.md` (190 dòng) và `Phantichweb/README-cap-2-3-chi-tiet.md` (1.302 dòng) từ hai tệp gửi riêng. Đã mở và đối chiếu đủ 37 PNG từ ba ZIP ảnh, theo tên `image.png` đến `image-36.png`. Bộ ảnh tập trung vào landing, xác thực, onboarding và màn cấp 1. README cấp 2–3 mô tả các luồng sâu bằng văn bản. Screencast khoảng 11 phút 26 giây chưa có trong nguồn phiên này. Những nhận xét về tương tác sâu dựa vào hai README, với giới hạn quan sát ghi dưới đây. [AIO English](https://aioenglish.com/)

## Cách đọc bằng chứng

[Ma trận feature parity](feature-parity.csv) nối từng route/feature hoặc pattern tái sử dụng với nguồn, ảnh, UC/FR/BR, runtime main, PR, tác động schema/API/UI, quyền dữ liệu, độ ưu tiên và acceptance. `README` và `C23` trong cột Source lần lượt chỉ README gốc và README cấp 2–3. URL trong bảng là đường dẫn AIO tại thời điểm khảo sát. Các placeholder thay mã tài khoản, mã mời, ID và dữ liệu cá nhân. Cột Observed ghi điều tác giả báo cáo đã thấy hoặc điều ảnh cho thấy khi có đối chiếu. Inferred ghi suy luận hoặc kết quả chưa thử. Owner proposal ghi cách áp dụng cho EStudy cần review khi vượt policy hiện hành.

Trạng thái lấy từ main `6830f277900c284c5d2427775622402dc45ba171` và các feature heads được liệt kê. Partial thiếu một hoặc nhiều tầng luồng. Implemented on PR cho biết có đường chạy trong phạm vi PR. Contract only, UI fixture only và Mocked chỉ ghi phần bằng chứng tương ứng. Trạng thái parity là bản ghi khảo sát Phase 2. Các quyết định chủ dự án mới hơn nằm trong [decision register](../architecture/database/policies-rollout.md#phase-2-owner-decisions). Một feature đủ điều kiện Complete sau khi có runtime tích hợp, quyền, DB/API/UI theo phạm vi và acceptance trên SHA cuối. [UC status](../delivery/uc-status.md) · [CI inventory](../delivery/integration-ci-inventory.md)

Ưu tiên quyết định chủ dự án mới được xác nhận, policy A01–H01, ADR đã duyệt, FR/UC đã duyệt, trải nghiệm quan sát, code trạng thái và cuối cùng là giả thiết thiết kế. Dùng module/flow bản mẫu để xác định cấu trúc. Nội dung học, nhãn thương hiệu, mascot, dữ liệu định danh, mã mời, asset và điều khoản trong nguồn thuộc phạm vi tham chiếu. [Policy rollout](../architecture/database/policies-rollout.md) · [Tầm nhìn EStudy](vision.md)

## Đối chiếu ảnh và hành vi

| Ảnh đã xem | Màn hình và điều quan sát | Pattern và coverage |
|---|---|---|
| image.png, image-1, image-2, image-7 | Header có anchor tính năng/FAQ, hai CTA, demo nằm cạnh hero, module cards, giải thích phương pháp, FAQ và footer. Ảnh tổng quan thu nhỏ. | G-01.1–4, L-15.1. Demo chỉ minh họa tương tác, screenshot không chứng minh ghi fact. |
| image-3, image-4, image-5, image-6 | Dialog login/register hai tab, email/password, link quên mật khẩu, nút provider và trạng thái kiểm chứng. | G-02.1–2. Dùng luồng Identity hiện hành, quyền OAuth cần decision riêng. |
| image-8, image-9, image-10, image-11 | Stepper, nhánh tự khai và TOEIC/IELTS, mục tiêu đích. | L-01.1–2. Ảnh 9 là TOEIC, ảnh 10 là IELTS. Mapping band → CEFR chưa được chứng minh. |
| image-12, image-13, image-14, image-15 | Accent và audio mẫu, thời lượng, lựa chọn privacy/AI/feed, màn xác nhận. | L-01.2–3, L-11.2. Thời lượng lựa chọn và ước tính quan sát không áp dụng làm policy EStudy. |
| image-16, image-17, image-18, image-19, image-20, image-21 | Tour với spotlight/Skip/Next, check-in theo tuần, bảy thẻ module, danh sách việc học và rail lộ trình, podium và feed. | L-02, L-11, L-12. Thứ hạng và số lượng là snapshots. Hiệu ứng click check-in chưa được tác giả thử. |
| image-22, image-23, image-24, image-25 | Navigation trái, cấu hình cá nhân dưới đáy, dock với thao tác kéo, bố cục Home tổng thể. | L-02.1–2, L-13, L-14. Dock trong ảnh chỉ xác nhận các mục hiện trong tour. Tin nhắn lấy từ C23 §1.8. |
| image-26, image-27, image-28 | Gõ câu theo CEFR và topic lưới, từ vựng theo tab và nhóm nhiều cấp, grammar theo level/topic và trạng thái. | L-03–05. Khi mô tả cấp 2–4, dùng C23 §§2–4. |
| image-29, image-30, image-31, image-32 | Dictionary với rail phụ, IPA grid US/UK và nhóm âm cuối, đọc/dịch có vùng nguồn và nội dung riêng, video featured/discover/channel. | L-06–09. Từ trong ảnh dictionary khác ví dụ C23 §5.1. Source/video trong ảnh chỉ dùng nhận diện pattern, quyền riêng theo P-14. |
| image-33, image-34, image-35, image-36 | Progress và bạn bè, overview/chapter mixed activities, bảng ý tưởng có filter, Settings hai cột với anchors. | L-10–14. Tên/thứ tự chương mẫu ở C23 §9.2 khác ảnh 34. Dùng mẫu cấu trúc đa module. |

Đã đọc C23 §§1–14. Các nhóm cấp 2–4 dùng template dựa trên track/chapter, topic detail, collection/group, focused practice, semantic lookup, asset-based detail, assessment intro/history, social profile và legal document. C23 §14.1–14.2 được đối chiếu với [route map EStudy](../design/route-map.md). Các route redirect hoặc lỗi tại §13, §14.4 được ghi ở bảng query/alias. README cấp 1 cho biết placement visual của module, các bước onboarding, popup auth và Settings. [Ma trận feature parity](feature-parity.csv)

Các phần khảo sát dừng trước khi nộp đáp án gõ câu, chọn đáp án flashcard, hoàn thành grammar quiz, nộp dịch, thu âm, thực hiện placement/level-up và ba mode video khác Dictation. Routes cấp sau của một số chương, bộ từ, topic, bài báo, video và kênh chỉ được lấy mẫu. Bố cục desktop ghi từ ảnh chụp ở zoom khác nhau. Giá trị font, kích thước CSS, mobile layout và thuật toán AIO cần xem là chưa xác minh. Pattern EStudy sẽ được đánh giá bằng E2E-14–25. [Acceptance](../testing/acceptance-test-plan.md#phase-2-e2e-14-25)

## Product Gap Analysis

| Câu hỏi | Kết luận |
|---|---|
| 1. Backend đủ cho màn hình mục tiêu? | Main đủ cho email Identity, profile, catalog/preview, enrollment phiên bản, start session starter, draft/section/block/exercise và review/publish M0. Home có kế hoạch, progress, app-shell routes, Teacher scope và quy trình học hoàn chỉnh còn thiếu backend hoặc cần ghép PR. |
| 2. Có thể reuse gì? | Identity cookie/CSRF, Course/CourseVersion/Section/Lesson/ContentBlock/Exercise, ownership pattern, pinned Enrollment, SRS policy thuần, client API và profile. #45/#39/#27/#51/#32 bổ sung cùng Session, evaluator và renderer. #48/#50/#33 dùng chung bank. |
| 3. Phần nào chủ yếu frontend? | Guest marketing/FAQ bằng học liệu gốc, shell/workspace navigation, tour tùy chọn, detailed route states và các mode/filters đã có API. Bố cục Desktop/Mobile, control focus, error/empty/loading và composed screens cần actual API acceptance lúc mở. |
| 4. Projection mới? | Home/continue/due, published topic/module counts, course/module/path progress, scoped Teacher roster/detail, approved profile/offerings, review queue và committed leaderboard. Giới hạn dữ liệu trước sort/count/page. |
| 5. Schema impact? | Review history, activities/attempts/completion, canonical bank/logs, engagement facts và governance là schema đang điều phối. Curriculum/Planner, TG profile/offerings/relationships, assignments, vocab membership và assessment/event privacy đi theo quyết định riêng. [Domain/ERD impacts](../architecture/database/erd.md#9-phase-2-domain-và-schema-impact) |
| 6. UC hoặc policy mới? | Cross-module path/plan, interaction settings, collections, Tutor, Assessment và optional social/legal. Grammar basic dùng UC-06–08/20 và required ACK. Mastery, media ingestion, social consent và assessment transition phụ thuộc quyết định chưa duyệt. [Extension UC](../business/use-cases.md#extension-use-cases-phase-2) |
| 7. ADR nào? | ADR-0002 cho Teacher-guided, ADR-0003 cho LearningMode hiện có, ADR-0004–0007 đề xuất cho Curriculum, Daily Plan, Interaction settings và Assignment. [ADR index](../README.md) |
| 8. Chỗ duplicate? | #27 đã mang các commit đầu #45/#39 và evaluator/renderer chung với #32. Ghép full heads có xung đột thực. #33 mang toàn bộ #48, #50 là delta chung gốc #48. #31 sở hữu rounds, #44 consume, #42 quyết định/publication, #25 clone. #34 và #52 có bảy file docs giao nhau. [Dependency](../delivery/integration-dependencies.md) |
| 9. Hoãn phần nào? | Social, public learner profiles, boards, native app, import video và nội dung ngoài nguồn duyệt. AI, payment, chat realtime, classroom, live video, booking, automatic grading mở và teacher-exclusive content nằm ngoài scope hiện tại. [Decision register](../architecture/database/policies-rollout.md#phase-2-owner-decisions) |
| 10. Đạt trải nghiệm tới đâu? | Core demo có thể đạt shell, module → lesson, focus mode, phản hồi, progress, bank/SRS và luồng duyệt bằng ít học liệu gốc sau khi các gates của Slice 0–2 đạt. Home tự lập kế hoạch và Teacher-guided end-to-end cần Slice 3–4. Reading/IPA/video/assessment, social và legal production có cổng riêng. [Roadmap](../delivery/backlog.md#roadmap-phase-2) |

## Functional decomposition theo actor

| Actor | Nhóm và hành trình |
|---|---|
| Guest | G-01 landing/demo/FAQ và legal → G-02 Identity email → G-03 Published catalog/preview hoặc Teacher discovery theo policy. |
| Learner | L-01 onboarding → L-02 Home/tiếp tục → L-03 gõ câu, L-04 vocabulary/SRS, L-05 grammar. L-06 dictionary, L-07 IPA, L-08 đọc/dịch và L-09 video theo rights/capability. L-10 curriculum/assessment → L-11 plan/goal và L-12 progress/leaderboard/social → L-13 Settings, L-14 tiện ích/report/feedback, L-15 legal. |
| Teacher | T-01 Partnership → T-02 Dashboard, T-03 profile → T-04 Studio → T-05 Offering → T-06 scoped roster/progress. T-07 assignments sau TG foundation, T-08 aggregate analytics, T-09 account/recovery. |
| Admin | A-01 Dashboard → A-02 users, A-03 RBAC, A-04 MFA → A-05 Partnership, A-06 public profile → A-07 content → A-08 moderation → A-09 analytics/threshold → A-10 audit/ops/privacy. |

[Ma trận đầy đủ theo màn và workflow](feature-parity.csv) · [Design system](../design/ux-ui.md) · [Route và screen inventory](../design/route-map.md) · [Conflict register](../architecture/database/policies-rollout.md#phase-2-policy-conflicts)
