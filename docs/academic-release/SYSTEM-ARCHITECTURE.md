# Kiến trúc hệ thống

EStudy chạy một SPA React 18/Vite 5 và một ứng dụng ASP.NET Core Minimal API (.NET 10, C# 14). Cả tự học và học khóa có giáo viên dùng `StudyDbContext` trên SQL Server. Giao diện chính dùng JSX/CSS V6.2 và tái sử dụng một số thành phần TypeScript của V3. [Entry HTML](../../client/index.html) · [Entry React](../../client/src/main.jsx) · [Khởi tạo API](../../src/EStudy.Api/Program.cs) · [DbContext](../../src/EStudy.Infrastructure/Persistence/StudyDbContext.cs)

## Thành phần

```mermaid
flowchart LR
    subgraph SPA["React / Vite"]
      UI["Landing, Learner, StaffPortal"]
      Runner["Runner tự học và UI phiên khóa"]
      HTTP["shared/api.ts"]
      UI --> Runner
      UI --> HTTP
      Runner --> HTTP
    end
    subgraph Server["ASP.NET Core"]
      Endpoints["Program.cs và AcademicEndpoints"]
      Identity["ASP.NET Core Identity và actor"]
      Academic["AcademicStudy, AcademicStaff, AcademicAccounts"]
      V3["Use case V3 và domain model"]
      Catalog["AcademicCatalog JSON nhúng"]
      EF["StudyDbContext và store EF Core"]
      Endpoints --> Identity & Academic & V3
      Academic --> Catalog & EF
      Identity --> EF
      V3 --> EF
    end
    HTTP -->|"HTTP cùng origin qua proxy"| Endpoints
    EF --> SQL[(SQL Server)]
```

| Khu vực code | Trách nhiệm |
| --- | --- |
| `client/src/main.jsx`, `academic-courses.jsx`, `academic-staff.jsx` | Điều hướng bằng hash trên hai entry URL `/` và `/admin`, tải theo tài khoản, module Learner và workspace staff |
| `client/src/study/` và `client/src/app/` | Tạo view học liệu tự luyện, điều khiển Runner, tái sử dụng `LearningActivities` và `CompletionResult` cho phiên khóa |
| `EStudy.Api` | Đăng ký route, cookie, rate limit, CSRF, guard Development/loopback và ánh xạ lỗi. `Program.cs` kết nối các endpoint V3, `AcademicEndpoints.cs` thêm nhóm demo |
| `EStudy.Application` | Use case V3 cho soạn khóa, xuất bản, ghi danh, phiên học, giáo trình, tiến độ và các nghiệp vụ giữ lại |
| `EStudy.Domain` | Quy tắc phiên khóa, nội dung, review, SRS, XP và các value object |
| `EStudy.Infrastructure` | `AcademicStudy/Staff/Accounts`, danh mục tự học, Identity, mapping SQL, store EF Core và seed/reset |

## Hai engine học và dữ liệu dùng chung

```mermaid
flowchart TB
    SelfUI["Gõ câu, Từ vựng, Ngữ pháp, IPA, Đọc & Dịch, Video"]
    GuidedUI["Ghi danh và học bài trong khóa"]
    Self["AcademicStudy"]
    Guided["EnrollmentUseCases và SessionUseCases"]
    Curriculum["CurriculumUseCases và SqlCurriculumStore"]
    Staff["AcademicStaff và CourseUseCases"]
    Profile["Identity / LearningProfiles"]
    SelfDB[("academic.Learners và academic.Sessions")]
    CourseDB[("content và learning")]
    Ledger[("engagement.XpLedger")]
    SelfUI --> Self
    GuidedUI --> Guided
    Self --> SelfDB & Ledger
    Guided --> CourseDB & Ledger
    Profile -->|"actor và hồ sơ"| Self & Guided
    Curriculum -->|"nhóm từ gắn với giáo trình"| Self
    Curriculum -->|"bài khóa được ghim"| Guided
    Staff -->|"roster, nháp và công bố"| CourseDB
    Staff -->|"tổng hợp phiên tự học"| SelfDB
```

- **Tự học V6.2.** Catalog chủ đề, chế độ và đáp án authored được xuất bằng script và nhúng vào assembly. `AcademicStudy` chọn học liệu, ghim snapshot, chấm xác định và lưu phiên JSON cùng kho từ. Nhóm từ trong giáo trình được dựng từ bảng từ vựng SQL. [Script xuất catalog](../../scripts/export-v62-catalog.mjs) · [AcademicStudy](../../src/EStudy.Infrastructure/AcademicDemo/AcademicStudy.cs)
- **Khóa học V3.** Tận dụng Studio, version, lượt duyệt, publication, enrollment và session snapshot quan hệ. Các khái niệm này cần phiên bản xuất bản được ghim, chủ sở hữu và tình trạng truy cập. UI chính dùng các endpoint V3 tương ứng và phần bổ sung `/teacher/demo/courses/{id}` cho thao tác nháp. [CourseUseCases](../../src/EStudy.Application/Content/CourseUseCases.cs) · [SessionUseCases](../../src/EStudy.Application/Learning/SessionUseCases.cs)
- **Điểm nối.** ASP.NET Core Identity xác định cùng một Learner. Lưu onboarding cập nhật cả Academic profile và `identity.LearningProfiles`. Hai engine ghi nguồn riêng vào cùng `engagement.XpLedger`, nơi unique key chặn grant trùng. `/demo/home` hợp lịch sử hoàn thành, streak và thời lượng của cả hai. SQL giữ một lựa chọn giáo trình, có thể chứa mục bài khóa và nhóm từ. [Quy tắc](BUSINESS-RULES.md) · [ERD](ERD.md)

Định dạng bài authored và thao tác nhanh của V6.2 phù hợp một module tự học trực tiếp. Tiếp tục dùng engine khóa V3 giữ được logic ghim phiên bản, quyền ghi danh và chu trình soạn–duyệt đã có. Cả hai chạy trong cùng process, một DB và cùng cơ chế cấp XP phía server. Chi phí là hai contract phiên và hai kiểu lưu trữ cần theo dõi khi đọc báo cáo.

## Triển khai local

```mermaid
flowchart LR
    Browser["Một trang trình duyệt"]
    Vite["localhost:5173 · Vite preview hoặc dev"]
    API["localhost:5080 · ASP.NET Core Development"]
    SQL[("SQL Server Developer · loopback:1433")]
    Volume[("Volume SQL của đồ án")]
    Static["client/dist và media nội bộ"]
    CLI["academic-demo.sh"]
    Browser -->|"HTML, media, /api, /health"| Vite
    Vite -->|"phục vụ tĩnh"| Static
    Vite -->|"/api và /health"| API
    API -->|"EF Core"| SQL
    SQL --- Volume
    CLI -->|"sql · Compose demo"| SQL
    CLI -->|"seed, reset, api"| API
```

Vite proxy giúp trình duyệt gọi cùng origin với cookie Identity. Trước mỗi POST, helper lấy `/api/v1/auth/csrf` với cookie rồi gửi `X-CSRF-TOKEN`. API đối chiếu actor, quyền và dữ liệu đầu vào. Giao dịch ghi SQL hoàn tất trước khi UI tải lại view. Các lỗi được trả cho UI qua HTTP và Problem Details khi áp dụng. [HTTP helper](../../client/src/shared/api.ts) · [Proxy Vite](../../client/vite.config.ts) · [Luồng chi tiết](SEQUENCE-DIAGRAMS.md)

Cookie hết hạn theo phiên và cần Data Protection key ổn định qua restart. Core data nằm trong SQL. `localStorage` lưu theme, hướng dẫn, nháp onboarding và URL video cá nhân. Nháp câu chưa gửi dùng `sessionStorage`. Ghi âm nhại nằm trong trình duyệt. Clip tự học MP4/VTT là tài sản tĩnh. Khi API lỗi, app chính báo lỗi ở màn tải và cung cấp thử lại tại điểm đã nối.

Compose demo giới hạn một SQL container 3 GiB, 2 CPU và SQL memory 2048 MB. `academic-demo.sh` dùng bản Release và ép kiểm RAM trước lệnh. Quy mô seed đủ cho bốn vai trò, có snapshot/restart và giữ volume qua lần chạy. Build tuần tự và workflow cloud có phạm vi riêng. [Chạy local](INSTALLATION-GUIDE.md) · [Giới hạn RAM](../integration/RESOURCE-LIMITS-16GB.md) · [Kiểm thử](TEST-REPORT.md)
