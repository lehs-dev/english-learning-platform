> **Historical V3 reference — superseded where conflicting (2026-12-07).** The active owner-approved academic demo policy is [DEMO-FIRST](../integration/DEMO-FIRST.md), with [integration plan](../integration/INTEGRATION-PLAN.md) and [demo checklist](../integration/DEMO-CHECKLIST.md). Earlier production gates, scope exclusions, PR sequencing and evidence apply only as historical context, not current blockers. Original content follows.

# PRD — EStudy V3

## Tầm nhìn sản phẩm

EStudy V3 giúp người học xây dựng khả năng tiếng Anh qua thực hành, phản hồi và ôn tập. Learner có thể tự học hoàn chỉnh hoặc tìm Teacher và đăng ký một khóa học có hướng dẫn. Hai hình thức dùng chung nội dung đã xuất bản, phiên bản khóa học, learning engine, evaluator và lịch sử học tập.

**Tự học.** Learner học theo CEFR qua câu, ngữ cảnh, từ vựng và Grammar, với bài tập và phản hồi theo Study, Practice và Test. Home đưa Learner tới bài tiếp theo, kho từ, ôn đến hạn và tiến độ. Curriculum, Daily Plan, Daily Goal và streak hỗ trợ thói quen học. Dictionary, IPA, Reading and Translation và video dùng nguồn hợp lệ và mở theo roadmap. Các công cụ tự học dùng được độc lập với quan hệ gia sư. [Phạm vi và rollout](../delivery/backlog.md)

**Học với Teacher.** Learner khám phá hồ sơ Teacher được phép công khai, xem khóa học và đăng ký với Teacher. Teacher biên soạn, quản lý khóa học theo ownership/assignment và hướng dẫn Learner qua quan hệ có hiệu lực. Phạm vi Teacher đọc được giới hạn theo consent, phiên bản khóa học và fact tạo trong quan hệ, sau khi T01–T08 được duyệt. Assignment và nhận xét là extension cần decision riêng. [Phân tích và ADR](../architecture/decisions/0002-teacher-guided-learning.md)

## Vấn đề cần giải quyết

- Learner dùng nhiều nguồn rời rạc, khó chọn bài tiếp theo và thiếu phản hồi hoặc lịch ôn. Một số Learner cần Teacher hướng dẫn thêm.
- Teacher cần công cụ biên soạn học liệu tương tác và dữ liệu tiến độ đủ để hướng dẫn trong phạm vi được phép.
- Admin cần kiểm duyệt nội dung và vận hành với quyền hạn giới hạn, lịch sử quyết định và audit.

## Actor và workspace

| Actor | Phạm vi sản phẩm |
|---|---|
| Guest | Landing, catalog, preview giới hạn và hồ sơ Teacher được phép công khai. |
| Learner | Learner workspace cho tự học, đăng ký học với Teacher và quản lý hồ sơ học tập. |
| Teacher | Tài khoản và workspace riêng để quản lý hồ sơ, soạn khóa học và hướng dẫn Learner trong phạm vi hợp lệ. Quyền authoring dựa trên ownership hoặc Admin assignment. |
| Admin | Admin workspace dựa trên quyền hiện hành và phạm vi nghiệp vụ. Admin có permission thực hiện content review. |

Creator là role legacy M0. Trong target, authoring là trách nhiệm của Teacher được cấp quyền. Teacher Partnership là luồng Learner nộp hồ sơ trong Settings để được xét cấp tài khoản Teacher riêng. Account Learner gốc giữ nguyên và nhận thông báo trong app sau khi được duyệt. Quan hệ học với Teacher phát sinh từ đăng ký học có hướng dẫn. [Authorization và Teacher Partnership](../business/authorization.md)

## Mục tiêu

