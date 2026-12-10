# UC-15 — XP từ kết quả học và ôn từ

Theo E01/P-04 và contract từ [#38](https://github.com/lehs-dev/EStudyV3/pull/38), candidate ghi nhận 20 XP cho lần đầu hoàn thành lesson và 10 XP cho lần đầu đạt perfect. Mỗi loại thưởng có khóa riêng theo Learner và logical lesson. Perfect dùng kết quả chính xác từ engine, có điểm tối đa dương và không dùng Reveal. Hoàn thành từ Curriculum hoặc module gốc gọi cùng Session command và dùng cùng ledger keys.

Khi lesson có stable logical ID, SQL Server tuần tự hóa Complete của cùng Learner, rồi kiểm điều kiện lần đầu theo logical lesson. Các kết quả đã có trong học liệu cũ xác định điều kiện first-use, không tạo thêm XP hồi tố. Với logical ID chưa xác minh, phép Complete vẫn ghi kết quả và cần remediation lineage trước khi nhận XP. Transaction ghi `SessionCompletion` và XP cùng nhau. SRS ghi 2 XP trong cùng lần lưu schedule và `ReviewLog` cho Hard/Good/Easy khi due. Review sớm và Again không tạo XP.

Migration `20261204151044_AddXpLedger` thêm bảng `engagement.XpLedger`. Khóa unique bảo vệ từng nguồn cấp XP. Foreign keys ghim kết quả hoặc review thật. Downgrade bị từ chối khi ledger đã có dữ liệu. Learner Home hiển thị tổng theo account đã xác thực. E02 bổ sung [daily goal và streak](uc14-study-day.md). Section completion, reversal và leaderboard còn mở.

## Kiểm thử

`dotnet test EStudy.slnx -c Release --no-build` kiểm award keys và thời điểm đến hạn. Sau build, migrate SQL Server và khởi động Mailpit theo README, chạy `tests/e2e20_grammar.py` và `tests/uc11_review.py` trên hai database Development cô lập. Các ca kiểm việc Complete rollback nếu ledger bị từ chối, replay, retake, clone, concurrent Complete giữa hai phiên bản, SRS due và early review. E2E-20 kiểm tổng XP trên Learner Home ở 390 và 1280 px.

Kiểm chứng local đạt 420 xUnit, Release, TypeScript/Vite, EF không drift, E2E-20 ở 390/1280 px và UC-11 SQL/HTTP/Chromium. Hai completion đồng thời trên hai version cùng logical lesson ghi đúng hai khoản thưởng với tổng 30 XP. Constraint thử nghiệm từ chối XP làm rollback XP, kết quả hoặc lịch ôn cùng transaction. Delta idempotent chạy hai lần trên DB có result, selections và Bank items giữ hash bốn bảng. Từ chối downgrade khi ledger có dữ liệu và giữ migration history.
