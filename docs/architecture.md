# Kiến trúc EStudy

Tài liệu này mô tả cấu trúc đang dùng và cách phát triển tiếp. Các quy tắc có thể kiểm tra bằng máy nằm trong `architecture-policy.json` và `scripts/check-architecture.py`; v1 sinh OpenAPI từ code. V2 triển khai theo [hợp đồng đã đóng băng](../contracts/EStudy.Api.v2.md). Khi tài liệu và code khác nhau, phải kiểm tra đường gọi thực tế rồi cập nhật cả hai.

## Hướng phụ thuộc

Bốn project production có các reference sau:

| Project | Được tham chiếu |
| --- | --- |
| Domain | Không project nào khác |
| Application | Domain |
| Infrastructure | Application, Domain |
| Api | Application, Infrastructure tại composition root |

Domain/Application không import EF Core, ASP.NET Core, SQL Client hoặc adapter. Api chỉ được biết Infrastructure trong `Program.cs` và `Hosting/`, nơi cấu hình DI, cookie, middleware và tác vụ phát triển. Endpoint lấy dịch vụ/port thuộc Application.

Đặt interface trong Application chỉ có ý nghĩa khi Application thực sự sở hữu quyết định và thứ tự các bước. Một service chuyển nguyên request cho một lớp EF thực hiện cả quy trình chưa hoàn thành việc tách tầng.

- **Domain:** bất biến của một thực thể, chuyển trạng thái, chấm điểm, lịch ôn và các giá trị có ý nghĩa nghiệp vụ.
- **Application:** phối hợp thực thể/port, kiểm tra quyền và revision, trình tự thao tác, quyết định commit hoặc từ chối. Interface mô tả nhu cầu của thao tác, không lộ `DbContext`, `IQueryable` hay kiểu transaction của EF.
- **Infrastructure:** truy vấn/projection SQL, ánh xạ dữ liệu, khóa và transaction thực tế, Identity, mã hóa, file/media và email. Có thể giữ điều kiện lọc quyền trong SQL để không tải dữ liệu ngoài phạm vi; quyết định nghiệp vụ tương ứng cần có tên và điểm sở hữu rõ.
- **Api:** chuyển HTTP thành input, lấy người dùng hiện tại, áp dụng transport filter và trả response. Không tự thực hiện workflow bằng nhiều adapter.

Không thêm một lớp trung gian chỉ để chuyển tiếp, một generic repository cho mọi bảng, hoặc một pattern chưa giải quyết vấn đề cụ thể. Các port hẹp, constructor injection, domain state và query projection là những công cụ chính.

## Tìm mã nguồn theo ngữ cảnh

| Ngữ cảnh | Câu hỏi nó giải quyết |
| --- | --- |
| Content | Soạn khóa học, học liệu, câu hỏi, duyệt và xuất bản |
| Learning | Ghi danh, phiên học khóa học, bài làm, hướng dẫn và bài tập của giảng viên |
| SelfStudy | Luyện tập độc lập, hồ sơ/thời gian học, ngân hàng từ cá nhân |
| Retention | Từ điển, bộ sưu tập, lịch ôn và lần ôn từ vựng |
| Identity | Tài khoản, xác thực, quyền, MFA, hồ sơ/hợp tác giảng viên |
| Feedback | Đánh giá khóa học, báo cáo và xử lý phản hồi |
| Engagement | Kế hoạch, ngày học, XP, streak, bảng xếp hạng |
| Discussions | Bình luận, báo cáo bình luận và kiểm duyệt thảo luận |
| Analytics | Projection phục vụ báo cáo |
| Site | Nội dung chung của nền tảng |

Một vai trò như Teacher có mặt trong nhiều ngữ cảnh. Không gom mọi thứ chứa chữ Teacher vào một thư mục: hồ sơ tài khoản, quyền biên soạn và quan hệ hướng dẫn có trách nhiệm khác nhau.

Trong Infrastructure, adapter được nhóm theo ngữ cảnh. Mapping và row dùng cho dữ liệu học tập nằm trong `Persistence/<Context>/`; trạng thái riêng của Identity, chẳng hạn MFA, nằm cạnh adapter Identity tương ứng. Trạng thái thuần nghiệp vụ không phụ thuộc các row đó. Không tạo một cây ứng dụng thứ hai dưới tên `AcademicDemo`.

