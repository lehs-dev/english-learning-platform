# EStudy Demo V5.1 — bản chuẩn giao diện đồ án

React 18 + Vite 5 + JSX/CSS. Tiếp nối V4, giữ thiết kế EStudy, CMS, Teacher Studio và Guided Tour. **Đây là frontend prototype có nghiệp vụ mô phỏng bằng localStorage/sessionStorage, không phải hệ thống API/SQL đã hoàn thiện.** Không dùng dữ liệu cá nhân hoặc mật khẩu thật; không thu tiền thật. Các quyền và thời gian chạy ở client chỉ để trình diễn, không phải ranh giới bảo mật.

## Chạy

```bash
npm install
npm run dev
npm test
npm run build
```

- `http://localhost:5173/`: Guest, Learner, Teacher. Điều hướng hash.
- `http://localhost:5173/admin`: Admin portal riêng.
- Mật khẩu tài khoản seed: `123456` (chỉ demo). Học viên: `student@aio.local`, `ha@aio.local`; giảng viên: `teacher@aio.local`, `david@aio.local`, `mai@aio.local`; admin: `admin@aio.local`.
- Tài khoản mới: mật khẩu ≥8 ký tự, có hoa, thường, số, ký tự đặc biệt; nhập xác nhận mật khẩu. Các tài khoản demo cố định là ngoại lệ.
- Nên dùng cùng browser/origin cho các vai trò; có thể mở admin ở tab riêng. Clear site data để chạy sạch từ seed. V5 giữ các key V4 để tận dụng dữ liệu, nhưng seed mới không tự thêm vào store V4 đã chỉnh sửa. Nên chạy bản V5.1 ở origin sạch hoặc reset trước khi nghiệm thu.

## Điểm mới V5.1

- Landing mới theo video tham chiếu: header, sổ gõ câu tương tác ngay tại trang khách (không ghi XP hoặc tự đăng nhập), thống kê học liệu mẫu thực, tab kỹ năng, giải thích phương pháp, câu mẫu, khóa học và FAQ. Không quảng cáo app store hay số liệu giả.
- Sidebar Learner 11 mục. Học cùng giáo viên là hub: Giáo viên, Khám phá khóa học, Khóa học của tôi, Luyện tập & đánh giá, Bài được giao, Lịch học. Bánh răng cạnh hồ sơ mở cài đặt, lịch hoạt động, lịch sử giao dịch, tour và đăng xuất. Các URL V5 cũ vẫn truy cập được.
- Teacher tạo/sửa/xóa lịch chung hằng tuần theo khóa, ngày trong tuần, giờ UTC+7, ghi chú và URL HTTPS tùy chọn. Learner ghi danh miễn phí hoặc mua mô phỏng; chỉ người ghi danh thấy URL tham gia. Admin tra cứu lịch chung. Không còn đặt lịch gia sư cá nhân. Không có hệ thống live video, lịch nghỉ/bù hoặc nhắc lịch tự động.
- Danh sách học viên và giao bài của Teacher dựa trên ghi danh; giao cả lớp tạo một bài giao cho mỗi người đang ghi danh vào khóa đó. Giữ key `aio-*` và email demo cũ để tương thích dữ liệu V5; dữ liệu đặt lịch cũ không được chuyển đổi vì không tương đương với lịch chung.
- Thử guest: mở trang chủ khi chưa đăng nhập, gõ một câu đúng, thử lại/câu tiếp, kiểm tra không tạo session; chuyển tab kỹ năng, FAQ và các CTA. Thử learner: mở bánh răng, kiểm tra lịch/giao dịch, chọn giáo viên, khóa miễn phí/có phí, xem lịch chỉ sau ghi danh. Kiểm tra viewport 390px, 768px và desktop trên máy có dependencies.

## Điểm mới từ V4

- Guest: danh mục khóa công khai và xem cấu trúc, yêu cầu đăng nhập để học.
- Learner: tìm/lọc khóa, ghi danh miễn phí, đơn mua khóa có giá, mô phỏng thành công/thất bại/hủy, lịch sử; khóa và đề gắn khóa kiểm tra ghi danh ở client. Tiến độ bài, bài cuối khóa, Practice/Assessment, bộ từ cá nhân và lịch ôn SRS 7 mức, lịch hoạt động tuần UTC+7, điểm đại diện, avatar. Kết bạn có lời mời/chấp nhận giữa tài khoản demo. Thu âm IPA, video tự tạo có phụ đề và bài luyện. Giữ hệ thống tự học hiện có.
- Teacher: thêm giá/mục tiêu/chủ đề, nhóm chương, tài nguyên văn bản/link, sắp xếp bài; ngân hàng MCQ, ngữ liệu đọc/nghe TTS, tạo đề với trọng số, chọn câu, thời lượng, số lượt, phạm vi, sao chép, ngừng xuất bản, lịch sử. Báo cáo đơn và ghi danh theo khóa thuộc mình. Giữ luồng duyệt, giao bài/feedback và lịch dạy.
- Admin: tạo Student/Teacher, đổi vai trò/trạng thái, tìm/lọc/phân trang, báo cáo ghi danh/giao dịch/doanh thu mô phỏng, hồ sơ; giữ CMS, duyệt khóa và audit. Admin gốc được giữ cố định; không có workflow nhiều Admin thật.
- Media: `public/media/greetings.mp4` là video tự tạo gồm ba câu chào hỏi, hình thẻ chữ và giọng tổng hợp eSpeak offline, phụ đề EN/VI. Các video bên thứ ba trong V4 chỉ là metadata, không tuyên bố có nguồn phát; video YouTube cá nhân mở link gốc.

