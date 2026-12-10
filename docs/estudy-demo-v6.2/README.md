# EStudy Demo V6.2

Prototype đồ án tiếng Anh — React 18 + Vite + JSX/CSS. V6.2 nâng cấp nghiệp vụ tự học trên giao diện V6.1. 80 test model/service đạt (66 cũ + 14 mới), smoke test Chromium cho các module tự học đạt trên bộ chạy tạm. Vite build chưa xác nhận vì dependency không có trong cache. Đây vẫn là prototype, không có backend thật; các GAPS nghiệp vụ V6 còn nguyên.

## Mới trong V6.2 — tự học và tích hợp Agent

- Gõ câu: 26 bộ, 33 bài, 99 cặp câu minh họa, 3 chế độ, feedback và ôn riêng câu sai.
- Từ vựng: 49 từ, 8 chủ đề; flashcard, chọn nghĩa, gõ từ, 4 mức SRS và bộ từ cá nhân.
- Ngữ pháp: 16 chủ điểm, lý thuyết/ví dụ/lỗi thường gặp và 48 câu theo bài, thêm kho chung CMS.
- Phát âm: bảng âm, hướng dẫn cấu âm, nghe/nhại, thu âm cục bộ và phân biệt cặp âm khi có dữ liệu.
- Đọc & dịch: 4 bài song ngữ, 8 câu đọc hiểu, dịch theo tham chiếu, tra từ tại chỗ.
- Video: 3 clip nội bộ, 11 đoạn nghe, phụ đề Anh/Việt; nghe chép, quiz, nhại và dịch theo đoạn.
- Từ điển: tìm biến thể từ, nghĩa Việt không dấu, gợi ý chính tả, lịch sử tra và lưu vào bộ từ.
- Phiên học chung: snapshot, nháp, resume, feedback, điểm nullable và lịch sử theo tài khoản.

**Bắt đầu tích hợp:** [Đặc tả V6.2](docs/V6.2-SELF-STUDY.md) và [Agent handoff](docs/AGENT-INTEGRATION-V6.2.md). Số liệu ở trên là seed mặc định trên origin mới; các nội dung do CMS đã xuất bản không bị ghi đè. Không giả lập AI chấm phát âm hoặc dịch ngữ nghĩa.

## Mới trong V6.1 — nâng cấp UI/UX

- Teacher/Admin: sidebar sáng có icon, khu tên/role/đăng xuất cố định sát đáy; menu cuộn riêng, nội dung căn trên. Trên điện thoại, chuyển sang thanh đầu trang với điều hướng cuộn ngang để giữ diện tích làm việc.
- Search/filter gọn, lọc khóa theo công bố/bản sửa/trình độ/hình thức, lọc người dùng theo loại/trạng thái, catalogue dùng cùng component, tìm không dấu, đếm kết quả và phân trang.
- Không còn mục Từ điển độc lập ở sidebar và thẻ Trang chủ. Cú EStudy mở panel tra từ tại chỗ: nghĩa Việt, phiên âm, phát âm UK/US, ví dụ, lưu/bỏ lưu từ để ôn SRS. Link cũ `#/tu-dien?q=hello` chuyển về Trang chủ và mở panel. Nút tra từ trong kho cá nhân dùng cùng panel, không rời bài đang học.
- Onboarding: đăng ký mới → trình độ → mục tiêu → giọng đọc → thời gian → quyền riêng tư → sẵn sàng → Trang chủ. Có quay lại, nháp tự lưu, chặn đi thẳng route học khi chưa xong, lưu từng tài khoản. Tự mở lại trong Cài đặt → Tài khoản → Thiết lập hành trình học. Chọn giọng áp dụng cho TTS; audio/video thu sẵn không thay giọng. Mục tiêu là tự khai báo, chưa phải cá nhân hóa AI hay chứng chỉ chính thức.
- Chỉ dùng logo/tên **EStudy**. Giữ email demo `@aio.local` và key legacy để tương thích dữ liệu; không có thương hiệu AIO English hiển thị trên giao diện.
- Bản V6.1 là cập nhật UI/UX và onboarding, không tuyên bố hoàn thành những GAPS nghiệp vụ còn lại của V6.0. Không có backend mới.

## 1. Chạy trên máy nhóm

Khuyến nghị Node.js 20 LTS hoặc 22, npm, trình duyệt hiện đại. Giải nén, mở terminal trong thư mục có `package.json`:

```sh
npm install
npm test
npm run dev
```

