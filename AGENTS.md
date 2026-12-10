# EStudy — V6.2 Academic Demo Edition

**Quyết định chủ dự án 07/12/2026:** V6.2 frontend + Backend V3 tinh gọn. Đồ án môn học, dữ liệu giả, không khách hàng, không production, chấm xong archive. Máy triển khai **16 GB RAM**. Mục tiêu: giống V6.2, nghiệp vụ demo chạy trên .NET/SQL Server thật, seed/reset được, không lỗi trình diễn.

## Thứ tự ưu tiên
1. Yêu cầu mới nhất của chủ dự án; AGENTS.md và [rào RAM](docs/integration/RESOURCE-LIMITS-16GB.md) bắt buộc.
2. [DEMO-FIRST](docs/integration/DEMO-FIRST.md), [kế hoạch](docs/integration/INTEGRATION-PLAN.md), [prompt Codex](docs/integration/CODEX-MASTER-PROMPT.md).
3. Source nguyên bản tại docs/estudy-demo-v6.2/: chuẩn UI/UX, screen/flow và học liệu mẫu, không phải luật backend bắt buộc.
4. Source V3/test hiện có: bằng chứng và linh kiện tái sử dụng.
5. Tất cả tài liệu cũ, ADR/UC/FR/BR/AUTH, roadmap, release gate, acceptance matrix và .agents/skills chỉ tham chiếu/tùy chọn khi xung đột. Không đọc hết trước khi bắt đầu, không dùng gate production cũ làm veto.

## Frontend
Adopt source V6.2 vào client/; giữ JSX/JS, CSS, mascot, animation, typography, route, responsive, modal, flow. TS/TSX có thể cùng tồn tại. Không port máy móc vào shell V3 hay upgrade framework vô ích. Một app chính, reference giữ nguyên; không chạy cả hai server đồng thời. Nối HTTP thật; adapter hoặc DTO theo UI. LocalStorage chỉ cho UI preferences/draft/simulation rõ ràng, không fallback DB giả khi API lỗi.

## Backend và database
Giữ .NET 10/C#14, EF Core, SQL Server. Reuse cái có sẵn nếu nhanh; thay phần cản trở. Clean Architecture/Rich Domain tùy chọn; CRUD/direct EF/screen-specific API được phép. Breaking DTO/API/schema/migration đã duyệt. Self-study có thể dùng Enrollment engine hoặc module nhẹ riêng nếu nhanh hơn, nhưng chỉ một XP/progress/SRS policy nhất quán. Không microservices, broker/outbox mới, abstraction thừa, query tuning nếu không ảnh hưởng demo.
Dữ liệu local demo bỏ được. Cho phép đổi bảng, consolidate migration, initial migration mới, reset chỉ DB demo local xác minh cụ thể; kiểm server/database/connection, explicit reset flag; không drop unknown/remote/shared DB, không xóa volume dùng chung. SQL Server thật, seed tự động repeatable.

## Bảo mật/tính đúng tối thiểu
Identity/hash, cookie/CSRF, actor server, role/ownership cơ bản, validation/parameterized SQL, local-only Development guard. Không tự grant admin khi register, không secret thật, không public deploy. Advanced MFA/email/recovery có thể mô phỏng local rõ ràng. Không gỡ bảo mật đang chạy tốt chỉ vì có thể. Chấm xác định server-side cho kết quả có điểm, không tin XP/score/owner từ client, tránh double-submit/XP. Media local có quyền, không tải nguồn trái phép, không AI speech grading; ghi simulated/unscored/deferred.

## Thực thi và kiểm chứng (16 GB)
**Đọc RESOURCE-LIMITS-16GB.md trước mọi build/test/runtime.** Chỉ một workload nặng, một SQL/API/Vite/browser, không matrix, không dotnet test EStudy.slnx, không act, không full suite SQL/Chromium/load/upgrade, không nhiều agent thực thi đồng thời. Build API project -m:1, restore --disable-parallel; focused test class với tests/demo-light.runsettings; reference unit JS tuần tự. SQL Docker override 3 GiB/2048 MB nếu phù hợp. Giữ ~3 GB available; dưới 2.5 GB hoặc từ 85% RAM trở lên thì dừng/hoãn workload task, không kill process chủ máy.
Build backend/frontend tuần tự, fresh DB seed/reset, smoke thật Guest/Learner/Teacher/Admin, persist refresh/restart, media. Manual smoke có bằng chứng được phép; không full matrix. Test cũ có thể sửa khi chủ ý đổi contract; không xóa/skip để che bug, không báo PASS nếu chưa chạy. CI cloud không là local gate; có thể chuyển legacy CI sang manual khi tích hợp cần, ghi rõ lý do.
Tự quyết định lựa chọn thường ngày, không dừng ở plan. Commit checkpoint, ghi tiến độ để resume, bảo toàn user changes. Không tự merge main, deploy/archive. Báo actual result, giới hạn, lệnh chạy/reset, credentials giả và commit. Docs-only không bắt buộc đổi runtime/test.
