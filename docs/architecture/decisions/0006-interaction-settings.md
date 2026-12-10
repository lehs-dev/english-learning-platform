# ADR-0006 — InteractionMode và Difficulty theo capability

**Accepted direction và các invariant theo D05.** FR-27, UC-X03. [ADR-0003](0003-learning-attempt-modes.md) tiếp tục là nguồn cho Study/Practice/Test và attempt policy. Non-default runtime đợi learning stack và snapshot ownership ổn định.

| Chiều | Trách nhiệm |
|---|---|
| LearningMode | Retry, hint/reveal, feedback, scoring và Test answer secrecy theo B01–B04. |
| InteractionMode | Cách trình bày/input trong capability của activity, ví dụ Typing, Listening/typing với audio hợp lệ và ListenAndSpeak tự luyện nếu được duyệt. Grammar guided có thể là template. Video chỉ khai báo supported modes khi renderer và media sẵn sàng. |
| Difficulty | Authored variant hoặc mức hỗ trợ đã duyệt, được versioned với schema. Giá trị UI không tự nới lỏng rubric hoặc Test feedback. |

Phương án enum duy nhất tạo tổ hợp khó kiểm chứng và làm nhập nhằng grading. Đề xuất shape typed theo activity, advertise allowed combinations từ published/pinned resource, validate lại khi Start. Default legacy là behavior đã có, với version rõ ràng. Chọn settings ở setup, pin capability/interaction, difficulty và compatible settings version trong snapshot. Resume đọc snapshot. Đổi có chủ ý cần start/restart theo policy hiện có và một key mới. Unsupported/unknown version bị từ chối trước mutation, thiếu asset sau khi start trả controlled availability theo publication scope. Query route chỉ preselect sau validation.

Audio playback và local transient record/playback theo D09 là các capability độc lập. ListenAndSpeak dùng self-practice. Chốt allowlist cho từng asset/activity version và migration compatibility sau khi #45/#39/#27 thống nhất schema ownership. E2E-18 gồm unsupported combination không đổi dữ liệu, refresh/resume, request replay theo fingerprint, restart chủ ý, legacy default và Test answer secrecy. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions)