Mở `http://localhost:5173/` và `http://localhost:5173/admin` (nếu Vite chọn cổng khác, thay đúng cổng trên cả hai). Admin là pathname riêng, các route bên trong dùng hash. Không mở trực tiếp `index.html` bằng file://. Build/preview: `npm run build`, `npm run preview`. Test model dùng Node test runner, không cần npm install. Trong môi trường bàn giao V6.2, `npm install --offline` lỗi ENOTCACHED và `npm run build` báo vite: not found nên chưa xác minh build/dev; lệnh trên là cách chạy dự kiến theo package, không phải kết quả đã chạy thành công.

## 2. Tài khoản demo

Tất cả mật khẩu seed: `123456`. Chỉ dữ liệu giả; không nhập mật khẩu thật.

| Email | Vai trò / mục đích |
|---|---|
| student@aio.local | Minh Anh, Student, khóa đang học, hai bài luyện câu cùng nguồn |
| ha@aio.local | Ngọc Hà, Student, đơn pending, bài tự luận đã nộp muộn, hỏi đáp |
| an@aio.local | Student, khóa đợt trước đã hoàn thành |
| bao@aio.local | Student, đã hoàn tiền, enrollment revoked |
| demo@aio.local | Student mới, chưa ghi danh |
| teacher@aio.local | Ms. Linh, Teacher, khóa đang học và pending review, bài chờ chấm |
| david@aio.local | Teacher, khóa miễn phí, khóa kết thúc |
| mai@aio.local | Teacher, khóa draft/rejected |
| admin@aio.local | Super Admin (mọi quyền, role quản trị động, reset) |
| content-admin@aio.local | Admin học liệu/CMS |
| review-admin@aio.local | Admin kiểm duyệt khóa |
| finance-admin@aio.local | Admin tài chính, refund/revenue |
| support-admin@aio.local | Admin hỗ trợ, user/ticket |

Guest tự đăng ký Student với mật khẩu đủ rule hiển thị; đăng ký mới từ V6.1 sẽ tự đăng nhập và mở thiết lập học tập 6 bước trước khi vào Trang chủ. Tài khoản seed và tài khoản cũ không bị ép thiết lập lại. Teacher/Admin tạo bởi Admin phù hợp. Đăng nhập Student/Teacher từ website; Admin tại `/admin`. Có thể mở hai tab cùng origin để quan sát nhưng không coi là concurrency production.

## 3. Reset và seed

Đăng nhập Super Admin → Tùy chọn tài khoản → Reset dữ liệu demo → xác nhận; logout phiên Admin. Reset thay toàn bộ `estudy-v6-state` bằng seed mới có ngày tương đối; xóa phiên `aio-demo`, `estudy-v6-admin`, không chủ động xóa kho/tiến độ tự học V5.1 hoặc phiên học V6.2. Không reset khi cần giữ thao tác trình diễn. Nếu browser có dữ liệu V5.1 cũ, ưu tiên origin mới; V6 **không migrate** tài khoản/ghi danh/đơn/đề/bài giao/lịch legacy. Các key cũ không bị tự xóa. Đơn Pending hết hạn 15 phút, seed dates theo lúc reset; nếu để lâu reset trước demo.

## 4. Kịch bản trình diễn gợi ý (checklist UI, chưa E2E xác minh)

1. Review: Teacher `teacher@aio.local` → Khóa học: `intro-a1` pending; Admin review → Kiểm duyệt → xem giáo trình/lịch → duyệt. Student mở catalogue và thấy bản đã duyệt (khóa này tuyển sinh từ ngày mai tương đối seed). Để trình diễn ghi danh ngay, dùng khóa `daily` miễn phí đang mở. Teacher tạo khóa mới cũng cần title/objectives/benefits, block hợp lệ và lịch trong thời gian học rồi submit.
2. Bản sửa: Teacher Linh mở `running` (đang công bố + draft v2). Bổ sung giải thích hoặc bài tùy chọn, gửi duyệt; reject rồi approve. Learner đang ghi danh vẫn thấy bản published, không thấy nháp. Không sửa giá/bài bắt buộc/Final khi có ghi danh.
3. Ghi danh và thanh toán: Student `demo` đăng ký `daily` free, hoặc `paid-a2` → mua demo → mô phỏng thất bại/hủy → đơn mới → success. Chỉ success cấp quyền. Finance Admin xem đơn paid/refund với lý do; Learner mất quyền học riêng, vẫn thấy lịch sử. Không nhập thông tin thẻ.
4. Giao bài/chấm: Teacher Linh → Giao bài → chọn `running` (đang học), chọn học viên, dạng Essay/Typing/Resource/Assessment, hạn và thang điểm → giao. Student `student`/`ha` → Học cùng giáo viên → Bài được giao → làm/nộp. Teacher xem từng lần, nhập nhận xét/điểm tự luận và công bố. Bài `Luyện câu A` và B cùng nguồn vẫn có recipient/submission riêng. Bài tự luận của Hà có sẵn để chấm.
5. Học theo khóa + Final: Student Minh/Hà vào `running` → hoàn thành từng block bài bắt buộc, luyện câu trong context course. Đủ bài mới làm Final, đạt ngưỡng tạo Completion; không lấy XP làm điểm thi. Practice/Assessment ở tab riêng có snapshot, autosave và hết giờ chốt khi app hoạt động.
6. Lịch nhóm/hỏi đáp: Linh xem lịch của `running`, hủy buổi hoặc tạo bù; không cho trùng giờ. Hà đặt câu hỏi trong khóa ongoing, Linh trả lời, Hà xem thông báo. Student chưa ghi danh hoặc revoked không có link họp mới.
7. RBAC: Super Admin → Vai trò & quyền → tạo role mới với quyền xem/duyệt phù hợp → Tài khoản Admin → gán role → đăng nhập Admin đó. Content Admin thử `http://localhost:5173/admin#/review` hoặc `/admin#/orders`: route guard; test model xác nhận action guard. Không xóa role đang dùng hoặc last super.
8. Kho/CMS/ticket: Content Admin lưu nháp học liệu/site rồi publish; Guest thấy bản published, khóa pin bản cũ. Student gửi khiếu nại khóa/đơn của mình; Support Admin nhận xử lý, trả lời. Admin ghi nhận audit và dashboard lấy dữ liệu store, không lấy số doanh thu giả hardcode.

