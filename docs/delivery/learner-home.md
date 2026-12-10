# Trang chủ Learner

Khi hoàn thành hồ sơ lần đầu từ trang gốc, Learner vào `/learn/home`. Trang cũng mở được từ thanh điều hướng. Chi tiết đã mở bằng link riêng giữ đường dẫn khi hoàn thành hồ sơ. Thẻ khóa học, ngữ pháp, bộ từ vựng và từ điển dẫn đến tuyến đang hoạt động. CEFR lấy từ hồ sơ đã lưu. Thẻ mục tiêu hiển thị số phút đã ghim cho ngày học.

`GET /api/v1/learner-home` yêu cầu cookie hợp lệ, quyền Learner và onboarding. Query chọn phiên gần đây nhất còn Active hoặc Paused của owner trên phiên bản đã ghim. Nút mở bài dùng link của chính phiên đó. Số từ đến hạn dùng UTC cutoff của SRS. Lộ trình ghim đúng version đã chọn, và ba Enrollment gần đây hiển thị số lesson đã hoàn thành hoặc từng đạt. Refresh chỉ đọc. Khi tài khoản đổi hoặc mất phiên đăng nhập, giao diện bỏ kết quả cũ.

Tổng XP đọc committed ledger của Learner. Active time, Daily Goal và streak đọc từ committed study days. Thanh điều hướng mở bảng xếp hạng từ XP đã commit. Daily Plan và Teacher-guided còn mở. [Leaderboard](uc15-leaderboard.md) [XP ledger](uc15-xp-ledger.md) · [Study day](uc14-study-day.md)

## Kiểm thử

- `tests/uc07_submit.py` qua Mailpit, onboarding, Home và vào Catalog để học.
- `tests/e2e17_curriculum.py` kiểm Home theo owner, quyền, số từ đến hạn, link đến phiên đang học, lộ trình ghim và số bài hoàn thành trước/sau khi học. Ca Chromium chạy 390 và 1280 px trên API thật.
- `tests/uc03_browser.py` kiểm onboarding, Home và chuyển tài khoản trên Chromium với API mô phỏng.