## Kịch bản nghiệm thu đề xuất

1. Guest xem danh mục → đăng ký tài khoản mới → onboarding → học gõ câu → xem XP/lịch hoạt động.
2. Học viên mở khóa **Giao tiếp hằng ngày** → ghi danh miễn phí → học. Mở **Giao tiếp công việc A2** → mua → mô phỏng thất bại hoặc hủy, thử lại → thành công → học. Admin thấy đơn và doanh thu mô phỏng. Không nhập thẻ hoặc thanh toán thật.
3. Teacher Ms. Linh tạo khóa (chương, lesson, cặp câu, tài nguyên) → gửi duyệt → Admin xem nội dung và duyệt → học viên ghi danh. Teacher giao bài; học viên làm và nhận feedback. Chỉ giao bài thuộc khóa đã xuất bản cho học viên đã ghi danh; không tự cấp quyền qua bài tập.
4. Teacher mở **Ngân hàng câu hỏi** → tạo MCQ → **Practice & Assessment** → chọn câu, trọng số, cấu hình, xuất bản. Learner làm Practice, xem lời giải; làm Assessment có đồng hồ, reload giữ lượt, nộp và xem điểm theo kỹ năng (không hiện đáp án đúng). Tạo Final gắn khóa, hoàn thành các bài rồi thi. Đề mẫu Placement chỉ gợi ý, không cấp chứng chỉ hoặc tự thay CEFR.
5. Từ điển lưu từ → Từ vựng của tôi → ôn SRS, tạo bộ cá nhân, thêm từ; IPA → luyện âm/thu âm (localhost, cấp quyền micro); Video → English greetings · EStudy → phát video/đổi phụ đề/luyện nghe chép.
6. Hai học viên trong cùng trình duyệt lần lượt đăng nhập để gửi/chấp nhận lời mời; giáo viên mở Lịch dạy, tạo lịch tuần cho khóa mình phụ trách; học viên đã ghi danh xem lịch chung trong Học cùng giáo viên → Lịch học; Admin xem lịch toàn hệ thống.
7. Admin khóa một tài khoản demo, xác nhận đăng nhập bị từ chối; mở khóa và đổi vai trò; xem nhật ký. CMS chỉnh bản nháp và xuất bản, kiểm tra nội dung trên learner.

## Kiểm tra đã thực hiện

- `npm test`: 16/16 tests mô hình nghiệp vụ pass (không cần dependency).
- TypeScript parser và transpile JSX/JS: tất cả 13 file nguồn không có lỗi cú pháp.
- ffprobe: MP4 H.264 + AAC, 15,046 giây.
- **Chưa build Vite và chưa chạy browser/E2E**: npm install gặp EAI_AGAIN khi truy cập registry, React/Vite chưa có sẵn. Cần chạy `npm install`, `npm run build`, kịch bản trên tại máy có mạng. Không coi các tests mô hình là nghiệm thu UI hay bảo mật.

## Hạn chế cần biết

Học liệu nhỏ và còn dùng chung bank cho một số chủ đề; lộ trình là mẫu, chưa có bộ bài theo từng CEFR đầy đủ. SRS là mô hình đơn giản. Không có xác thực server, DB, đồng bộ đa thiết bị, server timer, immutable media, payment gateway, lưu trữ phiên bản đầy đủ, hoặc bảo đảm giao dịch đồng thời. Màn đề có snapshot khi bắt đầu lượt, chưa phải hệ thống khảo thí an toàn. Practice gắn khóa/độc lập, chưa có cấu hình riêng theo chương/bài; Final được biểu diễn bằng loại đề riêng thay vì quan hệ chọn đề; chưa giữ mốc hoàn thành lịch sử khi đổi bài; thống kê doanh thu local chưa đủ đối soát merchant. Ngữ liệu nghe dùng TTS chứ không upload kho file bất biến. Một số bảng V4 vẫn có seed/mẫu và lọc/phân trang chưa đầy đủ. Avatar admin/teacher lưu local; danh sách người dùng/Teacher directory chưa đồng bộ đầy đủ như DB thật. Các phần chi tiết sẽ được đối chiếu trong `SCOPE-MAPPING.md`.
