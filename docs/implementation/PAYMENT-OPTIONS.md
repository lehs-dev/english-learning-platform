# Phương án thanh toán khóa học EStudy

Issue #100 đang chờ quyết định sản phẩm. Có thể mô tả giá VND trên phiên bản khóa, có khóa mẫu để trình diễn và từ chối ghi danh miễn phí khi phiên bản có học phí. Việc thanh toán và doanh thu thuộc giai đoạn sau quyết định. [Issue #100](https://github.com/lehs-dev/english-learning-platform/issues/100)

## Source trước PR #78

- `VnpayGateway` tạo URL Sandbox, định danh đơn, quy đổi đơn vị VND theo adapter, ký và xác minh HMAC SHA-512, đọc trạng thái và số tiền từ dữ liệu đã xác minh. Tận dụng quy tắc canonicalization và các ca kiểm chữ ký/số tiền. Giá mới nên lưu nguyên đồng ngay lúc chốt đơn. Phần xử lý giá phân số lịch sử của repo cũ chỉ có ý nghĩa nếu nhập đơn cũ. [Gateway tại eb7c91d](https://github.com/lehs-dev/english-learning-platform/blob/eb7c91d/src/EnglishLearningPlatform.Infrastructure/Commerce/VnpayGateway.cs)
- `VnpayController` tách IPN khỏi Return, giới hạn kích thước query, loại tham số lặp và trả JSON theo đúng tên trường adapter. Return cũ dùng MVC `TempData` để chuyển sang trang kết quả, có cả chế độ xác nhận local qua Return. Với SPA/Minimal API, Return có thể chuyển đến trang trạng thái bằng ID đơn sau xác minh chữ ký. Chủ đơn đăng nhập để đọc trạng thái từ server. [Controller tại eb7c91d](https://github.com/lehs-dev/english-learning-platform/blob/eb7c91d/src/EnglishLearningPlatform.Web/Controllers/VnpayController.cs)
- `PaymentConfirmationService` xác minh merchant, provider, số tiền, currency và thời điểm, khóa settlement, ghi payment, enrollment và audit trong transaction. Code cũ gắn enrollment theo `CourseId`. EStudy hiện ghim `CourseVersionId`, nên dùng lại nguyên tắc settlement và bộ test tình huống, đồng thời giữ version được báo giá ở đầu luồng. [Settlement tại eb7c91d](https://github.com/lehs-dev/english-learning-platform/blob/eb7c91d/src/EnglishLearningPlatform.Infrastructure/Commerce/PaymentConfirmationService.cs)

## So sánh phạm vi

| Phương án | Learner | Teacher và Admin | Phụ thuộc |
| --- | --- | --- | --- |
| Tiếp tục nghiệm thu với khóa miễn phí | Ghi danh và học ngay khóa miễn phí. Khóa có phí hiển thị giá và trạng thái chờ mở đăng ký | Teacher cấu hình giá. Admin kiểm duyệt metadata với nội dung | Metadata, publication và kiểm giá server khi ghi danh |
| VNPay Sandbox | Tạo đơn từ giá server, chuyển Sandbox và theo dõi trạng thái đơn | Admin tra cứu settlement và đối soát. Teacher xem số liệu Sandbox có nhãn | Merchant/Ký bí mật qua cấu hình, cấu hình Return, quyết định IPN, transaction và test |
| Mô phỏng Development | Lệnh mô phỏng có nhãn, quyết định kết quả qua server Development | Admin truy vết đơn mô phỏng. Teacher xem hoạt động mô phỏng | Development/loopback guard và bộ dữ liệu riêng cho giao dịch mô phỏng |

Phương án khóa miễn phí phù hợp kịch bản chấm hiện tại và để lại một quyết định rõ ràng giữa trình diễn tích hợp Sandbox và mô phỏng Development. Nếu chọn Sandbox, xác nhận cách nhận IPN tương thích với giới hạn triển khai local trước khi thiết kế endpoint. Cần kiểm lại hợp đồng nhà cung cấp và phiên bản đặc tả trước khi bật tích hợp.

## Schema đề xuất nếu được duyệt

| Bảng | Cột chính | Ràng buộc |
| --- | --- | --- |
| `commerce.Orders` | ID, LearnerId, CourseId, CourseVersionId, PriceVnd, Currency, Provider, Status, CreatedAt, ExpiresAt, RequestId, Revision | Khóa ngoại đến Identity và CourseVersion, giá nguyên dương, duy nhất `(LearnerId, RequestId)`, version thuộc đúng khóa |
| `commerce.Payments` | ID, OrderId, Provider, ProviderTransactionId, AmountVnd, Currency, Status, ReceivedAt, PaidAt | Duy nhất `(Provider, ProviderTransactionId)`, tối đa một settlement thành công mỗi đơn, FK tới Order |
| `commerce.EnrollmentGrants` | PaymentId, EnrollmentId, GrantedAt | ID payment và ID enrollment duy nhất để truy vết cấp quyền |

Ngày giờ lưu UTC. Khoản giá và version trong Order là snapshot. Thanh toán hợp lệ đến sau thay đổi version cần quy tắc xử lý riêng cho version còn khả dụng và hàng đợi đối soát khi khóa bị ẩn hoặc quyền Learner đã thay đổi.

1. Server xác định Learner từ cookie, khóa publication scope, xác nhận giá/khả dụng và ghi đơn idempotent. Client gửi version đang xem và mã yêu cầu.
2. IPN xác minh chữ ký, merchant, ref, trạng thái, amount/currency và thời gian. Return hiển thị tiến độ theo trạng thái đã lưu. Chế độ Sandbox local nếu chỉ có Return cần một quy tắc xác minh server thay thế được duyệt, như truy vấn giao dịch tới provider.
3. Transaction settlement ghi receipt, trạng thái Order, audit và cấp quyền cho version khi hợp lệ. Replay cùng receipt trả trạng thái đã ghi. Dữ liệu cạnh tranh hoặc mâu thuẫn được đưa vào đối soát.
4. Báo cáo Admin và Teacher đếm giao dịch đã settlement theo ngày UTC+7. Báo cáo cần thể hiện giao dịch hoàn tiền và giao dịch Sandbox theo nguồn. Learner có lịch sử đơn riêng và trạng thái đợi xác nhận.

Kịch bản kiểm thử sau khi được duyệt gồm chữ ký sai, tham số lặp, sai số tiền, callback trùng/đồng thời, đơn hết hạn, khóa bị ẩn, learner bị khóa, lỗi commit rồi retry, tra đơn của tài khoản khác và đối soát khoản đã nhận mà quyền học chưa cấp.