### Cách đọc một luồng

Bắt đầu từ `Api/Endpoints/<Feature>Endpoints.cs`, đọc request/response và Application service mà endpoint gọi. Trong service, xác định quy tắc Domain, các port cần dùng, thứ tự lấy quyền/khóa và thời điểm commit. Sau đó tìm implementation trong Infrastructure qua đăng ký DI của tính năng.

Ví dụ tự học đi qua `SelfStudyEndpoints`, `StudySessionService`, trạng thái phiên ở Domain/SelfStudy và các adapter trong Infrastructure/SelfStudy. Sửa điểm chấm thuộc Domain; đổi SQL hoặc định dạng payload lưu trữ thuộc adapter. Serializer dùng snapshot để không buộc Domain biết cấu trúc lưu trữ.

## Tên và kích thước trách nhiệm

C# dùng một type cấp cao nhất trong mỗi file và tên file trùng tên type. Ngoại lệ hẹp là file migration/designer do EF sinh và được kiểm tra theo cặp. Không tạo file và thư mục cùng tên để chia một class lớn thành những mảnh khó tìm.

Tên cần nói rõ ngữ cảnh:

| Ý nghĩa | Từ dùng |
| --- | --- |
| Duyệt bản thảo của editor | EditorialReview / EditorialAssignment |
| Đánh giá khóa học của học viên | CourseRating / LearnerCourseReview |
| Ôn từ vựng | VocabularyReview |
| Giải thích đáp án quiz | QuizAnswerFeedback |
| Quyền/quản trị tài khoản | AccountAuthorization / AccountGovernance |
| Kết quả phân trang | Tên ngữ cảnh + PageResponse hoặc kiểu phân trang có tên rõ |

Dùng `Service` cho một nhóm thao tác Application có cùng trách nhiệm. Dùng `Command` cho ý định thay đổi, `Request` cho input công khai, `Response` cho kết quả và `Projection`/`Snapshot` cho dữ liệu đọc nội bộ khi cần phân biệt. Tên cũ còn cần tương thích HTTP/DB không được thay đổi chỉ để đồng nhất cách viết.

Các hậu tố port mô tả trách nhiệm:

- `Repository`: tải/lưu aggregate Domain.
- `Queries`: projection phục vụ đọc.
- `Persistence`/`Store`: nhu cầu lưu trữ cụ thể của một workflow.
- `Source`/`Catalog`: cung cấp dữ liệu hoặc danh mục.
- `Transaction`: phạm vi commit/rollback; không chứa quy tắc nội dung.

Không chia class chỉ theo số dòng. Tách khi các nhóm phương thức có lý do thay đổi khác nhau: đọc và ghi, xác thực và quản trị, soạn câu hỏi và chấm bài, truy vấn từ và tạo bài luyện. Một class đã di chuyển thư mục vẫn cần được rà soát trách nhiệm.

Các chuỗi đã lưu hoặc công khai như role, id namespace, audit action, mã lỗi, JSON member, HTTP route và data-protection purpose là hợp đồng. Đổi tên type/file không tự cho phép đổi những chuỗi này. Ví dụ tên type `QuizAnswerFeedback` vẫn trả JSON member `quizReview` theo hợp đồng hiện có.

## Frontend

`index.html` chỉ khởi động `src/main.jsx`. `app/App.jsx` ghép router/shell; feature sở hữu màn hình, hành vi và model cục bộ. `shared` cung cấp thành phần dùng chung và HTTP client, không import ngược `features` hoặc `app`. Feature không import composition root.

Component dùng PascalCase và `.jsx`/`.tsx`; hook/helper dùng camelCase và đuôi phù hợp với nội dung. File có JSX dùng đuôi JSX/TSX; file chỉ export hàm không cần `.jsx`. CSS đặt tên theo mục đích trong `styles/`, giữ thứ tự cascade trong entrypoint. Không đưa số phiên bản thiết kế vào tên file.

`npm run architecture:check` dùng TypeScript AST để kiểm tra module còn được dùng và chu trình import ở runtime. Điểm vào công cụ phải được khai báo rõ trong `client/scripts/frontend-graph.config.mjs`; một module chỉ được dùng bởi công cụ cần lý do riêng và khai báo đã thừa cũng bị từ chối.

