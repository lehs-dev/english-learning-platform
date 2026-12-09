# EStudy — V6.2 Academic Demo Edition

Đồ án học tiếng Anh chạy local. App chính dùng giao diện V6.2 trong `client/`, API .NET 10 và SQL Server từ Backend V3. Bản tham chiếu V6.2 được lưu tại `docs/estudy-demo-v6.2/`.

Để chạy cả ba container, sao chép `.env.example` thành `.env`, điền mật khẩu và chạy `bash scripts/academic-demo.sh up`. Có thể mở bốn vai trò trong cùng một trình duyệt qua các địa chỉ riêng. [Hướng dẫn Docker và bảng cổng](docs/integration/ACADEMIC-DEMO-RUNBOOK.md#chạy-ba-container)

- Tài liệu kỹ thuật, ERD, hướng dẫn bốn vai trò, bằng chứng kiểm thử và kịch bản bảo vệ. [Bộ bàn giao Academic Release](docs/academic-release/README.md)
- Khởi động, seed/reset, tài khoản giả và kịch bản chấm. [Runbook Academic Demo](docs/integration/ACADEMIC-DEMO-RUNBOOK.md)
- Kết quả chạy, giới hạn và trạng thái tích hợp. [Tiến độ](docs/integration/IMPLEMENTATION-STATUS.md) · [Checklist](docs/integration/DEMO-CHECKLIST.md)
- Ngân sách 16 GB RAM, lệnh build tuần tự và cách smoke nhẹ. [Giới hạn tài nguyên](docs/integration/RESOURCE-LIMITS-16GB.md)
- Hợp đồng demo và tài liệu lịch sử. [Chính sách demo-first](docs/integration/DEMO-FIRST.md) · [Mục lục tài liệu](docs/README.md)
