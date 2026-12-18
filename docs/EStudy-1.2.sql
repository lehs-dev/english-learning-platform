/* EStudy 1.2 | SQL Server 2022 | Lược đồ khởi tạo cho database mới và trống.
   Chọn đúng database trước khi chạy toàn bộ. Không chạy trên EStudyDemo.
   Thời gian datetime2 là UTC. Ngày học theo múi giờ của người học. CEFR từ 1=A1 đến 6=C2.
   Tạo ba vai trò, quyền và ngưỡng cấp đầu tiên. Không tạo tài khoản hoặc học liệu.
   Dùng cấu hình nested triggers mặc định của SQL Server để đồng bộ khi chuyển vai trò.
   Đọc docs/README-1.2.md về thứ tự giao dịch, quyền và kiểm thử.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
IF NOT EXISTS (SELECT 1 FROM sys.configurations WHERE name='nested triggers' AND value_in_use=1)
    THROW 51003, N'Enable nested triggers before installing the schema.', 1;
IF @@TRANCOUNT <> 0 THROW 51001, N'Run outside any existing transaction.', 1;
IF DB_ID() <= 4 OR EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped=0)
    THROW 51002, N'A new empty user database is required.', 1;

BEGIN TRY
BEGIN TRANSACTION;

IF SCHEMA_ID(N'app') IS NULL EXEC(N'CREATE SCHEMA [app] AUTHORIZATION [dbo]');
IF SCHEMA_ID(N'catalog') IS NULL EXEC(N'CREATE SCHEMA [catalog] AUTHORIZATION [dbo]');
IF SCHEMA_ID(N'classroom') IS NULL EXEC(N'CREATE SCHEMA [classroom] AUTHORIZATION [dbo]');
IF SCHEMA_ID(N'lex') IS NULL EXEC(N'CREATE SCHEMA [lex] AUTHORIZATION [dbo]');
IF SCHEMA_ID(N'social') IS NULL EXEC(N'CREATE SCHEMA [social] AUTHORIZATION [dbo]');
IF SCHEMA_ID(N'study') IS NULL EXEC(N'CREATE SCHEMA [study] AUTHORIZATION [dbo]');

-- 01   Tài khoản đăng nhập và thông tin xác thực của ASP.NET Core Identity.
CREATE TABLE [dbo].[AspNetUsers] (
    [Id] uniqueidentifier NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL CONSTRAINT [DF_AspNetUsers_EmailConfirmed] DEFAULT (0),
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL CONSTRAINT [DF_AspNetUsers_PhoneNumberConfirmed] DEFAULT (0),
    [TwoFactorEnabled] bit NOT NULL CONSTRAINT [DF_AspNetUsers_TwoFactorEnabled] DEFAULT (0),
    [LockoutEnd] datetimeoffset(7) NULL,
    [LockoutEnabled] bit NOT NULL CONSTRAINT [DF_AspNetUsers_LockoutEnabled] DEFAULT (1),
    [AccessFailedCount] int NOT NULL CONSTRAINT [DF_AspNetUsers_AccessFailedCount] DEFAULT (0),
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
CREATE UNIQUE INDEX [EmailIndex] ON [dbo].[AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL;

-- 02   Vai trò hệ thống. Quyền nằm trong AspNetRoleClaims.
CREATE TABLE [dbo].[AspNetRoles] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(256) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [NormalizedName] nvarchar(256) COLLATE Latin1_General_100_BIN2 NOT NULL,
    CONSTRAINT [CK_AspNetRoles_Kind] CHECK ([Name] IN ('Learner','Teacher','Admin') AND [NormalizedName]=UPPER([Name])),
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
CREATE UNIQUE INDEX [RoleNameIndex] ON [dbo].[AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

-- 03   Mỗi tài khoản có hồ sơ dùng đúng một vai trò do Profiles đồng bộ.
CREATE TABLE [dbo].[AspNetUserRoles] (
    [UserId] uniqueidentifier NOT NULL,
    [RoleId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [UQ_AspNetUserRoles_User] UNIQUE ([UserId])
);
CREATE INDEX [IX_AspNetUserRoles_01_RoleId] ON [dbo].[AspNetUserRoles] ([RoleId], [UserId]);

-- 04   Quyền theo vai trò.
CREATE TABLE [dbo].[AspNetRoleClaims] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [RoleId] uniqueidentifier NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id])
);
CREATE INDEX [IX_AspNetRoleClaims_01_RoleId] ON [dbo].[AspNetRoleClaims] ([RoleId]);

-- 05   Claim của người dùng. Không dùng để tự cấp quyền quản trị.
CREATE TABLE [dbo].[AspNetUserClaims] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id])
);
CREATE INDEX [IX_AspNetUserClaims_01_UserId] ON [dbo].[AspNetUserClaims] ([UserId]);

-- 06   Liên kết nhà cung cấp đăng nhập.
CREATE TABLE [dbo].[AspNetUserLogins] (
    [LoginProvider] nvarchar(128) NOT NULL,
    [ProviderKey] nvarchar(128) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey])
);
CREATE INDEX [IX_AspNetUserLogins_01_UserId] ON [dbo].[AspNetUserLogins] ([UserId]);

-- 07   Token do Identity quản lý.
CREATE TABLE [dbo].[AspNetUserTokens] (
    [UserId] uniqueidentifier NOT NULL,
    [LoginProvider] nvarchar(128) NOT NULL,
    [Name] nvarchar(128) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name])
);

-- 08   Hồ sơ công khai, mã tìm bạn và trạng thái tài khoản.
CREATE TABLE [app].[Profiles] (
    [UserId] uniqueidentifier NOT NULL,
    [AccountKind] varchar(12) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT [DF_Profiles_Kind] DEFAULT ('Learner'),
    CONSTRAINT [CK_Profiles_Kind] CHECK ([AccountKind] IN ('Learner','Teacher','Admin')),
    [Handle] nvarchar(40) NOT NULL,
    [PublicCode] varchar(32) NOT NULL,
    [DisplayName] nvarchar(100) NOT NULL,
    [AvatarUrl] nvarchar(600) NULL,
    [State] varchar(12) NOT NULL CONSTRAINT [DF_Profiles_State] DEFAULT ('Active'),
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Profiles_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Profiles] PRIMARY KEY ([UserId]),
    CONSTRAINT [UQ_Profiles_01] UNIQUE ([Handle]),
    CONSTRAINT [UQ_Profiles_02] UNIQUE ([PublicCode]),
    CONSTRAINT [CK_Profiles_01] CHECK ([State] IN ('Active', 'Suspended', 'Closed')),
    CONSTRAINT [CK_Profiles_02] CHECK (LEN([Handle]) >= 3 AND LEN([DisplayName]) >= 1)
);

-- 09   Thiết lập học tập duy nhất, tạo khi hoàn tất onboarding.
CREATE TABLE [app].[Learners] (
    [UserId] uniqueidentifier NOT NULL,
    [CurrentLevel] tinyint NOT NULL,
    [TargetLevel] tinyint NOT NULL,
    [Goal] nvarchar(240) NULL,
    [MinutesPerDay] smallint NOT NULL,
    [Accent] varchar(2) NOT NULL CONSTRAINT [DF_Learners_Accent] DEFAULT ('US'),
    [TimeZoneId] nvarchar(80) NOT NULL CONSTRAINT [DF_Learners_TimeZoneId] DEFAULT ('Asia/Ho_Chi_Minh'),
    [InRanking] bit NOT NULL CONSTRAINT [DF_Learners_InRanking] DEFAULT (0),
    [AllowFriendRequests] bit NOT NULL CONSTRAINT [DF_Learners_AllowFriendRequests] DEFAULT (1),
    [OnboardedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Learners_OnboardedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Learners] PRIMARY KEY ([UserId]),
    CONSTRAINT [CK_Learners_01] CHECK ([CurrentLevel] BETWEEN 1 AND 6 AND [TargetLevel] BETWEEN [CurrentLevel] AND 6),
    CONSTRAINT [CK_Learners_02] CHECK ([MinutesPerDay] BETWEEN 5 AND 480),
    CONSTRAINT [CK_Learners_03] CHECK ([Accent] IN ('US', 'UK'))
);

-- 10   Hồ sơ giảng viên, quyết định kích hoạt hoặc đình chỉ.
CREATE TABLE [app].[Teachers] (
    [UserId] uniqueidentifier NOT NULL,
    [Education] nvarchar(320) NOT NULL,
    [Bio] nvarchar(2000) NULL,
    [State] varchar(12) NOT NULL CONSTRAINT [DF_Teachers_State] DEFAULT ('Pending'),
    [DecidedBy] uniqueidentifier NULL,
    [DecidedAt] datetime2(3) NULL,
    [Reason] nvarchar(600) NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Teachers] PRIMARY KEY ([UserId]),
    CONSTRAINT [CK_Teachers_01] CHECK ([State] IN ('Pending', 'Active', 'Rejected', 'Suspended')),
    CONSTRAINT [CK_Teachers_02] CHECK (([State]='Pending' AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL) OR ([State]<>'Pending' AND [DecidedBy] IS NOT NULL AND [DecidedBy]<>[UserId] AND [DecidedAt] IS NOT NULL)),
    CONSTRAINT [CK_Teachers_03] CHECK ([State] NOT IN ('Rejected','Suspended') OR NULLIF(LTRIM(RTRIM([Reason])),N'') IS NOT NULL)
);
CREATE INDEX [IX_Teachers_01_State] ON [app].[Teachers] ([State], [UserId]);

-- 11   Nhật ký hành động quản trị. Đích là tham chiếu lịch sử, không dùng để phân quyền.
CREATE TABLE [app].[AuditEvents] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [ActorId] uniqueidentifier NOT NULL,
    [ActionCode] varchar(64) NOT NULL,
    [TargetType] varchar(48) NOT NULL,
    [TargetKey] nvarchar(128) NOT NULL,
    [OldState] nvarchar(80) NULL,
    [NewState] nvarchar(80) NULL,
    [Reason] nvarchar(600) NULL,
    [OccurredAt] datetime2(3) NOT NULL CONSTRAINT [DF_AuditEvents_OccurredAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_AuditEvents] PRIMARY KEY ([Id])
);
CREATE INDEX [IX_AuditEvents_01_TargetType] ON [app].[AuditEvents] ([TargetType], [TargetKey], [OccurredAt]);
CREATE INDEX [IX_AuditEvents_02_ActorId] ON [app].[AuditEvents] ([ActorId], [OccurredAt]);

-- 12   Cây chủ đề chung cho lớp, bài học và các lộ trình.
CREATE TABLE [catalog].[Topics] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [ParentId] bigint NULL,
    [Slug] varchar(100) NOT NULL,
    [Name] nvarchar(140) NOT NULL,
    [SortNo] smallint NOT NULL CONSTRAINT [DF_Topics_SortNo] DEFAULT (1),
    CONSTRAINT [PK_Topics] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Topics_01] UNIQUE ([Slug]),
    CONSTRAINT [CK_Topics_01] CHECK ([ParentId]<>[Id]),
    CONSTRAINT [CK_Topics_02] CHECK ([SortNo] > 0)
);
CREATE INDEX [IX_Topics_01_ParentId] ON [catalog].[Topics] ([ParentId], [SortNo]);

-- 13   Tệp âm thanh, ảnh hoặc video. Lưu khóa kho tệp hay URL, nguồn và tình trạng sử dụng.
CREATE TABLE [catalog].[Assets] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [UploadedBy] uniqueidentifier NOT NULL,
    [Kind] varchar(12) NOT NULL,
    [Location] nvarchar(1200) NOT NULL,
    [SourceName] nvarchar(240) NULL,
    [LicenseNote] nvarchar(500) NULL,
    [DurationMs] int NULL,
    [State] varchar(12) NOT NULL CONSTRAINT [DF_Assets_State] DEFAULT ('Pending'),
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Assets_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Assets] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Assets_01] CHECK ([Kind] IN ('Audio', 'Image', 'Video')),
    CONSTRAINT [CK_Assets_02] CHECK ([State] IN ('Pending', 'Ready', 'Blocked')),
    CONSTRAINT [CK_Assets_03] CHECK ([DurationMs] > 0)
);
CREATE INDEX [IX_Assets_01_UploadedBy] ON [catalog].[Assets] ([UploadedBy], [State]);

-- 14   Lớp do một giảng viên phụ trách. Gate là lựa chọn mở lớp sau khi được duyệt.
CREATE TABLE [classroom].[Classes] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [TeacherId] uniqueidentifier NOT NULL,
    [TopicId] bigint NOT NULL,
    [Title] nvarchar(180) NOT NULL,
    [Description] nvarchar(1200) NOT NULL,
    [MinLevel] tinyint NOT NULL,
    [MaxLevel] tinyint NOT NULL,
    [Gate] varchar(12) NOT NULL CONSTRAINT [DF_Classes_Gate] DEFAULT ('Closed'),
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Classes_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Classes] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Classes_01] UNIQUE ([Id], [TeacherId]),
    CONSTRAINT [CK_Classes_01] CHECK ([MinLevel] BETWEEN 1 AND 6 AND [MaxLevel] BETWEEN [MinLevel] AND 6),
    CONSTRAINT [CK_Classes_02] CHECK ([Gate] IN ('Closed', 'Open', 'Hidden', 'Archived'))
);
CREATE INDEX [IX_Classes_01_TeacherId] ON [classroom].[Classes] ([TeacherId], [Gate]);
CREATE INDEX [IX_Classes_02_TopicId] ON [classroom].[Classes] ([TopicId], [Gate]);

-- 15   Duyệt khởi tạo lớp. Chỉ nộp lại sau Returned. Approved là quyết định cuối cùng.
CREATE TABLE [classroom].[ClassReviews] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [ClassId] bigint NOT NULL,
    [TeacherId] uniqueidentifier NOT NULL,
    [RoundNo] int NOT NULL,
    [SubmittedAt] datetime2(3) NOT NULL CONSTRAINT [DF_ClassReviews_SubmittedAt] DEFAULT (SYSUTCDATETIME()),
    [Outcome] varchar(12) NOT NULL CONSTRAINT [DF_ClassReviews_Outcome] DEFAULT ('Pending'),
    [DecidedBy] uniqueidentifier NULL,
    [DecidedAt] datetime2(3) NULL,
    [Reason] nvarchar(800) NULL,
    [IsCurrent] bit NOT NULL CONSTRAINT [DF_ClassReviews_IsCurrent] DEFAULT (1),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_ClassReviews] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_ClassReviews_01] UNIQUE ([ClassId], [RoundNo]),
    CONSTRAINT [CK_ClassReviews_01] CHECK ([RoundNo] > 0),
    CONSTRAINT [CK_ClassReviews_02] CHECK ([Outcome] IN ('Pending', 'Approved', 'Returned')),
    CONSTRAINT [CK_ClassReviews_03] CHECK (([Outcome]='Pending' AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL) OR ([Outcome]<>'Pending' AND [DecidedBy] IS NOT NULL AND [DecidedBy]<>[TeacherId] AND [DecidedAt] IS NOT NULL AND [DecidedAt]>=[SubmittedAt])),
    CONSTRAINT [CK_ClassReviews_04] CHECK ([Outcome]<>'Returned' OR NULLIF(LTRIM(RTRIM([Reason])),N'') IS NOT NULL),
    CONSTRAINT [CK_ClassReviews_05] CHECK ([Outcome]<>'Pending' OR [IsCurrent]=1)
);
CREATE UNIQUE INDEX [UX_ClassReviews_01_ClassId] ON [classroom].[ClassReviews] ([ClassId]) WHERE [IsCurrent]=1;
CREATE INDEX [IX_ClassReviews_02_Outcome] ON [classroom].[ClassReviews] ([Outcome], [SubmittedAt]);
CREATE INDEX [IX_ClassReviews_03_ClassId] ON [classroom].[ClassReviews] ([ClassId], [RoundNo], [Outcome]);

-- 16   Một quan hệ ghi danh cho mỗi cặp lớp và học viên.
CREATE TABLE [classroom].[Enrollments] (
    [ClassId] bigint NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [State] varchar(12) NOT NULL CONSTRAINT [DF_Enrollments_State] DEFAULT ('Active'),
    [JoinedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Enrollments_JoinedAt] DEFAULT (SYSUTCDATETIME()),
    [EndedAt] datetime2(3) NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Enrollments] PRIMARY KEY ([ClassId], [LearnerId]),
    CONSTRAINT [CK_Enrollments_01] CHECK ([State] IN ('Active', 'Left', 'Removed')),
    CONSTRAINT [CK_Enrollments_02] CHECK (([State]='Active' AND [EndedAt] IS NULL) OR ([State]<>'Active' AND [EndedAt] IS NOT NULL AND [EndedAt]>=[JoinedAt]))
);
CREATE INDEX [IX_Enrollments_01_LearnerId] ON [classroom].[Enrollments] ([LearnerId], [State], [ClassId]);
CREATE INDEX [IX_Enrollments_02_ClassId] ON [classroom].[Enrollments] ([ClassId], [State]);

-- 17   Mục từ theo từ loại. FamilyKey nối họ từ, BaseEntryId nối từ gốc.
CREATE TABLE [lex].[Entries] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [Headword] nvarchar(140) NOT NULL,
    [PartOfSpeech] varchar(24) NOT NULL,
    [Variant] smallint NOT NULL CONSTRAINT [DF_Entries_Variant] DEFAULT (1),
    [FamilyKey] nvarchar(140) NULL,
    [BaseEntryId] bigint NULL,
    [IpaUk] nvarchar(180) NULL,
    [IpaUs] nvarchar(180) NULL,
    [AudioUkId] bigint NULL,
    [AudioUsId] bigint NULL,
    [PastSimple] nvarchar(140) NULL,
    [PastParticiple] nvarchar(140) NULL,
    [SourceNote] nvarchar(400) NULL,
    [State] varchar(10) NOT NULL CONSTRAINT [DF_Entries_State] DEFAULT ('Draft'),
    [EditedBy] uniqueidentifier NOT NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Entries] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Entries_01] UNIQUE ([Headword], [PartOfSpeech], [Variant]),
    CONSTRAINT [CK_Entries_01] CHECK ([State] IN ('Draft', 'Live', 'Hidden')),
    CONSTRAINT [CK_Entries_02] CHECK ([Variant] > 0),
    CONSTRAINT [CK_Entries_03] CHECK ([BaseEntryId]<>[Id]),
    CONSTRAINT [CK_Entries_04] CHECK (([PastSimple] IS NULL AND [PastParticiple] IS NULL) OR ([PastSimple] IS NOT NULL AND [PastParticiple] IS NOT NULL)),
    CONSTRAINT [CK_Entries_05] CHECK ([PastSimple] IS NULL OR [PartOfSpeech]='verb')
);
CREATE INDEX [IX_Entries_01_FamilyKey] ON [lex].[Entries] ([FamilyKey]);
CREATE INDEX [IX_Entries_02_BaseEntryId] ON [lex].[Entries] ([BaseEntryId]);

-- 18   Nghĩa cụ thể của mục từ, kèm cấp độ và diễn giải.
CREATE TABLE [lex].[Senses] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [EntryId] bigint NOT NULL,
    [SenseNo] smallint NOT NULL,
    [Cefr] tinyint NOT NULL,
    [MeaningVi] nvarchar(350) NOT NULL,
    [ExplanationVi] nvarchar(2000) NULL,
    [DefinitionEn] nvarchar(1200) NULL,
    CONSTRAINT [PK_Senses] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Senses_01] UNIQUE ([EntryId], [SenseNo]),
    CONSTRAINT [CK_Senses_01] CHECK ([SenseNo] > 0),
    CONSTRAINT [CK_Senses_02] CHECK ([Cefr] BETWEEN 1 AND 6)
);
CREATE INDEX [IX_Senses_01_MeaningVi] ON [lex].[Senses] ([MeaningVi]);

-- 19   Ví dụ, cụm kết hợp và từ liên quan theo nghĩa.
CREATE TABLE [lex].[Usages] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [SenseId] bigint NOT NULL,
    [Kind] varchar(16) NOT NULL,
    [TextEn] nvarchar(900) NOT NULL,
    [TextVi] nvarchar(900) NULL,
    [SortNo] smallint NOT NULL,
    [RelatedSenseId] bigint NULL,
    CONSTRAINT [PK_Usages] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Usages_01] UNIQUE ([SenseId], [Kind], [SortNo]),
    CONSTRAINT [CK_Usages_01] CHECK ([Kind] IN ('Example', 'Collocation', 'Synonym', 'Antonym')),
    CONSTRAINT [CK_Usages_02] CHECK ([SortNo] > 0)
);

-- 20   Danh mục tiền tố, hậu tố và giải thích tiếng Việt.
CREATE TABLE [lex].[Affixes] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [Kind] varchar(8) NOT NULL,
    [Form] nvarchar(40) NOT NULL,
    [MeaningVi] nvarchar(400) NOT NULL,
    CONSTRAINT [PK_Affixes] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Affixes_01] UNIQUE ([Kind], [Form]),
    CONSTRAINT [CK_Affixes_01] CHECK ([Kind] IN ('Prefix', 'Suffix'))
);

-- 21   Gắn phụ tố vào mục từ theo thứ tự cấu tạo.
CREATE TABLE [lex].[EntryAffixes] (
    [EntryId] bigint NOT NULL,
    [AffixId] bigint NOT NULL,
    [SortNo] smallint NOT NULL,
    CONSTRAINT [PK_EntryAffixes] PRIMARY KEY ([EntryId], [SortNo]),
    CONSTRAINT [CK_EntryAffixes_01] CHECK ([SortNo] > 0)
);
CREATE INDEX [IX_EntryAffixes_01_AffixId] ON [lex].[EntryAffixes] ([AffixId], [EntryId]);

-- 22   Âm IPA theo giọng, vị trí trong bảng âm và bản phát mẫu.
CREATE TABLE [lex].[Sounds] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [Accent] varchar(2) NOT NULL,
    [Symbol] nvarchar(40) NOT NULL,
    [Category] nvarchar(80) NOT NULL,
    [GridRow] smallint NOT NULL,
    [GridCol] smallint NOT NULL,
    [GuideVi] nvarchar(1800) NULL,
    [AudioId] bigint NULL,
    [ExampleSenseId] bigint NULL,
    CONSTRAINT [PK_Sounds] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Sounds_01] UNIQUE ([Accent], [Symbol]),
    CONSTRAINT [UQ_Sounds_02] UNIQUE ([Accent], [GridRow], [GridCol]),
    CONSTRAINT [CK_Sounds_01] CHECK ([Accent] IN ('UK', 'US')),
    CONSTRAINT [CK_Sounds_02] CHECK ([GridRow] > 0),
    CONSTRAINT [CK_Sounds_03] CHECK ([GridCol] > 0)
);

-- 23   Định danh bài ổn định. Module Class bắt buộc có lớp, các module tự học không gắn lớp.
CREATE TABLE [catalog].[Lessons] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [Module] varchar(12) NOT NULL,
    [ClassId] bigint NULL,
    [SectionKey] uniqueidentifier NULL,
    [SortNo] int NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [Visibility] varchar(10) NOT NULL CONSTRAINT [DF_Lessons_Visibility] DEFAULT ('Active'),
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Lessons_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Lessons] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Lessons_01] UNIQUE ([Id], [ClassId]),
    CONSTRAINT [UQ_Lessons_02] UNIQUE ([Id], [Module]),
    CONSTRAINT [CK_Lessons_01] CHECK ([Module] IN ('Typing', 'Vocab', 'Grammar', 'Pronounce', 'Sentence', 'Passage', 'News', 'Video', 'Class')),
    CONSTRAINT [CK_Lessons_02] CHECK ([Visibility] IN ('Active', 'Hidden', 'Archived')),
    CONSTRAINT [CK_Lessons_03] CHECK (([Module]='Class' AND [ClassId] IS NOT NULL AND [SortNo] IS NOT NULL AND [SortNo]>0) OR ([Module]<>'Class' AND [ClassId] IS NULL AND [SectionKey] IS NULL AND [SortNo] IS NULL))
);
CREATE UNIQUE INDEX [UX_Lessons_01_ClassId] ON [catalog].[Lessons] ([ClassId], [SortNo]) WHERE [ClassId] IS NOT NULL;
CREATE INDEX [IX_Lessons_02_Module] ON [catalog].[Lessons] ([Module], [Visibility]);
CREATE INDEX [IX_Lessons_03_CreatedBy] ON [catalog].[Lessons] ([CreatedBy]);
CREATE INDEX [IX_Lessons_04_SectionKey] ON [catalog].[Lessons] ([SectionKey], [SortNo]) WHERE [SectionKey] IS NOT NULL;

-- 24   Nội dung từng lần phát hành. Tạo bản mới khi sửa bài đã công bố.
CREATE TABLE [catalog].[LessonVersions] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [LessonId] bigint NOT NULL,
    [VersionNo] int NOT NULL,
    [Title] nvarchar(240) NOT NULL,
    [Cefr] tinyint NOT NULL,
    [Minutes] smallint NOT NULL,
    [CompletionRule] varchar(18) NOT NULL CONSTRAINT [DF_LessonVersions_CompletionRule] DEFAULT ('AllRequired'),
    [State] varchar(10) NOT NULL CONSTRAINT [DF_LessonVersions_State] DEFAULT ('Draft'),
    [SourceName] nvarchar(180) NULL,
    [SourceUrl] nvarchar(900) NULL,
    [SourcePublishedAt] datetime2(3) NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_LessonVersions_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [PublishedBy] uniqueidentifier NULL,
    [PublishedAt] datetime2(3) NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_LessonVersions] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_LessonVersions_01] UNIQUE ([LessonId], [VersionNo]),
    CONSTRAINT [UQ_LessonVersions_02] UNIQUE ([Id], [LessonId]),
    CONSTRAINT [CK_LessonVersions_01] CHECK ([VersionNo] > 0),
    CONSTRAINT [CK_LessonVersions_02] CHECK ([Cefr] BETWEEN 1 AND 6),
    CONSTRAINT [CK_LessonVersions_03] CHECK ([Minutes] > 0),
    CONSTRAINT [CK_LessonVersions_04] CHECK ([CompletionRule] IN ('AllRequired', 'Manual','SelfPaced','CardsOrQuiz')),
    CONSTRAINT [CK_LessonVersions_05] CHECK ([State] IN ('Draft', 'Live', 'Retired', 'Blocked')),
    CONSTRAINT [CK_LessonVersions_06] CHECK (([State]='Draft' AND [PublishedAt] IS NULL AND [PublishedBy] IS NULL) OR ([State]<>'Draft' AND [PublishedAt] IS NOT NULL AND [PublishedBy] IS NOT NULL AND [PublishedAt]>=[CreatedAt]))
);
CREATE UNIQUE INDEX [UX_LessonVersions_01_LessonId] ON [catalog].[LessonVersions] ([LessonId]) WHERE [State]='Live';
CREATE UNIQUE INDEX [UX_LessonVersions_02_LessonId] ON [catalog].[LessonVersions] ([LessonId]) WHERE [State]='Draft';
CREATE INDEX [IX_LessonVersions_03_Cefr] ON [catalog].[LessonVersions] ([Cefr], [State]);

-- 25   Gắn nhiều chủ đề vào cùng một bản học liệu.
CREATE TABLE [catalog].[VersionTopics] (
    [VersionId] bigint NOT NULL,
    [TopicId] bigint NOT NULL,
    CONSTRAINT [PK_VersionTopics] PRIMARY KEY ([VersionId], [TopicId])
);
CREATE INDEX [IX_VersionTopics_01_TopicId] ON [catalog].[VersionTopics] ([TopicId], [VersionId]);

-- 26   Một phần nội dung có thứ tự, câu hỏi, câu dịch, thẻ từ hoặc âm IPA.
CREATE TABLE [catalog].[Blocks] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [VersionId] bigint NOT NULL,
    [SortNo] int NOT NULL,
    [Kind] varchar(12) NOT NULL,
    [Required] bit NOT NULL CONSTRAINT [DF_Blocks_Required] DEFAULT (1),
    [TextEn] nvarchar(max) NULL,
    [TextVi] nvarchar(max) NULL,
    [AssetId] bigint NULL,
    [SenseId] bigint NULL,
    [SoundId] bigint NULL,
    [Unit] varchar(10) NULL,
    [StartMs] int NULL,
    [EndMs] int NULL,
    [Hint] nvarchar(800) NULL,
    [Explanation] nvarchar(1500) NULL,
    [AcceptedJson] nvarchar(max) NULL,
    CONSTRAINT [PK_Blocks] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Blocks_01] UNIQUE ([VersionId], [SortNo]),
    CONSTRAINT [UQ_Blocks_02] UNIQUE ([Id], [VersionId]),
    CONSTRAINT [CK_Blocks_01] CHECK ([SortNo] > 0),
    CONSTRAINT [CK_Blocks_02] CHECK ([Kind] IN ('Text', 'Document', 'Video', 'Audio', 'Quiz', 'Typing', 'Card', 'Sound', 'Translation')),
    CONSTRAINT [CK_Blocks_03] CHECK ([Unit] IN ('Word', 'Phrase', 'Sentence', 'Paragraph')),
    CONSTRAINT [CK_Blocks_04] CHECK (([Kind]='Card' AND [SenseId] IS NOT NULL) OR [Kind]<>'Card'),
    CONSTRAINT [CK_Blocks_05] CHECK (([Kind]='Sound' AND [SoundId] IS NOT NULL) OR ([Kind]<>'Sound' AND [SoundId] IS NULL)),
    CONSTRAINT [CK_Blocks_06] CHECK ([Kind] NOT IN ('Video','Audio') OR [AssetId] IS NOT NULL),
    CONSTRAINT [CK_Blocks_07] CHECK ([Kind] NOT IN ('Text','Document','Quiz') OR [TextEn] IS NOT NULL OR [TextVi] IS NOT NULL),
    CONSTRAINT [CK_Blocks_08] CHECK ([Kind] NOT IN ('Typing','Translation') OR ([Unit] IS NOT NULL AND [TextEn] IS NOT NULL AND [TextVi] IS NOT NULL)),
    CONSTRAINT [CK_Blocks_09] CHECK (([StartMs] IS NULL AND [EndMs] IS NULL) OR ([StartMs] IS NOT NULL AND [EndMs] IS NOT NULL AND [StartMs]>=0 AND [EndMs]>[StartMs] AND [AssetId] IS NOT NULL)),
    CONSTRAINT [CK_Blocks_10] CHECK ([AcceptedJson] IS NULL OR ISJSON([AcceptedJson])=1)
);
CREATE INDEX [IX_Blocks_01_SenseId] ON [catalog].[Blocks] ([SenseId], [VersionId]) WHERE [SenseId] IS NOT NULL;
CREATE INDEX [IX_Blocks_02_AssetId] ON [catalog].[Blocks] ([AssetId]) WHERE [AssetId] IS NOT NULL;
CREATE INDEX [IX_Blocks_03_SoundId] ON [catalog].[Blocks] ([SoundId]) WHERE [SoundId] IS NOT NULL;

-- 27   Lựa chọn trắc nghiệm một đáp án. Khi công bố phải có đúng một đáp án đúng.
CREATE TABLE [catalog].[Choices] (
    [BlockId] bigint NOT NULL,
    [ChoiceNo] smallint NOT NULL,
    [Label] nvarchar(1200) NOT NULL,
    [IsCorrect] bit NOT NULL,
    CONSTRAINT [PK_Choices] PRIMARY KEY ([BlockId], [ChoiceNo]),
    CONSTRAINT [CK_Choices_01] CHECK ([ChoiceNo] > 0)
);
CREATE UNIQUE INDEX [UX_Choices_01_BlockId] ON [catalog].[Choices] ([BlockId]) WHERE [IsCorrect]=1;

-- 28   Mỗi dòng là một phiên bản lộ trình. Các phiên bản cùng họ dùng chung PathKey.
CREATE TABLE [catalog].[Paths] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [PathKey] uniqueidentifier NOT NULL CONSTRAINT [DF_Paths_PathKey] DEFAULT (NEWSEQUENTIALID()),
    [VersionNo] int NOT NULL CONSTRAINT [DF_Paths_VersionNo] DEFAULT (1),
    [Code] varchar(60) NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Kind] varchar(16) NOT NULL,
    [MinLevel] tinyint NOT NULL,
    [MaxLevel] tinyint NOT NULL,
    [TopicId] bigint NULL,
    [ExtendsPathId] bigint NULL,
    [Accent] varchar(2) NULL,
    [State] varchar(12) NOT NULL CONSTRAINT [DF_Paths_State] DEFAULT ('Draft'),
    [EditorId] uniqueidentifier NOT NULL,
    [PublishedAt] datetime2(3) NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Paths] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Paths_01] UNIQUE ([PathKey], [VersionNo]),
    CONSTRAINT [UQ_Paths_02] UNIQUE ([Code], [VersionNo]),
    CONSTRAINT [CK_Paths_01] CHECK ([VersionNo] > 0),
    CONSTRAINT [CK_Paths_02] CHECK ([MinLevel] BETWEEN 1 AND 6 AND [MaxLevel] BETWEEN [MinLevel] AND 6),
    CONSTRAINT [CK_Paths_03] CHECK ([Kind] IN ('Level', 'Topic', 'Grammar', 'Core', 'Vocabulary', 'Pronunciation', 'Guided')),
    CONSTRAINT [CK_Paths_04] CHECK ([Accent] IN ('UK', 'US')),
    CONSTRAINT [CK_Paths_05] CHECK ([State] IN ('Draft', 'Live', 'Hidden', 'Archived')),
    CONSTRAINT [CK_Paths_06] CHECK ([ExtendsPathId]<>[Id]),
    CONSTRAINT [CK_Paths_07] CHECK ([Kind]<>'Topic' OR [TopicId] IS NOT NULL),
    CONSTRAINT [CK_Paths_08] CHECK (([State]='Draft' AND [PublishedAt] IS NULL) OR ([State]<>'Draft' AND [PublishedAt] IS NOT NULL))
);
CREATE UNIQUE INDEX [UX_Paths_01_PathKey] ON [catalog].[Paths] ([PathKey]) WHERE [State]='Live';
CREATE INDEX [IX_Paths_01_State] ON [catalog].[Paths] ([State], [Kind]);
-- UQ_Paths_02 đã có chỉ mục cho cặp (Code, VersionNo).

-- 29   Chương hoặc nhóm theo cấp độ, chủ đề và nhánh kỹ năng.
CREATE TABLE [catalog].[PathGroups] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [PathId] bigint NOT NULL,
    [SortNo] int NOT NULL,
    [Title] nvarchar(180) NOT NULL,
    [Cefr] tinyint NULL,
    [TopicId] bigint NULL,
    [Skill] varchar(16) NULL,
    CONSTRAINT [PK_PathGroups] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_PathGroups_01] UNIQUE ([PathId], [SortNo]),
    CONSTRAINT [UQ_PathGroups_02] UNIQUE ([Id], [PathId]),
    CONSTRAINT [CK_PathGroups_01] CHECK ([SortNo] > 0),
    CONSTRAINT [CK_PathGroups_02] CHECK ([Cefr] BETWEEN 1 AND 6),
    CONSTRAINT [CK_PathGroups_03] CHECK ([Skill] IN ('Typing', 'Vocabulary', 'Grammar', 'Pronunciation', 'Reading', 'Video', 'Mixed'))
);
CREATE INDEX [IX_PathGroups_01_TopicId] ON [catalog].[PathGroups] ([TopicId], [Cefr]);

-- 30   Xếp lại cùng một bài tự học trong nhiều lộ trình. Không sao chép nội dung.
CREATE TABLE [catalog].[PathItems] (
    [GroupId] bigint NOT NULL,
    [LessonId] bigint NOT NULL,
    [Module] varchar(12) NOT NULL,
    [SortNo] int NOT NULL,
    [DayHint] smallint NULL,
    CONSTRAINT [PK_PathItems] PRIMARY KEY ([GroupId], [LessonId]),
    CONSTRAINT [UQ_PathItems_01] UNIQUE ([GroupId], [SortNo]),
    CONSTRAINT [CK_PathItems_01] CHECK ([SortNo] > 0),
    CONSTRAINT [CK_PathItems_02] CHECK ([DayHint] > 0),
    CONSTRAINT [CK_PathItems_03] CHECK ([Module] IN ('Typing', 'Vocab', 'Grammar', 'Pronounce', 'Sentence', 'Passage', 'News', 'Video'))
);
CREATE INDEX [IX_PathItems_01_LessonId] ON [catalog].[PathItems] ([LessonId], [GroupId]);

-- 31   Trao đổi trong bài của lớp. Trả lời phải cùng bài, ẩn vẫn giữ mạch hội thoại.
CREATE TABLE [classroom].[Comments] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [ClassId] bigint NOT NULL,
    [LessonId] bigint NOT NULL,
    [ParentId] bigint NULL,
    [AuthorId] uniqueidentifier NOT NULL,
    [Body] nvarchar(2000) NOT NULL,
    [State] varchar(10) NOT NULL CONSTRAINT [DF_Comments_State] DEFAULT ('Visible'),
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Comments_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [EditedAt] datetime2(3) NULL,
    [ModeratedBy] uniqueidentifier NULL,
    [ModeratedAt] datetime2(3) NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Comments] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Comments_01] UNIQUE ([Id], [LessonId]),
    CONSTRAINT [CK_Comments_01] CHECK ([State] IN ('Visible', 'Hidden', 'Removed')),
    CONSTRAINT [CK_Comments_02] CHECK ([ParentId]<>[Id]),
    CONSTRAINT [CK_Comments_03] CHECK (([ModeratedBy] IS NULL AND [ModeratedAt] IS NULL) OR ([ModeratedBy] IS NOT NULL AND [ModeratedAt] IS NOT NULL)),
    CONSTRAINT [CK_Comments_04] CHECK ([State]<>'Hidden' OR [ModeratedBy] IS NOT NULL),
    CONSTRAINT [CK_Comments_05] CHECK (LEN([Body])>0)
);
CREATE INDEX [IX_Comments_01_LessonId] ON [classroom].[Comments] ([LessonId], [CreatedAt], [Id]);
CREATE INDEX [IX_Comments_02_ClassId] ON [classroom].[Comments] ([ClassId], [State], [CreatedAt]);
CREATE INDEX [IX_Comments_03_ParentId] ON [classroom].[Comments] ([ParentId]);

-- 32   Bộ từ do một học viên sở hữu.
CREATE TABLE [study].[Decks] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [Title] nvarchar(120) NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Decks_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Decks] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Decks_01] UNIQUE ([LearnerId], [Title]),
    CONSTRAINT [UQ_Decks_02] UNIQUE ([Id], [LearnerId])
);

-- 33   Thẻ ôn riêng theo nghĩa hoặc từ người học tự nhập, có đúng một lịch ôn hiện hành.
CREATE TABLE [study].[Cards] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [SenseId] bigint NULL,
    [CustomEn] nvarchar(140) NULL,
    [CustomVi] nvarchar(350) NULL,
    [Stage] smallint NOT NULL CONSTRAINT [DF_Cards_Stage] DEFAULT (0),
    [DueAt] datetime2(3) NOT NULL CONSTRAINT [DF_Cards_DueAt] DEFAULT (SYSUTCDATETIME()),
    [LastReviewedAt] datetime2(3) NULL,
    [IsPaused] bit NOT NULL CONSTRAINT [DF_Cards_IsPaused] DEFAULT (0),
    [AddedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Cards_AddedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Cards] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Cards_01] UNIQUE ([Id], [LearnerId]),
    CONSTRAINT [CK_Cards_01] CHECK (([SenseId] IS NOT NULL AND [CustomEn] IS NULL AND [CustomVi] IS NULL) OR ([SenseId] IS NULL AND [CustomEn] IS NOT NULL AND [CustomVi] IS NOT NULL AND LEN([CustomEn])>0 AND LEN([CustomVi])>0)),
    CONSTRAINT [CK_Cards_02] CHECK ([Stage]>=0)
);
CREATE UNIQUE INDEX [UX_Cards_01_LearnerId] ON [study].[Cards] ([LearnerId], [SenseId]) WHERE [SenseId] IS NOT NULL;
CREATE INDEX [IX_Cards_02_LearnerId] ON [study].[Cards] ([LearnerId], [DueAt]) WHERE [IsPaused]=0;

-- 34   Liên kết thẻ và bộ từ cùng chủ sở hữu.
CREATE TABLE [study].[DeckCards] (
    [DeckId] bigint NOT NULL,
    [CardId] bigint NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [AddedAt] datetime2(3) NOT NULL CONSTRAINT [DF_DeckCards_AddedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_DeckCards] PRIMARY KEY ([DeckId], [CardId])
);
CREATE INDEX [IX_DeckCards_01_CardId] ON [study].[DeckCards] ([CardId], [DeckId]);

-- 35   Lịch sử ôn thẻ có mã yêu cầu để chống gửi lại.
CREATE TABLE [study].[Reviews] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [CardId] bigint NOT NULL,
    [RequestId] uniqueidentifier NOT NULL,
    [Rating] varchar(8) NOT NULL,
    [ReviewedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Reviews_ReviewedAt] DEFAULT (SYSUTCDATETIME()),
    [OldStage] smallint NOT NULL,
    [NewStage] smallint NOT NULL,
    [OldDueAt] datetime2(3) NOT NULL,
    [NextDueAt] datetime2(3) NOT NULL,
    [Algorithm] varchar(32) NOT NULL,
    CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Reviews_01] UNIQUE ([CardId], [RequestId]),
    CONSTRAINT [CK_Reviews_01] CHECK ([Rating] IN ('Again', 'Hard', 'Good', 'Easy')),
    CONSTRAINT [CK_Reviews_02] CHECK ([NewStage]>=0 AND [OldStage]>=0 AND [NextDueAt]>[ReviewedAt])
);
CREATE INDEX [IX_Reviews_01_CardId] ON [study].[Reviews] ([CardId], [ReviewedAt]);

-- 36   Mỗi lần học ghim một phiên bản. Phiên lớp tham chiếu đúng ghi danh, phiên tự học không gắn lớp.
CREATE TABLE [study].[Attempts] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [LessonId] bigint NOT NULL,
    [Module] varchar(12) NOT NULL,
    [ClassId] bigint NULL,
    [VersionId] bigint NOT NULL,
    [RequestId] uniqueidentifier NOT NULL,
    [Mode] varchar(16) NOT NULL,
    [Intent] varchar(10) NOT NULL CONSTRAINT [DF_Attempts_Intent] DEFAULT ('Study'),
    [StudyTaskId] bigint NULL,
    [RetryOfId] bigint NULL,
    [EndReason] nvarchar(160) NULL,
    [Difficulty] tinyint NULL,
    [State] varchar(12) NOT NULL CONSTRAINT [DF_Attempts_State] DEFAULT ('Active'),
    [StartedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Attempts_StartedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Attempts_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    [EndedAt] datetime2(3) NULL,
    [ActiveSeconds] int NOT NULL CONSTRAINT [DF_Attempts_ActiveSeconds] DEFAULT (0),
    [CursorNo] int NOT NULL CONSTRAINT [DF_Attempts_CursorNo] DEFAULT (1),
    [ScorePct] decimal(9,6) NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Attempts] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Attempts_01] UNIQUE ([LearnerId], [RequestId]),
    CONSTRAINT [UQ_Attempts_02] UNIQUE ([Id], [VersionId]),
    CONSTRAINT [UQ_Attempts_03] UNIQUE ([Id], [LearnerId], [LessonId]),
    CONSTRAINT [CK_Attempts_01] CHECK (([Module]='Class' AND [ClassId] IS NOT NULL) OR ([Module]<>'Class' AND [ClassId] IS NULL)),
    CONSTRAINT [CK_Attempts_02] CHECK (
        ([Module]='Typing' AND [Mode] IN ('Typing','Dictation','Shadowing'))
        OR ([Module]='Vocab' AND [Mode] IN ('Flashcards','Deep','Quiz'))
        OR ([Module] IN ('Grammar','Video') AND [Mode] IN ('Standard','Quiz'))
        OR ([Module]='Pronounce' AND [Mode] IN ('ListenSpeak','Shadowing'))
        OR ([Module]='Sentence' AND [Mode] IN ('EnVi','ViEn'))
        OR ([Module] IN ('Passage','News') AND [Mode] IN ('Read','EnVi','ViEn'))
        OR ([Module]='Class' AND [Mode]='Standard')
    ),
    CONSTRAINT [CK_Attempts_Task] CHECK ([StudyTaskId] IS NULL OR ([ClassId] IS NULL AND [RetryOfId] IS NULL)),
    CONSTRAINT [CK_Attempts_Score] CHECK (([ClassId] IS NULL AND [Mode]<>'Read') OR [ScorePct] IS NULL),
    CONSTRAINT [CK_Attempts_Read] CHECK ([Mode]<>'Read' OR [Intent]<>'Test'),
    CONSTRAINT [CK_Attempts_03] CHECK ([State] IN ('Active', 'Paused', 'Completed', 'Abandoned')),
    CONSTRAINT [CK_Attempts_04] CHECK (([State] IN ('Active','Paused') AND [EndedAt] IS NULL) OR ([State] IN ('Completed','Abandoned') AND [EndedAt] IS NOT NULL AND [EndedAt]>=[StartedAt])),
    CONSTRAINT [CK_Attempts_05] CHECK ([UpdatedAt]>=[StartedAt] AND [ActiveSeconds]>=0),
    CONSTRAINT [CK_Attempts_06] CHECK ([ScorePct] BETWEEN 0 AND 100),
    CONSTRAINT [CK_Attempts_07] CHECK ([Difficulty] BETWEEN 1 AND 3),
    CONSTRAINT [CK_Attempts_08] CHECK ([CursorNo] > 0),
    CONSTRAINT [CK_Attempts_09] CHECK ([Intent] IN ('Study','Practice','Test')),
    CONSTRAINT [CK_Attempts_10] CHECK ([RetryOfId] IS NULL OR ([RetryOfId]<>[Id] AND [Intent]='Practice')),
    CONSTRAINT [CK_Attempts_11] CHECK ([EndReason] IS NULL OR [State]='Abandoned'),
    CONSTRAINT [UQ_Attempts_04] UNIQUE ([Id],[LearnerId],[VersionId])
);
CREATE UNIQUE INDEX [UX_Attempts_01_LearnerId] ON [study].[Attempts] ([LearnerId], [LessonId]) WHERE [EndedAt] IS NULL;
CREATE INDEX [IX_Attempts_02_LearnerId] ON [study].[Attempts] ([LearnerId], [State], [UpdatedAt]);
CREATE INDEX [IX_Attempts_03_ClassId] ON [study].[Attempts] ([ClassId], [LearnerId], [State]);
CREATE INDEX [IX_Attempts_04_VersionId] ON [study].[Attempts] ([VersionId], [State]);
CREATE INDEX [IX_Attempts_05_Completed] ON [study].[Attempts] ([LearnerId], [LessonId], [ScorePct] DESC)
    INCLUDE ([EndedAt], [RetryOfId]) WHERE [State]='Completed' AND [RetryOfId] IS NULL;

-- 37   Trạng thái mới nhất của từng phần trong một lần học. Mỗi lần học lại có Attempts riêng.
CREATE TABLE [study].[BlockResults] (
    [AttemptId] bigint NOT NULL,
    [BlockId] bigint NOT NULL,
    [VersionId] bigint NOT NULL,
    [ChoiceNo] smallint NULL,
    [AnswerText] nvarchar(max) NULL,
    [IsCorrect] bit NULL,
    [PositionMs] int NULL,
    [DraftText] nvarchar(max) NULL,
    [HintUsed] bit NOT NULL CONSTRAINT [DF_BlockResults_Hint] DEFAULT (0),
    [Revealed] bit NOT NULL CONSTRAINT [DF_BlockResults_Revealed] DEFAULT (0),
    [TryCount] smallint NOT NULL CONSTRAINT [DF_BlockResults_TryCount] DEFAULT (0),
    [DoneAt] datetime2(3) NULL,
    [UpdatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_BlockResults_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_BlockResults] PRIMARY KEY ([AttemptId], [BlockId]),
    CONSTRAINT [CK_BlockResults_01] CHECK ([TryCount]>=0),
    CONSTRAINT [CK_BlockResults_02] CHECK ([PositionMs]>=0)
);
CREATE INDEX [IX_BlockResults_01_BlockId] ON [study].[BlockResults] ([BlockId], [ChoiceNo]);

-- 38   Lộ trình cá nhân sau onboarding. Giữ mục tiêu gốc tại thời điểm lập kế hoạch.
CREATE TABLE [study].[Plans] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [PathId] bigint NOT NULL,
    [StartLevel] tinyint NOT NULL,
    [GoalLevel] tinyint NOT NULL,
    [DailyMinutes] smallint NOT NULL,
    [StartsOn] date NOT NULL,
    [State] varchar(12) NOT NULL CONSTRAINT [DF_Plans_State] DEFAULT ('Active'),
    [CreatedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Plans_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Plans] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Plans_01] UNIQUE ([Id], [LearnerId]),
    CONSTRAINT [UQ_Plans_02] UNIQUE ([Id], [PathId]),
    CONSTRAINT [CK_Plans_01] CHECK ([StartLevel] BETWEEN 1 AND 6 AND [GoalLevel] BETWEEN [StartLevel] AND 6),
    CONSTRAINT [CK_Plans_02] CHECK ([DailyMinutes] BETWEEN 5 AND 480),
    CONSTRAINT [CK_Plans_03] CHECK ([State] IN ('Active', 'Finished', 'Replaced'))
);
CREATE UNIQUE INDEX [UX_Plans_01_LearnerId] ON [study].[Plans] ([LearnerId]) WHERE [State]='Active';
CREATE INDEX [IX_Plans_02_PathId] ON [study].[Plans] ([PathId]);

-- 39   Việc theo ngày thuộc đúng nhóm của lộ trình, hoàn thành bằng lần học đúng người và bài.
CREATE TABLE [study].[Tasks] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [PlanId] bigint NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [PathId] bigint NOT NULL,
    [GroupId] bigint NOT NULL,
    [LessonId] bigint NOT NULL,
    [StudyDate] date NOT NULL,
    [SortNo] smallint NOT NULL,
    [BudgetMinutes] smallint NOT NULL,
    [CompletedAttemptId] bigint NULL,
    [CancelledAt] datetime2(3) NULL,
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Tasks] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Tasks_OwnerLesson] UNIQUE ([Id],[LearnerId],[LessonId]),
    CONSTRAINT [UQ_Tasks_01] UNIQUE ([PlanId], [StudyDate], [SortNo]),
    CONSTRAINT [UQ_Tasks_02] UNIQUE ([PlanId], [StudyDate], [LessonId]),
    CONSTRAINT [CK_Tasks_01] CHECK ([SortNo] > 0),
    CONSTRAINT [CK_Tasks_02] CHECK ([BudgetMinutes] > 0),
    CONSTRAINT [CK_Tasks_03] CHECK ([CompletedAttemptId] IS NULL OR [CancelledAt] IS NULL)
);
CREATE INDEX [IX_Tasks_01_LearnerId] ON [study].[Tasks] ([LearnerId], [StudyDate]);
CREATE UNIQUE INDEX [UX_Tasks_02_CompletedAttemptId] ON [study].[Tasks] ([CompletedAttemptId]) WHERE [CompletedAttemptId] IS NOT NULL;
CREATE INDEX [IX_Tasks_03_GroupId] ON [study].[Tasks] ([GroupId], [LessonId]);

-- 40   Ngày địa phương đã chốt cho từng học viên. Chỉ CheckedInAt mới xác nhận điểm danh.
CREATE TABLE [study].[StudyDays] (
    [LearnerId] uniqueidentifier NOT NULL,
    [StudyDate] date NOT NULL,
    [TimeZoneId] nvarchar(80) NOT NULL,
    [StartUtc] datetime2(3) NOT NULL,
    [EndUtc] datetime2(3) NOT NULL,
    [CheckedInAt] datetime2(3) NULL,
    CONSTRAINT [PK_StudyDays] PRIMARY KEY ([LearnerId], [StudyDate]),
    CONSTRAINT [CK_StudyDays_01] CHECK ([EndUtc]>[StartUtc]),
    CONSTRAINT [CK_StudyDays_02] CHECK ([CheckedInAt]>=[StartUtc] AND [CheckedInAt]<[EndUtc])
);
CREATE UNIQUE INDEX [UX_StudyDays_01_LearnerId] ON [study].[StudyDays] ([LearnerId], [StartUtc]);
CREATE INDEX [IX_StudyDays_02_LearnerId] ON [study].[StudyDays] ([LearnerId], [StudyDate]) WHERE [CheckedInAt] IS NOT NULL;

-- 41   Sổ XP chỉ ghi thêm. Điểm hoàn thuộc ngày gốc, AwardedAt là lúc ghi khoản hoàn.
CREATE TABLE [study].[XpEvents] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [LearnerId] uniqueidentifier NOT NULL,
    [StudyDate] date NOT NULL,
    [Kind] varchar(10) NOT NULL,
    [LessonId] bigint NULL,
    [AttemptId] bigint NULL,
    [ReviewId] bigint NULL,
    [OriginalGrantId] bigint NULL,
    [ModeratedBy] uniqueidentifier NULL,
    [ModerationRequestId] uniqueidentifier NULL,
    [ModerationReason] nvarchar(1000) NULL,
    [Points] int NOT NULL,
    [AwardedAt] datetime2(3) NOT NULL CONSTRAINT [DF_XpEvents_AwardedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_XpEvents] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_XpEvents_01] CHECK (
        ([Kind]='Lesson' AND [Points]=20) OR ([Kind]='Perfect' AND [Points]=10)
        OR ([Kind]='DueReview' AND [Points]=2)
        OR ([Kind]='CheckIn' AND [Points]=15) OR ([Kind]='DailyPlan' AND [Points]=50) OR ([Kind]='Daily' AND [Points]=15) OR ([Kind]='Reversal' AND [Points]<0)
    ),
    CONSTRAINT [CK_XpEvents_02] CHECK (
        ([Kind] IN ('Lesson','Perfect') AND [LessonId] IS NOT NULL AND [AttemptId] IS NOT NULL)
        OR ([Kind] IN ('Daily','DailyPlan','CheckIn','DueReview','Reversal') AND [LessonId] IS NULL AND [AttemptId] IS NULL)
    ),
    CONSTRAINT [CK_XpEvents_04] CHECK (
        ([Kind]='DueReview' AND [ReviewId] IS NOT NULL) OR ([Kind]<>'DueReview' AND [ReviewId] IS NULL)
    ),
    CONSTRAINT [CK_XpEvents_05] CHECK (
        ([Kind]='Reversal' AND [OriginalGrantId] IS NOT NULL AND [OriginalGrantId]<>[Id]
         AND [ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL
         AND [ModerationRequestId]<>'00000000-0000-0000-0000-000000000000'
         AND NULLIF(LTRIM(RTRIM([ModerationReason])),N'') IS NOT NULL)
        OR ([Kind]<>'Reversal' AND [OriginalGrantId] IS NULL AND [ModeratedBy] IS NULL
            AND [ModerationRequestId] IS NULL AND [ModerationReason] IS NULL)
    )
);
CREATE UNIQUE INDEX [UX_XpEvents_01_LearnerId] ON [study].[XpEvents] ([LearnerId], [LessonId]) WHERE [Kind]='Lesson';
CREATE UNIQUE INDEX [UX_XpEvents_02_LearnerId] ON [study].[XpEvents] ([LearnerId], [StudyDate]) WHERE [Kind]='Daily';
CREATE UNIQUE INDEX UX_XpEvents_CheckIn ON study.XpEvents(LearnerId,StudyDate) WHERE Kind='CheckIn';
CREATE UNIQUE INDEX UX_XpEvents_DailyPlan ON study.XpEvents(LearnerId,StudyDate) WHERE Kind='DailyPlan';
CREATE INDEX [IX_XpEvents_03_AwardedAt] ON [study].[XpEvents] ([AwardedAt], [LearnerId]);
CREATE INDEX [IX_XpEvents_04_AttemptId] ON [study].[XpEvents] ([AttemptId]) WHERE [AttemptId] IS NOT NULL;
CREATE UNIQUE INDEX [UX_XpEvents_05_Perfect] ON [study].[XpEvents] ([LearnerId], [LessonId]) WHERE [Kind]='Perfect';
CREATE UNIQUE INDEX [UX_XpEvents_07_Review] ON [study].[XpEvents] ([ReviewId]) WHERE [ReviewId] IS NOT NULL;
CREATE UNIQUE INDEX [UX_XpEvents_08_Original] ON [study].[XpEvents] ([OriginalGrantId]) WHERE [OriginalGrantId] IS NOT NULL;
CREATE UNIQUE INDEX [UX_XpEvents_09_Request] ON [study].[XpEvents] ([ModeratedBy], [ModerationRequestId]) WHERE [ModerationRequestId] IS NOT NULL;

-- 42   Ngưỡng XP tích lũy để tính cấp tài khoản. Độc lập với trình độ CEFR.
CREATE TABLE [study].[LevelThresholds] (
    [LevelNo] smallint NOT NULL,
    [MinXp] bigint NOT NULL,
    [Label] nvarchar(80) NOT NULL,
    CONSTRAINT [PK_LevelThresholds] PRIMARY KEY ([LevelNo]),
    CONSTRAINT [UQ_LevelThresholds_01] UNIQUE ([MinXp]),
    CONSTRAINT [CK_LevelThresholds_01] CHECK ([LevelNo] > 0),
    CONSTRAINT [CK_LevelThresholds_02] CHECK ([MinXp]>=0)
);

-- 43   Một cặp người học theo thứ tự GUID của SQL Server, chỉ lưu một chiều.
CREATE TABLE [social].[Friendships] (
    [LowId] uniqueidentifier NOT NULL,
    [HighId] uniqueidentifier NOT NULL,
    [RequestedBy] uniqueidentifier NOT NULL,
    [State] varchar(10) NOT NULL CONSTRAINT [DF_Friendships_State] DEFAULT ('Pending'),
    [ChangedBy] uniqueidentifier NOT NULL,
    [RequestedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Friendships_RequestedAt] DEFAULT (SYSUTCDATETIME()),
    [ChangedAt] datetime2(3) NOT NULL CONSTRAINT [DF_Friendships_ChangedAt] DEFAULT (SYSUTCDATETIME()),
    [Stamp] rowversion NOT NULL,
    CONSTRAINT [PK_Friendships] PRIMARY KEY ([LowId], [HighId]),
    CONSTRAINT [CK_Friendships_01] CHECK ([LowId]<[HighId]),
    CONSTRAINT [CK_Friendships_02] CHECK ([RequestedBy] IN ([LowId],[HighId]) AND [ChangedBy] IN ([LowId],[HighId])),
    CONSTRAINT [CK_Friendships_03] CHECK ([State] IN ('Pending', 'Accepted', 'Declined', 'Removed', 'Blocked')),
    CONSTRAINT [CK_Friendships_04] CHECK (([State]<>'Pending' OR [ChangedBy]=[RequestedBy]) AND ([State] NOT IN ('Accepted','Declined') OR [ChangedBy]<>[RequestedBy]))
);
CREATE INDEX [IX_Friendships_01_HighId] ON [social].[Friendships] ([HighId], [State]);
CREATE INDEX [IX_Friendships_02_LowId] ON [social].[Friendships] ([LowId], [State]);

-- 44   Tin riêng giữa đúng hai thành viên. Chỉ cho gửi khi tình bạn đang được chấp nhận.
CREATE TABLE [social].[Messages] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [LowId] uniqueidentifier NOT NULL,
    [HighId] uniqueidentifier NOT NULL,
    [SenderId] uniqueidentifier NOT NULL,
    [ClientId] uniqueidentifier NOT NULL,
    [Body] nvarchar(3000) NOT NULL,
    [SentAt] datetime2(3) NOT NULL CONSTRAINT [DF_Messages_SentAt] DEFAULT (SYSUTCDATETIME()),
    [ReadAt] datetime2(3) NULL,
    CONSTRAINT [PK_Messages] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Messages_01] UNIQUE ([SenderId], [ClientId]),
    CONSTRAINT [CK_Messages_01] CHECK ([SenderId] IN ([LowId],[HighId])),
    CONSTRAINT [CK_Messages_02] CHECK ([ReadAt]>=[SentAt]),
    CONSTRAINT [CK_Messages_03] CHECK (LEN([Body])>0)
);
CREATE INDEX [IX_Messages_01_LowId] ON [social].[Messages] ([LowId], [HighId], [Id]);

-- 45   Chương tùy chọn của lớp. Mã chương ổn định khi đổi tên hoặc thứ tự.
CREATE TABLE [classroom].[Sections] (
    [SectionKey] uniqueidentifier NOT NULL CONSTRAINT [DF_Sections_SectionKey] DEFAULT (NEWSEQUENTIALID()),
    [ClassId] bigint NOT NULL,
    [Title] nvarchar(180) NOT NULL,
    [SortNo] int NOT NULL,
    CONSTRAINT [PK_Sections] PRIMARY KEY ([SectionKey]),
    CONSTRAINT [UQ_Sections_01] UNIQUE ([SectionKey], [ClassId]),
    CONSTRAINT [UQ_Sections_02] UNIQUE ([ClassId], [SortNo]),
    CONSTRAINT [CK_Sections_01] CHECK ([SectionKey]<>'00000000-0000-0000-0000-000000000000'),
    CONSTRAINT [CK_Sections_02] CHECK (LEN([Title])>0 AND [SortNo]>0)
);

-- 46   Nhiều yêu cầu có thể cùng mở một lượt. Giữ từng lần trả lời và phản hồi đã trả.
CREATE TABLE study.AttemptActions (
    Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_AttemptActions PRIMARY KEY,
    LearnerId uniqueidentifier NOT NULL,
    RequestKey nvarchar(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
    PayloadHash binary(32) NOT NULL,
    AttemptId bigint NOT NULL,
    VersionId bigint NOT NULL,
    BlockId bigint NULL,
    Kind varchar(16) NOT NULL,
    AnswerJson nvarchar(max) NULL,
    ResponseJson nvarchar(max) NOT NULL,
    OccurredAt datetime2(3) NOT NULL CONSTRAINT DF_AttemptActions_At DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_AttemptActions_Request UNIQUE (LearnerId,RequestKey),
    CONSTRAINT CK_AttemptActions_Key CHECK (LEN(RequestKey)>0 AND DATALENGTH(RequestKey)=DATALENGTH(RTRIM(RequestKey))),
    CONSTRAINT CK_AttemptActions_Answer CHECK (Kind<>'Answer' OR AnswerJson IS NOT NULL),
    CONSTRAINT CK_AttemptActions_Kind CHECK (Kind IN ('Start','Resume','Pause','Navigate','Draft','Hint','Reveal','Answer','Progress','Complete','Abandon')),
    CONSTRAINT CK_AttemptActions_Action CHECK (Kind NOT IN ('Navigate','Draft','Hint','Reveal','Answer') OR BlockId IS NOT NULL),
    CONSTRAINT CK_AttemptActions_Json CHECK (ISJSON(ResponseJson)=1 AND (AnswerJson IS NULL OR ISJSON(AnswerJson)=1)),
    CONSTRAINT FK_AttemptActions_Attempts FOREIGN KEY (AttemptId,LearnerId,VersionId)
        REFERENCES study.Attempts(Id,LearnerId,VersionId),
    CONSTRAINT FK_AttemptActions_Blocks FOREIGN KEY (BlockId,VersionId) REFERENCES catalog.Blocks(Id,VersionId)
);
CREATE INDEX IX_AttemptActions_AttemptId ON study.AttemptActions (AttemptId,Id);
ALTER TABLE study.Attempts ADD CONSTRAINT FK_Attempts_Retry
    FOREIGN KEY (RetryOfId,LearnerId,VersionId) REFERENCES study.Attempts(Id,LearnerId,VersionId);

-- Khóa ngoại. Mặc định NO ACTION, chỉ các quan hệ nội bộ Identity dùng CASCADE.
ALTER TABLE [dbo].[AspNetUserRoles] WITH CHECK ADD CONSTRAINT [FK_AspNetUserRoles_01_AspNetUsers]
    FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[AspNetUserRoles] WITH CHECK ADD CONSTRAINT [FK_AspNetUserRoles_02_AspNetRoles]
    FOREIGN KEY ([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[AspNetRoleClaims] WITH CHECK ADD CONSTRAINT [FK_AspNetRoleClaims_01_AspNetRoles]
    FOREIGN KEY ([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[AspNetUserClaims] WITH CHECK ADD CONSTRAINT [FK_AspNetUserClaims_01_AspNetUsers]
    FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[AspNetUserLogins] WITH CHECK ADD CONSTRAINT [FK_AspNetUserLogins_01_AspNetUsers]
    FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[AspNetUserTokens] WITH CHECK ADD CONSTRAINT [FK_AspNetUserTokens_01_AspNetUsers]
    FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
ALTER TABLE [app].[Profiles] WITH CHECK ADD CONSTRAINT [FK_Profiles_01_AspNetUsers]
    FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);
ALTER TABLE [app].[Learners] WITH CHECK ADD CONSTRAINT [FK_Learners_01_Profiles]
    FOREIGN KEY ([UserId]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [app].[Teachers] WITH CHECK ADD CONSTRAINT [FK_Teachers_01_Profiles]
    FOREIGN KEY ([UserId]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [app].[Teachers] WITH CHECK ADD CONSTRAINT [FK_Teachers_02_Profiles]
    FOREIGN KEY ([DecidedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [app].[AuditEvents] WITH CHECK ADD CONSTRAINT [FK_AuditEvents_01_Profiles]
    FOREIGN KEY ([ActorId]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [catalog].[Topics] WITH CHECK ADD CONSTRAINT [FK_Topics_01_Topics]
    FOREIGN KEY ([ParentId]) REFERENCES [catalog].[Topics] ([Id]);
ALTER TABLE [catalog].[Assets] WITH CHECK ADD CONSTRAINT [FK_Assets_01_Profiles]
    FOREIGN KEY ([UploadedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [classroom].[Classes] WITH CHECK ADD CONSTRAINT [FK_Classes_01_Teachers]
    FOREIGN KEY ([TeacherId]) REFERENCES [app].[Teachers] ([UserId]);
ALTER TABLE [classroom].[Classes] WITH CHECK ADD CONSTRAINT [FK_Classes_02_Topics]
    FOREIGN KEY ([TopicId]) REFERENCES [catalog].[Topics] ([Id]);
ALTER TABLE [classroom].[Sections] WITH CHECK ADD CONSTRAINT [FK_Sections_01_Classes]
    FOREIGN KEY ([ClassId]) REFERENCES [classroom].[Classes] ([Id]);
ALTER TABLE [classroom].[ClassReviews] WITH CHECK ADD CONSTRAINT [FK_ClassReviews_01_Classes]
    FOREIGN KEY ([ClassId], [TeacherId]) REFERENCES [classroom].[Classes] ([Id], [TeacherId]);
ALTER TABLE [classroom].[ClassReviews] WITH CHECK ADD CONSTRAINT [FK_ClassReviews_02_Profiles]
    FOREIGN KEY ([DecidedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [classroom].[Enrollments] WITH CHECK ADD CONSTRAINT [FK_Enrollments_01_Classes]
    FOREIGN KEY ([ClassId]) REFERENCES [classroom].[Classes] ([Id]);
ALTER TABLE [classroom].[Enrollments] WITH CHECK ADD CONSTRAINT [FK_Enrollments_02_Learners]
    FOREIGN KEY ([LearnerId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [lex].[Entries] WITH CHECK ADD CONSTRAINT [FK_Entries_01_Entries]
    FOREIGN KEY ([BaseEntryId]) REFERENCES [lex].[Entries] ([Id]);
ALTER TABLE [lex].[Entries] WITH CHECK ADD CONSTRAINT [FK_Entries_02_Assets]
    FOREIGN KEY ([AudioUkId]) REFERENCES [catalog].[Assets] ([Id]);
ALTER TABLE [lex].[Entries] WITH CHECK ADD CONSTRAINT [FK_Entries_03_Assets]
    FOREIGN KEY ([AudioUsId]) REFERENCES [catalog].[Assets] ([Id]);
ALTER TABLE [lex].[Entries] WITH CHECK ADD CONSTRAINT [FK_Entries_04_Profiles]
    FOREIGN KEY ([EditedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [lex].[Senses] WITH CHECK ADD CONSTRAINT [FK_Senses_01_Entries]
    FOREIGN KEY ([EntryId]) REFERENCES [lex].[Entries] ([Id]);
ALTER TABLE [lex].[Usages] WITH CHECK ADD CONSTRAINT [FK_Usages_01_Senses]
    FOREIGN KEY ([SenseId]) REFERENCES [lex].[Senses] ([Id]);
ALTER TABLE [lex].[Usages] WITH CHECK ADD CONSTRAINT [FK_Usages_02_Senses]
    FOREIGN KEY ([RelatedSenseId]) REFERENCES [lex].[Senses] ([Id]);
ALTER TABLE [lex].[EntryAffixes] WITH CHECK ADD CONSTRAINT [FK_EntryAffixes_01_Entries]
    FOREIGN KEY ([EntryId]) REFERENCES [lex].[Entries] ([Id]);
ALTER TABLE [lex].[EntryAffixes] WITH CHECK ADD CONSTRAINT [FK_EntryAffixes_02_Affixes]
    FOREIGN KEY ([AffixId]) REFERENCES [lex].[Affixes] ([Id]);
ALTER TABLE [lex].[Sounds] WITH CHECK ADD CONSTRAINT [FK_Sounds_01_Assets]
    FOREIGN KEY ([AudioId]) REFERENCES [catalog].[Assets] ([Id]);
ALTER TABLE [lex].[Sounds] WITH CHECK ADD CONSTRAINT [FK_Sounds_02_Senses]
    FOREIGN KEY ([ExampleSenseId]) REFERENCES [lex].[Senses] ([Id]);
ALTER TABLE [catalog].[Lessons] WITH CHECK ADD CONSTRAINT [FK_Lessons_01_Classes]
    FOREIGN KEY ([ClassId]) REFERENCES [classroom].[Classes] ([Id]);
ALTER TABLE [catalog].[Lessons] WITH CHECK ADD CONSTRAINT [FK_Lessons_02_Profiles]
    FOREIGN KEY ([CreatedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [catalog].[Lessons] WITH CHECK ADD CONSTRAINT [FK_Lessons_03_Sections]
    FOREIGN KEY ([SectionKey], [ClassId]) REFERENCES [classroom].[Sections] ([SectionKey], [ClassId]);
ALTER TABLE [catalog].[LessonVersions] WITH CHECK ADD CONSTRAINT [FK_LessonVersions_01_Lessons]
    FOREIGN KEY ([LessonId]) REFERENCES [catalog].[Lessons] ([Id]);
ALTER TABLE [catalog].[LessonVersions] WITH CHECK ADD CONSTRAINT [FK_LessonVersions_02_Profiles]
    FOREIGN KEY ([CreatedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [catalog].[LessonVersions] WITH CHECK ADD CONSTRAINT [FK_LessonVersions_03_Profiles]
    FOREIGN KEY ([PublishedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [catalog].[VersionTopics] WITH CHECK ADD CONSTRAINT [FK_VersionTopics_01_LessonVersions]
    FOREIGN KEY ([VersionId]) REFERENCES [catalog].[LessonVersions] ([Id]);
ALTER TABLE [catalog].[VersionTopics] WITH CHECK ADD CONSTRAINT [FK_VersionTopics_02_Topics]
    FOREIGN KEY ([TopicId]) REFERENCES [catalog].[Topics] ([Id]);
ALTER TABLE [catalog].[Blocks] WITH CHECK ADD CONSTRAINT [FK_Blocks_01_LessonVersions]
    FOREIGN KEY ([VersionId]) REFERENCES [catalog].[LessonVersions] ([Id]);
ALTER TABLE [catalog].[Blocks] WITH CHECK ADD CONSTRAINT [FK_Blocks_02_Assets]
    FOREIGN KEY ([AssetId]) REFERENCES [catalog].[Assets] ([Id]);
ALTER TABLE [catalog].[Blocks] WITH CHECK ADD CONSTRAINT [FK_Blocks_03_Senses]
    FOREIGN KEY ([SenseId]) REFERENCES [lex].[Senses] ([Id]);
ALTER TABLE [catalog].[Blocks] WITH CHECK ADD CONSTRAINT [FK_Blocks_04_Sounds]
    FOREIGN KEY ([SoundId]) REFERENCES [lex].[Sounds] ([Id]);
ALTER TABLE [catalog].[Choices] WITH CHECK ADD CONSTRAINT [FK_Choices_01_Blocks]
    FOREIGN KEY ([BlockId]) REFERENCES [catalog].[Blocks] ([Id]);
ALTER TABLE [catalog].[Paths] WITH CHECK ADD CONSTRAINT [FK_Paths_01_Topics]
    FOREIGN KEY ([TopicId]) REFERENCES [catalog].[Topics] ([Id]);
ALTER TABLE [catalog].[Paths] WITH CHECK ADD CONSTRAINT [FK_Paths_02_Paths]
    FOREIGN KEY ([ExtendsPathId]) REFERENCES [catalog].[Paths] ([Id]);
ALTER TABLE [catalog].[Paths] WITH CHECK ADD CONSTRAINT [FK_Paths_03_Profiles]
    FOREIGN KEY ([EditorId]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [catalog].[PathGroups] WITH CHECK ADD CONSTRAINT [FK_PathGroups_01_Paths]
    FOREIGN KEY ([PathId]) REFERENCES [catalog].[Paths] ([Id]);
ALTER TABLE [catalog].[PathGroups] WITH CHECK ADD CONSTRAINT [FK_PathGroups_02_Topics]
    FOREIGN KEY ([TopicId]) REFERENCES [catalog].[Topics] ([Id]);
ALTER TABLE [catalog].[PathItems] WITH CHECK ADD CONSTRAINT [FK_PathItems_01_PathGroups]
    FOREIGN KEY ([GroupId]) REFERENCES [catalog].[PathGroups] ([Id]);
ALTER TABLE [catalog].[PathItems] WITH CHECK ADD CONSTRAINT [FK_PathItems_02_Lessons]
    FOREIGN KEY ([LessonId], [Module]) REFERENCES [catalog].[Lessons] ([Id], [Module]);
ALTER TABLE [classroom].[Comments] WITH CHECK ADD CONSTRAINT [FK_Comments_01_Lessons]
    FOREIGN KEY ([LessonId], [ClassId]) REFERENCES [catalog].[Lessons] ([Id], [ClassId]);
ALTER TABLE [classroom].[Comments] WITH CHECK ADD CONSTRAINT [FK_Comments_02_Comments]
    FOREIGN KEY ([ParentId], [LessonId]) REFERENCES [classroom].[Comments] ([Id], [LessonId]);
ALTER TABLE [classroom].[Comments] WITH CHECK ADD CONSTRAINT [FK_Comments_03_Profiles]
    FOREIGN KEY ([AuthorId]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [classroom].[Comments] WITH CHECK ADD CONSTRAINT [FK_Comments_04_Profiles]
    FOREIGN KEY ([ModeratedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [study].[Decks] WITH CHECK ADD CONSTRAINT [FK_Decks_01_Learners]
    FOREIGN KEY ([LearnerId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [study].[Cards] WITH CHECK ADD CONSTRAINT [FK_Cards_01_Learners]
    FOREIGN KEY ([LearnerId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [study].[Cards] WITH CHECK ADD CONSTRAINT [FK_Cards_02_Senses]
    FOREIGN KEY ([SenseId]) REFERENCES [lex].[Senses] ([Id]);
ALTER TABLE [study].[DeckCards] WITH CHECK ADD CONSTRAINT [FK_DeckCards_01_Decks]
    FOREIGN KEY ([DeckId], [LearnerId]) REFERENCES [study].[Decks] ([Id], [LearnerId]);
ALTER TABLE [study].[DeckCards] WITH CHECK ADD CONSTRAINT [FK_DeckCards_02_Cards]
    FOREIGN KEY ([CardId], [LearnerId]) REFERENCES [study].[Cards] ([Id], [LearnerId]);
ALTER TABLE [study].[Reviews] WITH CHECK ADD CONSTRAINT [FK_Reviews_01_Cards]
    FOREIGN KEY ([CardId]) REFERENCES [study].[Cards] ([Id]);
ALTER TABLE [study].[Attempts] WITH CHECK ADD CONSTRAINT [FK_Attempts_01_Learners]
    FOREIGN KEY ([LearnerId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [study].[Attempts] WITH CHECK ADD CONSTRAINT [FK_Attempts_02_Lessons]
    FOREIGN KEY ([LessonId], [Module]) REFERENCES [catalog].[Lessons] ([Id], [Module]);
ALTER TABLE [study].[Attempts] WITH CHECK ADD CONSTRAINT [FK_Attempts_03_Lessons]
    FOREIGN KEY ([LessonId], [ClassId]) REFERENCES [catalog].[Lessons] ([Id], [ClassId]);
ALTER TABLE [study].[Attempts] WITH CHECK ADD CONSTRAINT [FK_Attempts_04_Enrollments]
    FOREIGN KEY ([ClassId], [LearnerId]) REFERENCES [classroom].[Enrollments] ([ClassId], [LearnerId]);
ALTER TABLE [study].[Attempts] WITH CHECK ADD CONSTRAINT [FK_Attempts_05_LessonVersions]
    FOREIGN KEY ([VersionId], [LessonId]) REFERENCES [catalog].[LessonVersions] ([Id], [LessonId]);
ALTER TABLE [study].[BlockResults] WITH CHECK ADD CONSTRAINT [FK_BlockResults_01_Attempts]
    FOREIGN KEY ([AttemptId], [VersionId]) REFERENCES [study].[Attempts] ([Id], [VersionId]);
ALTER TABLE [study].[BlockResults] WITH CHECK ADD CONSTRAINT [FK_BlockResults_02_Blocks]
    FOREIGN KEY ([BlockId], [VersionId]) REFERENCES [catalog].[Blocks] ([Id], [VersionId]);
ALTER TABLE [study].[BlockResults] WITH CHECK ADD CONSTRAINT [FK_BlockResults_03_Choices]
    FOREIGN KEY ([BlockId], [ChoiceNo]) REFERENCES [catalog].[Choices] ([BlockId], [ChoiceNo]);
ALTER TABLE [study].[Plans] WITH CHECK ADD CONSTRAINT [FK_Plans_01_Learners]
    FOREIGN KEY ([LearnerId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [study].[Plans] WITH CHECK ADD CONSTRAINT [FK_Plans_02_Paths]
    FOREIGN KEY ([PathId]) REFERENCES [catalog].[Paths] ([Id]);
ALTER TABLE [study].[Tasks] WITH CHECK ADD CONSTRAINT [FK_Tasks_01_Plans]
    FOREIGN KEY ([PlanId], [LearnerId]) REFERENCES [study].[Plans] ([Id], [LearnerId]);
ALTER TABLE [study].[Tasks] WITH CHECK ADD CONSTRAINT [FK_Tasks_02_Plans]
    FOREIGN KEY ([PlanId], [PathId]) REFERENCES [study].[Plans] ([Id], [PathId]);
ALTER TABLE [study].[Tasks] WITH CHECK ADD CONSTRAINT [FK_Tasks_03_PathGroups]
    FOREIGN KEY ([GroupId], [PathId]) REFERENCES [catalog].[PathGroups] ([Id], [PathId]);
ALTER TABLE [study].[Tasks] WITH CHECK ADD CONSTRAINT [FK_Tasks_04_PathItems]
    FOREIGN KEY ([GroupId], [LessonId]) REFERENCES [catalog].[PathItems] ([GroupId], [LessonId]);
ALTER TABLE [study].[Tasks] WITH CHECK ADD CONSTRAINT [FK_Tasks_05_Attempts]
    FOREIGN KEY ([CompletedAttemptId], [LearnerId], [LessonId]) REFERENCES [study].[Attempts] ([Id], [LearnerId], [LessonId]);
ALTER TABLE [study].[StudyDays] WITH CHECK ADD CONSTRAINT [FK_StudyDays_01_Learners]
    FOREIGN KEY ([LearnerId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [study].[XpEvents] WITH CHECK ADD CONSTRAINT [FK_XpEvents_01_StudyDays]
    FOREIGN KEY ([LearnerId], [StudyDate]) REFERENCES [study].[StudyDays] ([LearnerId], [StudyDate]);
ALTER TABLE [study].[XpEvents] WITH CHECK ADD CONSTRAINT [FK_XpEvents_02_Attempts]
    FOREIGN KEY ([AttemptId], [LearnerId], [LessonId]) REFERENCES [study].[Attempts] ([Id], [LearnerId], [LessonId]);
ALTER TABLE [study].[XpEvents] WITH CHECK ADD CONSTRAINT [FK_XpEvents_03_Reviews]
    FOREIGN KEY ([ReviewId]) REFERENCES [study].[Reviews] ([Id]);
ALTER TABLE [study].[XpEvents] WITH CHECK ADD CONSTRAINT [FK_XpEvents_04_XpEvents]
    FOREIGN KEY ([OriginalGrantId]) REFERENCES [study].[XpEvents] ([Id]);
ALTER TABLE [study].[XpEvents] WITH CHECK ADD CONSTRAINT [FK_XpEvents_05_Profiles]
    FOREIGN KEY ([ModeratedBy]) REFERENCES [app].[Profiles] ([UserId]);
ALTER TABLE [study].[Attempts] WITH CHECK ADD CONSTRAINT [FK_Attempts_Task]
    FOREIGN KEY ([StudyTaskId],[LearnerId],[LessonId]) REFERENCES [study].[Tasks] ([Id],[LearnerId],[LessonId]);
ALTER TABLE [social].[Friendships] WITH CHECK ADD CONSTRAINT [FK_Friendships_01_Learners]
    FOREIGN KEY ([LowId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [social].[Friendships] WITH CHECK ADD CONSTRAINT [FK_Friendships_02_Learners]
    FOREIGN KEY ([HighId]) REFERENCES [app].[Learners] ([UserId]);
ALTER TABLE [social].[Messages] WITH CHECK ADD CONSTRAINT [FK_Messages_01_Friendships]
    FOREIGN KEY ([LowId], [HighId]) REFERENCES [social].[Friendships] ([LowId], [HighId]);

-- Loại tài khoản là nguồn duy nhất cho vai trò Identity. Chỉ ba vai trò hệ thống.
-- Các lệnh quản trị cấp quyền theo vai trò, không gán thêm vai trò cho người dùng.
INSERT dbo.AspNetRoles (Id,Name,NormalizedName,ConcurrencyStamp)
SELECT NEWID(),k.Name,UPPER(k.Name),CONVERT(nvarchar(36),NEWID())
FROM (VALUES (N'Learner'),(N'Teacher'),(N'Admin')) AS k(Name);
INSERT dbo.AspNetRoleClaims (RoleId,ClaimType,ClaimValue)
SELECT r.Id,N'permission',p.Code
FROM (VALUES
    ('Learner','class.join'),('Learner','study.learn'),('Learner','teacher.apply'),
    ('Learner','comment.write'),('Learner','social.use'),
    ('Teacher','class.create'),('Teacher','class.submit.own'),('Teacher','class.manage.own'),
    ('Teacher','lesson.edit.own'),('Teacher','lesson.publish.own'),
    ('Teacher','comment.write'),('Teacher','comment.moderate.own'),
    ('Admin','admin.access'),('Admin','teacher.manage'),('Admin','class.approve'),
    ('Admin','class.hide'),('Admin','lesson.read.all'),('Admin','lesson.edit.all'),
    ('Admin','lesson.publish.all'),('Admin','lesson.hide'),('Admin','comment.moderate.all'),
    ('Admin','selfstudy.edit'),('Admin','selfstudy.publish'),('Admin','engagement.xp.reverse'),
    ('Admin','audit.read')
) AS p(Kind,Code) JOIN dbo.AspNetRoles AS r ON r.Name=p.Kind;
INSERT study.LevelThresholds (LevelNo,MinXp,Label) VALUES (1,0,N'Cấp 1');

EXEC(N'CREATE TRIGGER dbo.TR_AspNetRoles_KeepSystemRoles
ON dbo.AspNetRoles AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted AS d LEFT JOIN inserted AS i ON i.Id=d.Id
               WHERE i.Id IS NULL OR d.Name<>i.Name OR d.NormalizedName<>i.NormalizedName)
        THROW 51030, N''System roles cannot be removed or renamed.'', 1;
END;');

EXEC(N'CREATE TRIGGER dbo.TR_AspNetUserRoles_MatchProfile
ON dbo.AspNetUserRoles AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM (SELECT UserId FROM deleted UNION SELECT UserId FROM inserted) AS users
        LEFT JOIN app.Profiles AS p WITH (HOLDLOCK) ON p.UserId=users.UserId
        LEFT JOIN dbo.AspNetUserRoles AS ur ON ur.UserId=users.UserId
        LEFT JOIN dbo.AspNetRoles AS r ON r.Id=ur.RoleId
        WHERE p.UserId IS NULL OR r.Id IS NULL OR p.AccountKind<>r.Name
    )
        THROW 51031, N''Identity membership must match the single profile role.'', 1;
END;');

EXEC(N'CREATE TRIGGER app.TR_Profiles_OneRole
ON app.Profiles AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM deleted AS d LEFT JOIN inserted AS i ON i.UserId=d.UserId
        WHERE i.UserId IS NULL OR (i.AccountKind<>d.AccountKind AND
            (d.AccountKind<>''Learner'' OR i.AccountKind<>''Teacher''))
    ) OR EXISTS (
        SELECT 1 FROM inserted AS i WHERE i.AccountKind=''Teacher'' AND NOT EXISTS (
            SELECT 1 FROM app.Teachers AS t WITH (HOLDLOCK)
            WHERE t.UserId=i.UserId AND t.State IN (''Active'',''Suspended'')
        )
    )
        THROW 51032, N''Only an approved learner may transition to teacher. Close accounts instead of deleting them.'', 1;

    INSERT dbo.AspNetUserRoles (UserId,RoleId)
    SELECT i.UserId,r.Id FROM inserted AS i JOIN dbo.AspNetRoles AS r ON r.Name=i.AccountKind
    LEFT JOIN deleted AS d ON d.UserId=i.UserId WHERE d.UserId IS NULL;

    UPDATE ur SET RoleId=r.Id
    FROM dbo.AspNetUserRoles AS ur JOIN inserted AS i ON i.UserId=ur.UserId
    JOIN dbo.AspNetRoles AS r ON r.Name=i.AccountKind WHERE ur.RoleId<>r.Id;

    -- Vô hiệu hóa thông tin xác thực cũ khi chuyển vai trò hoặc khóa tài khoản.
    UPDATE u SET SecurityStamp=CONVERT(nvarchar(36),NEWID()),ConcurrencyStamp=CONVERT(nvarchar(36),NEWID())
    FROM dbo.AspNetUsers AS u JOIN inserted AS i ON i.UserId=u.Id
    JOIN deleted AS d ON d.UserId=i.UserId
    WHERE i.AccountKind<>d.AccountKind OR i.State<>d.State;
END;');

-- Hồ sơ Learner được giữ để đọc lịch sử. Chỉ AccountKind hiện tại cấp không gian làm việc.
EXEC(N'CREATE TRIGGER app.TR_Teachers_ProtectDecision
ON app.Teachers AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted AS d LEFT JOIN inserted AS i ON i.UserId=d.UserId WHERE i.UserId IS NULL)
       OR EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.UserId=i.UserId
        JOIN app.Profiles AS p WITH (UPDLOCK,HOLDLOCK) ON p.UserId=i.UserId
        LEFT JOIN app.Profiles AS a WITH (HOLDLOCK) ON a.UserId=i.DecidedBy
        WHERE (d.UserId IS NULL AND i.State<>''Pending'')
           OR (i.State=''Pending'' AND p.State<>''Active'')
           OR (d.State=i.State AND EXISTS (
               SELECT d.DecidedBy,d.DecidedAt,CONVERT(varbinary(1200),d.Reason)
               EXCEPT SELECT i.DecidedBy,i.DecidedAt,CONVERT(varbinary(1200),i.Reason)
           ))
           OR (d.State=''Rejected'' AND i.State NOT IN (''Rejected'',''Pending''))
           OR (d.State=''Pending'' AND i.State=''Suspended'')
           OR (d.State IN (''Active'',''Suspended'') AND i.State NOT IN (''Active'',''Suspended''))
           OR (i.State IN (''Pending'',''Rejected'') AND p.AccountKind<>''Learner'')
           OR (d.State=''Pending'' AND i.State=''Active'' AND (p.AccountKind<>''Learner'' OR p.State<>''Active''))
           OR (i.State<>''Pending'' AND (d.State<>i.State OR d.DecidedBy<>i.DecidedBy OR d.DecidedAt<>i.DecidedAt)
               AND (a.AccountKind<>''Admin'' OR a.State<>''Active''))
    )
        THROW 51033, N''Invalid teacher application or administrator decision.'', 1;

    UPDATE p SET AccountKind=''Teacher''
    FROM app.Profiles AS p JOIN inserted AS i ON i.UserId=p.UserId
    JOIN deleted AS d ON d.UserId=i.UserId
    WHERE d.State=''Pending'' AND i.State=''Active'';

    UPDATE u SET SecurityStamp=CONVERT(nvarchar(36),NEWID()),ConcurrencyStamp=CONVERT(nvarchar(36),NEWID())
    FROM dbo.AspNetUsers AS u JOIN inserted AS i ON i.UserId=u.Id
    JOIN deleted AS d ON d.UserId=i.UserId
    WHERE d.State<>i.State AND d.State IN (''Active'',''Suspended'');

    INSERT app.AuditEvents (ActorId,ActionCode,TargetType,TargetKey,OldState,NewState,Reason,OccurredAt)
    SELECT i.DecidedBy,''teacher.decision'',''Teacher'',CONVERT(nvarchar(36),i.UserId),d.State,i.State,i.Reason,i.DecidedAt
    FROM inserted AS i JOIN deleted AS d ON d.UserId=i.UserId
    WHERE d.State<>i.State AND i.State<>''Pending'';
END;');

EXEC(N'CREATE VIEW app.vActiveLearners AS
SELECT l.UserId FROM app.Learners AS l JOIN app.Profiles AS p ON l.UserId=p.UserId
WHERE p.State=''Active'' AND p.AccountKind=''Learner'';');

EXEC(N'CREATE TRIGGER app.TR_Learners_ProtectProfile
ON app.Learners AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted AS i JOIN app.Profiles AS p WITH (HOLDLOCK) ON p.UserId=i.UserId
               WHERE p.AccountKind<>''Learner'' OR p.State<>''Active'')
       OR EXISTS (SELECT 1 FROM deleted AS d LEFT JOIN inserted AS i ON i.UserId=d.UserId WHERE i.UserId IS NULL)
        THROW 51034, N''Only active learners can change their learning profile. Retain past records.'', 1;
END;');

EXEC(N'CREATE TRIGGER study.TR_Plans_PinLivePath
ON study.Plans AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id=i.Id
        LEFT JOIN app.vActiveLearners AS u WITH (HOLDLOCK) ON u.UserId=i.LearnerId
        JOIN catalog.Paths AS p WITH (HOLDLOCK) ON p.Id=i.PathId
        WHERE (d.Id IS NULL AND (i.State<>''Active'' OR p.State<>''Live'' OR u.UserId IS NULL))
           OR d.LearnerId<>i.LearnerId OR d.PathId<>i.PathId
           OR (d.State<>''Active'' AND i.State<>d.State)
           OR (i.State=''Finished'' AND EXISTS (
              SELECT 1 FROM study.Tasks t WITH (HOLDLOCK) WHERE t.PlanId=i.Id
                AND t.CancelledAt IS NULL AND t.CompletedAttemptId IS NULL
           ))
    )
        THROW 51035, N''Choose a live path for an active learner. Replace plans instead of repointing them.'', 1;
END;');

EXEC(N'CREATE TRIGGER study.TR_Reviews_KeepHistory
ON study.Reviews AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
       OR EXISTS (SELECT 1 FROM inserted AS i JOIN study.Cards AS c WITH (HOLDLOCK) ON c.Id=i.CardId
                  LEFT JOIN app.vActiveLearners AS u WITH (HOLDLOCK) ON u.UserId=c.LearnerId
                  WHERE u.UserId IS NULL OR c.IsPaused=1)
        THROW 51036, N''Append reviews only for active cards and learners.'', 1;
END;');

EXEC(N'CREATE TRIGGER study.TR_Cards_KeepOwner
ON study.Cards AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted AS i
               LEFT JOIN deleted AS d ON d.Id=i.Id
               LEFT JOIN app.vActiveLearners AS u WITH (HOLDLOCK) ON u.UserId=i.LearnerId
               WHERE u.UserId IS NULL OR d.LearnerId<>i.LearnerId)
        THROW 51037, N''Only active learners may maintain their own cards.'', 1;
END;');

-- Khi nộp lại, hạ IsCurrent của vòng Returned và thêm vòng Pending trong cùng giao dịch.
-- Application khóa lớp, xác thực người gửi hoặc người duyệt và kiểm tra Stamp.
EXEC(N'CREATE TRIGGER [classroom].[TR_ClassReviews_ProtectHistory]
ON [classroom].[ClassReviews]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Giữ nguyên lớp, giáo viên, vòng và thời điểm gửi. Không xóa hoặc kích hoạt lại lịch sử.
    IF EXISTS (
        SELECT 1 FROM deleted AS d
        LEFT JOIN inserted AS i ON i.Id=d.Id
        WHERE i.Id IS NULL OR i.ClassId<>d.ClassId OR i.TeacherId<>d.TeacherId
           OR i.RoundNo<>d.RoundNo OR i.SubmittedAt<>d.SubmittedAt
           OR (d.IsCurrent<>i.IsCurrent AND (d.IsCurrent=0 OR d.Outcome<>''Returned''))
           OR (d.Outcome<>''Pending'' AND EXISTS (
                SELECT CONVERT(varbinary(12),d.Outcome),d.DecidedBy,d.DecidedAt,CONVERT(varbinary(1600),d.Reason)
                EXCEPT
                SELECT CONVERT(varbinary(12),i.Outcome),i.DecidedBy,i.DecidedAt,CONVERT(varbinary(1600),i.Reason)
           ))
    )
        THROW 51020, N''Keep review history. Only a returned round can be superseded.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id=i.Id
        WHERE d.Id IS NULL AND (
            i.Outcome<>''Pending'' OR i.RoundNo-1<>COALESCE((
                SELECT MAX(r.RoundNo) FROM classroom.ClassReviews AS r WITH (HOLDLOCK)
                WHERE r.ClassId=i.ClassId AND r.Id<>i.Id
            ),0)
        )
    )
        THROW 51040, N''Submit a pending round with the next round number.'', 1;

    -- Chỉ kiểm tra tại thời điểm nộp và ra quyết định, không xét lại người duyệt vòng cũ.
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id=i.Id
        JOIN app.Teachers AS t WITH (HOLDLOCK) ON t.UserId=i.TeacherId
        JOIN app.Profiles AS p WITH (HOLDLOCK) ON p.UserId=t.UserId
        LEFT JOIN app.Profiles AS a WITH (HOLDLOCK) ON a.UserId=i.DecidedBy
        WHERE (d.Id IS NULL OR d.Outcome=''Pending'') AND (
            p.AccountKind<>''Teacher'' OR p.State<>''Active'' OR t.State<>''Active''
            OR (i.DecidedBy IS NOT NULL AND (a.AccountKind<>''Admin'' OR a.State<>''Active''))
        )
    )
        THROW 51041, N''Class review requires an active teacher and decisions require an active admin.'', 1;
END;');

-- Phạm vi của bài là cố định, kể cả khi bài hoặc lớp đang ẩn.
EXEC(N'CREATE TRIGGER [catalog].[TR_Lessons_ProtectScope]
ON [catalog].[Lessons]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted AS i JOIN deleted AS d ON d.Id=i.Id
        WHERE EXISTS (
            SELECT CONVERT(varbinary(12),d.Module),d.ClassId,d.CreatedBy,d.CreatedAt
            EXCEPT
            SELECT CONVERT(varbinary(12),i.Module),i.ClassId,i.CreatedBy,i.CreatedAt
        )
    )
        THROW 51042, N''A lesson must keep its original scope and creator.'', 1;
END;');

-- Kiểm tra cả nguồn lẫn đích khi chuyển dữ liệu giữa hai bản.
EXEC(N'CREATE TRIGGER [catalog].[TR_Blocks_RequireDraft]
ON [catalog].[Blocks]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM (SELECT VersionId FROM inserted UNION SELECT VersionId FROM deleted) AS x
        JOIN catalog.LessonVersions AS v WITH (HOLDLOCK) ON v.Id=x.VersionId
        WHERE v.State<>''Draft''
    )
        THROW 51043, N''Only draft lesson blocks can change.'', 1;
END;');

EXEC(N'CREATE TRIGGER [catalog].[TR_Choices_RequireDraft]
ON [catalog].[Choices]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM (SELECT BlockId FROM inserted UNION SELECT BlockId FROM deleted) AS x
        JOIN catalog.Blocks AS b WITH (HOLDLOCK) ON b.Id=x.BlockId
        JOIN catalog.LessonVersions AS v WITH (HOLDLOCK) ON v.Id=b.VersionId
        WHERE v.State<>''Draft''
    )
        THROW 51044, N''Only draft lesson choices can change.'', 1;
END;');

EXEC(N'CREATE TRIGGER [catalog].[TR_VersionTopics_RequireDraft]
ON [catalog].[VersionTopics]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM (SELECT VersionId FROM inserted UNION SELECT VersionId FROM deleted) AS x
        JOIN catalog.LessonVersions AS v WITH (HOLDLOCK) ON v.Id=x.VersionId
        WHERE v.State<>''Draft''
    )
        THROW 51045, N''Only draft lesson topics can change.'', 1;
END;');

-- Bảo vệ cấu trúc lộ trình từ lần công bố đầu tiên.
EXEC(N'CREATE TRIGGER [catalog].[TR_Paths_KeepLiveVersionImmutable]
ON [catalog].[Paths]
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    -- Kể cả sau khi ẩn hoặc lưu trữ, chỉ được thay đổi trạng thái hiển thị.
    -- Loại Stamp và State khỏi phép so sánh. So sánh nhị phân để giữ chính xác chuỗi.
    IF EXISTS (
        SELECT 1 FROM deleted AS d
        LEFT JOIN inserted AS i ON i.Id=d.Id
        WHERE d.PublishedAt IS NOT NULL AND (
            i.Id IS NULL OR i.PublishedAt IS NULL OR i.PublishedAt<>d.PublishedAt
            OR EXISTS (
                SELECT d.PathKey,d.VersionNo,CONVERT(varbinary(60),d.Code),CONVERT(varbinary(400),d.Title),
                       CONVERT(varbinary(16),d.Kind),d.MinLevel,d.MaxLevel,d.TopicId,d.ExtendsPathId,
                       CONVERT(varbinary(2),d.Accent),d.EditorId
                EXCEPT
                SELECT i.PathKey,i.VersionNo,CONVERT(varbinary(60),i.Code),CONVERT(varbinary(400),i.Title),
                       CONVERT(varbinary(16),i.Kind),i.MinLevel,i.MaxLevel,i.TopicId,i.ExtendsPathId,
                       CONVERT(varbinary(2),i.Accent),i.EditorId
            )
        )
    )
        THROW 51017, N''A published path version is immutable. Create a new version.'', 1;
END;');

EXEC(N'CREATE TRIGGER [catalog].[TR_PathGroups_KeepLiveVersionImmutable]
ON [catalog].[PathGroups]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        JOIN catalog.Paths AS p WITH (HOLDLOCK) ON p.Id=i.PathId
        WHERE p.PublishedAt IS NOT NULL
    ) OR EXISTS (
        SELECT 1
        FROM deleted AS d
        JOIN catalog.Paths AS p WITH (HOLDLOCK) ON p.Id=d.PathId
        WHERE p.PublishedAt IS NOT NULL
    )
        THROW 51018, N''Groups of a published path version are immutable.'', 1;
END;');

EXEC(N'CREATE TRIGGER [catalog].[TR_PathItems_KeepLiveVersionImmutable]
ON [catalog].[PathItems]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        JOIN catalog.PathGroups AS g WITH (HOLDLOCK) ON g.Id=i.GroupId
        JOIN catalog.Paths AS p WITH (HOLDLOCK) ON p.Id=g.PathId
        WHERE p.PublishedAt IS NOT NULL
    ) OR EXISTS (
        SELECT 1
        FROM deleted AS d
        JOIN catalog.PathGroups AS g WITH (HOLDLOCK) ON g.Id=d.GroupId
        JOIN catalog.Paths AS p WITH (HOLDLOCK) ON p.Id=g.PathId
        WHERE p.PublishedAt IS NOT NULL
    )
        THROW 51019, N''Items of a published path version are immutable.'', 1;
END;');

EXEC(N'CREATE TRIGGER [catalog].[TR_Topics_PreventCycles]
ON [catalog].[Topics]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT UPDATE(ParentId) RETURN;
    DECLARE @HasCycle bit=0;
    -- Chỉ lần ngược từ những nhánh vừa đổi. Cây cũ hợp lệ nên mọi vòng mới đi qua dòng vừa đổi.
    ;WITH TopicWalk AS (
        SELECT i.ParentId AS CurrentId,
               CONVERT(varchar(max), ''/'' + CONVERT(varchar(20),i.Id) + ''/'') AS Seen,
               CONVERT(bit,0) AS CycleFound
        FROM inserted AS i
        WHERE i.ParentId IS NOT NULL
        UNION ALL
        SELECT t.ParentId,
               CONVERT(varchar(max), w.Seen + CONVERT(varchar(20),t.Id) + ''/''),
               CONVERT(bit,CASE WHEN CHARINDEX(''/'' + CONVERT(varchar(20),t.Id) + ''/'',w.Seen)>0 THEN 1 ELSE 0 END)
        FROM TopicWalk AS w
        JOIN catalog.Topics AS t WITH (HOLDLOCK) ON t.Id=w.CurrentId
        WHERE w.CycleFound=0
    )
    SELECT TOP (1) @HasCycle=1 FROM TopicWalk WHERE CycleFound=1
    OPTION (MAXRECURSION 0);
    IF @HasCycle=1
        THROW 51010, N''Topic parent cycle is not allowed.'', 1;
END;');

EXEC(N'CREATE TRIGGER [social].[TR_Messages_RequireAcceptedFriendship]
ON [social].[Messages]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        JOIN social.Friendships AS f WITH (HOLDLOCK) ON f.LowId=i.LowId AND f.HighId=i.HighId
        WHERE f.State<>''Accepted''
           OR NOT EXISTS (SELECT 1 FROM app.vActiveLearners AS u WITH (HOLDLOCK) WHERE u.UserId=i.LowId)
           OR NOT EXISTS (SELECT 1 FROM app.vActiveLearners AS u WITH (HOLDLOCK) WHERE u.UserId=i.HighId)
    )
        THROW 51011, N''Messages require an accepted friendship.'', 1;
END;');

-- Cùng một tập lượt tự học hợp lệ cho nhiệm vụ, XP và tiến độ bài.
EXEC(N'CREATE VIEW study.vStudyCompletions AS
SELECT a.Id,a.LearnerId,a.LessonId,a.StudyTaskId,a.EndedAt,a.ScorePct
FROM study.Attempts a
WHERE a.State=''Completed'' AND a.Intent<>''Practice'' AND a.RetryOfId IS NULL AND a.Module<>''Class'' AND a.ClassId IS NULL
  AND (a.Mode<>''Read'' OR NOT EXISTS (
      SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=a.VersionId AND b.Required=1
        AND b.Kind IN (''Translation'',''Typing'',''Quiz'')
  ));');

EXEC(N'CREATE TRIGGER [study].[TR_Tasks_RequireCompletedAttempt]
ON [study].[Tasks]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        LEFT JOIN study.vStudyCompletions AS a WITH (HOLDLOCK) ON a.Id=i.CompletedAttemptId
        LEFT JOIN study.StudyDays AS d WITH (HOLDLOCK) ON d.LearnerId=i.LearnerId
             AND a.EndedAt>=d.StartUtc AND a.EndedAt<d.EndUtc
        WHERE i.CompletedAttemptId IS NOT NULL AND (a.Id IS NULL OR d.LearnerId IS NULL
           OR a.StudyTaskId<>i.Id OR (a.StudyTaskId IS NULL AND d.StudyDate<>i.StudyDate))
    ) OR EXISTS (
        SELECT 1 FROM deleted d JOIN inserted i ON i.Id=d.Id
        WHERE d.StudyDate<>i.StudyDate OR d.PlanId<>i.PlanId OR d.LessonId<>i.LessonId
           OR (d.CompletedAttemptId IS NOT NULL AND (i.CompletedAttemptId IS NULL OR d.CompletedAttemptId<>i.CompletedAttemptId))
           OR (d.CancelledAt IS NOT NULL AND i.CancelledAt IS NULL)
    )
        THROW 51012, N''Keep the schedule and link the selected task to its original self-study attempt.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted i JOIN study.Plans p WITH (HOLDLOCK) ON p.Id=i.PlanId
        WHERE p.State=''Finished'' AND i.CancelledAt IS NULL AND i.CompletedAttemptId IS NULL
    )
        THROW 51012, N''Finished plans cannot acquire outstanding tasks.'', 1;

    -- Giữ tập việc đã dùng để xét thưởng, kể cả khi đã hoàn điểm.
    IF EXISTS (
        SELECT 1
        FROM (
            SELECT LearnerId,StudyDate FROM inserted WHERE CancelledAt IS NULL
            UNION ALL
            SELECT LearnerId,StudyDate FROM deleted WHERE CancelledAt IS NULL
        ) AS t
        JOIN study.XpEvents AS x WITH (HOLDLOCK) ON x.LearnerId=t.LearnerId AND x.StudyDate=t.StudyDate
        WHERE x.Kind IN (''Daily'',''DailyPlan'')
    )
        THROW 51024, N''Tasks used for a daily XP award must be preserved.'', 1;
    IF EXISTS (
        SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id=d.Id WHERE i.Id IS NULL
    )
        THROW 51012, N''Cancel pending tasks instead of deleting their history.'', 1;
END;');

-- Đếm theo lịch kể cả khi học trước hoặc học bù. Không tạo ngày điểm danh cho việc tương lai.
EXEC(N'CREATE VIEW [study].[vDailyProgress] AS
SELECT t.LearnerId,t.StudyDate,COUNT(*) AS TaskCount,SUM(CONVERT(int,t.BudgetMinutes)) AS MinutesPlanned,
       SUM(IIF(a.Id IS NULL,0,1)) AS CompletedCount,MIN(IIF(a.Id IS NULL,0,1)) AS AllDone,
       MAX(a.EndedAt) AS LastCompletedAt
FROM study.Tasks AS t
LEFT JOIN study.vStudyCompletions AS a ON a.Id=t.CompletedAttemptId
WHERE t.CancelledAt IS NULL GROUP BY t.LearnerId,t.StudyDate;');

-- Trigger chỉ đối chiếu dữ kiện đã lưu. Ứng dụng khóa cùng ngày trước khi đổi việc hoặc cấp XP.
EXEC(N'CREATE TRIGGER [study].[TR_XpEvents_RequireQualification]
ON [study].[XpEvents]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted i JOIN study.StudyDays d WITH (HOLDLOCK)
          ON d.LearnerId=i.LearnerId AND d.StudyDate=i.StudyDate
        WHERE i.Kind=''CheckIn'' AND (d.CheckedInAt IS NULL OR i.AwardedAt<d.CheckedInAt OR i.AwardedAt>=d.EndUtc)
    ) THROW 51015, N''Check-in required.'', 1;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 51025, N''XP events are append-only. Insert a reversal to correct an award.'', 1;
    IF EXISTS (
        SELECT 1 FROM inserted AS i LEFT JOIN app.vActiveLearners AS u WITH (HOLDLOCK) ON u.UserId=i.LearnerId
        WHERE i.Kind<>''Reversal'' AND u.UserId IS NULL
    )
        THROW 51028, N''Only active learners can receive XP.'', 1;

    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        JOIN study.StudyDays AS d WITH (HOLDLOCK) ON d.LearnerId=i.LearnerId AND d.StudyDate=i.StudyDate
        WHERE i.Kind IN (''Daily'',''DailyPlan'') AND (d.CheckedInAt IS NULL OR i.AwardedAt<d.CheckedInAt OR i.AwardedAt>=d.EndUtc OR NOT EXISTS (
            SELECT 1 FROM study.vDailyProgress AS p WITH (HOLDLOCK)
            WHERE p.LearnerId=i.LearnerId AND p.StudyDate=i.StudyDate AND p.TaskCount>0 AND p.AllDone=1 AND p.LastCompletedAt<=i.AwardedAt
        ))
    )
        THROW 51015, N''Daily XP requires check-in and completion of all non-cancelled tasks (at least one).'', 1;

    IF EXISTS (
        SELECT 1
        FROM inserted AS i
        LEFT JOIN study.vStudyCompletions AS a WITH (HOLDLOCK) ON a.Id=i.AttemptId
        JOIN study.StudyDays AS d WITH (HOLDLOCK) ON d.LearnerId=i.LearnerId AND d.StudyDate=i.StudyDate
        WHERE i.AttemptId IS NOT NULL AND (a.Id IS NULL OR a.EndedAt<d.StartUtc OR a.EndedAt>=d.EndUtc
           OR (i.Kind=''Perfect'' AND (a.ScorePct IS NULL OR a.ScorePct<>100 OR EXISTS (
               SELECT 1 FROM study.BlockResults AS r WHERE r.AttemptId=a.Id AND r.Revealed=1
           ) OR EXISTS (
               SELECT 1 FROM study.AttemptActions AS h WHERE h.AttemptId=a.Id AND h.Kind=''Reveal''
           )))
        )
    )
        THROW 51016, N''XP requires a qualifying completed attempt for that study day.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        JOIN study.Reviews AS r WITH (HOLDLOCK) ON r.Id=i.ReviewId
        JOIN study.Cards AS c WITH (HOLDLOCK) ON c.Id=r.CardId
        JOIN study.StudyDays AS d WITH (HOLDLOCK) ON d.LearnerId=i.LearnerId AND d.StudyDate=i.StudyDate
        WHERE c.LearnerId<>i.LearnerId OR (r.Rating=''Again'' AND r.Algorithm NOT LIKE ''v2:%'') OR r.ReviewedAt<r.OldDueAt
           OR r.ReviewedAt<d.StartUtc OR r.ReviewedAt>=d.EndUtc
    )
        THROW 51026, N''DueReview XP requires a successful due review by this learner on that day.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        JOIN study.XpEvents AS g ON g.Id=i.OriginalGrantId
        JOIN app.Profiles AS p WITH (HOLDLOCK) ON p.UserId=i.ModeratedBy
        WHERE g.LearnerId<>i.LearnerId OR g.StudyDate<>i.StudyDate OR g.Points<=0
           OR i.Points<>-CONVERT(bigint,g.Points) OR i.AwardedAt<g.AwardedAt
           OR p.AccountKind<>''Admin'' OR p.State<>''Active''
    )
        THROW 51027, N''An active administrator must reverse the full original grant for its learner and day.'', 1;
END;');

EXEC(N'CREATE TRIGGER [study].[TR_StudyDays_ProtectDailyXp]
ON [study].[StudyDays]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1 FROM deleted AS d
        LEFT JOIN inserted AS i ON i.LearnerId=d.LearnerId AND i.StudyDate=d.StudyDate
        WHERE i.LearnerId IS NULL OR i.StartUtc<>d.StartUtc OR i.EndUtc<>d.EndUtc OR i.TimeZoneId<>d.TimeZoneId
           OR (d.CheckedInAt IS NOT NULL AND (i.CheckedInAt IS NULL OR i.CheckedInAt<>d.CheckedInAt))
    )
        THROW 51021, N''Keep the study day window and first check-in.'', 1;
    IF EXISTS (
        SELECT 1 FROM inserted AS i LEFT JOIN app.vActiveLearners AS u WITH (HOLDLOCK) ON u.UserId=i.LearnerId
        WHERE u.UserId IS NULL
    )
        THROW 51029, N''Study days are only available to active learners.'', 1;
    IF EXISTS (
        SELECT 1 FROM inserted AS i JOIN study.StudyDays AS d WITH (HOLDLOCK)
        ON d.LearnerId=i.LearnerId AND d.StudyDate<>i.StudyDate
        WHERE d.StartUtc<i.EndUtc AND d.EndUtc>i.StartUtc
    )
        THROW 51038, N''Study days of a learner cannot overlap.'', 1;
END;');

-- Không ngăn chặn việc thu hồi tệp sau này. Khi đọc vẫn phải lọc trạng thái hiện tại.
EXEC(N'CREATE TRIGGER [lex].[TR_Entries_RequireReadyAudio]
ON [lex].[Entries]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Âm mẫu là tùy chọn. Kiểm tra khi gắn mới, đổi tệp hoặc công bố mục từ.
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id=i.Id
        CROSS APPLY (VALUES (i.AudioUkId,d.AudioUkId),(i.AudioUsId,d.AudioUsId)) AS f(NewId,OldId)
        JOIN catalog.Assets AS a WITH (HOLDLOCK) ON a.Id=f.NewId
        WHERE (f.OldId IS NULL OR f.OldId<>f.NewId OR (i.State=''Live'' AND d.State<>''Live''))
          AND (a.State<>''Ready'' OR a.Kind<>''Audio'')
    )
        THROW 51022, N''Dictionary audio must reference a ready audio asset.'', 1;
END;');

EXEC(N'CREATE TRIGGER [lex].[TR_Sounds_RequireReadyAudio]
ON [lex].[Sounds]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id=i.Id
        JOIN catalog.Assets AS a WITH (HOLDLOCK) ON a.Id=i.AudioId
        WHERE (d.AudioId IS NULL OR d.AudioId<>i.AudioId)
          AND (a.State<>''Ready'' OR a.Kind<>''Audio'')
    )
        THROW 51023, N''IPA audio must reference a ready audio asset.'', 1;
END;');

-- Tìm tin nhắn theo phía HighId khi dựng inbox cho một learner.
CREATE INDEX [IX_Messages_02_HighId] ON [social].[Messages] ([HighId], [LowId], [Id]);

-- Nguồn nghe trực tiếp cho từ điển và IPA. Dùng LEFT JOIN khi âm mẫu là tùy chọn.
EXEC(N'CREATE VIEW [catalog].[vReadyAudio] AS
SELECT a.Id,a.Location,a.DurationMs
FROM catalog.Assets AS a
WHERE a.Kind=''Audio'' AND a.State=''Ready'';');

-- Tạo view trong từng batch động để toàn bộ lược đồ có thể rollback cùng nhau.

-- Quyền từ các vai trò. Khi xử lý yêu cầu, kiểm tra thêm trạng thái và phạm vi tài nguyên.
EXEC(N'CREATE VIEW [app].[vRolePermissions] AS
SELECT DISTINCT ur.UserId, rc.ClaimValue AS PermissionCode
FROM dbo.AspNetUserRoles AS ur
JOIN dbo.AspNetRoleClaims AS rc ON rc.RoleId=ur.RoleId
JOIN app.Profiles AS p ON p.UserId=ur.UserId
JOIN dbo.AspNetRoles AS r ON r.Id=ur.RoleId AND r.Name=p.AccountKind
LEFT JOIN app.Teachers AS t ON t.UserId=p.UserId
WHERE rc.ClaimType=N''permission'' AND rc.ClaimValue IS NOT NULL AND p.State=''Active''
  AND (p.AccountKind<>''Teacher'' OR t.State=''Active'');');

-- Chỉ review hiện tại quyết định trạng thái; các round cũ giữ nguyên để audit.
EXEC(N'CREATE VIEW [classroom].[vClassState] AS
SELECT c.Id AS ClassId,c.TeacherId,c.Gate,
       CASE WHEN c.Gate=''Archived'' THEN ''Archived''
            WHEN c.Gate=''Hidden'' OR t.State<>''Active'' OR p.State<>''Active'' OR p.AccountKind<>''Teacher'' THEN ''Hidden''
            WHEN f.Outcome=''Approved'' THEN c.Gate
            WHEN f.Outcome=''Pending'' THEN ''Pending''
            WHEN f.Outcome=''Returned'' THEN ''Returned''
            ELSE ''Draft'' END AS EffectiveState
FROM classroom.Classes AS c
JOIN app.Teachers AS t ON t.UserId=c.TeacherId
JOIN app.Profiles AS p ON p.UserId=c.TeacherId
LEFT JOIN classroom.ClassReviews AS f ON f.ClassId=c.Id AND f.IsCurrent=1;');

-- Duyệt không tự mở đăng ký. Khi đã duyệt, đổi Gate không làm mất quyết định.
EXEC(N'CREATE TRIGGER [classroom].[TR_Classes_RequireApprovalToOpen]
ON [classroom].[Classes]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id=i.Id
        JOIN classroom.vClassState AS c WITH (HOLDLOCK) ON c.ClassId=i.Id
        WHERE (i.Gate=''Open'' AND (d.Id IS NULL OR d.Gate<>''Open'') AND c.EffectiveState<>''Open'')
           OR (d.Id IS NULL AND (i.Gate<>''Closed'' OR c.EffectiveState<>''Draft''))
           OR d.TeacherId<>i.TeacherId
    )
        THROW 51046, N''Create a closed class with an active teacher. Keep its owner and open only after approval.'', 1;
END;');

-- Một dòng mỗi lỗi cấu trúc cần xử lý trước khi công bố. API còn kiểm tra nội dung, quyền và nguồn.
EXEC(N'CREATE VIEW [catalog].[vPublishIssues] AS
SELECT v.Id AS VersionId, CAST(''NoRequiredBlock'' AS varchar(32)) AS Issue
FROM catalog.LessonVersions AS v
WHERE NOT EXISTS (SELECT 1 FROM catalog.Blocks AS b WHERE b.VersionId=v.Id AND (b.Required=1 OR v.CompletionRule IN (''Manual'',''SelfPaced'') OR (v.CompletionRule=''CardsOrQuiz'' AND b.Kind IN (''Card'',''Quiz''))))
UNION ALL
SELECT b.VersionId,''QuizOptions''
FROM catalog.Blocks AS b LEFT JOIN catalog.Choices AS o ON o.BlockId=b.Id
GROUP BY b.Id,b.VersionId,b.Kind
HAVING (b.Kind=''Quiz'' AND (SUM(CASE WHEN o.ChoiceNo IS NOT NULL THEN 1 ELSE 0 END)<2 OR SUM(CASE WHEN o.IsCorrect=1 THEN 1 ELSE 0 END)<>1))
    OR (b.Kind<>''Quiz'' AND SUM(CASE WHEN o.ChoiceNo IS NOT NULL THEN 1 ELSE 0 END)>0)
UNION ALL
SELECT b.VersionId,''AssetUnavailable''
FROM catalog.Blocks AS b JOIN catalog.Assets AS a ON b.AssetId=a.Id
WHERE a.State<>''Ready'' OR (b.Kind=''Video'' AND a.Kind<>''Video'') OR (b.Kind=''Audio'' AND a.Kind<>''Audio'')
UNION ALL
SELECT b.VersionId,''EntryUnavailable''
FROM catalog.Blocks AS b JOIN lex.Senses AS s ON s.Id=b.SenseId JOIN lex.Entries AS e ON e.Id=s.EntryId
WHERE e.State<>''Live''
UNION ALL
SELECT b.VersionId,''EntryAudioUnavailable''
FROM catalog.Blocks AS b
JOIN lex.Senses AS s ON s.Id=b.SenseId
JOIN lex.Entries AS e ON e.Id=s.EntryId
JOIN catalog.Assets AS a ON a.Id=e.AudioUkId OR a.Id=e.AudioUsId
WHERE a.State<>''Ready'' OR a.Kind<>''Audio''
UNION ALL
SELECT b.VersionId,''SoundAudioUnavailable''
FROM catalog.Blocks AS b
JOIN lex.Sounds AS s ON s.Id=b.SoundId
JOIN catalog.Assets AS a ON a.Id=s.AudioId
WHERE a.State<>''Ready'' OR a.Kind<>''Audio''
UNION ALL
SELECT v.Id,''InvalidCompletionRule''
FROM catalog.LessonVersions AS v JOIN catalog.Lessons AS l ON l.Id=v.LessonId
WHERE (l.Module=''Class'' AND v.CompletionRule<>''Manual'')
   OR (l.Module<>''Class'' AND v.CompletionRule=''Manual'')
   OR (v.CompletionRule=''CardsOrQuiz'' AND (l.Module<>''Vocab'' OR NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=v.Id AND b.Kind IN (''Card'',''Quiz''))))
   OR (v.CompletionRule=''SelfPaced'' AND (l.Module NOT IN (''Video'',''Grammar'',''Passage'',''News'',''Pronounce'')
        OR EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=v.Id AND b.Required=1 AND b.Kind IN (''Quiz'',''Typing'',''Translation''))))
   OR (l.Module=''Class'' AND EXISTS (
    SELECT 1 FROM catalog.Blocks AS b WHERE b.VersionId=v.Id
    AND b.Kind NOT IN (''Text'',''Document'',''Audio'',''Video'',''Quiz'')
));');

-- Chỉ phát hành từ Draft. Sau khi phát hành, sửa nội dung bằng một phiên bản mới.
-- PublishedBy lưu người phát hành. Application xác minh danh tính, quyền và ghi nhật ký.
EXEC(N'CREATE TRIGGER [catalog].[TR_LessonVersions_ProtectPublication]
ON [catalog].[LessonVersions]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted AS i LEFT JOIN deleted AS d ON d.Id=i.Id
        WHERE (d.Id IS NULL AND i.State<>''Draft'')
           OR (d.State=''Draft'' AND i.State NOT IN (''Draft'',''Live''))
           OR (d.State=''Retired'' AND i.State=''Live'')
           OR (d.State=''Blocked'' AND i.State<>''Blocked'')
    ) OR EXISTS (
        SELECT 1 FROM deleted AS d LEFT JOIN inserted AS i ON i.Id=d.Id
        WHERE d.LessonId<>i.LessonId OR d.VersionNo<>i.VersionNo
           OR d.CreatedBy<>i.CreatedBy OR d.CreatedAt<>i.CreatedAt
           OR (d.PublishedAt IS NOT NULL AND (i.Id IS NULL OR EXISTS (
                SELECT d.PublishedBy,d.PublishedAt,CONVERT(varbinary(480),d.Title),d.Cefr,d.Minutes,
                       CONVERT(varbinary(18),d.CompletionRule),CONVERT(varbinary(360),d.SourceName),
                       CONVERT(varbinary(1800),d.SourceUrl),d.SourcePublishedAt
                EXCEPT
                SELECT i.PublishedBy,i.PublishedAt,CONVERT(varbinary(480),i.Title),i.Cefr,i.Minutes,
                       CONVERT(varbinary(18),i.CompletionRule),CONVERT(varbinary(360),i.SourceName),
                       CONVERT(varbinary(1800),i.SourceUrl),i.SourcePublishedAt
           )))
    )
        THROW 51047, N''Keep the lesson version identity and published content. Publish a new draft.'', 1;

    IF NOT EXISTS (SELECT 1 FROM inserted WHERE State=''Live'') RETURN;

    IF EXISTS (
        SELECT 1 FROM inserted AS i JOIN deleted AS d ON d.Id=i.Id
        JOIN catalog.Lessons AS l WITH (HOLDLOCK) ON l.Id=i.LessonId
        LEFT JOIN classroom.vClassState AS c WITH (HOLDLOCK) ON c.ClassId=l.ClassId
        JOIN app.Profiles AS p WITH (HOLDLOCK) ON p.UserId=i.PublishedBy
        WHERE d.State=''Draft'' AND i.State=''Live'' AND (
            p.State<>''Active''
            OR (l.ClassId IS NOT NULL AND (c.ClassId IS NULL OR c.EffectiveState NOT IN (''Open'',''Closed'')))
            OR (p.AccountKind<>''Admin'' AND (
                l.ClassId IS NULL OR p.AccountKind<>''Teacher'' OR p.UserId<>c.TeacherId
            ))
        )
    )
        THROW 51048, N''Publish as an active admin or the active teacher of an approved class.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i JOIN deleted AS d ON d.Id=i.Id
        JOIN catalog.vPublishIssues AS x WITH (HOLDLOCK) ON x.VersionId=i.Id
        WHERE d.State=''Draft'' AND i.State=''Live''
    )
        THROW 51049, N''Resolve all lesson publication issues before going live.'', 1;
END;');

-- Bản được phép bắt đầu về phía nội dung. Bài lớp vẫn phải kiểm tra ghi danh của người gọi.
EXEC(N'CREATE VIEW [catalog].[vAvailableLessons] AS
SELECT l.Id AS LessonId,l.Module,l.ClassId,l.SortNo,v.Id AS VersionId,v.Title,v.Cefr,v.Minutes,v.CompletionRule
FROM catalog.Lessons AS l JOIN catalog.LessonVersions AS v ON v.LessonId=l.Id
LEFT JOIN classroom.vClassState AS c ON c.ClassId=l.ClassId
WHERE l.Visibility=''Active'' AND v.State=''Live''
  AND (l.ClassId IS NULL OR c.EffectiveState IN (''Open'',''Closed''))
  AND NOT EXISTS (SELECT 1 FROM catalog.vPublishIssues AS x WHERE x.VersionId=v.Id);');

-- Danh sách lớp công khai. Đếm riêng ghi danh và từng loại nội dung để tránh nhân bản khi JOIN.
EXEC(N'CREATE VIEW [classroom].[vClassCards] AS
SELECT c.Id AS ClassId,c.Title,c.Description,c.MinLevel,c.MaxLevel,c.TeacherId,
       p.DisplayName,p.AvatarUrl,t.Name AS TopicName,
       COALESCE(e.Learners,0) AS Learners,COALESCE(b.Lessons,0) AS Lessons,
       COALESCE(b.Lectures,0) AS Lectures,COALESCE(b.Videos,0) AS Videos,COALESCE(b.Questions,0) AS Questions
FROM classroom.Classes AS c JOIN classroom.vClassState AS cs ON cs.ClassId=c.Id
JOIN app.Profiles AS p ON p.UserId=c.TeacherId JOIN catalog.Topics AS t ON t.Id=c.TopicId
LEFT JOIN (
    SELECT e.ClassId,COUNT(*) AS Learners FROM classroom.Enrollments AS e
    JOIN app.vActiveLearners AS u ON u.UserId=e.LearnerId WHERE e.State=''Active'' GROUP BY e.ClassId
) AS e ON e.ClassId=c.Id
LEFT JOIN (
    SELECT l.ClassId, COUNT(DISTINCT l.LessonId) AS Lessons,
           SUM(CASE WHEN a.Kind IN (''Text'',''Document'') THEN 1 ELSE 0 END) AS Lectures,
           SUM(CASE WHEN a.Kind=''Video'' THEN 1 ELSE 0 END) AS Videos,
           SUM(CASE WHEN a.Kind=''Quiz'' THEN 1 ELSE 0 END) AS Questions
    FROM catalog.vAvailableLessons AS l JOIN catalog.Blocks AS a ON a.VersionId=l.VersionId
    WHERE l.ClassId IS NOT NULL GROUP BY l.ClassId
) AS b ON b.ClassId=c.Id
WHERE cs.EffectiveState=''Open'';');

-- Thẻ giảng viên và số lớp công khai có thể xem.
EXEC(N'CREATE VIEW [classroom].[vTeacherCards] AS
SELECT t.UserId AS TeacherId,p.DisplayName,p.AvatarUrl,t.Education,t.Bio,COALESCE(c.OpenClasses,0) AS OpenClasses
FROM app.Teachers AS t JOIN app.Profiles AS p ON p.UserId=t.UserId
LEFT JOIN (
    SELECT TeacherId,COUNT(*) AS OpenClasses FROM classroom.vClassState
    WHERE EffectiveState=''Open'' GROUP BY TeacherId
) AS c ON c.TeacherId=t.UserId
WHERE p.State=''Active'' AND p.AccountKind=''Teacher'' AND t.State=''Active'';');

-- Manual cho phép xác nhận ngay. Các bộ đếm nội dung chỉ ghi nhận hoạt động thật.
EXEC(N'CREATE VIEW [study].[vAttemptReadiness] AS
SELECT x.AttemptId,x.RequiredCount,x.DoneCount,x.ContentCount,x.ContentDone,x.QuizCount,x.QuizDone,
       CASE WHEN x.CompletionRule=''AllRequired'' AND x.RequiredCount>0 AND x.DoneCount=x.RequiredCount THEN 1
            WHEN x.CompletionRule=''Manual'' AND x.Module=''Class'' THEN 1
            WHEN x.CompletionRule=''SelfPaced'' AND x.RetryOfId IS NULL THEN 1
            WHEN (x.CompletionRule=''CardsOrQuiz'' OR x.RetryOfId IS NOT NULL) AND x.RequiredCount>0 AND x.DoneCount=x.RequiredCount THEN 1
            ELSE 0 END AS CanComplete
FROM (
    SELECT a.Id AS AttemptId,a.Module,v.CompletionRule,a.RetryOfId,
           SUM(CASE WHEN a.ClassId IS NULL AND b.Id IS NOT NULL THEN 1 ELSE 0 END) AS RequiredCount,
           SUM(CASE WHEN a.ClassId IS NULL AND r.DoneAt IS NOT NULL
                AND (b.Kind<>''Quiz'' OR r.ChoiceNo IS NOT NULL)
                AND (b.Kind NOT IN (''Typing'',''Translation'') OR a.Mode=''Read'' OR r.AnswerText IS NOT NULL)
                THEN 1 ELSE 0 END) AS DoneCount,
           SUM(CASE WHEN b.Kind IN (''Text'',''Document'',''Video'',''Audio'') THEN 1 ELSE 0 END) AS ContentCount,
           SUM(CASE WHEN b.Kind IN (''Text'',''Document'',''Video'',''Audio'') AND r.DoneAt IS NOT NULL THEN 1 ELSE 0 END) AS ContentDone,
           SUM(CASE WHEN b.Kind=''Quiz'' THEN 1 ELSE 0 END) AS QuizCount,
           SUM(CASE WHEN b.Kind=''Quiz'' AND r.DoneAt IS NOT NULL AND r.ChoiceNo IS NOT NULL THEN 1 ELSE 0 END) AS QuizDone
    FROM study.Attempts AS a JOIN catalog.LessonVersions AS v ON v.Id=a.VersionId
    LEFT JOIN study.BlockResults AS missed ON missed.AttemptId=a.RetryOfId AND missed.IsCorrect=0 AND missed.DoneAt IS NOT NULL
    LEFT JOIN catalog.Blocks AS b ON b.VersionId=a.VersionId AND
        ((a.RetryOfId IS NULL AND ((v.CompletionRule<>''CardsOrQuiz'' AND (a.ClassId IS NOT NULL OR b.Required=1))
        OR (v.CompletionRule=''CardsOrQuiz'' AND b.Kind=IIF(a.Mode=''Quiz'',''Quiz'',''Card'')))) OR b.Id=missed.BlockId)
    LEFT JOIN study.BlockResults AS r ON r.AttemptId=a.Id AND r.BlockId=b.Id
    GROUP BY a.Id,a.Module,v.CompletionRule,a.RetryOfId
) AS x;');

-- Quyền ở thời điểm đọc hay ghi kết quả. Bản Retired chỉ phục vụ lượt đã mở.
EXEC(N'CREATE VIEW study.vAccessibleAttempts AS
SELECT a.Id AS AttemptId,a.LearnerId,a.VersionId,a.State AS AttemptState,v.State AS VersionState
FROM study.Attempts AS a
JOIN app.vActiveLearners AS u ON u.UserId=a.LearnerId
JOIN catalog.Lessons AS l ON l.Id=a.LessonId
JOIN catalog.LessonVersions AS v ON v.Id=a.VersionId
LEFT JOIN classroom.vClassState AS c ON c.ClassId=a.ClassId
LEFT JOIN classroom.Enrollments AS e ON e.ClassId=a.ClassId AND e.LearnerId=a.LearnerId
WHERE l.Visibility=''Active'' AND v.State IN (''Live'',''Retired'')
  AND (a.ClassId IS NULL OR (e.State=''Active'' AND c.EffectiveState IN (''Open'',''Closed'')))
  AND NOT EXISTS (SELECT 1 FROM catalog.vPublishIssues AS x WHERE x.VersionId=v.Id);');

EXEC(N'CREATE TRIGGER classroom.TR_Enrollments_CheckAccess
ON classroom.Enrollments AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.ClassId=i.ClassId AND d.LearnerId=i.LearnerId
        LEFT JOIN app.vActiveLearners AS u WITH (HOLDLOCK) ON u.UserId=i.LearnerId
        JOIN classroom.vClassState AS c WITH (HOLDLOCK) ON c.ClassId=i.ClassId
        WHERE i.State=''Active'' AND (d.State IS NULL OR d.State<>''Active'')
          AND (c.EffectiveState<>''Open'' OR u.UserId IS NULL OR c.TeacherId=i.LearnerId)
    )
        THROW 51050, N''Joining requires an open class and an active learner.'', 1;
END;');

EXEC(N'CREATE TRIGGER study.TR_Attempts_ProtectCompletionReferences
ON study.Attempts AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM deleted AS d JOIN inserted AS i ON i.Id=d.Id
        JOIN study.Tasks AS t WITH (HOLDLOCK) ON t.CompletedAttemptId=i.Id
        WHERE d.State=''Completed'' AND i.State<>''Completed''
    )
        THROW 51013, N''A completed task must keep its completed attempt.'', 1;
    IF EXISTS (
        SELECT 1 FROM deleted AS d JOIN inserted AS i ON i.Id=d.Id
        JOIN study.XpEvents AS x WITH (HOLDLOCK) ON x.AttemptId=i.Id
        WHERE d.State=''Completed'' AND i.State<>''Completed''
    )
        THROW 51014, N''An XP event must keep its completed attempt.'', 1;
    IF EXISTS (
        SELECT 1 FROM deleted AS d LEFT JOIN inserted AS i ON i.Id=d.Id
        WHERE i.Id IS NULL OR d.EndedAt IS NOT NULL OR EXISTS (
            SELECT d.LearnerId,d.LessonId,d.ClassId,d.VersionId,d.RequestId,d.StartedAt,d.Intent,d.Mode,d.Difficulty,d.RetryOfId,d.StudyTaskId
            EXCEPT
            SELECT i.LearnerId,i.LessonId,i.ClassId,i.VersionId,i.RequestId,i.StartedAt,i.Intent,i.Mode,i.Difficulty,i.RetryOfId,i.StudyTaskId
        )
    )
        THROW 51052, N''Keep closed attempts and pinned attempt details.'', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS i
        LEFT JOIN deleted AS d ON d.Id=i.Id
        LEFT JOIN study.vAccessibleAttempts AS v WITH (HOLDLOCK) ON v.AttemptId=i.Id
        WHERE (d.Id IS NULL AND (i.State<>''Active'' OR v.VersionState<>''Live''))
           OR (i.State<>''Abandoned'' AND v.AttemptId IS NULL)
           OR (d.Id IS NULL AND i.StudyTaskId IS NOT NULL AND NOT EXISTS (
                 SELECT 1 FROM study.Tasks t WITH (HOLDLOCK)
                 WHERE t.Id=i.StudyTaskId AND t.CancelledAt IS NULL AND t.CompletedAttemptId IS NULL
           ))
           OR (d.Id IS NULL AND i.RetryOfId IS NOT NULL AND NOT EXISTS (
                 SELECT 1 FROM study.Attempts AS a
                 JOIN study.BlockResults AS r ON r.AttemptId=a.Id
                 WHERE a.Id=i.RetryOfId AND a.State=''Completed'' AND a.LearnerId=i.LearnerId
                   AND a.VersionId=i.VersionId AND a.Mode=i.Mode AND r.IsCorrect=0 AND r.DoneAt IS NOT NULL
           ))
    )
        THROW 51051, N''An attempt needs current access and an eligible lesson version.'', 1;
    IF EXISTS (
        SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.Id=i.Id
        WHERE d.Id IS NULL AND (
            (i.Intent=''Test'' AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind IN (''Quiz'',''Typing'',''Translation'')))
            OR (i.Module=''Pronounce'' AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind IN (''Sound'',''Audio'')))
            OR (i.Module=''Video'' AND i.Mode=''Standard'' AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind=''Video''))
            OR (i.Mode IN (''Flashcards'',''Deep'') AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind=''Card''))
            OR (i.Mode=''Read'' AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind IN (''Text'',''Document'',''Translation'')))
            OR (i.Mode=''Quiz'' AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind=''Quiz''))
            OR (i.Mode IN (''ViEn'',''EnVi'') AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind=''Translation''))
            OR (i.Module=''Typing'' AND NOT EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Kind=''Typing''))
            OR (i.Module=''Typing'' AND i.Mode IN (''Dictation'',''Shadowing'') AND EXISTS (
                SELECT 1 FROM catalog.Blocks b LEFT JOIN catalog.vReadyAudio m ON m.Id=b.AssetId
                WHERE b.VersionId=i.VersionId AND b.Kind=''Typing'' AND m.Id IS NULL))
            OR (i.Mode=''Read'' AND EXISTS (SELECT 1 FROM catalog.Blocks b WHERE b.VersionId=i.VersionId AND b.Required=1
                AND (b.Kind IN (''Typing'',''Quiz'') OR (i.StudyTaskId IS NOT NULL AND b.Kind=''Translation''))))
        )
    )
        THROW 51051, N''The attempt mode must match its lesson content.'', 1;
    IF EXISTS (
        SELECT 1 FROM inserted AS i JOIN deleted AS d ON d.Id=i.Id
        JOIN study.vAttemptReadiness AS r ON r.AttemptId=i.Id
        WHERE i.State=''Completed'' AND (d.State<>''Active'' OR r.CanComplete=0)
    )
        THROW 51054, N''An active attempt must satisfy its completion rule.'', 1;
END;');

EXEC(N'CREATE TRIGGER study.TR_BlockResults_ProtectAnswers
ON study.BlockResults AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1 FROM inserted AS i JOIN study.Attempts AS a WITH (HOLDLOCK) ON a.Id=i.AttemptId
        WHERE (a.Intent=''Test'' AND (i.HintUsed=1 OR i.Revealed=1))
           OR (a.Mode=''Read'' AND (i.ChoiceNo IS NOT NULL OR i.AnswerText IS NOT NULL OR i.IsCorrect IS NOT NULL OR i.DraftText IS NOT NULL))
    ) OR (EXISTS (SELECT 1 FROM deleted) AND (UPDATE(AttemptId) OR UPDATE(BlockId) OR UPDATE(VersionId)))
       OR EXISTS (
        SELECT 1 FROM (
            SELECT AttemptId,BlockId FROM inserted UNION SELECT AttemptId,BlockId FROM deleted
        ) AS r
        JOIN study.Attempts AS a WITH (HOLDLOCK) ON a.Id=r.AttemptId
        LEFT JOIN study.vAccessibleAttempts AS v WITH (HOLDLOCK) ON v.AttemptId=a.Id
        WHERE v.AttemptId IS NULL OR a.State<>''Active'' OR (a.RetryOfId IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM study.BlockResults AS old
            WHERE old.AttemptId=a.RetryOfId AND old.BlockId=r.BlockId AND old.IsCorrect=0 AND old.DoneAt IS NOT NULL
        ))
    )
        THROW 51053, N''Results require the same block in an active, accessible attempt.'', 1;
END;');

EXEC(N'CREATE TRIGGER study.TR_AttemptActions_KeepHistory
ON study.AttemptActions AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted)
        THROW 51055, N''Attempt actions and command receipts are append-only.'', 1;
    IF EXISTS (
        SELECT 1 FROM inserted AS i
        JOIN study.Attempts AS a WITH (HOLDLOCK) ON a.Id=i.AttemptId
        LEFT JOIN study.vAccessibleAttempts AS v WITH (HOLDLOCK) ON v.AttemptId=a.Id
        WHERE (i.Kind<>''Abandon'' AND v.AttemptId IS NULL)
           OR (i.Kind=''Navigate'' AND a.ClassId IS NULL)
           OR (a.Intent=''Test'' AND i.Kind IN (''Hint'',''Reveal''))
           OR (a.Mode=''Read'' AND i.Kind IN (''Answer'',''Draft'',''Hint'',''Reveal''))
           OR a.State<>CASE i.Kind WHEN ''Pause'' THEN ''Paused'' WHEN ''Complete'' THEN ''Completed''
                                    WHEN ''Abandon'' THEN ''Abandoned'' ELSE ''Active'' END
           OR (a.RetryOfId IS NOT NULL AND i.BlockId IS NOT NULL AND NOT EXISTS (
               SELECT 1 FROM study.BlockResults AS r
               WHERE r.AttemptId=a.RetryOfId AND r.BlockId=i.BlockId AND r.DoneAt IS NOT NULL AND r.IsCorrect=0
           ))
    )
        THROW 51056, N''This action is not allowed for the current attempt.'', 1;
END;');

-- Một kết quả cho một người và một bài. Không có bản ghi là chưa từng bắt đầu.
EXEC(N'CREATE VIEW [study].[vLessonProgress] AS
SELECT a.LearnerId,a.LessonId,
       CASE WHEN c.FirstCompletedAt IS NOT NULL THEN ''Completed''
            WHEN o.Id IS NOT NULL THEN ''InProgress'' WHEN a.HasPractice=1 THEN ''Practiced'' ELSE ''Abandoned'' END AS ProgressState,
       c.FirstCompletedAt,o.Id AS OpenAttemptId,b.ScorePct AS BestScore,a.LastActivityAt
FROM (
    SELECT LearnerId,LessonId,MAX(UpdatedAt) AS LastActivityAt,MAX(IIF(State=''Completed'',1,0)) AS HasPractice
    FROM study.Attempts GROUP BY LearnerId,LessonId
) AS a
LEFT JOIN study.Attempts AS o ON o.LearnerId=a.LearnerId AND o.LessonId=a.LessonId AND o.EndedAt IS NULL
LEFT JOIN (
    SELECT LearnerId,LessonId,MIN(EndedAt) AS FirstCompletedAt FROM study.Attempts
    WHERE State=''Completed'' AND RetryOfId IS NULL AND (ClassId IS NOT NULL OR Id IN (SELECT Id FROM study.vStudyCompletions)) GROUP BY LearnerId,LessonId
) AS c ON c.LearnerId=a.LearnerId AND c.LessonId=a.LessonId
OUTER APPLY (
    SELECT TOP (1) h.ScorePct FROM study.Attempts AS h
    WHERE h.LearnerId=a.LearnerId AND h.LessonId=a.LessonId AND h.State=''Completed''
      AND h.ClassId IS NULL AND h.RetryOfId IS NULL AND h.ScorePct IS NOT NULL
    ORDER BY h.ScorePct DESC
) AS b;');

-- Tổng XP trọn đời và cấp tài khoản, khác với CEFR. Cấu hình ngưỡng 0 cho cấp 1.
EXEC(N'CREATE VIEW [study].[vAccountLevels] AS
SELECT x.LearnerId,x.TotalXp,z.LevelNo,z.Label
FROM (
    SELECT l.UserId AS LearnerId,COALESCE(SUM(CONVERT(bigint,e.Points)),0) AS TotalXp
    FROM app.Learners AS l LEFT JOIN study.XpEvents AS e ON e.LearnerId=l.UserId
    GROUP BY l.UserId
) AS x LEFT JOIN study.LevelThresholds AS z ON z.MinXp=(
    SELECT MAX(h.MinXp) FROM study.LevelThresholds AS h WHERE h.MinXp<=x.TotalXp
);');

COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
