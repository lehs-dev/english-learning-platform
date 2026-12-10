# UC-15 — Bảng xếp hạng từ XP ledger

E03 đọc XP đã commit theo BR-043/044. Candidate dùng calendar từ PR #37 tại `4239cd860850e65ad728ca167b026b337f6a5f45`. [Quy tắc đã duyệt](../business/rules.md#leaderboard)

`GET /api/v1/leaderboard?period=daily|weekly|monthly|all-time&page=1` yêu cầu Learner active, đã xác thực email và onboarding. API `no-store`. Nhóm xếp hạng gồm Learner đủ điều kiện có XP dương. SQL lấy SUM bigint từ ledger, loại tài khoản suspend/khác account kind trước khi tính hạng. Kỳ ngày, tuần từ Thứ Hai và tháng theo `Asia/Ho_Chi_Minh`, dùng UTC start-inclusive/end-exclusive. Bảng dùng competition rank 1, 2, 2, 4. ID nội bộ chỉ tham gia thứ tự ổn định của hàng đồng điểm khi phân trang. API trả tối đa 20 hàng và thứ hạng riêng của người đang đọc.

`ShowName` lấy đúng tên đã chọn trong Settings. `Anonymous` và tên trống dùng mã mờ theo Learner và kỳ. Bí mật 32 byte được tạo lúc khởi động lần đầu trong thư mục Data Protection riêng trên môi trường Development. HMAC giữ alias qua restart khi thư mục khóa được giữ, đổi giữa các kỳ. Một lần đọc sử dụng profile hiện hành. Response của người khác chỉ có hạng, tên hiển thị, XP và cờ `isYou`. Lần đọc trả `accountId` của chính viewer để React loại response từ phiên cũ. Thay đổi chế độ tên không đổi XP/hạng.

Đường dẫn `/learn/leaderboard` hỗ trợ kỳ và số trang trong URL. UI khôi phục Back/reload, chỉ đọc API chính thức, hiển thị loading/error/empty và hạng của Learner. Fraud exclusion và XP reversal còn phụ thuộc contract quyền và signed reversal ledger. Candidate không có migration cho lượt đọc này.

## Kiểm chứng

`python tests/uc15_leaderboard.py --sql-container <container> --database EStudyM0LeaderboardCI --screenshot-dir <thư-mục>` chạy SQL Server/Mailpit/cookie/CSRF và Chromium 390/1280 px. Hai khoản XP thực được ghi từ due SRS. Fixture SQL cô lập tạo các tài khoản, review logs và XP còn lại để kiểm 22 hàng đồng hạng qua ranh giới trang, lấy hạng 24 kế tiếp, cutoffs trước/đúng đầu/cuối kỳ và exclude tài khoản suspend, chưa xác thực hoặc Teacher. HTTP kiểm guest/onboarding, privacy ở phiên khác, thay alias theo kỳ và qua restart cùng thư mục khóa. Browser kiểm nav, chọn kỳ, phân trang và Back. Unit test calendar kiểm UTC+7, chuyển tuần/tháng/năm và all-time.

Local đạt 445 xUnit, Release, TypeScript/Vite, EF không drift và actual SQL/HTTP/Chromium. Ảnh `uc15-leaderboard-*.png` thuộc artifact retention.
