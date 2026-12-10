# Kịch bản nghiệm thu V6.0

Reset seed V6 trước mỗi kịch bản độc lập; không cần xóa dữ liệu tự học. Đăng xuất role cũ rồi đăng nhập tài khoản trong README.md trên cùng origin. Các ngày seed tương đối theo lúc reset. Model test dùng `seed(now)` và `execute`/`reconcile` với thời điểm inject; không phải test browser. Các bước dưới là checklist thao tác, chưa có kết quả E2E. **MODEL PASS** chỉ xác nhận assertion được lập trình ở test tương ứng, không phải mọi nhánh của scenario. Kiểm tra chi tiết `tests/v6-service.test.mjs`, `tests/*.test.mjs`, `test-output.txt`, `TEST-RESULTS.md`, `GAPS.md`.

| Test ID | Seed / bước thao tác từ yêu cầu nghiệm thu | Expected | Actual / phạm vi xác nhận |
|---|---|---|---|
| TC-REG-01 | Guest đăng ký, onboarding, học một câu, tra từ/ôn SRS | Luồng tự học cũ hoạt động, không phát sinh enrollment sai | MODEL PASS — TC-REG-01 model: đăng ký Student, email unique, không tạo ghi danh; UI NOT RUN |
| TC-COURSE-01 | Teacher tạo khóa với text + resource chung + câu riêng + đề, lịch; gửi duyệt | Draft → PendingReview, không thấy trên catalogue | MODEL PASS — TC-COURSE-01: tạo bản nháp, lịch, block rồi gửi duyệt, không công khai; UI NOT RUN |
| TC-COURSE-02 | Review Admin duyệt, Learner tìm khóa | Publish đúng bản, preview công khai không lộ link/đáp án | MODEL PASS — TC-COURSE-02: approve, public projection không có payload / link; UI NOT RUN |
| TC-COURSE-03 | Teacher sửa bản đang publish; Admin từ chối rồi duyệt lại | Học viên cũ vẫn học v1; draft không công khai; chỉ approve mới đổi bản | MODEL PASS — TC-COURSE-03: sửa v2 từ chối rồi duyệt, v1 còn hiển thị; UI NOT RUN |
| TC-COURSE-04 | Xóa khóa đã có ghi danh; ngừng tuyển sinh | Xóa bị chặn, học viên cũ tiếp tục học, người mới không đăng ký | MODEL PASS — TC-COURSE-04: không xóa khóa đã ghi danh, đóng tuyển sinh; UI NOT RUN |
| TC-COURSE-05 | Sửa bài bắt buộc/final khi có học viên | Bị chặn thay đổi bất lợi, đề xuất clone đợt mới | MODEL PASS — TC-COURSE-05: khóa thay đổi bài bắt buộc/Final/giá đã có ghi danh; UI NOT RUN |
| TC-RESOURCE-01 | Admin update/publish/archive resource được Teacher dùng | Kho mới dùng bản mới, khóa đang pin bản cũ không hỏng | MODEL PASS — TC-RESOURCE-01: publish bản mới, archive, bản ghim giữ nguyên; UI NOT RUN |
| TC-RESOURCE-02 | Teacher copy resource chung rồi chỉnh | Kho chung không đổi; bản riêng không hiện công khai | MODEL PASS — TC-RESOURCE-02: copy shared thành private, cấm sửa kho chung; UI NOT RUN |
| TC-ENROLL-01 | Đăng ký free hai lần hoặc khi đầy/đóng | Không trùng enrollment; full/closed bị chặn | MODEL PASS — TC-ENROLL-01: free idempotent và full; UI NOT RUN |
| TC-PAY-01 | Mua demo thất bại/hủy rồi mua thành công | Chỉ success cấp enrollment, revenue đúng, lịch sử đầy đủ | MODEL PASS — TC-PAY-01: fail/cancel không grant, success idempotent và ledger; UI NOT RUN |
| TC-PAY-02 | Pending hết hạn/giá thay đổi/đã ghi danh/hết chỗ | Không thanh toán stale order; báo lý do | MODEL PASS — TC-PAY-02: stale order do giá, expired, hết chỗ; UI NOT RUN |
| TC-PAY-03 | Refund bằng Finance Admin, thử refund lần hai | Revoked, giữ kết quả, net revenue đúng, chặn refund trùng | MODEL PASS — TC-PAY-03: refund đúng quyền, một lần, giữ history; UI NOT RUN |
| TC-ASSIGN-01 | Teacher giao cùng bài hai lần; Student làm một lần từ bài A | Chỉ A có submission, B vẫn chưa làm | MODEL PASS — TC-ASSIGN-01: hai bài giao cùng nguồn độc lập và nộp idempotent; UI NOT RUN |
| TC-ASSIGN-02 | Student làm cùng học liệu ở tự học | Không tự hoàn thành bài giao | MODEL PASS — TC-ASSIGN-02: kết quả course không hoàn thành assignment; UI NOT RUN |
| TC-ASSIGN-03 | Giao cả khóa, người học mới đăng ký sau đó | Không tự thêm recipient; Teacher thêm riêng nếu hợp lệ | MODEL PASS — TC-ASSIGN-03: snapshot recipient, thêm riêng không lặp; UI NOT RUN |
| TC-ASSIGN-04 | Nộp đúng hạn/muộn/quá hạn, gia hạn, thu hồi | Trạng thái và late flag đúng; không mất submission cũ | MODEL PASS — TC-ASSIGN-04: deadline, gia hạn, thu hồi và late giữ lịch sử; UI NOT RUN |
| TC-ASSIGN-05 | Nộp bài tự luận, Teacher chấm và nhận xét | Learner thấy đúng feedback sau publish; score range validate | MODEL PASS — TC-ASSIGN-05: tự luận chấm trong thang và công bố; UI NOT RUN |
| TC-EXAM-01 | Tạo Skill Assessment Listening bằng câu Grammar | Không cho publish; thông báo lỗi cụ thể | MODEL PASS — TC-EXAM-01: skill không khớp bị chặn; UI NOT RUN |
| TC-EXAM-02 | Start timed exam, reload, hết giờ rồi mở lại | Resume đúng attempt; timeout chốt một lần, không sinh lượt mới | MODEL PASS — TC-EXAM-02: resume đúng lượt, autosave và timeout idempotent; UI NOT RUN |
| TC-EXAM-03 | Hết lượt/Teacher cấp thêm lượt, sửa câu sau start | Chặn khi hết lượt; allowance hoạt động; snapshot không đổi | MODEL PASS — TC-EXAM-03: allowance + snapshot không đổi khi sửa câu; UI NOT RUN |
| TC-FINAL-01 | Chưa học đủ, thi Final; học đủ, fail/pass | Chặn khi chưa đủ; fail chưa hoàn thành; pass tạo Completion | MODEL PASS — TC-FINAL-01: chặn khi chưa đủ bài, fail/pass và completion; UI NOT RUN |
| TC-FINAL-02 | Khóa không Final hoặc thêm bài tùy chọn sau completion | Hoàn thành theo bài bắt buộc; lịch sử completion giữ nguyên | MODEL PASS — TC-FINAL-02: không Final, completion giữ sau thêm bài tùy chọn; UI NOT RUN |
| TC-SCH-01 | Teacher tạo lịch hai khóa trùng giờ | Bị chặn; lịch liền kề cho phép; ngày ngoài course bị chặn | MODEL PASS — TC-SCH-01: kiểm trùng Teacher, giờ liền kề, ngoài thời hạn; UI NOT RUN |
| TC-SCH-02 | Hủy/đổi lịch, tạo buổi bù | Learner nhận thông báo; lịch cũ lưu lịch sử | MODEL PASS — TC-SCH-02: hủy, bù, thông báo, giữ buổi cũ; UI NOT RUN |
| TC-SCH-03 | Guest/un-enrolled/refunded mở link lịch | Không thấy meeting URL trong projection/UI | MODEL PASS — TC-SCH-03 model: guest/un-enrolled/revoked không đủ quyền học; UI NOT RUN |
| TC-QA-01 | Student hỏi, Teacher trả lời, Student xem/đóng | Đúng thread/permission; người khác không đọc được | MODEL PASS — TC-QA-01: gửi/trả lời/đóng và chặn user khác; UI NOT RUN |
| TC-RBAC-01 | Super Admin tạo role mới, gán Admin, đăng nhập | Menu/action hiện đúng quyền, không phụ thuộc tên role | MODEL PASS — TC-RBAC-01: role động, tự cấp dependency xem; UI NOT RUN |
| TC-RBAC-02 | Content Admin mở URL duyệt khóa hoặc refund | Từ chối route và action; không đổi dữ liệu | MODEL PASS — TC-RBAC-02: Content Admin không được review/refund; UI NOT RUN |
| TC-RBAC-03 | Admin có hai role, thu hồi một lúc đang đăng nhập | Quyền là hợp các role; thao tác sau thu hồi bị chặn | MODEL PASS — TC-RBAC-03: quyền hợp, thu hồi có hiệu lực ngay; UI NOT RUN |
| TC-RBAC-04 | Xóa role đang dùng, khóa Super Admin cuối | Bị chặn; audit thay đổi thành công đúng actor | MODEL PASS — TC-RBAC-04: role đang dùng, last super, audit; UI NOT RUN |
| TC-USER-01 | Khóa/vô hiệu Teacher đang có khóa hoặc đổi type | Có ràng buộc chuyển giao/đình chỉ; không để khóa vô chủ | MODEL PASS — TC-USER-01: không khóa Teacher để lớp vô chủ; khẩn đình chỉ; UI NOT RUN |
| TC-USER-02 | Chuyển giao sang Teacher khác, Teacher cũ mở khóa | Teacher mới có quyền, Teacher cũ mất quyền; giữ lịch sử và học liệu | MODEL PASS — TC-USER-02: chuyển giao giữ bài nộp, ownership đổi; UI NOT RUN |
| TC-TICKET-01 | Learner báo Teacher không dạy, Admin phản hồi và xử lý | Ticket đúng trạng thái; chỉ bên có quyền thấy; action liên kết audit | MODEL PASS — TC-TICKET-01: ticket đúng chủ thể, trạng thái và internal note; UI NOT RUN |
| TC-ADMIN-01 | Đình chỉ khóa rồi restore | Chặn enrollment/học/link mới, giữ lịch sử; restore không tự mở tuyển sinh quá hạn | MODEL PASS — TC-ADMIN-01: suspend/restore và hết hạn vẫn đóng; UI NOT RUN |
| TC-CMS-01 | Lưu draft rồi publish landing | Guest chỉ thấy published version; permission UPDATE/PUBLISH đúng | MODEL PASS — TC-CMS-01: draft/publish độc lập, quyền đúng; UI NOT RUN |
| TC-REPORT-01 | Tạo enrollment, submission, payment, refund | Dashboard/report và chi tiết thống nhất, không hardcode | MODEL PASS — TC-REPORT-01: ledger đúng theo giao dịch; không tính Pending/Failed; UI NOT RUN |
| TC-OWN-01 | Teacher A mở dữ liệu Teacher B; Student A mở kết quả B | Từ chối trong demo action/route, không ghi dữ liệu | MODEL PASS — TC-OWN-01: Teacher và Student khác chủ thể bị chặn; UI NOT RUN |
| TC-RELOAD-01 | Reload, đổi tab/role cùng origin | Dữ liệu lưu đúng, không nhân đôi notification/audit | MODEL PASS — TC-RELOAD-01 model: serialize, nộp lại không sinh transaction, notification; UI NOT RUN |
| TC-REG-02 | Kiểm tra các route tự học, SRS, từ điển, IPA, video, bạn bè, kế hoạch | Không regression ngoài thay đổi tích hợp đã ghi nhận | NOT RUN — browser regression |

