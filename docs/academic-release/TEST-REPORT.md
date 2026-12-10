# Báo cáo kiểm thử Academic Release

Baseline tài liệu là merge commit `67b730a4a1e1f6222ec1c324495d5102518a53cd`. Kết quả cloud bên dưới được truy vấn theo `head_sha` và sự kiện GitHub. Kết quả local theo mốc được ghi trong PR và checkpoint. So sánh Git xác nhận tree head PR #59 và merge baseline giống nhau. Lượt làm tài liệu đối chiếu tĩnh, không chạy lại ứng dụng hoặc unit test local. [PR #58](https://github.com/lehs-dev/EStudyV3/pull/58) · [PR #59](https://github.com/lehs-dev/EStudyV3/pull/59) · [Checkpoint](../integration/IMPLEMENTATION-STATUS.md) · [Final Polish Report](../integration/FINAL-POLISH-REPORT.md)

## GitHub Actions

| Mốc và sự kiện | SHA được kiểm | Academic demo build | M6 video contract | UC-06 SQL snapshot |
| --- | --- | --- | --- | --- |
| Checkpoint trước Demo Polish, `pull_request` | `2b6c434edf8e86cab5ad783aca252417063eec5e` | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47871653602) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47871653441) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47871653378) |
| Cùng checkpoint, `push` | `2b6c434edf8e86cab5ad783aca252417063eec5e` | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47871453366) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47871453227) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47871453065) |
| Head PR #58, `pull_request` | `398441939caaf6b12ef44550f4c7f8505cd98985` | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47882613048) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47882613011) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/47882613127) |
| Head PR #59, `pull_request` | `a382163ccd317e43a3c39658ce3189d5f12adb83` | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/48264380728) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/48264380840) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/48264380853) |
| Baseline sau merge #59, `push` | `67b730a4a1e1f6222ec1c324495d5102518a53cd` | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/48265775163) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/48265775181) | [PASS](https://github.com/lehs-dev/EStudyV3/actions/runs/48265775262) |

