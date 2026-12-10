# M6 — Video: contract và renderer độc lập (Draft)

Base main: `6830f277900c284c5d2427775622402dc45ba171`.
Branch: `chatgpt/m6-video-contract-20261203-6830f27`.
Trace: FR-24, BR-017, BR-019, P-14, UC-21, UC-10/12, NFR-02/03/04.
Không đánh dấu FR-24 hoặc UC-21 hoàn thành.

## Current Development candidate (PR #24)

The independent renderer is now mounted in the learner Instruction flow through SessionVideo; StudyMediaStore and MediaEndpoints provide real authorized SQL-backed descriptors and same-origin content/caption routes. Teacher Studio attachment, immutable clone references and current rights/integrity checks are integrated in this candidate, not yet accepted on main. Renderer fixture tests remain separate from actual SQL/HTTP/Chromium acceptance. Default-off and non-Development restrictions, rights and bounded private storage are documented in [UC21](uc21-media.md). No external content or production scanner/storage approval.

## Historical scaffold baseline (not current runtime)

The original source below records the initial contract and the pre-integration verification limits. It must not be read as a statement that the current Media candidate lacks HTTP or SQL storage.

## Quyết định phạm vi

Main chưa có media/lexicon; P-14 chưa duyệt provider/license. PR #24 (UC-21)
đang Draft, chỉ có domain/validation/owner attach guard, chưa có storage,
DB, learner read hoặc HTTP. Không nhân bản MediaAsset, không lấy AIO,
không scrape từ điển, không nhập/đăng ký media và không thay schema.
Chọn video trước như lát cắt kỹ thuật độc lập, chưa có xác nhận ưu tiên
sản phẩm; IPA chờ UC-10/12 và UC-21 riêng. Không tích hợp AI.

## Tiêu chí và ranh giới

- Application read-only: Actor server, truy vấn session theo owner hiện tại,
  block thuộc lesson của đúng CourseVersionId đã pin; guest 401,
  foreign/denied/wrong version 404. Adapter tương lai phải kiểm current
  enrollment, entitlement, version/takedown, block slot và account eligibility.
  Chỉ Active/Paused ở contract ban đầu; không suy diễn quyền preview/history.
- VideoResource chỉ là read projection của UC-21, không tạo lifecycle mới.
  Require Ready + license code/evidence/attribution + confirmed time +
  quyền được duyệt bởi policy adapter. Evidence không tự chứng minh license.
  Language code và accent riêng; không tự suy diễn accent từ language.
- Phạm vi bảo thủ: video, captions và transcript đều phải Ready, được cấp
  quyền, cùng ngôn ngữ; thiếu asset/metadata, quarantine, thiếu caption hay
  transcript -> Unavailable không URL hay transcript. Khi playback lỗi,
  transcript hợp lệ đã cấp quyền vẫn đọc được. Không tự dịch/tổng hợp nội dung.
  Yêu cầu audio description cho visual-only/nội dung có thông tin hình ảnh
  chưa được giải quyết; cần duyệt accessibility policy trước runtime.
- DTO chỉ chứa metadata hiển thị và route cùng origin có scope, không trả
  object key, raw license evidence hay URL bucket. Các route đề xuất
  /api/v1/sessions/{sessionId}/video/{blockId}/content và /captions
  chưa tồn tại, không đăng ký DI, không nối vào App.tsx hoặc public catalog.
  Mỗi GET/Range/caption phải kiểm lại quyền và trạng thái hiện tại;
  private/no-store, nosniff, MIME và byte range đã duyệt, chống TOCTOU,
  revoke/quarantine giữa lần đọc. Không mutate published snapshot.
- React renderer không autoplay, có native controls và nút keyboard,
  caption WebVTT mặc định, transcript hiển thị, attribution, lang, fallback,
  responsive và focus visible. Parent tương lai phải unmount/reset khi logout,
  đổi actor/session/block; client không phải authorization boundary.

## Kiểm thử

- xUnit: scope owner, foreign/guest, terminal session, adapter deny,
  snapshot mismatch, Ready/PendingScan/Quarantined/Retired/unknown, missing
  video/caption/transcript, rights/language và URL scope.
- Workflow M6 video contract: npm build, Python Playwright/Chromium,
  ffmpeg tạo blue screen + sine tone WebM 4s, caption WebVTT tự viết.
  Fixture nguyên gốc tổng hợp được phép dùng/nhân bản cho kiểm thử repo;
  không có asset bên thứ ba, không hàm ý phê duyệt license production.
  Browser route mock (không phải API): 360/768/1280, keyboard play/pause,
  actual currentTime, track loaded/cues, no autoplay, responsive,
  missing/invalid/external media và lỗi video/caption fallback.
  Lệnh: npm ci và npm run dev trong client; python tests/m6_video_browser.py
  (Playwright Chromium + ffmpeg).
- CI base verify chạy backend build/test/EF pending model và frontend build.
  Môi trường phiên thiếu dotnet SDK và Git network, chưa chạy suite local;
  Node 22/ffmpeg có nhưng không có checkout/deps. Chỉ báo kết quả Actions
  đã quan sát trên head cụ thể trong PR.

## Gate trước Ready for review

Owner xác nhận ưu tiên video và P-14 (provider, license, captions/transcript
và audio description, MIME/codec/limits); UC-21/24 adapter và migration
được tích hợp theo contract thật (không tự merge); UC-10/12 cho IPA riêng.
Cần HTTP/SQL Server end-to-end với actor A/B, guest, version pin,
withdrawn/takedown, current grant, missing object, quarantine sau publish,
Range/caption authorization, license/attribution, browser playback với
fixture được cấp quyền, keyboard, 360/768/1280, axe/manual WCAG.
Cần toàn bộ checks xanh trên head sau tích hợp. Không dùng fake store
để tuyên bố đã kiểm quyền HTTP, SQL hoặc provider.