## 5. Kiến trúc và giới hạn

- `src/v6/model.js`: enums, validation, entitlement, selectors, permissions; `service.js`: commands domain, immutable copy/reconcile; `store.js`: localStorage, event subscription; `seed.js`: seed tương đối.
- `src/v6/{teacher,admin,learner,courses,resources,assessment,assignments,support,legacy,ui}.jsx`: UI theo role. `main.jsx`, `Landing51.jsx`, `content.js`, `TypingStudio.jsx` adapters. Các component/module tự học V5.1 còn trong source.
- Một aggregate business `estudy-v6-state`; mỗi command đọc state, kiểm quyền, commit một lần, thông báo/audit theo action. Không có bảo mật production: mọi dữ liệu nằm trong browser, người sửa localStorage có thể bypass. Không có server timer, DB transaction hoặc guarantee nhiều tab ghi đồng thời. Không có backend .NET/SQL Server, API mạng, VNPay, email, livestream. Backend thật phải thực thi guard/transaction/validation phía server.
- API và SQL trong docs là thiết kế đề xuất, chưa đối chiếu EStudyV3 repo/hồ sơ đăng ký gốc (không được cung cấp). Không có node_modules kèm ZIP. Có ảnh chụp smoke test từ bộ chạy tạm Chromium ở `docs/previews-v6.1/`; đây không phải bản Vite build.

## 6. Tài liệu bàn giao

| Tài liệu | Nội dung |
|---|---|
| `SCOPE-MAPPING.md` + `docs/BASELINE-AND-CHANGELOG.md` | Đối chiếu nguồn V5.1 và quyết định V6 |
| `docs/FUNCTIONAL-SPEC.md`, `docs/ROUTE-MAP.md`, `docs/SCREEN-SPEC.md` | Actor, use case, luồng, màn hình và field map |
| `docs/PERMISSION-MATRIX.md`, `docs/STATE-MACHINES.md` | Quyền, guard, transition và side effects |
| `docs/ERD.md`, `docs/DATA-DICTIONARY.md` | Logical model SQL, store mapping, PK/FK và constraints |
| `docs/API-CONTRACT.md`, `docs/FEATURE-TRACEABILITY.md` | 62 mutation commands + read models, DTO/API/guard/entity/test |
| `docs/TEST-CASES.md`, `docs/TEST-RESULTS.md`, `docs/test-output.txt` | Checklist acceptance, kết quả thực thi và hạn chế |
| `docs/GAPS.md` | Các mục chưa đạt theo UseCase ID, quyết định khác yêu cầu |

Kết quả V6.1: 16 test V5.1 + 41 test V6.0 + 9 test V6.1 = 66 PASS, 0 FAIL. Xem `docs/V6.1-RELEASE.md`, `docs/test-output-v6.1.txt`, `docs/ui-smoke-output-v6.1.txt`. Không đồng nghĩa toàn bộ acceptance UI của V6.0 đã pass. Đọc GAPS trước khi nghiệm thu.


Kết quả V6.2: xem `docs/test-output-v6.2.txt`, `docs/ui-smoke-output-v6.2.txt`, `docs/QA-V6.2.md`, `docs/V6.2-SELF-STUDY.md`, `docs/AGENT-INTEGRATION-V6.2.md`.
