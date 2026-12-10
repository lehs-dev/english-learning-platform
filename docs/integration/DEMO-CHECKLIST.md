# Checklist nghiệm thu Academic Demo (16 GB RAM)

Chỉ đánh dấu các mục có bằng chứng. Lệnh chạy, kết quả và giới hạn được ghi trong checkpoint. [Tiến độ tích hợp](IMPLEMENTATION-STATUS.md)

- [x] Source V6.2 nhập 115/115 gốc và lockfile, manifest khớp ZIP. Thư mục reference không đổi trong tích hợp.
- [x] Unit reference JS 80/80 chạy tuần tự. `ReviewScheduleTests` 21/21.
- [x] Kiểm RAM, SDK, Node và SQL. Reference build, chụp và so landing desktop 1280/mobile 390 với app chính. Đóng reference trước app chính.
- [x] Build API Release một MSBuild node, client production build và migration khớp model.
- [x] Reset từ DB SQL Server riêng, migrate và seed tự động. Seed lặp giữ dữ liệu đã ghi. Đã đưa DB thử về fixture gốc và đọc lại thành công.
- [x] Guest học thử và xem catalog, Learner đăng ký/onboarding, Home, Daily Plan và chọn giáo trình từ SQL.
- [x] Typing/Grammar có chấm server, nhận hỗ trợ, kết quả và lịch sử, XP cộng một lần. Tải lại tiếp tục phiên đang học.
- [x] Cú tra và lưu từ, ôn đến hạn theo P-05/v1, kiểm điểm rỗng của mục ôn. Từ và lịch ôn tồn tại trong SQL.
- [x] IPA tự xác nhận và thu bằng micro giả lập Chromium, Reading/Video chấm khách quan. Ba MP4 phát, cả sáu track VTT tải được cue.
- [x] Teacher dashboard, roster, giao bài, bài nộp đúng hạn và CRUD nháp khóa/bài/bài tập. Admin người dùng, xét ứng tuyển, công bố thông báo và duyệt/xuất bản khóa.
- [x] Một Chromium/page, desktop 1280 và mobile 390 tuần tự. Lượt hoàn chỉnh không có exception trình duyệt hay HTTP 5xx.
- [x] Sau restart đọc lại hồ sơ, XP, phiên học, từ đã lưu, bài giao, ứng tuyển và khóa đã xuất bản.
- [x] Runbook có lệnh chạy/reset/seed, tài khoản giả, kịch bản chấm và các chức năng mô phỏng hoặc hoãn.
- [x] Giữ nguyên giới hạn RAM, không chạy full CI/test matrix local và không merge/triển khai.

- [x] Demo Polish kiểm riêng ẩn phiên bản khóa, giữ kết quả cũ, thu quyền Teacher và cấp lại.

Chưa kiểm trên micro thật. [Runbook](ACADEMIC-DEMO-RUNBOOK.md)
