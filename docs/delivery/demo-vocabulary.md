# Từ vựng mẫu EStudy cho môi trường Development

Mười hai nghĩa và câu ví dụ trong `LocalDemoVocabulary.cs` được viết cho demo EStudy V3. Mã `EStudy-Authored-Development-Demo` ghi phạm vi sử dụng nội bộ của bộ mẫu. Dữ liệu lưu riêng thông tin nguồn, attribution và tham chiếu nội bộ tới nội dung trong repo. Không sử dụng bộ từ, bản dịch, ảnh hay âm thanh từ nguồn khảo sát. Bộ mẫu chỉ gồm văn bản.

Hai bộ mẫu trong `LocalDemoVocabularyCollections.cs` xếp 12 nghĩa theo trình độ và chủ đề. Từ có thể xuất hiện ở nhiều nhóm với cùng canonical ID.

| Bộ từ | Nhóm | Nội dung |
|---|---|---|
| Đi lại hằng ngày | Nhà ga và vé · A1, Đặt chỗ · A2, Đổi lịch trình · B1 | Nhà ga, dịch vụ đặt chỗ, hoàn tiền và chuyển tuyến. `ticket` dùng chung ở A1 và A2. |
| Học tập và lịch hẹn | Trong lớp học · A1, Xác nhận cuộc hẹn · B1 | `book` (sách), không gian học và cách xác nhận lịch. |

## Chạy trên máy phát triển

Trỏ `ConnectionStrings__StudyDb` tới SQL Server loopback và một database riêng có tên bắt đầu bằng `EStudyM0Demo`. Migrate database đó theo README, rồi chạy từ thư mục gốc:

```sh
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http -- --seed-demo-vocabulary
```

Đăng ký hoặc đăng nhập Learner đã hoàn thành hồ sơ, mở **Bộ từ vựng** để chọn nhóm hoặc tìm `book` trong **Từ điển** để chọn đúng nghĩa. Sau khi chủ động thêm, mục từ hiện trong **Ôn từ đến hạn** ở stage 0. Chạy lệnh lại giữ nội dung, canonical IDs, nhóm và lịch ôn hiện có. Hai invocation đồng thời được tuần tự hóa trong SQL Server. Command tạo dữ liệu catalogue trên database Development riêng.

## Kiểm chứng

Sau khi build Release và migrate DB cô lập mới, chạy với SQL Server và Mailpit local:

```sh
python3 tests/uc10_demo_seed.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0DemoVocabulary
```

Bộ test chạy seed Production để kiểm từ chối và chạy hai seed Development đồng thời. HTTP kiểm đúng 12 nghĩa, hai nghĩa riêng của `book`, nội dung audio để trống, evidence nội bộ và thao tác Add tự chọn. Sau khi chạy seed thêm lần nữa, kiểm giữ nguyên mục từ và trạng thái ôn qua restart API.

Kiểm chứng local trên `EStudyM0DemoVocabularyResume` đã migrate đủ. `python3 -B tests/uc10_demo_seed.py --sql-container <container> --database EStudyM0DemoVocabularyResume` đạt: Production bị từ chối, hai lần seed đồng thời chỉ tạo 12 nghĩa, hai nghĩa của `book` giữ ID khác nhau, và seed lại sau Add giữ schedule của Learner. Workflow retention chạy cùng ca kiểm trên DB riêng.
