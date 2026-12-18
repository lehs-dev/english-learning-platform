-- Chỉ chạy trên DB thử riêng đã cài schema 1.2. Mỗi ca lỗi chạy ở giao dịch riêng.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF @@TRANCOUNT<>0 THROW 52100, 'Run class checks outside a transaction.', 1;

DECLARE @admin uniqueidentifier=NEWID(), @teacher uniqueidentifier=NEWID(), @other uniqueidentifier=NEWID();
INSERT dbo.AspNetUsers (Id) VALUES (@admin),(@teacher),(@other);
INSERT app.Profiles (UserId,Handle,PublicCode,DisplayName,AccountKind) VALUES
    (@admin,CONVERT(nvarchar(36),@admin),REPLACE(CONVERT(char(36),@admin),'-',''),N'Class admin','Admin'),
    (@teacher,CONVERT(nvarchar(36),@teacher),REPLACE(CONVERT(char(36),@teacher),'-',''),N'Class owner','Learner'),
    (@other,CONVERT(nvarchar(36),@other),REPLACE(CONVERT(char(36),@other),'-',''),N'Other teacher','Learner');
INSERT app.Teachers (UserId,Education) VALUES (@teacher,N'TESOL'),(@other,N'TESOL');
UPDATE app.Teachers SET State='Active',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
WHERE UserId IN (@teacher,@other);
IF (SELECT COUNT(*) FROM app.Profiles WHERE UserId IN (@teacher,@other) AND AccountKind='Teacher')<>2
    THROW 52125, 'Teacher activation did not update both profiles.', 1;
INSERT catalog.Topics (Slug,Name) VALUES (CONVERT(varchar(36),@teacher),N'Class topic');
DECLARE @topic bigint=SCOPE_IDENTITY();
INSERT classroom.Classes (TeacherId,TopicId,Title,Description,MinLevel,MaxLevel)
VALUES (@teacher,@topic,N'Conversation',N'Introductions',1,2);
DECLARE @class bigint=SCOPE_IDENTITY();

BEGIN TRY
    UPDATE classroom.Classes SET Gate='Open' WHERE Id=@class;
    THROW 52101, 'A draft class accepted enrollment.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51046 THROW;
END CATCH;
DECLARE @now datetime2(3)=SYSUTCDATETIME();
BEGIN TRY
    INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo,SubmittedAt,Outcome,DecidedBy,DecidedAt)
    VALUES (@class,@teacher,1,@now,'Approved',@admin,@now);
    THROW 52102, 'A review skipped Pending.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51040 THROW;
END CATCH;
UPDATE app.Teachers SET State='Suspended',Reason=N'Check submission',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
WHERE UserId=@teacher;
BEGIN TRY
    INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo) VALUES (@class,@teacher,1);
    THROW 52103, 'A suspended teacher submitted a class.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51041 THROW;
END CATCH;
UPDATE app.Teachers SET State='Active',Reason=NULL,DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
WHERE UserId=@teacher;
INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo) VALUES (@class,@teacher,1);
BEGIN TRY
    UPDATE classroom.ClassReviews SET Outcome='Approved',DecidedBy=@other,DecidedAt=SYSUTCDATETIME()
    WHERE ClassId=@class AND IsCurrent=1;
    THROW 52104, 'A teacher approved a class.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51041 THROW;
END CATCH;
UPDATE app.Profiles SET State='Suspended' WHERE UserId=@admin;
BEGIN TRY
    UPDATE classroom.ClassReviews SET Outcome='Approved',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
    WHERE ClassId=@class AND IsCurrent=1;
    THROW 52105, 'A suspended admin approved a class.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51041 THROW;
END CATCH;
UPDATE app.Profiles SET State='Active' WHERE UserId=@admin;
UPDATE classroom.ClassReviews SET Outcome='Returned',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME(),Reason=N'Edit title'
WHERE ClassId=@class AND IsCurrent=1;

-- Lỗi khi tạo vòng kế tiếp phải trả lại cờ IsCurrent của vòng cũ.
BEGIN TRY
    BEGIN TRANSACTION;
    UPDATE classroom.ClassReviews SET IsCurrent=0 WHERE ClassId=@class AND IsCurrent=1;
    INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo) VALUES (@class,@teacher,3);
    THROW 52106, 'A review skipped a round.', 1;
END TRY
BEGIN CATCH
    IF XACT_STATE()<>0 ROLLBACK;
    IF ERROR_NUMBER()<>51040 THROW;
END CATCH;
IF NOT EXISTS (SELECT 1 FROM classroom.vClassState WHERE ClassId=@class AND EffectiveState='Returned')
    THROW 52107, 'The previous review was not restored.', 1;
BEGIN TRANSACTION;
UPDATE classroom.Classes SET Title=N'English conversation' WHERE Id=@class;
UPDATE classroom.ClassReviews SET IsCurrent=0 WHERE ClassId=@class AND IsCurrent=1;
INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo) VALUES (@class,@teacher,2);
COMMIT;

-- Có thể soạn bài trước khi duyệt. Chỉ phát hành sau khi lớp được duyệt.
INSERT catalog.Lessons (Module,ClassId,SortNo,CreatedBy) VALUES ('Class',@class,1,@teacher);
DECLARE @lesson bigint=SCOPE_IDENTITY();
INSERT catalog.LessonVersions (LessonId,VersionNo,Title,Cefr,Minutes,CompletionRule,CreatedBy)
VALUES (@lesson,1,N'Hello',1,5,'Manual',@teacher);
DECLARE @first bigint=SCOPE_IDENTITY();
INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@first,1,'Text',N'Hello');
INSERT catalog.VersionTopics (VersionId,TopicId) VALUES (@first,@topic);
BEGIN TRY
    UPDATE catalog.LessonVersions SET State='Live',PublishedBy=@teacher,PublishedAt=SYSUTCDATETIME() WHERE Id=@first;
    THROW 52108, 'A pending class published a lesson.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51048 THROW;
