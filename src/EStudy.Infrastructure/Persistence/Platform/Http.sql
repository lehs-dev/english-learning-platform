SET XACT_ABORT ON;
BEGIN TRANSACTION;
CREATE TABLE app.CommandReceipts(
 Actor uniqueidentifier NOT NULL REFERENCES app.Profiles(UserId),
 RequestId uniqueidentifier NOT NULL, Fingerprint binary(32) NOT NULL,
 StatusCode int NOT NULL, Body nvarchar(max) NOT NULL,
 PRIMARY KEY(Actor,RequestId)
);
CREATE TABLE study.DeviceLeases(
 LearnerId uniqueidentifier PRIMARY KEY REFERENCES app.Learners(UserId),
 Browser uniqueidentifier NOT NULL, LeaseId uniqueidentifier NOT NULL, ExpiresAt datetime2 NOT NULL
);
CREATE TABLE study.PlanningOptions(
 Id int PRIMARY KEY CHECK(Id=1), Minutes nvarchar(300) NOT NULL CHECK(ISJSON(Minutes)=1), Stamp rowversion
);
INSERT study.PlanningOptions(Id,Minutes) VALUES (1,N'[30,60,120]');
CREATE TABLE app.Credentials(UserId uniqueidentifier REFERENCES app.Teachers(UserId),AssetId bigint REFERENCES catalog.Assets(Id),PRIMARY KEY(UserId,AssetId));
CREATE TABLE app.WorkGroups(Id bigint IDENTITY PRIMARY KEY,Name nvarchar(120) NOT NULL UNIQUE,Codes nvarchar(max) NOT NULL CHECK(ISJSON(Codes)=1),Stamp rowversion);
CREATE TABLE app.AdminGroups(UserId uniqueidentifier REFERENCES app.Profiles(UserId),GroupId bigint REFERENCES app.WorkGroups(Id),PRIMARY KEY(UserId,GroupId));
INSERT dbo.AspNetRoleClaims(RoleId,ClaimType,ClaimValue)
SELECT r.Id,N'permission',p.Code FROM dbo.AspNetRoles r CROSS JOIN (VALUES('roles.manage'),('accounts.manage'),('analytics.read')) p(Code) WHERE r.Name='Admin';
INSERT app.WorkGroups(Name,Codes)
SELECT N'Admin',CONCAT('[',STRING_AGG(QUOTENAME(ClaimValue,'"'),','),']')
FROM dbo.AspNetRoleClaims rc JOIN dbo.AspNetRoles r ON rc.RoleId=r.Id WHERE r.Name='Admin' AND ClaimType='permission';
EXEC(N'CREATE TRIGGER app.InitialAdminGroup ON app.Profiles AFTER INSERT AS BEGIN
SET NOCOUNT ON;
INSERT app.AdminGroups(UserId,GroupId) SELECT UserId,1 FROM inserted WHERE AccountKind=''Admin'';
END');
EXEC(N'ALTER VIEW app.vRolePermissions AS
SELECT DISTINCT ur.UserId, rc.ClaimValue AS PermissionCode
FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetRoleClaims rc ON rc.RoleId=ur.RoleId
JOIN app.Profiles p ON p.UserId=ur.UserId JOIN dbo.AspNetRoles r ON r.Id=ur.RoleId AND r.Name=p.AccountKind
LEFT JOIN app.Teachers t ON t.UserId=p.UserId
WHERE rc.ClaimType=N''permission'' AND p.State=''Active'' AND (p.AccountKind<>''Teacher'' OR t.State=''Active'')
AND (p.AccountKind<>''Admin'' OR EXISTS (SELECT 1 FROM app.AdminGroups a JOIN app.WorkGroups g ON a.GroupId=g.Id CROSS APPLY OPENJSON(g.Codes) j WHERE a.UserId=p.UserId AND j.value=rc.ClaimValue))');
CREATE TABLE social.Events(Id bigint IDENTITY PRIMARY KEY, Recipient uniqueidentifier NOT NULL REFERENCES app.Profiles(UserId), Peer uniqueidentifier NULL, MessageId bigint REFERENCES social.Messages(Id), Kind varchar(32) NOT NULL, CreatedAt datetime2(3) DEFAULT SYSUTCDATETIME() NOT NULL, ReadAt datetime2(3));
CREATE INDEX IX_Events_Recipient ON social.Events(Recipient,Id);
EXEC(N'CREATE TRIGGER social.PostEvent ON social.Messages AFTER INSERT AS BEGIN
 SET NOCOUNT ON;
 INSERT social.Events(Recipient,Peer,MessageId,Kind)
 SELECT IIF(SenderId=LowId,HighId,LowId),SenderId,Id,''Message'' FROM inserted;
END');
EXEC(N'CREATE TRIGGER social.FriendEvent ON social.Friendships AFTER INSERT,UPDATE AS BEGIN
 SET NOCOUNT ON;
 INSERT social.Events(Recipient,Peer,Kind)
 SELECT IIF(ChangedBy=LowId,HighId,LowId),ChangedBy,''Friendship'' FROM inserted WHERE State IN (''Pending'',''Accepted'');
 INSERT social.Events(Recipient,Peer,Kind)
 SELECT LowId,HighId,''ConversationHidden'' FROM inserted WHERE State IN (''Blocked'',''Removed'')
 UNION ALL SELECT HighId,LowId,''ConversationHidden'' FROM inserted WHERE State IN (''Blocked'',''Removed'');
END');
EXEC(N'CREATE TRIGGER study.AccessEvent ON study.DeviceLeases AFTER DELETE AS BEGIN
SET NOCOUNT ON;
INSERT social.Events(Recipient,Kind) SELECT LearnerId,''AccessChanged'' FROM deleted;
END');
INSERT dbo.AspNetRoleClaims(RoleId,ClaimType,ClaimValue) SELECT Id,'permission','social.use' FROM dbo.AspNetRoles WHERE Name='Teacher';
ALTER TABLE social.Friendships DROP CONSTRAINT FK_Friendships_01_Learners,FK_Friendships_02_Learners;
ALTER TABLE social.Friendships ADD FOREIGN KEY(LowId) REFERENCES app.Profiles(UserId),FOREIGN KEY(HighId) REFERENCES app.Profiles(UserId);
EXEC(N'ALTER TRIGGER social.TR_Messages_RequireAcceptedFriendship ON social.Messages AFTER INSERT,UPDATE AS BEGIN
SET NOCOUNT ON;
IF EXISTS (SELECT 1 FROM inserted i JOIN social.Friendships f WITH (HOLDLOCK) ON i.LowId=f.LowId AND i.HighId=f.HighId
WHERE f.State<>''Accepted'' OR NOT EXISTS(SELECT 1 FROM app.vRolePermissions r WHERE r.UserId=i.LowId AND PermissionCode=''social.use'')
OR NOT EXISTS(SELECT 1 FROM app.vRolePermissions r WHERE r.UserId=i.HighId AND PermissionCode=''social.use''))
THROW 51011, N''An accepted friendship is required.'',1;
END');
CREATE TABLE classroom.Admissions(Id bigint IDENTITY PRIMARY KEY,ClassId bigint NOT NULL REFERENCES classroom.Classes(Id),LearnerId uniqueidentifier NOT NULL REFERENCES app.Profiles(UserId),State varchar(15) NOT NULL,RequestedAt datetime2(3) NOT NULL,ProgressSince datetime2(3) NOT NULL,JoinedAt datetime2(3),EndedAt datetime2(3),Stamp rowversion,UNIQUE(ClassId,LearnerId));
CREATE TABLE classroom.Policies(ClassId bigint PRIMARY KEY REFERENCES classroom.Classes(Id),JoinMode varchar(10) NOT NULL CHECK(JoinMode IN('Direct','Code','Approval')),Hash binary(32));
CREATE TABLE classroom.Questions(CommentId bigint PRIMARY KEY REFERENCES classroom.Comments(Id));
CREATE TABLE catalog.Uploads(AssetId bigint PRIMARY KEY REFERENCES catalog.Assets(Id),Mime varchar(80) NOT NULL,Bytes varbinary(max) NOT NULL);
CREATE TABLE lex.Imports(Id bigint IDENTITY PRIMARY KEY,Collection varchar(10) NOT NULL);
CREATE TABLE lex.ImportRows(Id bigint IDENTITY PRIMARY KEY,Batch bigint REFERENCES lex.Imports(Id),Label nvarchar(300) NOT NULL,Part nvarchar(80) NOT NULL,Level varchar(2) NOT NULL,WordId bigint REFERENCES lex.Entries(Id),State varchar(10) DEFAULT 'Pending' NOT NULL,Topics nvarchar(max) DEFAULT N'[]' NOT NULL,Stamp rowversion);
CREATE INDEX IX_ImportRows_Batch ON lex.ImportRows(Batch,Id);
CREATE TABLE lex.Assignments(PathId bigint PRIMARY KEY REFERENCES catalog.Paths(Id),Links nvarchar(max) NOT NULL CHECK(ISJSON(Links)=1));
CREATE TABLE app.GoogleTransactions(Digest char(64) PRIMARY KEY,Subject nvarchar(128) NOT NULL,Email nvarchar(256) NOT NULL,Verified bit NOT NULL,Existing uniqueidentifier,ExpiresAt datetime2 NOT NULL);
COMMIT;