Cây cũ không được giữ song song “để tham khảo”; Git giữ lịch sử. Khi xóa một màn hình, kiểm tra cả import graph lẫn các route/chỗ export thực sự sử dụng nó. Tên gần giống nhau chưa đủ để kết luận hai màn hình trùng chức năng.

Ứng dụng vẫn có JavaScript và TypeScript. TypeScript chạy strict cho phần TS, `checkJs` hiện tắt cho JSX cũ. Cấu trúc đã có một entrypoint và một cây tính năng; việc tăng bao phủ type là thay đổi riêng, phải thực hiện ở các module đang dùng thay vì tạo cây màn hình mới.

### Hợp đồng backend/frontend

`contracts/EStudy.Api.json` được sinh từ các endpoint thật bằng công cụ .NET OpenAPI. `client/scripts/generate-contracts.mjs` dùng phiên bản `openapi-typescript` đã khóa để sinh `shared/api/generated/schema.d.ts`.

V2 dùng `contracts/EStudy.Api.v2.json` và `contracts/EStudy.Api.v2.md` làm chuẩn chung. Không ghi đè hai tệp này từ build .NET. `client/scripts/generate-contracts-v2.mjs` kiểm tra SHA-256 của hợp đồng và sinh `shared/api/generated/schema-v2.d.ts`. Kiểm tra v2 riêng bằng `npm --prefix client run contracts:v2:check`. Giữ client HTTP v1 tách biệt với cookie phiên, CSRF và biên nhận v2.

Frontend khai báo alias theo ngữ cảnh hoặc dùng `Pick` từ schema sinh sẵn; state cục bộ của UI vẫn do frontend sở hữu. Không tạo một thư mục hàng chục file chép tay từng response của backend. Không sửa file generated.

Trả về `object`/JSON tùy ý làm OpenAPI không mô tả được cấu trúc. Khi chỉnh một endpoint như vậy, thêm response cụ thể và metadata đúng với status/nullability trước khi sử dụng type sinh tự động. Schema sinh được không tự chứng minh mọi JSX caller hay mọi payload động đã an toàn kiểu.

## Demo, dữ liệu nhúng và migration

`Application:Mode=LocalDemo` phải được chọn rõ và chỉ dùng trong Development. `Development/` chứa seed, bootstrap, importer và công cụ nâng cấp cục bộ; runtime không lấy policy hoặc hằng số từ các lớp seed. Dữ liệu nhúng phục vụ runtime nằm cạnh catalog/media adapter, không bị biến thành “ứng dụng demo” riêng.

Seed/reset là thao tác riêng. Build và sinh contract dùng mock host, không chạy seed hoặc mở SQL. Host hiện chưa bật production; việc thêm hỗ trợ triển khai production cần thiết kế và kiểm thử riêng.

Các clip, transcript và JSON hiện là fixture nhỏ, có thể dùng offline. Không đổi byte transcript/clip chỉ để đổi tên; checksum và manifest là hợp đồng. Tài nguyên tải lên đi qua media storage hiện có. Khi bổ sung tập media lớn, chọn object storage hoặc Git LFS cùng quy trình upload và tải trong CI; không chỉ thêm thuộc tính LFS làm mất khả năng tải nội dung.

Host HTTP v1 dùng migration `InitialSchema` của `StudyDbContext`. [Domain 1.2](README-1.2.md) dùng `AddPlatform`, `PlatformDbContext` và SQL khởi tạo riêng cho database trống. Lệnh Development trong `Hosting/PlatformCommands.cs` và bộ tích hợp `EStudy.Platform.Tests` sử dụng cùng cấu hình DI. Hai cấu hình Identity không đăng ký chung. Không có bước chuyển dữ liệu demo cũ.