END CATCH;
UPDATE app.Profiles SET State='Suspended' WHERE UserId=@teacher;
BEGIN TRY
    UPDATE classroom.ClassReviews SET Outcome='Approved',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
    WHERE ClassId=@class AND IsCurrent=1;
    THROW 52109, 'A class with a suspended owner was approved.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51041 THROW;
END CATCH;
UPDATE app.Profiles SET State='Active' WHERE UserId=@teacher;
UPDATE classroom.ClassReviews SET Outcome='Approved',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
WHERE ClassId=@class AND IsCurrent=1;
IF NOT EXISTS (SELECT 1 FROM classroom.vClassState WHERE ClassId=@class AND EffectiveState='Closed')
    THROW 52110, 'Approval changed the enrollment gate.', 1;
BEGIN TRY
    UPDATE classroom.ClassReviews SET IsCurrent=0 WHERE ClassId=@class AND IsCurrent=1;
    THROW 52111, 'An approved class can be submitted again.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51020 THROW;
END CATCH;
BEGIN TRY
    UPDATE catalog.LessonVersions SET State='Live',PublishedBy=@other,PublishedAt=SYSUTCDATETIME() WHERE Id=@first;
    THROW 52112, 'An unrelated teacher published the lesson.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51048 THROW;
END CATCH;
INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@first,2,'Quiz',N'Choose a greeting');
DECLARE @quiz bigint=SCOPE_IDENTITY();
BEGIN TRY
    UPDATE catalog.LessonVersions SET State='Live',PublishedBy=@teacher,PublishedAt=SYSUTCDATETIME() WHERE Id=@first;
    THROW 52113, 'A quiz without choices went live.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51049 THROW;
END CATCH;
INSERT catalog.Choices (BlockId,ChoiceNo,Label,IsCorrect) VALUES (@quiz,1,N'Hello',1),(@quiz,2,N'Bye',0);
UPDATE catalog.LessonVersions SET State='Live',PublishedBy=@teacher,PublishedAt=SYSUTCDATETIME() WHERE Id=@first;
UPDATE classroom.Classes SET Gate='Open' WHERE Id=@class;
IF NOT EXISTS (SELECT 1 FROM catalog.vAvailableLessons WHERE VersionId=@first)
    THROW 52114, 'The teacher publication is unavailable.', 1;
BEGIN TRY
    UPDATE catalog.Lessons SET Module='Typing',ClassId=NULL,SortNo=NULL WHERE Id=@lesson;
    THROW 52115, 'The class lesson moved to self study.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51042 THROW;
END CATCH;
BEGIN TRY
    UPDATE catalog.LessonVersions SET Title=N'hello' WHERE Id=@first;
    THROW 52116, 'Published text changed case.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51047 THROW;
END CATCH;

-- Lưu sửa đổi của quản trị viên ở Draft. Một lệnh chạm cả hai bản phải thất bại trọn vẹn.
INSERT catalog.LessonVersions (LessonId,VersionNo,Title,Cefr,Minutes,CompletionRule,CreatedBy)
VALUES (@lesson,2,N'Greetings',1,5,'Manual',@admin);
DECLARE @next bigint=SCOPE_IDENTITY();
INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@next,1,'Text',N'Good morning');
BEGIN TRY
    UPDATE catalog.Blocks SET TextEn=N'Changed' WHERE VersionId IN (@first,@next) AND Kind='Text';
    THROW 52117, 'A mixed update changed published blocks.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51043 THROW;
END CATCH;
IF NOT EXISTS (SELECT 1 FROM catalog.Blocks WHERE VersionId=@next AND TextEn=N'Good morning')
    THROW 52118, 'A failed multirow update modified the draft.', 1;
BEGIN TRY
    UPDATE catalog.VersionTopics SET VersionId=@next WHERE VersionId=@first;
    THROW 52119, 'A topic moved from a live lesson to a draft.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51045 THROW;
END CATCH;
BEGIN TRANSACTION;
UPDATE catalog.LessonVersions SET State='Retired' WHERE Id=@first;
UPDATE catalog.LessonVersions SET State='Live',PublishedBy=@admin,PublishedAt=SYSUTCDATETIME() WHERE Id=@next;
COMMIT;
IF NOT EXISTS (SELECT 1 FROM catalog.vAvailableLessons WHERE VersionId=@next)
    THROW 52120, 'The replacement publication is unavailable.', 1;
BEGIN TRY
    DELETE catalog.Choices WHERE BlockId=@quiz;
    THROW 52121, 'Retired quiz choices were deleted.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51044 THROW;
END CATCH;
UPDATE catalog.LessonVersions SET State='Blocked' WHERE Id=@first;
BEGIN TRY
    UPDATE catalog.LessonVersions SET State='Draft',PublishedBy=NULL,PublishedAt=NULL WHERE Id=@first;
    THROW 52122, 'A blocked lesson became editable.', 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>51047 THROW;
END CATCH;
UPDATE catalog.Lessons SET Visibility='Hidden' WHERE Id=@lesson;
IF EXISTS (SELECT 1 FROM catalog.vAvailableLessons WHERE LessonId=@lesson)
    THROW 52123, 'A hidden lesson is still available.', 1;
IF (SELECT COUNT(*) FROM classroom.ClassReviews WHERE ClassId=@class)<>2
    THROW 52124, 'Lesson publication changed the class review history.', 1;
PRINT 'Class approval, publication and version checks passed.';