- **Academic demo build** restore và build API Release `-m:1`, build Vite rồi chạy unit JS của reference. Có bản ghi các step `success` ở baseline. [Workflow](../../.github/workflows/academic-demo.yml) · [Job baseline](https://github.com/lehs-dev/EStudyV3/actions/runs/48265775163/job/148170699743)
- **M6 video contract** chạy trình duyệt với fixture V3 tại `client/tests/m6-video.html`. Phát MP4/VTT và mic của app Academic nằm trong browser smoke local. [Workflow](../../.github/workflows/m6-video-contract.yml) · [Job baseline](https://github.com/lehs-dev/EStudyV3/actions/runs/48265775181/job/148170700246)
- **UC-06 SQL snapshot** chạy hồi quy SQL/HTTP V3 với hai job `fresh`, `upgrade` trên cloud. Phạm vi là snapshot phiên của UC-06. [Workflow](../../.github/workflows/uc06.yml) · [Fresh](https://github.com/lehs-dev/EStudyV3/actions/runs/48265775262/job/148170700261) · [Upgrade](https://github.com/lehs-dev/EStudyV3/actions/runs/48265775262/job/148170700536)

Checkpoint `2b6c434` ghi 8/8 checks, tương ứng các job trong 6 lượt workflow `push` và `pull_request`. Merge PR #58 là `7dfb1bc369f01c8fb3a43c185f64e6dd971a8e76`, được dùng làm base cho PR #59. [Tiến độ Demo Polish](../integration/IMPLEMENTATION-STATUS.md#demo-polish--pr-58--08122026)

## Bằng chứng local theo mốc

| Loại | Checkpoint tích hợp `2b6c434` | Demo Polish, head #58 `3984419` | Final Polish, head #59 `a382163` |
| --- | --- | --- | --- |
| Build | PASS API Release và Vite theo lượt. EF model khớp migration | PASS build API Release `-m:1` và production client | PASS build Release API `-m:1` và Vite production |
| Unit | PASS `ReviewScheduleTests` 21/21 và JS reference 80/80 | Bằng chứng unit được kế thừa từ checkpoint hoặc từ run cloud riêng theo SHA | PASS `CurriculumTests` 4/4 và JS reference 80/80 |
| HTTP/API | PASS bốn vai trò qua proxy. Kiểm CSRF, sai role/owner, chế độ Kiểm tra, XP lặp, SRS, học khóa, Teacher CRUD và giao bài, Admin duyệt/xuất bản | PASS kiểm B1 kế hoạch 5→15 phút, lịch sử hai nguồn, V3 tăng streak, XP khớp leaderboard. Phiên bị ẩn chặn tiếp tục, kết quả cũ còn cho chủ sở hữu | PASS bốn vai trò, hai nhóm từ SQL, tách tài khoản, tiến độ và XP nhóm, ghi danh, SRS, Teacher CRUD và giao bài, Admin review/CMS, đối chiếu dashboard |
| SQL persistence | PASS dùng SQL Server thật, reset fixture, seed lặp và `--verify` sau restart. Đọc lại hồ sơ, XP, phiên, kho, bài giao, trạng thái ứng tuyển và catalog | Giữ DB trong vòng kiểm thử. Kiểm thay đổi quyền/vòng đời và lịch sử đọc lại qua HTTP. Không có lượt reset mới được ghi riêng ở checkpoint này | PASS reset `EStudyM0DemoV62`, seed lần hai giữ số lượng và checksum bài giao/phiên. Xác nhận hồ sơ, XP, phiên, kho, bài giao, giáo trình, ứng tuyển và catalog đọc lại sau restart API |
| Browser | PASS Chromium desktop 1280, lượt cuối 390, đủ bốn vai trò, 3 MP4 và 6 VTT, micro giả lập | PASS lịch sử có thời lượng, đổi UK/US, FAQ, đường dẫn lộ trình, Admin ẩn khóa, thu/cấp lại quyền Teacher | PASS Chromium 1280/390 theo lượt, 89 ảnh app chính, form validation, media, refresh/restart, menu/bảng staff. Lượt chính 0 lỗi console và 0 HTTP 5xx. Một 503 được chèn riêng để thử nút tải lại |

Nguồn local. [Checkpoint tích hợp và Demo Polish](../integration/IMPLEMENTATION-STATUS.md) · [Báo cáo Final Polish](../integration/FINAL-POLISH-REPORT.md) · [Ảnh thật đã chọn](USER-GUIDE.md)

Lượt đầu tích hợp phát hiện lỗi xóa draft còn contributor và ca đã pass sau khi sửa. PR #58 ghi một 429 khi lặp đăng nhập trong cùng cửa sổ rate limit và một favicon 404 đã sửa. Final Polish kiểm lại tương phản tab hiện hành 5,98:1 và trạng thái bảng tài khoản ở 390 px sau bản CSS cuối. API build còn cảnh báo CS9107 và seed có cảnh báo EF include nhiều collection. Lần chạy `CurriculumTests` đầu bị chặn socket VSTest, lượt chạy lại với loopback được cấp quyền qua 4/4. [Checkpoint](../integration/IMPLEMENTATION-STATUS.md) · [Final Polish](../integration/FINAL-POLISH-REPORT.md)

## Truy vết yêu cầu và ca kiểm

| Yêu cầu | Bằng chứng quan sát |
| --- | --- |
| FR-01, FR-02, FR-03 | Final Polish Chromium kiểm Guest, form, sáu bước và danh mục. Smoke HTTP kiểm account, CSRF, đăng ký và lưu hồ sơ |
| FR-04 | Demo Polish kiểm thời lượng, kế hoạch theo CEFR/mục tiêu, lịch sử hai nguồn, streak từ V3 và XP khớp leaderboard. Final Polish đối chiếu dashboard SQL |
| FR-05, FR-06, FR-07, FR-08 | Smoke tích hợp kiểm Typing và Grammar, kết quả Test, SRS và XP lặp. `ReviewScheduleTests` ở checkpoint kiểm thuật toán. Final Polish có ảnh/tương tác của các module. Chưa có bằng chứng mọi chế độ và bộ từ đã được duyệt hết |
| FR-09, FR-10, FR-11, FR-12 | Smoke HTTP kiểm kết quả IPA tự xác nhận, Reading và Video có điểm. Chromium kiểm các màn, Cú, lưu từ, media, VTT và ghi âm bằng mic giả lập |
| FR-13 | Final Polish `CurriculumTests`, smoke HTTP chọn hai giáo trình/nhóm, kiểm sai account, ghi trạng thái `Đã học`/`Đã đạt`, check XP một lần và load lại sau restart |
| FR-14, FR-15 | Academic smoke kiểm ghi danh, bài V3, kết quả, lịch sử. UC-06 cloud kiểm snapshot V3 theo phạm vi riêng |
| FR-16, FR-17 | HTTP kiểm draft CRUD, ownership, bài giao và trạng thái đúng hạn. Browser kiểm roster, form và các tab Teacher |
| FR-18, FR-19 | HTTP kiểm Teacher gửi, Admin duyệt/công bố, Guest thấy, hồ sơ ứng tuyển đọc lại. Lượt riêng PR #58 kiểm tác động ẩn khóa |
| FR-20, FR-21 | PR #58 kiểm thu và trả quyền soạn. Final Polish kiểm màn staff, số liệu, CMS và bảng tài khoản mobile. Quyết định ứng tuyển và thông báo có smoke HTTP. Chưa có bằng chứng bao phủ mọi cấu hình quyền/quản trị V3 |
| NFR-01, NFR-05 | Log và báo cáo local về reset chính xác, seed lặp, readiness, build tuần tự và RAM. SQL sau smoke Final Polish khoảng 1,31 GiB trên giới hạn 3 GiB |
| NFR-02, NFR-03 | Smoke kiểm role/ownership, CSRF, chấm xác định, XP dedup và readback sau restart |
| NFR-04 | Chromium desktop 1280 và mobile 390 ở Final Polish. Hai nhóm kiểm sâu là trạng thái mobile và menu/tab. M6 fixture cloud kiểm contract V3 riêng |

[Script smoke HTTP](../../tests/academic_demo_smoke.py) · [ReviewScheduleTests](../../tests/EStudy.Domain.UnitTests/ReviewScheduleTests.cs) · [CurriculumTests](../../tests/EStudy.Domain.UnitTests/CurriculumTests.cs) · [Cấu hình test nhẹ](../../tests/demo-light.runsettings)

## Kiểm tra trong đợt bàn giao tài liệu

- Đối chiếu 186 route `/api/v1` được map, các bảng và FK trong snapshot khớp model của migration cuối, 132 cạnh FK trong ERD, 21 mã FR và 5 mã NFR. Kiểm các link nội bộ và thuật ngữ UI.
- Parse và render 28 khối Mermaid bằng thư viện Mermaid có sẵn trong VS Code và một trang Chromium cục bộ. Đối chiếu 22 ảnh đã chọn với ảnh nguồn và nhãn màn hình.
- Bằng chứng build, unit test, HTTP/SQL và browser smoke thuộc các mốc lịch sử ghi trong bảng. Diff bàn giao chỉ gồm tài liệu và ảnh.

## Kiểm thử ngoài phạm vi

Chưa chạy full .NET suite, full CI local, toàn bộ upgrade trên dữ liệu cũ, load/benchmark, coverage/mutation, đa trình duyệt hoặc đa thiết bị. Chưa xác nhận mic thực và mọi giọng hệ điều hành. Những màn mô phỏng hoặc API legacy không có ca Academic tương ứng được ghi theo phạm vi source. [Giới hạn](KNOWN-LIMITATIONS.md) · [Rào 16 GB](../integration/RESOURCE-LIMITS-16GB.md)
