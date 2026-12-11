# Tài liệu EStudy

- Yêu cầu nghiệp vụ hiện hành và hướng dẫn sửa. [PRODUCT.md](PRODUCT.md) · [AGENTS.md](../AGENTS.md)
- Cách chạy, seed và xác minh demo. [Runbook](integration/ACADEMIC-DEMO-RUNBOOK.md) · [Rào RAM 16 GB bắt buộc](integration/RESOURCE-LIMITS-16GB.md)

## Academic Release sau Feature Freeze

- [Mục lục bàn giao V6.2](academic-release/README.md) tập hợp SRS, Use Case, kiến trúc, API, database, ERD, báo cáo kiểm thử và tài liệu bảo vệ.
- [Cài đặt](academic-release/INSTALLATION-GUIDE.md) · [Hướng dẫn sử dụng](academic-release/USER-GUIDE.md) · [Kịch bản bảo vệ](academic-release/DEMO-SCRIPT.md).

## Tham chiếu theo mốc tích hợp

- Chính sách, kế hoạch ban đầu và kết quả kiểm chứng theo mốc. [DEMO-FIRST](integration/DEMO-FIRST.md) · [Kế hoạch](integration/INTEGRATION-PLAN.md) · [Master Prompt](integration/CODEX-MASTER-PROMPT.md) · [Checklist](integration/DEMO-CHECKLIST.md)
- Mã nguồn giao diện tham chiếu. [V6.2](estudy-demo-v6.2/REFERENCE-STATUS.md)

## Historical index (original)

# EStudy V3 — Specification baseline v0.1

EStudy dùng .NET 10, C# 14, EF Core, SQL Server và React theo Clean Architecture/Rich Domain. Tài liệu ghi quyết định của chủ dự án cho Self-learning, Teacher-guided learning và Admin phân quyền linh động. Phân tích Phase 2 đối chiếu hai README AIO English và 37 ảnh được cung cấp. [Phạm vi bằng chứng](product/reference-analysis.md)

## Thứ tự đọc và nguồn chuẩn
| Tài liệu | Nội dung |
|---|---|
| [product/vision.md](product/vision.md) | Self-learning, Teacher-guided learning, phạm vi và chỉ số |
| [product/reference-analysis.md](product/reference-analysis.md) | AIO reference, functional decomposition cho bốn actor và Product Gap Analysis |
| [product/feature-parity.csv](product/feature-parity.csv) | Traceability từng feature, bằng chứng, runtime, schema/API/UI và acceptance |
| [business/glossary.md](business/glossary.md) | Ubiquitous language |
| [business/rules.md](business/rules.md) | BR-001–059 và AUTH-001–012 |
| [business/authorization.md](business/authorization.md) | Actor, permission matrix và policy |
| [business/use-cases.md](business/use-cases.md) | UC-01–30, exception và outcome |
| [business/workflows.md](business/workflows.md) | Event storming, state machines, transaction |
| [requirements/functional.md](requirements/functional.md) | FR, ưu tiên và traceability |
| [requirements/user-stories.md](requirements/user-stories.md) | US và acceptance criteria |
| [requirements/non-functional.md](requirements/non-functional.md) | NFR và release gates |
| [domain/model.md](domain/model.md) | Context, aggregates, conceptual ERD |
| [domain/data-dictionary.md](domain/data-dictionary.md) | Schema roadmap, constraints, versioning |
| [architecture/database/README.md](architecture/database/README.md) | Đặc tả database target M0–M7 (proposed), ERD, physical data dictionary, policy & rollout; chưa phải migration |
| [design/ux-ui.md](design/ux-ui.md) · [route map](design/route-map.md) | IA, screen inventory, route behaviors, design system và UI acceptance |
| [architecture/system-design.md](architecture/system-design.md) | Layers, deployment, API, identity |
| [architecture/api-contract.md](architecture/api-contract.md) | API starter và contract dự kiến |
| [architecture/decisions/0001-baseline.md](architecture/decisions/0001-baseline.md) | ADR |
| [architecture/decisions/0002-teacher-guided-learning.md](architecture/decisions/0002-teacher-guided-learning.md) | Gap analysis và quyết định còn mở cho Teacher-guided learning |
| [architecture/decisions/0003-learning-attempt-modes.md](architecture/decisions/0003-learning-attempt-modes.md) | Study/Practice retry, Test final và ACK |
| [ADR-0004](architecture/decisions/0004-curriculum.md) · [ADR-0005](architecture/decisions/0005-daily-plan.md) | Curriculum và Daily Plan (đề xuất) |
| [ADR-0006](architecture/decisions/0006-interaction-settings.md) · [ADR-0007](architecture/decisions/0007-teacher-assignment.md) | InteractionMode/Difficulty và Teacher Assignment (đề xuất) |
| [testing/acceptance-test-plan.md](testing/acceptance-test-plan.md) | Test scenarios, demo, gates |
| [delivery/backlog.md](delivery/backlog.md) | Milestones và task dependencies |
| [delivery/verification.md](delivery/verification.md) | Trạng thái thực tế, hạn chế, kiểm chứng |
| [delivery/integration-plan.md](delivery/integration-plan.md) | Baseline, thứ tự review và merge, rủi ro tích hợp |

BR/AUTH, [chính sách rollout](architecture/database/policies-rollout.md) và ADR ghi đề xuất tại mốc V3, gồm XP, ngưỡng đạt mặc định 80% và lịch SRS. [Trạng thái UC](delivery/uc-status.md) và [kiểm chứng](delivery/verification.md) ghi phạm vi runtime theo SHA.

- [UC-01 registration and verification](delivery/uc01-registration.md) — M1 implementation notes and test scope.

- [UC-02 đăng nhập và khôi phục mật khẩu](delivery/uc02-authentication.md) — Contract, policy, test commands và verification.

- [UC-03 Learning Profile và Onboarding](delivery/uc03-learning-profile.md) — policy, API, verification, Muse handoff.

- [UC-19/20 reorder và exercise regression](delivery/uc19-20-regression.md) — SQL matrix, contract, recovery.

- [UC-09 pause/resume](delivery/uc09-pause-resume.md) — contract, transition tests, integration gates (Draft).

- UC-23 ghi review request theo vòng và giữ provenance của dữ liệu lịch sử. [Hợp đồng và kiểm thử](delivery/uc23-review-rounds.md)

- UC-26 cung cấp hàng chờ phân trang và chi tiết chỉ đọc theo version M0. [Hợp đồng, kiểm thử và phần còn lại](delivery/uc26-admin-queue.md)

- [UC-10 Vocabulary](delivery/uc10-vocabulary.md) ghi hợp đồng canonical sense, kho từ và quyền nội dung.

- [UC-11 SRS](delivery/uc11-srs.md) ghi cách ôn, migration và kiểm chứng.
