-- Run after docs/EStudy-1.2.sql on an isolated SQL Server database.
-- Each failure can invalidate its transaction. Never reuse a failed fixture.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
IF @@TRANCOUNT <> 0 THROW 52200, N'Run the XP tests outside any transaction.', 1;

DECLARE @cases TABLE (n int IDENTITY PRIMARY KEY, scenario varchar(40), expected int);
INSERT @cases (scenario, expected) VALUES
    ('check-in first', 0), ('completion first', 0),
    ('no check-in', 51015), ('no tasks', 51015), ('all cancelled', 51015),
    ('pending task', 51015), ('wrong day', 51012), ('wrong points', 547),
    ('duplicate daily', 2601), ('clear check-in', 51021), ('change paid tasks', 51024),
    ('unfinished attempt', 51016), ('duplicate lesson', 2601),
    ('imperfect score', 51016), ('reveal result', 51016), ('reveal receipt', 51016),
    ('review history', 51036), ('transfer card', 51037), ('draft plan', 51035), ('duplicate perfect', 2601),
    ('class lesson', 51016), ('class perfect', 51016), ('class section', 547), ('self-study section', 547),
    ('cross-class section', 547), ('self-study lesson with section', 547), ('delete used section',547),
    ('class daily',51015), ('class score',547), ('late daily',51015), ('early daily',51015),
    ('repeat attempt',2601), ('mismatched task',51012), ('wrong learner',547), ('wrong lesson',547),
    ('review early', 51026), ('review again', 51026), ('review owner', 51026),
    ('duplicate review', 2601), ('edit grant', 51025), ('delete grant', 51025),
    ('wrong moderator', 51027), ('wrong owner', 51027), ('wrong period', 51027),
    ('partial reversal', 51027), ('no reason', 547),
    ('duplicate reversal', 2601), ('duplicate request', 2601), ('regrant', 2601);

