# Sơ đồ quan hệ dữ liệu

## Cấp 1 · Quan hệ chính để trình bày

Hai nhánh phiên tách riêng. Identity xác định tài khoản, còn XP Ledger gom grant có nguồn từ một trong hai engine. `AcademicSessions` tương ứng `academic.Sessions`. `Sessions` tương ứng `learning.Sessions`. Mũi nối trong sơ đồ biểu diễn FK SQL. Các liên kết trong JSON được ghi riêng dưới nhóm Academic. [Từ điển bảng và cột](DATABASE-DESIGN.md)

```mermaid
erDiagram
    AspNetUsers ||--o{ AcademicSessions : "tự học"
    AspNetUsers ||--o{ Enrollments : "ghi danh"
    CourseVersions ||--o{ Enrollments : "phiên bản được ghim"
    CourseVersions ||--o{ ReviewRequests : "lượt kiểm duyệt"
    CourseVersions ||--o| Publications : "cửa sổ công bố"
    Enrollments ||--o{ Sessions : "học bài khóa"
    Sessions ||--o| SessionCompletions : "kết quả khóa"
    SessionCompletions o|--o{ XpLedger : "XP của phiên khóa"
    AcademicSessions o|--o{ XpLedger : "XP tự học"
    AspNetUsers ||--o{ LearnerPathSelections : "chọn giáo trình"
    CurriculumVersions ||--o{ LearnerPathSelections : "phiên bản giáo trình"
```

## Cấp 2 · Chi tiết theo nhóm