Host `PlatformV2` cài thêm `Persistence/Platform/Http.sql` và các script đánh số tại `Persistence/Platform/Upgrades`. `PlatformSchema.UpgradeAsync` khóa nâng cấp theo transaction, kiểm tra checksum và chỉ chạy phần chưa áp dụng. Cấu hình `PlatformModel` và khóa cache EF phân biệt cột trình độ nullable trên HTTP với schema nền 1.2. Host nạp hai hợp đồng v2 và v3 nhúng để kiểm tra route. [Hướng dẫn demo và nâng cấp](DEMO-VONG-DOI-HOC-TAP.md) mô tả cách triển khai. `PlatformCommand` xác minh quyền, khóa lệnh và kiểm tra biên nhận trước khi gọi nghiệp vụ. Các dịch vụ tham gia giao dịch ngoài để kết quả HTTP, thao tác học và sổ XP cùng được lưu hoặc cùng bị hủy. `CardsOrQuiz` xét nhánh thẻ hoặc câu hỏi theo chế độ. `Manual` của lớp giữ nguyên mã lưu trữ. Với bài tự học được phép xác nhận thủ công, mã nội bộ `SelfPaced` phân biệt điều kiện tính XP và được trả về dưới tên `Manual` trên HTTP.

Với HTTP, `Learning/Knowledge` ghi bằng chứng sau khi nộp bài tự học hoặc ôn thẻ đủ điều kiện, trước khi commit biên nhận. Domain quyết định trạng thái từng kỹ năng. Application chọn gợi ý và kiểm tra chế độ qua `StudyModePolicy`. Infrastructure đọc dữ liệu có phiên bản, điều kiện khả dụng và tổng hợp bằng SQL Server. Hồ sơ đánh giá và gợi ý không ghi sổ XP. `AccountKind` và Identity duy trì một vai trò hiện hành. `WorkspaceUsers` đánh dấu yêu cầu chuyển không gian của giảng viên đã duyệt.

Trong 1.2, `Identity/Profiles` quản lý quyền hiện hành, `Classroom` quản lý lớp và ghi danh, `Catalog` quản lý nội dung có phiên bản. `Learning/Attempts` dùng chung cho tự học và bài lớp. `Engagement/Planning` xét nhiệm vụ và XP trong giao dịch của lượt học, điểm danh hoặc ôn thẻ. `Retention/Lexicon`, `Retention/Cards` và `Social` quản lý từ vựng, lịch ôn và hội thoại. SQL sở hữu tính toàn vẹn tham chiếu, còn các quyết định nghiệp vụ nằm ở Domain và Application.

Trong 1.2, `StudyModePolicy` chọn chế độ theo module, nội dung và mục đích. `LearningAttempt` ghim phiên bản và nhiệm vụ được chọn. Application lấy khóa `learner:{id}`, kiểm tra quyền, rồi khóa lớp nếu có và khóa bài. Lượt lớp dùng Manual và chỉ ghi tiến độ thực tế, trạng thái và biên nhận. Lượt tự học đủ điều kiện lưu Completed trước khi gắn tối đa một việc và xét XP. Điểm danh dùng chung khóa học viên. Mọi bước ghi của một lệnh cùng commit hoặc rollback.

`PlanningService` và `ClassroomDirectory` trả tiến độ từ projection theo quyền hiện hành. Infrastructure dùng các view SQL cùng lịch sử lượt học, không lưu bản sao phần trăm hoặc thời điểm hoàn thành nhiệm vụ. Xem [hợp đồng cho màn hình học](README-1.2.md#hợp-đồng-cho-màn-hình-học).

## Kiểm soát thay đổi

CI chạy kiểm tra reference graph, import boundary, tên file/type, entrypoint và media manifest; biên dịch; kiểm tra hành vi Domain/Application; so sánh EF model snapshot; sinh và đối chiếu OpenAPI/TypeScript; kiểm tra frontend rồi build.

Bộ kiểm tra kiến trúc có các ca âm để chứng minh nó phát hiện vi phạm. Nó là bộ kiểm tra tĩnh dựa trên mã nguồn, không thay compiler hay review thiết kế. Test hành vi hiện không thay kiểm thử SQL Server, cookie/MFA thật, media và trình duyệt.

Một thay đổi ranh giới cần trả lời: quy tắc thuộc ngữ cảnh nào, dữ liệu đi qua port nào, ai giữ transaction và khóa, hợp đồng nào được giữ, bằng chứng nào xác nhận. Ghi kết quả kiểm tra thực tế trong PR; không chép số test từ PR cũ hay thêm tài liệu kế hoạch dài vào codebase.
