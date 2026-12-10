# Báo cáo kiểm thử EStudy sau PR #78

Kiểm chứng trên SQL Server Developer cục bộ, API .NET 10 Development và frontend build từ `client/src/main.jsx`. Baseline GitHub `d150e70`. SQL dùng hai volume do tác vụ tạo, mỗi lượt chạy một container giới hạn 3 GiB. Luồng nâng cấp dùng `estudy-completion-check`, luồng tạo mới dùng `estudy-completion-fresh`. [Kế hoạch và giới hạn môi trường](ESTUDY-COMPLETION-PLAN.md)

| Kiểm tra | Kết quả quan sát |
| --- | --- |
| Baseline API Release và Vite | PASS. Một warning compiler `CS9107` đã tồn tại ở `AccountKindIdentity.cs`. |
| Seed baseline trên volume SQL mới | PASS. Đã chạy migrations và seed `EStudyM0DemoV62`. Smoke bốn vai trò đọc dữ liệu SQL. |
| `ReviewScheduleTests` | PASS 21/21. Lần đầu VSTest bị sandbox chặn socket, lần chạy lại được phép dùng loopback. |
| `EnrollmentUseCaseTests` | PASS 12/12, gồm từ chối ghi danh miễn phí vào khóa có phí. |
| `ExerciseEvaluatorTests` | PASS 41/41, gồm Unicode tổ hợp, hoa/thường, dấu cuối và các câu trả lời không hợp lệ. |
| `SessionAssistanceTests` | PASS 17/17, gồm giữ điểm sau thao tác Reveal. |
| `QuizExerciseTests` | PASS 8/8, gồm 0/50/100%, lựa chọn trùng/sai phạm vi và đối chiếu lời giải. |
| `npm --prefix client run test:reference` | PASS 5/5 tệp unit JS của bản tham chiếu theo bộ đếm Node. |
| Migration học phí trên DB có dữ liệu | PASS. Giá cũ mặc định 0, seed lặp lại, khóa mẫu 149.000 VND, ghi danh miễn phí bị từ chối từ server. |
| Migration bình luận, ngân hàng câu hỏi và điểm Quiz | PASS trên DB hiện hữu. Smoke phát hiện constraint cũ chặn điểm 1/2 với lỗi 500. Migration `AllowPartialQuizScores` giới hạn ngoại lệ cho evaluator `quiz/1`. Smoke sau đó lưu và đọc lại 1/2 và 2/2. |
| Fresh SQL hiện tại | PASS. Tạo volume riêng, migrate toàn bộ và seed, gồm migration `AddAcademicAssignmentBatches`. Chạy smoke bốn vai trò và đọc lại một snapshot qua lần khởi động lại API. |
| Docker Compose và bốn cổng | PASS. `academic-demo.sh up` build API và Nginx tuần tự. Ba service healthy, Chromium đi qua bốn hostname loopback, kiểm vai trò và cookie theo hostname. Đăng xuất khỏi Admin giữ phiên Learner và Teacher. Restart backend container đọc lại snapshot qua Nginx. |
| Reset SQL demo | PASS. Đối chiếu project `estudy-completion-fresh`, volume `estudy-completion-fresh_estudy-sql` và `DB_NAME()` trước khi chạy `--reset-demo`. API migrate/seed và ba service healthy sau khi khởi động lại. |
| Signup và Teacher provisioning | PASS HTTP. Duplicate signup giữ dữ liệu gốc, role gửi từ client không có hiệu lực, cookie Remember Me, approval và activation replay. Đã kiểm nâng một hồ sơ `Approved` từ baseline chưa có Teacher thành tài khoản riêng. |
| Hồ sơ Learner và LearningProfile | PASS HTTP trên stack Compose sau reset. Cài đặt V3 được đọc lại trong Academic, thay đổi từ revision cũ nhận 409. Các lần lưu giữ timezone V3 và chế độ bí danh, và cập nhật thời lượng về cùng một nguồn. |
| Runner và learning grading | PASS HTTP. Test chuyển câu và nộp trong một lệnh, ẩn feedback khi làm, giữ draft/cursor, loại thời gian pause. Bài Teacher có chấm chuẩn hóa, chặn Reveal sau khi có điểm và giữ đáp án đã nhập riêng với tham chiếu. |
| Tra từ và ôn theo CEFR | PASS HTTP. Tra từ theo chiều Anh/Việt, biến thể tiếng Anh, tiếng Việt không dấu. Nhóm C2 nhận đúng từ và từ chối ID thuộc A1. Chromium mở nhóm C2 và tra nghĩa tiếng Việt. |
| Bình luận và moderation | PASS HTTP. Kiểm quyền Guest/Learner/Teacher khác, sửa bản cũ, reply, report, Admin ẩn và Teacher ẩn trong khóa sở hữu với audit. Bình luận đã gỡ giữ cấu trúc thread. |
| Roster, quyền và Admin Analytics | PASS HTTP. Một Learner có hai ghi danh, điểm Quiz, cửa sổ UTC+7, audit ẩn bình luận, thu quyền Teacher làm phiên cũ hết hiệu lực. Roster phân biệt hoàn thành một bài trong khóa hai bài với ngày hoàn thành toàn bộ. |
| Assignment và Daily Plan | PASS HTTP. Một lượt giao 2 Learner × 2 nội dung, replay cùng yêu cầu, hạn nộp, 0 điểm, ngưỡng đạt, phản hồi, thu hồi và hiển thị việc được giao với thời gian còn lại. |
| Kiểm duyệt | PASS HTTP. Reviewer đọc đáp án và lời giải, yêu cầu sửa, Teacher sửa và gửi lại. Yêu cầu duyệt cũ bị từ chối. Admin duyệt, xuất bản, tạm ẩn và khôi phục. Người học đọc lại outline và phát video trên cùng phiên sau khi khôi phục. Lệnh từ revision cũ và lệnh từ Teacher bị từ chối. |
| Media của bài học | PASS HTTP với WebM tổng hợp 2 giây, VTT và transcript có allowlist hash. Kiểm tải lên, Ready scan, Teacher preview, Admin reviewer, tải Range/caption từ phiên Learner. Phát hành bản mới giữ quyền mở giáo trình và media của bản đã ghi danh, bản cũ rời danh mục công khai. |
| Chromium danh mục và account | PASS 1280/390 px giá và trạng thái khóa. PASS 390 px validation khi rời ô, hiện/ẩn, đăng ký, cookie và reload. |
| Chromium Test Runner | PASS 390 px một thao tác mỗi câu, giữ mode/intent, pause, reload và kết thúc. |
| Chromium Quiz, bình luận và media | PASS. Chấm 2/2, xem lời giải sau khi nộp, đợi server lưu bình luận, reload, sang bài kế tiếp, quay về đúng phiên, phát video và bật phụ đề. |
| Studio trên SQL | PASS HTTP. Tạo, đổi tên và đổi thứ tự section, chuyển bài giữa nhóm, thêm/sửa/xóa Text, sắp thứ tự Text và Quiz và đọc preview đã lưu. |
| Audio của bài học | PASS HTTP và Chromium. Tải WebM audio, thay thế video có xác nhận, gỡ, gắn lại, kiểm quyền phát và Range. Chromium phát được trên phiên bản đã ghi danh và mở được bản chép lời. Dùng API trên host với FFmpeg và danh sách hash được duyệt. |
| SRS dùng chung với V3 | PASS HTTP. Seed chuyển đúng stage, ngày ôn, XP và lịch sử. Gỡ rồi thêm lại giữ lịch. Hai lượt nộp đồng thời qua hai API chỉ cộng 2 XP, và Again hẹn sau 10 phút. |
| Daily Plan trên SQL | PASS HTTP. Kiểm bài kế tiếp chưa được giao, URL tiếp tục phiên đang mở, số phút giảm sau khi trả lời, giữ mục đã hoàn thành hôm nay và ẩn gợi ý trùng bài được giao chưa làm. |
| Vòng đời tài khoản và báo cáo theo quyền | PASS HTTP. Admin tạo ba loại tài khoản, mở khóa và cấp lại Teacher activation. Chromium qua cổng Admin tạo/vô hiệu hóa Learner, lọc báo cáo Teacher theo khóa, bài và ngày, và mở Admin Analytics 30 ngày. |
| Khôi phục mật khẩu cục bộ | PASS Chromium và Mailpit. Email tồn tại và email không đăng ký cùng nhận 204. Liên kết đổi mật khẩu dùng một lần. Cookie cũ hết hiệu lực, mật khẩu cũ bị từ chối và đăng nhập bằng mật khẩu mới thành công. |
| Avatar Learner | PASS migration trên SQL có sẵn và Chromium. Nhận JPG, PNG và WebP, lưu thumbnail PNG. Trả 401 khi chưa đăng nhập, 409 với chủ hoặc revision không đúng, 400 khi định dạng giả hoặc ảnh hỏng, 413 với tệp vượt 2 MB. Tải lại vẫn thấy ảnh và gỡ được. |
| Lưu trữ khóa | PASS migration trên SQL có sẵn và HTTP. Chủ khóa đóng công bố, danh mục và ghi danh mới trả 404. Học viên đã ghi danh vẫn mở giáo trình và media. Admin thấy trạng thái riêng và audit. Bản sửa mới công bố được sau duyệt và từ chối ID công bố cũ. |
| Báo cáo nhiệm vụ Teacher | PASS HTTP và Chromium. Bộ lọc theo ngày, phiên bản và bài trả 4 nhiệm vụ thuộc kịch bản, gồm 2 đúng hạn, 1 muộn và 1 thu hồi. Ngày trước khi giao trả 0. Teacher khác nhận 404 với khóa ngoài phạm vi. |
| Build hiện tại và EF | PASS API Release và Vite. `dotnet ef migrations has-pending-model-changes` báo model khớp migration mới nhất. Bộ smoke HTTP bốn vai trò chạy lại và đọc snapshot sau restart API. |
| Compose sau hai migration mới | PASS. Build API và Nginx theo thứ tự trên project `estudy-completion-fresh`, cả ba service healthy. Chromium kiểm bốn hostname, hồ sơ Teacher, báo cáo, Admin Analytics và tài khoản. Đọc lại snapshot SQL qua Nginx, và tải/đọc/gỡ ảnh PNG ngay trong image API. |
| Vòng 2 — Quiz nháp và ngân hàng câu hỏi | PASS build API/Vite, HTTP trên SQL đã có dữ liệu và `tests/academic_demo_studio.cjs`. Chromium tạo/tìm/sửa đoạn đọc, nhân bản/lưu trữ, tạo rồi sửa Quiz bằng thêm/bỏ/đổi thứ tự và tải lại. HTTP giữ ID và rubric của câu đã ghim, kiểm điểm tối đa sau khi thêm/bỏ, từ chối revision cũ và bản đang duyệt. CRUD chương từ chối xóa khi còn bài và đánh lại thứ tự sau khi xóa chương trống đầu danh sách. |
| Vòng 2 — Upload media trực tiếp | PASS API Release, Vite, `VideoPlaybackTests` 11/11 và EF model khớp. API migrate rồi khởi động trên SQL có dữ liệu. `tests/academic_demo_media.py --direct` xác minh quyền, nguồn, MIME, dung lượng, chống phát khi PendingScan, Quarantined khi MP4 hỏng, retry cùng nội dung, Admin duyệt và Learner phát theo Range. Chromium Teacher tải và phát MP4 và MP3 trong nháp với cả hai tệp bổ sung để trống. |
| Vòng 2 — Khám phá và bản đã ghi danh | PASS `EnrollmentUseCaseTests` 13/13, HTTP trên SQL và Chromium. Hai phiên Admin xuất bản đồng thời cho một thành công và một 409. Hai phiên cùng một Learner POST ghi danh ở phiên bản mới trả đúng ID cũ. Người khác nhận phiên bản mới. Guest thấy khóa trong kết quả tìm kiếm, Learner đã ghi danh thấy tổng 0 và mở đúng bản ghim từ trang chi tiết phiên bản mới. |
| Vòng 2 — Lịch sử và phục hồi phiên | PASS HTTP bốn vai, SQL và Chromium. `academic_demo_history.py` tạo 151 bản ghi mô phỏng mới hơn ở tài khoản thử riêng. Trang 8 còn 12 mục, trang chi tiết 38 còn 4 mục, và cấm retry bằng tài khoản khác. Chromium qua cả 8 trang thật rồi mở phiên Test cũ với đúng ID và draft `am`. |