Mỗi sơ đồ chỉ mở rộng một nhóm và các điểm nối cần thiết. Nhãn cạnh là cột FK ở phía phụ thuộc. Bảng vật lý đầy đủ, kiểu, nullability và ràng buộc chi tiết nằm trong tài liệu schema. [Thiết kế cơ sở dữ liệu](DATABASE-DESIGN.md#tra-cứu-schema-vật-lý)

### Identity và hồ sơ

```mermaid
erDiagram
    AspNetUsers ||--o| AccountStates : UserId
    AspNetUsers o|--o{ AccountStates : SuspendedBy
    AspNetUsers ||--o| LearningProfiles : UserId
    AspNetUsers ||--o{ AspNetUserClaims : UserId
    AspNetUsers ||--o{ AspNetUserLogins : UserId
    AspNetUsers ||--o{ AspNetUserTokens : UserId
    AspNetUsers ||--o{ AspNetUserRoles : UserId
    AspNetRoles ||--o{ AspNetUserRoles : RoleId
    AspNetRoles ||--o{ AspNetRoleClaims : RoleId

    AspNetUsers {
        uniqueidentifier Id PK
        nvarchar NormalizedEmail
        nvarchar PasswordHash
    }
    AccountStates {
        uniqueidentifier UserId PK,FK
        nvarchar AccountKind
        bit IsSuspended
        nvarchar ActivationState
    }
    LearningProfiles {
        uniqueidentifier UserId PK,FK
        nvarchar Level
        int DailyMinutes
    }
    AspNetUserRoles {
        uniqueidentifier UserId PK,FK
        uniqueidentifier RoleId PK,FK
    }
```

### Bốn bảng Academic

```mermaid
erDiagram
    AspNetUsers ||--o| AcademicLearners : Id
    AspNetUsers ||--o{ AcademicSessions : LearnerId
    AspNetUsers ||--o{ AcademicAssignments : LearnerId
    AspNetUsers ||--o{ AcademicAssignments : AuthorId
    CourseVersions ||--o{ AcademicAssignments : CourseVersionId
    AcademicSessions o|--o{ XpLedger : AcademicSessionId

    AcademicLearners {
        uniqueidentifier Id PK,FK
        nvarchar Payload
    }
    AcademicSessions {
        uniqueidentifier Id PK
        uniqueidentifier LearnerId FK
        datetimeoffset UpdatedAt
        nvarchar Payload
    }
    AcademicAssignments {
        uniqueidentifier Id PK
        uniqueidentifier LearnerId FK
        uniqueidentifier AuthorId FK
        uniqueidentifier CourseVersionId FK
        nvarchar Title
        nvarchar Instructions
        nvarchar ActivityId
        datetimeoffset AssignedAt
        datetimeoffset DueAt
    }
    AcademicSite {
        int Id PK
        nvarchar Announcement
    }
```

`AcademicLearners` và `AcademicSessions` cùng tham chiếu tài khoản, không có FK nối trực tiếp. Liên kết từ phiên đến nhóm từ dùng key trong JSON. Bài giao so khớp `ActivityId`, người học và thời điểm hoàn thành bằng code. Hàng `academic.Site` đứng độc lập. [Quan hệ logic](DATABASE-DESIGN.md#payload-và-quan-hệ-logic)

### Soạn học liệu, phiên bản và công bố

```mermaid
erDiagram
    CourseVersions o|--o{ CourseVersions : "CourseId, BasedOnVersionId"
    CourseVersions ||--o{ CourseContributors : CourseVersionId
    CourseVersions ||--o{ CourseContributors : OriginVersionId
    AspNetUsers ||--o{ CourseContributors : UserId
    CourseVersions ||--o{ Sections : CourseVersionId
    CourseVersions ||--o{ Lessons : CourseVersionId
    Sections ||--o{ Lessons : SectionId
    Lessons ||--o{ ContentBlocks : LessonId
    ContentBlocks ||--o| Exercises : BlockId
    CourseVersions ||--o{ VersionTopics : CourseVersionId
    Topics ||--o{ VersionTopics : TopicId

    CourseVersions {
        uniqueidentifier Id PK
        uniqueidentifier CourseId FK
        uniqueidentifier BasedOnVersionId FK
        int Number
        uniqueidentifier Revision
        nvarchar Status
    }
    ContentBlocks {
        uniqueidentifier Id PK
        uniqueidentifier LessonId FK
        nvarchar Payload
        int Position
    }
```

```mermaid
erDiagram
    CourseVersions ||--o{ ReviewRequests : CourseVersionId
    ReviewRequests ||--o| ReviewSubmissionAudits : ReviewRequestId
    CourseVersions ||--o| LegacyReviewEvidence : CourseVersionId
    CourseVersions ||--o| Publications : "CourseId, CourseVersionId"
    CourseVersions ||--o| CourseVersionAccessBlocks : CourseVersionId
    AspNetUsers ||--o{ ReviewRequests : SubmittedBy
    AspNetUsers o|--o{ ReviewRequests : DecidedBy
    AspNetUsers o|--o{ Publications : PublisherId
    AspNetUsers ||--o{ CourseVersionAccessBlocks : ActorId

    ReviewRequests {
        uniqueidentifier Id PK
        uniqueidentifier CourseVersionId FK
        int Round
        nvarchar Status
    }
    Publications {
        uniqueidentifier Id PK
        uniqueidentifier CourseId FK
        uniqueidentifier CourseVersionId FK
        datetimeoffset PublishedAt
        datetimeoffset EndedAt
    }
```

Khóa logic dùng `CourseId` trên `CourseVersions`. `AuthorId`/`ReviewerId` của hàng phiên bản là cột nghiệp vụ. FK người dùng ở sơ đồ nằm trên các hàng contributor, review và publication tương ứng. Filtered unique index giữ một publication mở trên mỗi `CourseId` và một lượt duyệt mở trên mỗi version.

### Ghi danh, snapshot và kết quả khóa V3

```mermaid
erDiagram
    AspNetUsers ||--o{ Enrollments : UserId
    CourseVersions ||--o{ Enrollments : CourseVersionId
    Enrollments ||--o{ Sessions : "EnrollmentId, CourseVersionId"
    Lessons ||--o{ Sessions : "CourseVersionId, LessonId"
    PolicyVersions o|--o{ Sessions : ScorePolicyId
    Enrollments ||--o{ SessionStartRequests : EnrollmentId
    Sessions ||--o{ SessionStartRequests : SessionId
    Sessions ||--o{ SessionActivities : SessionId
    Sessions ||--o{ AnswerSubmissions : SessionId
    Sessions ||--o{ SessionAssistance : SessionId
    SessionActivities ||--o{ AnswerSubmissions : "SessionId, BlockId"
    SessionActivities ||--o{ SessionAssistance : "SessionId, BlockId"
    Sessions ||--o| SessionCompletions : SessionId

    Enrollments {
        uniqueidentifier Id PK
        uniqueidentifier CourseVersionId FK
        uniqueidentifier UserId FK
        nvarchar Status
    }
    Sessions {
        uniqueidentifier Id PK
        uniqueidentifier EnrollmentId FK
        uniqueidentifier CourseVersionId FK
        uniqueidentifier LessonId FK
        nvarchar Mode
        nvarchar Status
        uniqueidentifier Revision
    }
    SessionCompletions {
        uniqueidentifier SessionId PK,FK
        decimal ScorePercent
        bit Passed
    }
```

### Giáo trình và nhóm từ SQL

```mermaid
erDiagram
    AspNetUsers ||--o{ LearnerPathSelections : LearnerId
    CurriculumVersions ||--o{ LearnerPathSelections : CurriculumVersionId
    CurriculumVersions ||--o{ CurriculumChapters : CurriculumVersionId
    CurriculumChapters ||--o{ CurriculumItems : "CurriculumVersionId, ChapterId"
    Lessons o|--o{ CurriculumItems : "CourseVersionId, LessonId"
    VocabularyGroups o|--o{ CurriculumItems : "VocabularyCollectionId, VocabularyGroupId"
    Topics ||--o{ VocabularyGroups : TopicId
    VocabularyCollections ||--o{ VocabularyGroups : CollectionId
    VocabularyGroups ||--o{ VocabularyGroupEntries : GroupId
    VocabularyEntries ||--o{ VocabularyGroupEntries : EntryId

    CurriculumItems {
        uniqueidentifier Id PK
        uniqueidentifier CurriculumVersionId FK
        uniqueidentifier ChapterId FK
        nvarchar Kind
        uniqueidentifier CourseVersionId FK
        uniqueidentifier LessonId FK
        uniqueidentifier VocabularyCollectionId FK
        uniqueidentifier VocabularyGroupId FK
    }
    VocabularyGroupEntries {
        uniqueidentifier GroupId PK,FK
        uniqueidentifier EntryId PK,FK
        int Position
    }
```

### XP, ngày học và SRS quan hệ V3

```mermaid
erDiagram
    AspNetUsers ||--o{ XpLedger : LearnerId
    AcademicSessions o|--o{ XpLedger : AcademicSessionId
    SessionCompletions o|--o{ XpLedger : SessionId
    ReviewLogs o|--o{ XpLedger : ReviewLogId
    StudyDays o|--o{ XpLedger : "LearnerId, StudyDayId"
    XpLedger o|--o| XpLedger : "OriginalGrantId và cột nguồn"
    AspNetUsers ||--o{ StudyDays : LearnerId
    AspNetUsers ||--o{ LearnerVocabulary : UserId
    VocabularyEntries ||--o{ LearnerVocabulary : EntryId
    LearnerVocabulary ||--o{ ReviewLogs : LearnerVocabularyId

    XpLedger {
        uniqueidentifier Id PK
        uniqueidentifier LearnerId FK
        nvarchar SourceKey
        nvarchar Kind
        int Delta
        uniqueidentifier AcademicSessionId FK
        uniqueidentifier SessionId FK
        uniqueidentifier ReviewLogId FK
        uniqueidentifier StudyDayId FK
    }
    LearnerVocabulary {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        uniqueidentifier EntryId FK
        int Stage
        datetimeoffset DueAt
    }
```

```mermaid
erDiagram
    SessionCompletions o|--o{ StudyDays : QualifyingSessionId
    ReviewLogs o|--o{ StudyDays : QualifyingReviewLogId
    StudyDays ||--o{ StudyDayIntervals : StudyDayId
    StudyDays ||--o| DailyPlans : StudyDayId
    AspNetUsers ||--o{ DailyPlans : LearnerId
    DailyPlans ||--o{ DailyPlanReceipts : "PlanId, LearnerId"
    Sessions ||--o{ SessionStudyObservations : SessionId
    AspNetUsers ||--o{ LeaderboardModerationEvents : LearnerId
    AspNetUsers ||--o{ LeaderboardModerationEvents : ActorId
    LeaderboardModerationEvents o|--o| LeaderboardModerationEvents : "LearnerId, PreviousEventId"
```

### Ứng tuyển, hồ sơ công khai và kích hoạt Teacher V3

```mermaid
erDiagram
    AspNetUsers ||--o{ TeacherApplications : ApplicantLearnerId
    AspNetUsers o|--o{ TeacherApplications : DecidedBy
    TeacherApplications o|--o| TeacherApplications : "PreviousApplicationId, ApplicantLearnerId"
    TeacherApplications ||--o| TeacherDecisionReceipts : ApplicationId
    TeacherApplications ||--o{ TeacherPartnershipNotices : "ApplicationId, LearnerId"
    AccountStates ||--o| TeacherAccountLinks : "LearnerId, LearnerKind"
    AccountStates ||--o| TeacherAccountLinks : "TeacherId, TeacherKind"
    TeacherAccountLinks ||--o{ TeacherActivationGrants : "LearnerId, TeacherId"
    TeacherAccountLinks ||--o| TeacherPublicProfiles : TeacherId
    TeacherPublicProfiles ||--o{ TeacherProfileSnapshots : ProfileId
    TeacherProfileSnapshots o|--o| TeacherPublicProfiles : "Id, ApprovedSnapshotId"

    TeacherApplications {
        uniqueidentifier Id PK
        uniqueidentifier ApplicantLearnerId FK
        nvarchar FullName
        nvarchar Status
        uniqueidentifier Rev
    }
```

`TeacherApplicationForm` ánh xạ vào các cột của `identity.TeacherApplications`. Demo ghi quyết định trên bảng hồ sơ. Dòng cấp grant và kích hoạt nằm ở dịch vụ Teacher V3.

### Hướng dẫn, media riêng và governance V3

```mermaid
erDiagram
    TeacherAccountLinks ||--o{ TeacherOfferings : TeacherId
    TeacherAccountLinks ||--o{ TeacherCourseScopes : TeacherId
    CourseVersions ||--o{ TeacherCourseScopes : "CourseId, AnchorVersionId"
    CourseVersions ||--o{ TeacherAnalyticsSeals : CourseVersionId
    TeacherOfferings ||--o{ LearningRelationships : "OfferingId, TeacherId"
    CourseVersions ||--o{ LearningRelationships : CourseVersionId
    Enrollments ||--o{ LearningRelationships : "EnrollmentId, LearnerId, CourseVersionId"
    LearningRelationships ||--o{ TeacherAssignments : "RelationshipId, EnrollmentId, CourseVersionId"
    Lessons ||--o{ TeacherAssignments : "CourseVersionId, LessonId"
```

```mermaid
erDiagram
    AspNetUsers ||--o{ MediaAssets : OwnerId
    MediaAssets ||--o| PrivateMediaPayloads : AssetId
    MediaAssets ||--o{ VideoAttachments : VideoAssetId
    MediaAssets ||--o{ VideoAttachments : CaptionsAssetId
    MediaAssets ||--o{ VideoAttachments : TranscriptAssetId
    ContentBlocks ||--o| VideoAttachments : BlockId
```

```mermaid
erDiagram
    AspNetUsers ||--o| AccountGovernanceStates : UserId
    AspNetUsers ||--o| AdminMfaFactors : UserId
    AspNetUsers ||--o| AdminMfaThrottles : UserId
    AspNetUsers ||--o{ AdminMfaSessions : UserId
    AspNetRoles ||--o| RoleStates : RoleId
    AspNetRoles ||--o{ GovernedRoleGrants : RoleId
    AspNetUsers ||--o{ GovernedRoleGrants : GrantedBy
    AspNetUsers ||--o{ AccountSuspensionEvents : UserId
    AspNetUsers o|--o{ AuditLogs : ActorId
```

```mermaid
erDiagram
    AspNetUsers ||--o{ CourseReviews : UserId
    CourseVersions ||--o{ CourseReviews : "CourseId, IntakeVersionId"
    CourseReviews ||--o{ CourseReviewReceipts : "ReviewId, UserId, CourseId"
    AspNetUsers ||--o{ Reports : ReporterId
    CourseVersions ||--o{ Reports : "CourseId, TargetVersionId"
    LearningRelationships o|--o{ Reports : "RelationshipId, TargetVersionId"
    Reports ||--o{ ReportMutationReceipts : ReportId
    CourseVersions ||--o{ ReportModeratorScopes : "CourseId, AnchorVersionId"
```

Các sơ đồ V3 này phục vụ tra cứu schema. Phạm vi màn hình dùng các bảng Academic và V3 được nối cụ thể như mô tả trong [kiến trúc](SYSTEM-ARCHITECTURE.md) và [tham chiếu API](API-REFERENCE.md).
