# ADR-0004 — Learning Path và Curriculum đa module

**Accepted direction và contract lát đầu theo D03.** FR-26 và UC-X01. Track đơn module dùng Course/Section/Lesson. Curriculum phối hợp bài gõ câu, grammar và nhóm từ qua resource references của module tương ứng. [Reference](../../product/reference-analysis.md)

## Lựa chọn

| Phương án | Tác động |
|---|---|
| Dùng Course như Curriculum | Reuse authoring/publication và enrollment. Phù hợp một track có bài sở hữu bởi cùng version. Khó ghép resource khác module mà vẫn giữ version và provenance. |
| Composite Curriculum version | Một mapping đọc được, có chapter/item ordering, version và publication rule riêng. Thêm lifecycle/change-control cho composition. |
| Query từ metadata/tags | Phù hợp catalog browse và thí nghiệm UI. Membership thay đổi khó giải thích completion và lịch sử chương. |

Dùng Course cho track đơn module và composite cho lộ trình đa module. `LearningPath` có stable ID, `CurriculumVersion` chứa Chapter/Item có thứ tự và typed references tới published resource version. Lựa chọn của Learner pin composition version. PathProgress đọc committed facts cùng resource/version. Stable logical item key chỉ đi qua phiên bản khi provenance khớp. Điều phối schema cùng existing aggregates ở implementation slice. [ERD impacts](../database/erd.md#9-phase-2-domain-và-schema-impact)

## Quy tắc lát đầu

- Learner được chọn chương và bài hợp lệ. Next action dùng thứ tự đã ghim và committed progress. Chuyển path/version qua thao tác explicit, lưu lựa chọn mới và giữ history của lựa chọn trước. Lát đầu dùng thứ tự gợi ý và không có hard prerequisite.
- Canonical lesson launch sử dụng pinned Enrollment và engine hiện có. Hai entry points dẫn tới cùng Lesson version giữ một ngữ nghĩa hoàn thành. XP lấy logical lesson/section và BR-038, tránh nhân đôi khi cùng activity xuất hiện tại nhiều nơi.
- Validate reference và quyền khi publish, đọc và start. Ordinary supersession giữ lịch sử theo policy. Emergency block làm item unavailable với alternative hợp lệ, dữ liệu cũ giữ nguyên.
- Teacher có thể sử dụng cùng reference trong assignment sau TG-05. Việc chia sẻ path history cần policy dữ liệu riêng.

Gate E2E-17, concurrent publication, hidden item ở direct URL, back/refresh đúng chapter, two entry points same facts, fresh/populated upgrade nếu tạo schema. Thiếu mapping có provenance thì giữ flagged records để review. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions) · [Acceptance](../../testing/acceptance-test-plan.md#phase-2-e2e-14-25)