DECLARE @n int=1, @total int=(SELECT COUNT(*) FROM @cases), @scenario varchar(40), @expected int;
WHILE @n<=@total
BEGIN
    SELECT @scenario=scenario,@expected=expected FROM @cases WHERE n=@n;
    DECLARE @testing bit=0;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @learner uniqueidentifier=NEWID(), @other uniqueidentifier=NEWID(),
                @admin uniqueidentifier=NEWID(), @teacher uniqueidentifier=NEWID(),
                @section uniqueidentifier=NEWID(), @otherSection uniqueidentifier=NEWID(),
                @request uniqueidentifier=NEWID(),
                @day date='20260314', @at datetime2(3)='2026-03-14T11:00:00',
                @class bigint=NULL, @module varchar(12)='Grammar';
        INSERT dbo.AspNetUsers (Id) VALUES (@learner),(@other),(@admin),(@teacher);
        INSERT app.Profiles (UserId,Handle,PublicCode,DisplayName,AccountKind) VALUES
            (@learner,N'xptest1',REPLACE(CONVERT(char(36),@learner),'-',''),N'One','Learner'),(@other,N'xptest2',REPLACE(CONVERT(char(36),@other),'-',''),N'Two','Learner'),
            (@admin,N'xptest3',REPLACE(CONVERT(char(36),@admin),'-',''),N'Admin','Admin'),(@teacher,N'xptest4',REPLACE(CONVERT(char(36),@teacher),'-',''),N'Teacher','Learner');
        INSERT app.Learners (UserId,CurrentLevel,TargetLevel,MinutesPerDay)
        VALUES (@learner,1,2,30),(@other,1,2,30);
        INSERT study.StudyDays (LearnerId,StudyDate,TimeZoneId,StartUtc,EndUtc)
        VALUES (@learner,@day,'UTC',@day,DATEADD(day,1,@day)),
               (@learner,DATEADD(day,1,@day),'UTC',DATEADD(day,1,@day),DATEADD(day,2,@day)),
               (@other,@day,'UTC',@day,DATEADD(day,1,@day));
        IF @scenario NOT IN ('completion first','no check-in')
            UPDATE study.StudyDays SET CheckedInAt=DATEADD(minute,-1,@at)
            WHERE LearnerId=@learner AND StudyDate=@day;

        IF @scenario LIKE 'class %' OR @scenario IN ('cross-class section','delete used section')
        BEGIN
            INSERT app.Teachers (UserId,Education) VALUES (@teacher,N'Test');
            UPDATE app.Teachers SET State='Active',DecidedBy=@admin,DecidedAt=@at WHERE UserId=@teacher;
            INSERT catalog.Topics (Slug,Name) VALUES ('xptest',N'XP');
            INSERT classroom.Classes (TeacherId,TopicId,Title,Description,MinLevel,MaxLevel,CreatedAt)
            VALUES (@teacher,SCOPE_IDENTITY(),N'XP',N'XP',1,2,@at);
            SET @class=SCOPE_IDENTITY();
            SET @module='Class';
            INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo,SubmittedAt) VALUES (@class,@teacher,1,@at);
            UPDATE classroom.ClassReviews SET Outcome='Approved',DecidedBy=@admin,DecidedAt=SubmittedAt
            WHERE ClassId=@class;
            UPDATE classroom.Classes SET Gate='Open' WHERE Id=@class;
            INSERT classroom.Enrollments (ClassId,LearnerId,JoinedAt) VALUES (@class,@learner,@at);
            INSERT classroom.Sections (SectionKey,ClassId,Title,SortNo)
            VALUES (@section,@class,N'First',1),(@otherSection,@class,N'Second',2);
            IF @scenario='cross-class section'
            BEGIN
                INSERT classroom.Classes (TeacherId,TopicId,Title,Description,MinLevel,MaxLevel)
                SELECT TeacherId,TopicId,N'Other',Description,MinLevel,MaxLevel FROM classroom.Classes WHERE Id=@class;
                SET @class=SCOPE_IDENTITY();
            END;
        END;

        DECLARE @author uniqueidentifier=CASE WHEN @class IS NULL THEN @admin ELSE @teacher END;
        IF @scenario IN ('cross-class section','self-study lesson with section') SET @testing=1;
        INSERT catalog.Lessons (Module,ClassId,SectionKey,SortNo,CreatedBy,CreatedAt)
        VALUES (@module,@class,CASE WHEN @class IS NOT NULL OR @scenario='self-study lesson with section' THEN @section END,
                CASE WHEN @class IS NOT NULL THEN 1 END,@author,@at);
        IF @testing=1 THROW 52204, N'Lesson accepted a section outside its class.', 1;
        DECLARE @lesson bigint=SCOPE_IDENTITY();
        INSERT catalog.LessonVersions (LessonId,VersionNo,Title,Cefr,Minutes,CompletionRule,CreatedBy,CreatedAt)
        VALUES (@lesson,1,N'XP',1,5,IIF(@class IS NULL,'AllRequired','Manual'),@author,@at);
        DECLARE @version bigint=SCOPE_IDENTITY();
        INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@version,1,'Quiz',N'Pick one');
        DECLARE @block bigint=SCOPE_IDENTITY();
        INSERT catalog.Choices (BlockId,ChoiceNo,Label,IsCorrect)
        VALUES (@block,1,N'Yes',1),(@block,2,N'No',0);
        UPDATE catalog.LessonVersions SET State='Live',PublishedAt=CreatedAt,PublishedBy=@author
        WHERE Id=@version;
        INSERT study.Attempts (LearnerId,LessonId,Module,ClassId,VersionId,RequestId,Mode,StartedAt,UpdatedAt)
        VALUES (@learner,@lesson,@module,@class,@version,NEWID(),IIF(@class IS NULL,'Quiz','Standard'),@at,@at);
        DECLARE @attempt bigint=SCOPE_IDENTITY();
        IF @scenario<>'unfinished attempt'
        BEGIN
            INSERT study.BlockResults (AttemptId,BlockId,VersionId,ChoiceNo,IsCorrect,DoneAt)
            VALUES (@attempt,@block,@version,CASE WHEN @scenario='imperfect score' THEN 2 ELSE 1 END,
                    CASE WHEN @scenario='imperfect score' THEN 0 ELSE 1 END,@at);
            IF @scenario='reveal result' UPDATE study.BlockResults SET Revealed=1 WHERE AttemptId=@attempt;
            IF @scenario='reveal receipt'
                INSERT study.AttemptActions (LearnerId,RequestKey,PayloadHash,AttemptId,VersionId,Kind,BlockId,ResponseJson)
                VALUES (@learner,N'reveal',HASHBYTES('SHA2_256',N'reveal'),@attempt,@version,'Reveal',@block,N'{}');
            IF @scenario='class score' SET @testing=1;
            UPDATE study.Attempts SET State='Completed',EndedAt=@at,
                ScorePct=CASE WHEN @class IS NOT NULL AND @scenario<>'class score' THEN NULL WHEN @scenario='imperfect score' THEN 0 ELSE 100 END
            WHERE Id=@attempt;
        END;

        IF @class IS NOT NULL OR @scenario='self-study section'
        BEGIN
            SET @testing=1;
            IF @scenario='delete used section' DELETE classroom.Sections WHERE SectionKey=@section;
            ELSE IF @scenario='class daily'
                INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points,AwardedAt) VALUES (@learner,@day,'Daily',15,@at);
            ELSE
                INSERT study.XpEvents (LearnerId,StudyDate,Kind,LessonId,AttemptId,Points)
                VALUES (@learner,@day,CASE @scenario WHEN 'class lesson' THEN 'Lesson' WHEN 'class perfect' THEN 'Perfect' ELSE 'Section' END,
                        @lesson,@attempt,CASE @scenario WHEN 'class lesson' THEN 20 WHEN 'class perfect' THEN 10 ELSE 50 END);
            THROW 52201, N'An invalid class grant or section removal succeeded.', 1;
        END;

        -- Exercise multi-row INSERT and check a separate unique key for each award.
        IF @scenario IN ('unfinished attempt','imperfect score','reveal result','reveal receipt') SET @testing=1;
        INSERT study.XpEvents (LearnerId,StudyDate,Kind,LessonId,AttemptId,Points)
        VALUES (@learner,@day,'Lesson',@lesson,@attempt,20),(@learner,@day,'Perfect',@lesson,@attempt,10);
        DECLARE @grantId bigint=(SELECT Id FROM study.XpEvents WHERE LearnerId=@learner AND Kind='Lesson'),
                @perfectId bigint=(SELECT Id FROM study.XpEvents WHERE LearnerId=@learner AND Kind='Perfect');
        IF @scenario IN ('duplicate lesson','duplicate perfect','edit grant','delete grant')
        BEGIN
            SET @testing=1;
            IF @scenario='edit grant'
                UPDATE study.XpEvents SET AwardedAt=@at WHERE Id=@grantId;
            ELSE IF @scenario='delete grant'
                DELETE FROM study.XpEvents WHERE Id=@grantId;
            ELSE
                INSERT study.XpEvents (LearnerId,StudyDate,Kind,LessonId,AttemptId,Points)
                SELECT LearnerId,StudyDate,Kind,LessonId,AttemptId,Points FROM study.XpEvents
                WHERE Id=CASE WHEN @scenario='duplicate lesson' THEN @grantId ELSE @perfectId END;
        END;

        BEGIN
            INSERT catalog.Paths (Code,Title,Kind,MinLevel,MaxLevel,EditorId) VALUES ('xptest',N'XP','Grammar',1,2,@admin);
            DECLARE @path bigint=SCOPE_IDENTITY();
            INSERT catalog.PathGroups (PathId,SortNo,Title) VALUES (@path,1,N'XP');
            DECLARE @groupId bigint=SCOPE_IDENTITY();
            INSERT catalog.PathItems (GroupId,LessonId,Module,SortNo) VALUES (@groupId,@lesson,@module,1);
            IF @scenario IN ('pending task','check-in first','wrong lesson')
            BEGIN
                INSERT catalog.Lessons (Module,CreatedBy,CreatedAt) VALUES (@module,@author,@at);
                DECLARE @secondLesson bigint=SCOPE_IDENTITY();
                INSERT catalog.LessonVersions (LessonId,VersionNo,Title,Cefr,Minutes,CreatedBy,CreatedAt)
                VALUES (@secondLesson,1,N'XP 2',1,5,@author,@at);
                DECLARE @secondVersion bigint=SCOPE_IDENTITY();
                INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@secondVersion,1,'Text',N'Second task');
                UPDATE catalog.LessonVersions SET State='Live',PublishedAt=@at,PublishedBy=@author WHERE Id=@secondVersion;
                INSERT catalog.PathItems (GroupId,LessonId,Module,SortNo) VALUES (@groupId,@secondLesson,@module,2);
            END;
            IF @scenario='draft plan' SET @testing=1;
            ELSE UPDATE catalog.Paths SET State='Live',PublishedAt=@at WHERE Id=@path;
            INSERT study.Plans (LearnerId,PathId,StartLevel,GoalLevel,DailyMinutes,StartsOn)
            VALUES (@learner,@path,1,2,30,@day);
            DECLARE @plan bigint=SCOPE_IDENTITY();
            IF @scenario='wrong learner'
            BEGIN
                INSERT study.Plans (LearnerId,PathId,StartLevel,GoalLevel,DailyMinutes,StartsOn)
                VALUES (@other,@path,1,2,30,@day);
                SET @testing=1;
                INSERT study.Tasks (PlanId,LearnerId,PathId,GroupId,LessonId,StudyDate,SortNo,BudgetMinutes,CompletedAttemptId)
                VALUES (SCOPE_IDENTITY(),@other,@path,@groupId,@lesson,@day,1,5,@attempt);
                THROW 52206, N'Wrong learner accepted.',1;
            END;
            IF @scenario IN ('wrong lesson','mismatched task') SET @testing=1;
            IF @scenario<>'no tasks'
                INSERT study.Tasks (PlanId,LearnerId,PathId,GroupId,LessonId,StudyDate,SortNo,BudgetMinutes,CompletedAttemptId,CancelledAt)
                VALUES (@plan,@learner,@path,@groupId,IIF(@scenario='wrong lesson',@secondLesson,@lesson),
                        IIF(@scenario='mismatched task',DATEADD(day,1,@day),@day),1,5,
                        CASE WHEN @scenario<>'all cancelled' THEN @attempt END,
                        CASE WHEN @scenario='all cancelled' THEN @at END);
            IF @testing=1 THROW 52207,N'Unrelated task accepted.',1;
            IF @scenario='repeat attempt'
            BEGIN
                SET @testing=1;
                INSERT study.Tasks (PlanId,LearnerId,PathId,GroupId,LessonId,StudyDate,SortNo,BudgetMinutes,CompletedAttemptId)
                VALUES (@plan,@learner,@path,@groupId,@lesson,DATEADD(day,1,@day),1,5,@attempt);
                THROW 52208,N'Attempt completed two tasks.',1;
            END;
            -- Of two tasks only one is complete. Only a cancelled second task may be ignored.
            IF @scenario IN ('pending task','check-in first','wrong lesson')
                INSERT study.Tasks (PlanId,LearnerId,PathId,GroupId,LessonId,StudyDate,SortNo,BudgetMinutes,CancelledAt)
                VALUES (@plan,@learner,@path,@groupId,@secondLesson,@day,2,5,
                        CASE WHEN @scenario='check-in first' THEN @at END);
            IF @scenario='completion first'
                UPDATE study.StudyDays SET CheckedInAt=DATEADD(minute,1,@at)
                WHERE LearnerId=@learner AND StudyDate=@day;
            IF @scenario='wrong day'
            BEGIN
                SET @testing=1;
                UPDATE study.Tasks SET StudyDate=DATEADD(day,1,@day) WHERE PlanId=@plan;
                THROW 52205, N'The completed task moved to a different day.', 1;
            END;
            IF @scenario IN ('no check-in','no tasks','all cancelled','pending task','wrong points','late daily','early daily')
                SET @testing=1;
            INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points,AwardedAt)
            VALUES (@learner,@day,'Daily',CASE WHEN @scenario='wrong points' THEN 20 ELSE 15 END,
                CASE @scenario WHEN 'early daily' THEN DATEADD(day,-1,@at) WHEN 'late daily' THEN DATEADD(day,1,@at) ELSE DATEADD(minute,2,@at) END);
            IF @scenario IN ('duplicate daily','clear check-in','change paid tasks')
            BEGIN
                SET @testing=1;
                IF @scenario='clear check-in'
                    UPDATE study.StudyDays SET CheckedInAt=NULL WHERE LearnerId=@learner AND StudyDate=@day;
                ELSE IF @scenario='change paid tasks'
                    DELETE FROM study.Tasks WHERE PlanId=@plan;
                ELSE
                    INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points,AwardedAt) VALUES (@learner,@day,'Daily',15,DATEADD(minute,2,@at));
            END;

            INSERT study.Cards (LearnerId,CustomEn,CustomVi) VALUES (@learner,N'one',N'một');
            INSERT study.Reviews (CardId,RequestId,Rating,ReviewedAt,OldStage,NewStage,OldDueAt,NextDueAt,Algorithm)
            VALUES (SCOPE_IDENTITY(),NEWID(),CASE WHEN @scenario='review again' THEN 'Again' ELSE 'Good' END,
                    @at,0,1,CASE WHEN @scenario='review early' THEN DATEADD(hour,1,@at) ELSE @at END,
                    DATEADD(day,1,@at),'test');
            DECLARE @review bigint=SCOPE_IDENTITY();
            IF @scenario IN ('review early','review again','review owner') SET @testing=1;
            INSERT study.XpEvents (LearnerId,StudyDate,Kind,ReviewId,Points)
            VALUES (CASE WHEN @scenario='review owner' THEN @other ELSE @learner END,@day,'DueReview',@review,2);
            IF @scenario IN ('review history','transfer card')
            BEGIN
                SET @testing=1;
                IF @scenario='review history' UPDATE study.Reviews SET Rating='Again' WHERE Id=@review;
                ELSE UPDATE study.Cards SET LearnerId=@other WHERE Id=(SELECT CardId FROM study.Reviews WHERE Id=@review);
                THROW 52204, N'An awarded review was modified.', 1;
            END;
            IF @scenario='duplicate review'
            BEGIN
                SET @testing=1;
                INSERT study.XpEvents (LearnerId,StudyDate,Kind,ReviewId,Points)
                VALUES (@learner,@day,'DueReview',@review,2);
            END;

            IF @scenario IN ('wrong moderator','wrong owner','wrong period','partial reversal','no reason') SET @testing=1;
            INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points,OriginalGrantId,ModeratedBy,ModerationRequestId,ModerationReason)
            VALUES (CASE WHEN @scenario='wrong owner' THEN @other ELSE @learner END,
                    CASE WHEN @scenario='wrong period' THEN DATEADD(day,1,@day) ELSE @day END,
                    'Reversal',CASE WHEN @scenario='partial reversal' THEN -10 ELSE -20 END,@grantId,
                    CASE WHEN @scenario='wrong moderator' THEN @other ELSE @admin END,@request,
                    CASE WHEN @scenario='no reason' THEN N'   ' ELSE N'Correction' END);
            IF @scenario IN ('duplicate reversal','duplicate request','regrant')
            BEGIN
                SET @testing=1;
                IF @scenario='regrant'
                    INSERT study.XpEvents (LearnerId,StudyDate,Kind,LessonId,AttemptId,Points)
                    VALUES (@learner,@day,'Lesson',@lesson,@attempt,20);
                ELSE
                    INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points,OriginalGrantId,ModeratedBy,ModerationRequestId,ModerationReason)
                    VALUES (@learner,@day,'Reversal',CASE WHEN @scenario='duplicate request' THEN -10 ELSE -20 END,
                            CASE WHEN @scenario='duplicate request' THEN @perfectId ELSE @grantId END,
                            @admin,CASE WHEN @scenario='duplicate request' THEN @request ELSE NEWID() END,N'Correction');
            END;
            IF NOT EXISTS (SELECT 1 FROM study.vAccountLevels WHERE LearnerId=@learner AND TotalXp=27)
                OR (SELECT COUNT(*) FROM study.XpEvents WHERE LearnerId=@learner)<>5
                THROW 52202, N'Expected five events totalling 20 + 10 + 15 + 2 - 20 XP.', 1;
        END;
        IF @expected<>0 THROW 52203, N'The invalid operation unexpectedly succeeded.', 1;
        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        IF @testing=0 OR ERROR_NUMBER()<>@expected
        BEGIN
            PRINT CONCAT('Failed XP test: ',@scenario,', expected ',@expected);
            THROW;
        END;
    END CATCH;
    SET @n+=1;
END;
PRINT CONCAT('XP tests passed: ',@total);