## Phạm vi bằng chứng

- Smoke HTTP sử dụng `tests/academic_demo_smoke.py`. Các lệnh `--verify` đọc lại dữ liệu đã tạo sau restart khi cùng volume và Data Protection keys. Smoke kiểm các giá trị nghiệp vụ cụ thể trong JSON.
- Browser chạy `tests/academic_demo_browser.cjs` với một trang Chromium, dùng kích thước desktop và mobile lần lượt. Bộ test ghi nhận lỗi console, HTTP từ 400 và request thất bại. Tài nguyên 304 và request bị hủy do điều hướng được xử lý theo ngữ nghĩa của trình duyệt.
- `tests/academic_demo_portals.cjs` chạy một trang Chromium qua Nginx để kiểm hostname, guard theo vai trò và cookie.
- Lượt HTTP chạy sát nhau từng chạm giới hạn đăng nhập theo IP và nhận 429. Smoke độc lập đã vượt qua. Các workflow cũ hoặc full suite SQL/Chromium nằm ngoài ngân sách máy 16 GB. Warning EF về query include nhiều collection còn xuất hiện.
- Restore 10.0.14 từng báo `NU1902` cho `Microsoft.AspNetCore.Identity.EntityFrameworkCore`. Đã nâng Identity, OpenAPI, EF và công cụ EF lên `10.0.16`. Restore và build bằng SDK `10.0.405` hết NU1902, EF model khớp. API dùng runtime `10.0.16` trên host, seed được trên SQL đã có dữ liệu và đọc lại snapshot tài khoản, tiến độ, từ vựng, bài giao và danh mục. Còn warning CS9107 hiện hữu trong `AccountKindIdentity`. [Advisory Microsoft](https://github.com/advisories/GHSA-47j5-f64q-w7xc)
- [Issue Tracker](ESTUDY-ISSUE-TRACKER.md) ghi phần còn lại của từng issue, gồm các yếu tố chưa được nghiệm thu browser hoặc chưa triển khai.
- Hosted `UC-06 SQL (fresh)` tại `98842cb` thất bại trên cả push và PR khi fixture dùng ghi danh cũ để mở bài của bản mới. `2ad5716` kiểm riêng bản ghim và ghi danh của Learner mới, vẫn kiểm snapshot và truy cập chéo. Cả 8 job sau cập nhật đã xanh. [CI phát hiện lỗi](https://github.com/lehs-dev/english-learning-platform/actions/runs/48557973007) · [UC-06 SQL sau sửa](https://github.com/lehs-dev/english-learning-platform/actions/runs/48558637831)
