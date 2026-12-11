# Chính sách demo-first đã duyệt

> Chính sách tại mốc tích hợp 07/12/2026. Tra yêu cầu hiện hành và hướng dẫn thực thi tại [PRODUCT.md](../PRODUCT.md) và [AGENTS.md](../../AGENTS.md).

Đồ án EStudy local/Development, dữ liệu tổng hợp, không khách hàng/SLA/vận hành sau chấm. Ưu tiên: UI V6.2 đẹp đúng > demo chạy thật > SQL thật > reset/seed/start dễ > kiến trúc. [Rào RAM 16 GB](RESOURCE-LIMITS-16GB.md) bắt buộc.

| Giữ | Có thể đơn giản hóa/bỏ |
|---|---|
| React/Vite V6.2, .NET 10, EF Core, SQL Server | TS-only, strict DDD/CQRS, abstraction bắt buộc |
| Code V3 hoạt động | Tương thích API/migration/dữ liệu demo cũ |
| Kết quả học nhất quán | Tối ưu query, concurrency phức tạp |
| Login/hash/role/ownership/cookie/CSRF cơ bản | MFA/recovery/email production, exhaustive security test |
| Seed/reset, build và smoke thật tuần tự | Full CI local, load/stress/race/upgrade matrix, coverage |
| Media có quyền, local-only guard, báo cáo trung thực | Production scanner/storage/monitoring/legal release |

Cho phép CRUD/direct EF, đổi schema/migration, API theo màn hình, self-study riêng nếu phù hợp. Chỉ reset DB demo local xác minh, không remote/shared/unknown, không xóa volume chung. Không rewrite toàn backend vì triết lý mới. Không mock fallback khi API lỗi. External payment/refund/email/notification mô phỏng có nhãn, không giao dịch thật/AI provider.
Tài liệu production giữ làm evidence, không là gate. Deferred cũ không veto tính năng demo đơn giản. Ưu tiên luồng chấm, ghi giới hạn. Source V6.2 gốc giữ nguyên; UI/screenshot là chuẩn, mock logic không phải backend truth. Không hỏi chủ dự án mọi lựa chọn nhỏ.