## Bổ sung ngoài bảng yêu cầu

| ID | Bước | Expected | Actual |
|---|---|---|---|
| TC-RESOURCE-LEGACY | Content Admin lưu danh mục kế thừa thành draft rồi publish; role thiếu quyền aggregate thử sửa | Draft không công khai; đúng quyền mới publish; guard mutation | MODEL PASS |
| TC-CONTEXT-01 | Tạo session context của một Student, Student khác thử reuse ID | Chặn dùng session khác chủ | MODEL PASS |
| TC-SUBMIT-01 | Nộp cùng essay/request ID hai lần | Chỉ một bản nộp | MODEL PASS |
| UI-FORM-01 | Nhập trường trống, giá âm, ngày đảo, email trùng, đáp án trùng, điểm vượt thang; thử cancel | Báo lỗi và không ghi mutation | NOT RUN (model checks một phần) |
| UI-RESP-01 | Mở 1440px, 768px, 390px; kiểm sidebar/modal/table/hub | Không mất action; bảng cuộn, không overflow toàn trang | NOT RUN |
| UI-CONSOLE-01 | Login mọi role, điều hướng các tab, submit, reload | Không React error/console error | NOT RUN |

Lệnh chạy: `npm test`. Unit tests không cần React/Vite. Mọi test model dùng dữ liệu mới hoặc cloned; không đọc localStorage người dùng. Không có khẳng định bảo mật production.
