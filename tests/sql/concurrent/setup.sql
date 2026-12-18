-- Only the disposable test database has this synchronization table.
SET NOCOUNT ON;
SET XACT_ABORT ON;
CREATE TABLE dbo.TestWorkers (
    Scenario varchar(10) NOT NULL,
    Side int NOT NULL,
    SessionId smallint NOT NULL,
    PRIMARY KEY (Scenario,Side)
);

DECLARE @admin uniqueidentifier=NEWID(), @teacher uniqueidentifier=NEWID(), @learner uniqueidentifier=NEWID(),
        @day date='20260518', @at datetime2(3)='20260518 10:00';
INSERT dbo.AspNetUsers (Id) VALUES (@admin),(@teacher),(@learner);
INSERT app.Profiles (UserId,Handle,PublicCode,DisplayName,AccountKind) VALUES
    (@teacher,N'parallel.teacher','parallel-teacher',N'Teacher','Learner'),
    (@admin,N'parallel.admin','parallel-admin',N'Admin','Admin'),
    (@learner,N'parallel.learner','parallel-learner',N'Learner','Learner');
INSERT app.Teachers (UserId,Education) VALUES (@teacher,N'TESOL');
UPDATE app.Teachers SET State='Active',DecidedBy=@admin,DecidedAt=@at WHERE UserId=@teacher;
INSERT catalog.Topics (Slug,Name) VALUES ('parallel-test',N'Parallel');
INSERT classroom.Classes (TeacherId,TopicId,Title,Description,MinLevel,MaxLevel)
VALUES (@teacher,SCOPE_IDENTITY(),N'Parallel',N'Two submissions',1,2);
INSERT app.Learners (UserId,CurrentLevel,TargetLevel,MinutesPerDay) VALUES (@learner,1,2,15);
INSERT study.StudyDays (LearnerId,StudyDate,TimeZoneId,StartUtc,EndUtc)
VALUES (@learner,@day,N'UTC',@day,DATEADD(day,1,@day));

INSERT catalog.Lessons (Module,CreatedBy,CreatedAt) VALUES ('Grammar',@admin,@at);
DECLARE @lesson bigint=SCOPE_IDENTITY();
INSERT catalog.LessonVersions (LessonId,VersionNo,Title,Cefr,Minutes,CreatedBy,CreatedAt)
VALUES (@lesson,1,N'Grammar',1,10,@admin,@at);
DECLARE @version bigint=SCOPE_IDENTITY();
INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@version,1,'Text',N'Hello');
DECLARE @block bigint=SCOPE_IDENTITY();
UPDATE catalog.LessonVersions SET State='Live',PublishedBy=@admin,PublishedAt=@at WHERE Id=@version;
INSERT catalog.Paths (Code,Title,Kind,MinLevel,MaxLevel,EditorId) VALUES ('parallel',N'Path','Level',1,2,@admin);
DECLARE @path bigint=SCOPE_IDENTITY();
INSERT catalog.PathGroups (PathId,SortNo,Title) VALUES (@path,1,N'English');
DECLARE @groupId bigint=SCOPE_IDENTITY();
INSERT catalog.PathItems (GroupId,LessonId,Module,SortNo) VALUES (@groupId,@lesson,'Grammar',1);
UPDATE catalog.Paths SET State='Live',PublishedAt=@at WHERE Id=@path;
INSERT study.Plans (LearnerId,PathId,StartLevel,GoalLevel,DailyMinutes,StartsOn)
VALUES (@learner,@path,1,2,15,@day);
INSERT study.Tasks (PlanId,LearnerId,PathId,GroupId,LessonId,StudyDate,SortNo,BudgetMinutes)
VALUES (SCOPE_IDENTITY(),@learner,@path,@groupId,@lesson,@day,1,10);
INSERT study.Attempts (LearnerId,LessonId,Module,VersionId,RequestId,Mode,StartedAt,UpdatedAt)
VALUES (@learner,@lesson,'Grammar',@version,NEWID(),'Standard',@at,@at);
INSERT study.BlockResults (AttemptId,BlockId,VersionId,DoneAt) VALUES (SCOPE_IDENTITY(),@block,@version,@at);

INSERT catalog.Topics (Slug,Name) VALUES ('race-parent',N'Parent'),('race-child',N'Child');
DECLARE @other uniqueidentifier=NEWID();
INSERT dbo.AspNetUsers (Id) VALUES (@other);
INSERT app.Profiles (UserId,Handle,PublicCode,DisplayName) VALUES (@other,N'parallel.other',REPLACE(CONVERT(char(36),@other),'-',''),N'Other');
INSERT app.Learners (UserId,CurrentLevel,TargetLevel,MinutesPerDay) VALUES (@other,1,2,15);
INSERT social.Friendships (LowId,HighId,RequestedBy,ChangedBy,State)
VALUES (IIF(@learner<@other,@learner,@other),IIF(@learner<@other,@other,@learner),@learner,@other,'Accepted');
INSERT study.StudyDays (LearnerId,StudyDate,TimeZoneId,StartUtc,EndUtc,CheckedInAt)
VALUES (@other,@day,N'UTC',@day,DATEADD(day,1,@day),@at);
INSERT study.Plans (LearnerId,PathId,StartLevel,GoalLevel,DailyMinutes,StartsOn)
VALUES (@other,@path,1,2,15,@day);
INSERT study.Tasks (PlanId,LearnerId,PathId,GroupId,LessonId,StudyDate,SortNo,BudgetMinutes)
VALUES (SCOPE_IDENTITY(),@other,@path,@groupId,@lesson,@day,1,10);
INSERT study.Attempts (LearnerId,LessonId,Module,VersionId,RequestId,Mode,StartedAt,UpdatedAt)
VALUES (@other,@lesson,'Grammar',@version,NEWID(),'Standard',@at,@at);
DECLARE @attempt bigint=SCOPE_IDENTITY();
INSERT study.BlockResults (AttemptId,BlockId,VersionId,DoneAt) VALUES (@attempt,@block,@version,@at);
UPDATE study.Attempts SET State='Completed',EndedAt=@at WHERE Id=@attempt;