OBJ-01 tập trung công cụ học. OBJ-02 cung cấp lộ trình. OBJ-03 củng cố ghi nhớ. OBJ-04 cho phản hồi và tiến độ. OBJ-05 xây dựng thói quen. OBJ-06 hỗ trợ authoring tương tác. OBJ-07 mở rộng catalog và lựa chọn học có hướng dẫn. OBJ-08 quản trị chất lượng.

## Hành trình giá trị

- Tự học → khám phá → ghi danh → học và nhận phản hồi → xem tiến độ → lưu từ và ôn tập.
- Học có hướng dẫn → khám phá Teacher → xem khóa học → đăng ký → học bằng cùng engine → Teacher xem tiến độ được phép và hướng dẫn Learner.
- Học liệu → Teacher soạn và xem trước → gửi Admin kiểm duyệt → xuất bản → Learner học → Teacher xem thống kê tổng hợp và cải tiến phiên bản.

## Phạm vi và thứ tự

| Mức ưu tiên | Phạm vi target |
|---|---|
| Must | Identity, RBAC, onboarding, catalog, enrollment, Studio, workflow kiểm duyệt, course version bất biến và bài tập Instruction, MCQ, fill-blank, typing. Session, progress, kho từ và SRS. Teacher discovery và đăng ký học có hướng dẫn qua engine chung. |
| Should | Grammar qua Instruction và bài tập hiện có. Kế hoạch học, XP, daily goal, streak, dictionary có nguồn được duyệt, audio hợp lệ, Teacher analytics tổng hợp và version mới. |
| Theo dependency | Leaderboard sau XP ledger. IPA sau khi có dữ liệu phát âm được cấp quyền. Video runtime theo ưu tiên và quyền media. Placement Test là extension riêng. |
| Chờ quyết định riêng | Giao bài, nhận xét, lớp học, lịch hẹn, booking, chat, lớp học qua video, chấm thủ công, học phí, payment, commission, payout và hoàn tiền. |
| Hoãn | AI architecture-only trong M0–M7. |

Trạng thái runtime và bằng chứng được theo dõi theo từng UC. [UC status](../delivery/uc-status.md)

## Chỉ số đề xuất

| Chỉ số | Định nghĩa |
|---|---|
| Activation | Learner hoàn thành bài đầu trong 24 giờ trên lượt đăng ký hợp lệ. |
| Retention D7 | Learner có hoạt động học ngày thứ bảy trên cohort ngày đăng ký. |
| Completion | Enrollment hoàn tất trên tổng Enrollment cho chỉ số sản phẩm. |
| Due review completion | Mục từ đã ôn trên tổng mục từ đến hạn. |
| Teacher activation | Teacher gửi duyệt khóa đầu trên tổng số Teacher được cấp quyền authoring phù hợp. |
| Review SLA | Median thời gian từ submit đến quyết định. |

Mục tiêu định lượng cần dữ liệu thực tế. Thu thập fact tối thiểu, phân nhóm cohort và loại demo/bot. Teacher analytics theo phiên bản áp dụng mẫu số, cửa sổ và ngưỡng privacy của UC-25. [Phạm vi UC-25](../business/use-cases.md#uc-25--analytics)

## Tiêu chí demo tích hợp

Learner mới hoàn tất onboarding, ghi danh, học, nhận phản hồi, xem tiến độ và ôn từ. Teacher và Admin độc lập đưa một version từ draft đến publish. Learner có thể tìm Teacher và đăng ký khóa có hướng dẫn. Teacher chỉ xem được tiến độ được duyệt của quan hệ đang hợp lệ, với kiểm chứng Teacher ngoài phạm vi bị từ chối và quyền đọc bị thu hồi khi quan hệ kết thúc. [Acceptance plan](../testing/acceptance-test-plan.md)

Hai README và 37 ảnh tham chiếu cung cấp pattern sidebar, module catalogue, điều hướng nhiều cấp, focused lesson và learner home. EStudy dùng nhận diện, học liệu và policy riêng. [Reference và product gap](reference-analysis.md) · [UX/UI](../design/ux-ui.md)
