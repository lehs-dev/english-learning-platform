# ADR-0003 — Lượt trả lời theo Study, Practice và Test

**Trạng thái Accepted policy.** Quyết định B01–B04 đã được chủ dự án xác nhận ngày 03/12/2026. Runtime và schema thực hiện qua các PR learning engine.

## Bối cảnh

BR-025 và P-03 trên `main` tại `6830f277900c284c5d2427775622402dc45ba171` mô tả chấm theo final attempt hợp lệ mới nhất và cho phép retry trước Complete với một quy tắc chung. Test cần giữ kín kết quả trong lúc làm, đồng thời giai đoạn đầu chỉ cho một lượt final mỗi exercise. Session và Studio Preview tiếp tục dùng chung evaluator/renderer, với response projection theo capability và mode. [BR-019–029](../../business/rules.md#learning)

## Quyết định

- Study và Practice tiếp tục dùng latest valid final attempt theo `AttemptNumber` do server cấp. Cho retry trước Complete. Submit trả correctness, score và authored feedback. Hint theo exercise config và giữ nguyên điểm. Reveal pin state cho activity, đưa earned về 0 và loại perfect kể cả sau retry.
- Test chỉ ACK khi đang làm. Submissions, session read/resume và replay trước Complete không tiết lộ correctness, score hoặc rubric. Giai đoạn đầu mỗi exercise nhận tối đa một final attempt. Complete mở feedback theo result contract đã pin. Test không có hint/reveal.
- Exact replay là xử lý lại cùng request key và fingerprint, không tạo attempt mới hoặc cộng active time. Payload khác cùng key trả 409. Các request đều chịu current authority, version access và idle guard theo lifecycle. Required instruction chỉ hoàn tất sau explicit acknowledge và không cộng điểm.
- Completion chọn final attempt theo mode đã pin. Valid wrong answer tạo final attempt 0 điểm. Invalid schema hoặc answer shape không tạo attempt. Completed result và historical attempts giữ bất biến. Preview dùng evaluator/renderer chung mà không ghi học tập.

## Phương án cân nhắc

| Phương án | Đánh đổi |
|---|---|
| Dùng latest-attempt và feedback sau submit cho cả ba mode | Đơn giản hóa contract nhưng cho phép thay final answer và lộ kết quả trong Test. |
| Dùng first final attempt cho cả ba mode | Giữ một quy tắc nhưng bỏ retry đang được yêu cầu trong Study/Practice. |
| Chọn contract theo pinned mode | Giữ workflow Study/Practice và Test tương ứng. Cần mode-specific projection và kiểm thử replay/concurrency. |

## Tích hợp và kiểm chứng

Reconcile activity snapshot, attempt allocator, unique request key và lifecycle trước khi nối Completion. Nếu dữ liệu đã persist từ các integration heads cũ, inventory theo session và mode trước populated upgrade. Giữ result/attempts đã ghi, bảo toàn key/fingerprint và tránh tự tạo final result. Chọn DB invariant từ mapping thực tế để race hai final requests của Test chỉ được commit một lần.

Kiểm Study/Practice đúng rồi sai chọn lượt hợp lệ cuối, Reveal rồi retry vẫn 0 và không perfect, invalid payload không tạo attempt, Test race/replay giữ ACK-only đến Complete, required instruction chưa acknowledge bị chặn. Kiểm fresh SQL, populated upgrade và negative HTTP/Chromium theo mode. [UC-07](https://github.com/lehs-dev/EStudyV3/pull/27) · [UC-08](https://github.com/lehs-dev/EStudyV3/pull/36) · [UC-22](https://github.com/lehs-dev/EStudyV3/pull/32)
