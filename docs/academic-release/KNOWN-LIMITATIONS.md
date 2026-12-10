# Giới hạn đã biết

Tài liệu áp dụng cho bản V6.2 Academic tại `67b730a4a1e1f6222ec1c324495d5102518a53cd`. Trạng thái mô tả phạm vi trình diễn hiện tại. [SRS](SRS.md) · [Final Polish](../integration/FINAL-POLISH-REPORT.md)

## Mô phỏng và hoạt động một phần

| Phần | Phạm vi hiện có |
| --- | --- |
| Xác nhận tài khoản | Đăng ký `@estudy.test` đánh dấu xác nhận trong Identity. Màn demo có nhãn mô phỏng. Quy trình gửi email, khôi phục và MFA V3 nằm ở đường riêng |
| IPA và nghe nhại | Ghi âm cục bộ để nghe lại, các mục tự xác nhận có điểm rỗng. Mic và giọng TTS phụ thuộc trình duyệt/hệ điều hành. Lượt Chromium lịch sử dùng micro giả lập |
| Video | Ba clip tổng hợp nội bộ và sáu VTT. Video học liệu phát từ bundle. Liên kết video cá nhân lưu theo tài khoản trên trình duyệt. UX có phụ đề/lời thoại có thể tiết lộ đáp án |
| Giáo trình, CEFR và kho từ | CEFR tự khai trong onboarding. Kho 61 mục authored và hai giáo trình seed. Tra cứu, nghĩa và đáp án mẫu có giới hạn. Các nhóm gắn nhãn theo trình độ chỉ dùng dữ liệu EStudy. Hiện chưa có kiểm tra xếp lớp |
| Thư mục giảng viên | Hiển thị tên và các khóa đang công bố. Hồ sơ public chi tiết, offering và quan hệ hướng dẫn thuộc API V3 riêng |
| Hồ sơ ứng tuyển | Learner gửi và Admin lưu kết quả duyệt/từ chối. Việc tạo/kích hoạt Teacher mới qua grant của V3 nằm ngoài UI demo |
| Quản trị | CMS cập nhật một thông báo. Có số liệu, lọc, đình chỉ và quyền soạn khóa demo. Màn tài khoản/Vai trò & quyền không trình bày toàn bộ governance, audit hoặc MFA của V3 |
| Quyền riêng tư | Onboarding lưu lựa chọn chia sẻ trong Academic profile. Xếp hạng tài khoản mới dùng display mode `Anonymous` của hồ sơ V3. Một hệ thống chia sẻ hoạt động công khai chưa nằm trong demo |

## Chưa triển khai trong V6.2 Academic

Kho học liệu dùng chung và quy trình upload tác giả, ngân hàng câu hỏi hoặc đề thi độc lập, kiểm tra xếp lớp, chấm tay bài tự luận, hỏi đáp, inbox thông báo, khiếu nại và CMS đầy đủ chưa có màn hình/luồng demo hoàn chỉnh. Một số nhóm có API V3 hoặc bảng SQL phục vụ các hợp đồng trước đây. [API V3 còn map](API-REFERENCE.md) · [Schema](DATABASE-DESIGN.md)

Thanh toán/hoàn tiền, lịch dạy, lớp trực tuyến, cộng đồng, AI chấm giọng, email thật ở bản Academic và tích hợp thương mại nằm ngoài phạm vi đồ án. Ghi danh demo miễn phí. Các dữ liệu mẫu có thể xóa khi reset DB.

## Giới hạn kỹ thuật

- Hai engine có model phiên và contract khác nhau. Kho Academic và kho V3 có các bản ghi khác nhau, dùng chung thuật toán SRS. Đây là lý do cần ghi nguồn khi giải thích lịch sử, tiến độ và XP.
- Hai cột `Payload` là `nvarchar(max)`. Kiểm tra cấu trúc, ID bên trong và tính hợp lệ của snapshot do code đảm nhiệm. Thay đổi định dạng cần xét các phiên/learner đã lưu. Một số thống kê dùng `JSON_VALUE` hoặc deserialize dữ liệu trong ứng dụng.
- Dashboard phục vụ fixture nhỏ. Thời lượng là khoảng thời gian từ mở đến hoàn thành, có thể bao gồm lúc bỏ máy. Lịch sử hiển thị tối đa 150 kết quả gần nhất. Teacher và Admin dùng cửa sổ 30 ngày cho các thống kê hoạt động. Kết quả Admin tối đa 150 phiên hoàn thành trong cửa sổ.
- Giao bài theo người nhận, activity key và thời điểm. Một phiên đủ điều kiện có thể xuất hiện làm kết quả cho nhiều bài giao trùng hoạt động/chồng thời gian. Đã nộp muộn vẫn có kết quả.
- Frontend còn các file UI/TypeScript V3 để tái sử dụng. Entry hiện hành là `main.jsx`. Các route V3 legacy có thể đòi bootstrap, quyền hoặc cấu hình riêng. Khi cùng phục vụ khóa có video riêng tư, kiểm tra contract playback V3 và chính sách media. [Kiến trúc](SYSTEM-ARCHITECTURE.md)
- Bản chạy site/app cục bộ chỉ dành cho Development với dữ liệu giả. Không có SLA, thu thập telemetry sản xuất, tải lớn hoặc vận hành sau chấm.

## Giới hạn kiểm thử

Các lượt local lịch sử có HTTP, SQL, restart và Chromium theo vai trò. Có CI theo head và merge SHA cho các workflow được liệt kê trong Test Report. Full test suite, load/stress, browser/device matrix, real mic/TTS trên mọi máy và upgrade matrix đầy đủ chưa được xác minh cho bản demo. Các ca `fresh`/`upgrade` của workflow UC-06 trên GitHub chỉ chứng minh phạm vi snapshot UC-06. [Báo cáo kiểm thử](TEST-REPORT.md)
