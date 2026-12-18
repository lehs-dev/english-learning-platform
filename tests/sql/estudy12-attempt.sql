-- Each case runs on its own data. Authority changes below are interleaved writes, not a two-connection race.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF @@TRANCOUNT<>0 THROW 52400, 'Run attempt checks outside a transaction.', 1;

DECLARE @cases TABLE (n int IDENTITY PRIMARY KEY, scenario varchar(40), expected int);
INSERT @cases (scenario,expected) VALUES
    ('test result hint',51053), ('test result reveal',51053), ('class progression',0), ('join closed',51050), ('join suspended',51050),
    ('start paused',51051), ('start retired',51051), ('second open attempt',2601),
    ('change request',51052), ('move result',51053), ('paused result',51053),
    ('incomplete content',0), ('skip all',0), ('class mode',547), ('self mode',547), ('self manual',51049), ('blocked result',51053), ('blocked resume',51051),
    ('blocked restart',0), ('hidden lesson',51051), ('hidden class',51051),
    ('teacher suspended',51053), ('learner suspended',51051), ('enrollment removed',51053),
    ('closed attempt edit',51052), ('closed result edit',51053),
    ('self complete',0), ('self incomplete',51054),
    ('retry missed only',0), ('retry correct block',51053), ('retry wrong owner',547),
    ('receipt history',0), ('receipt reused',2627), ('receipt edited',51055), ('receipt wrong version',547),
    ('receipt no answer',547), ('receipt paused',51056), ('receipt test hint',51056),
    ('receipt test reveal',51056), ('receipt after complete',51056), ('receipt after abandon',51056);

DECLARE @n int=1, @total int=(SELECT COUNT(*) FROM @cases), @scenario varchar(40), @expected int;
WHILE @n<=@total
BEGIN
    SELECT @scenario=scenario,@expected=expected FROM @cases WHERE n=@n;
    DECLARE @testing bit=0;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @admin uniqueidentifier=NEWID(), @teacher uniqueidentifier=NEWID(),
                @linh uniqueidentifier=NEWID(), @minh uniqueidentifier=NEWID(),
                @class bigint=NULL, @self bit=IIF(@scenario LIKE 'self %',1,0);
        INSERT dbo.AspNetUsers (Id) VALUES (@admin),(@teacher),(@linh),(@minh);
        INSERT app.Profiles (UserId,Handle,PublicCode,DisplayName,AccountKind) VALUES
            (@admin,CONVERT(nvarchar(36),@admin),REPLACE(CONVERT(char(36),@admin),'-',''),N'Approver','Admin'),
            (@teacher,CONVERT(nvarchar(36),@teacher),REPLACE(CONVERT(char(36),@teacher),'-',''),N'Owner','Learner'),
            (@linh,CONVERT(nvarchar(36),@linh),REPLACE(CONVERT(char(36),@linh),'-',''),N'Linh','Learner'),
            (@minh,CONVERT(nvarchar(36),@minh),REPLACE(CONVERT(char(36),@minh),'-',''),N'Minh','Learner');
        INSERT app.Learners (UserId,CurrentLevel,TargetLevel,MinutesPerDay)
        VALUES (@linh,1,2,20),(@minh,1,2,20);

        IF @self=0
        BEGIN
            INSERT app.Teachers (UserId,Education) VALUES (@teacher,N'TESOL');
            UPDATE app.Teachers SET State='Active',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME() WHERE UserId=@teacher;
            INSERT catalog.Topics (Slug,Name) VALUES (CONVERT(varchar(36),@teacher),N'Travel');
            INSERT classroom.Classes (TeacherId,TopicId,Title,Description,MinLevel,MaxLevel)
            VALUES (@teacher,SCOPE_IDENTITY(),N'Travel English',N'Getting around',1,2);
            SET @class=SCOPE_IDENTITY();
            INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo) VALUES (@class,@teacher,1);
            UPDATE classroom.ClassReviews SET Outcome='Approved',DecidedBy=@admin,DecidedAt=SubmittedAt WHERE ClassId=@class;
            IF @scenario<>'join closed' UPDATE classroom.Classes SET Gate='Open' WHERE Id=@class;
            IF @scenario='join suspended' UPDATE app.Profiles SET State='Suspended' WHERE UserId=@minh;
            IF @scenario LIKE 'join %' SET @testing=1;
            INSERT classroom.Enrollments (ClassId,LearnerId) VALUES (@class,@linh),(@class,@minh);
            IF @testing=1 THROW 52401, 'Invalid class enrollment succeeded.', 1;
            UPDATE classroom.Classes SET Gate='Closed' WHERE Id=@class;
        END;

        DECLARE @author uniqueidentifier=IIF(@self=1,@admin,@teacher), @module varchar(12)=IIF(@self=1,'Video','Class');
        INSERT catalog.Assets (UploadedBy,Kind,Location,State,DurationMs)
        VALUES (@author,'Video',N'directions.mp4','Ready',30000);
        DECLARE @video bigint=SCOPE_IDENTITY();
        INSERT catalog.Lessons (Module,ClassId,SortNo,CreatedBy)
        VALUES (@module,@class,IIF(@self=1,NULL,1),@author);
        DECLARE @lesson bigint=SCOPE_IDENTITY(), @number int=1, @v1 bigint, @first bigint, @second bigint,
                @videoBlock bigint, @textBlock bigint, @quizBlock bigint, @extraQuiz bigint=NULL;
        WHILE @number<=IIF(@self=1,1,2)
        BEGIN
            INSERT catalog.LessonVersions (LessonId,VersionNo,Title,Cefr,Minutes,CompletionRule,CreatedBy)
            VALUES (@lesson,@number,N'Directions',1,5,IIF(@self=1 AND @scenario<>'self manual','AllRequired','Manual'),@author);
            DECLARE @version bigint=SCOPE_IDENTITY();
            INSERT catalog.Blocks (VersionId,SortNo,Kind,AssetId) VALUES (@version,1,'Video',@video);
            IF @number=1 SET @videoBlock=SCOPE_IDENTITY();
            INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@version,2,'Text',N'Ask for directions');
            IF @number=1 SET @textBlock=SCOPE_IDENTITY();
            INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@version,3,'Quiz',N'Which way?');
            SET @quizBlock=SCOPE_IDENTITY();
            INSERT catalog.Choices (BlockId,ChoiceNo,Label,IsCorrect)
            VALUES (@quizBlock,1,N'Left',IIF(@number=1,1,0)),(@quizBlock,2,N'Right',IIF(@number=1,0,1));
            IF @number=2 AND @scenario LIKE 'retry %'
            BEGIN
                INSERT catalog.Blocks (VersionId,SortNo,Kind,TextEn) VALUES (@version,4,'Quiz',N'Where?');
                SET @extraQuiz=SCOPE_IDENTITY();
                INSERT catalog.Choices (BlockId,ChoiceNo,Label,IsCorrect)
                VALUES (@extraQuiz,1,N'Here',1),(@extraQuiz,2,N'There',0);
            END;
            IF @number=2 UPDATE catalog.LessonVersions SET State='Retired' WHERE Id=@v1;
            IF @scenario='self manual' SET @testing=1;
            UPDATE catalog.LessonVersions SET State='Live',PublishedAt=CreatedAt,PublishedBy=@author WHERE Id=@version;

            -- Linh starts on v1 and pauses. Minh starts only after the answer changes on v2.
            IF @scenario IN ('class mode','self mode','start paused') OR (@number=2 AND @scenario IN ('start retired','second open attempt'))
                SET @testing=1;
            INSERT study.Attempts (LearnerId,LessonId,Module,ClassId,VersionId,RequestId,Mode,State,Intent)
            VALUES (IIF(@number=1 OR @scenario='second open attempt',@linh,@minh),@lesson,@module,@class,
                    IIF(@scenario='start retired' AND @number=2,@v1,@version),NEWID(),IIF(@scenario IN ('class mode','self mode'),'ViEn','Standard'),
                    IIF(@scenario='start paused','Paused','Active'),IIF(@scenario LIKE 'receipt test %' OR @scenario LIKE 'test result %','Test','Study'));
            IF @testing=1 THROW 52402, 'Invalid attempt start succeeded.', 1;
            IF @number=1
            BEGIN
                SET @first=SCOPE_IDENTITY();
                SET @v1=@version;
                IF @scenario<>'skip all' INSERT study.BlockResults (AttemptId,VersionId,BlockId,PositionMs,DoneAt)
                VALUES (@first,@v1,@videoBlock,30000,SYSUTCDATETIME());
                UPDATE study.Attempts SET State='Paused' WHERE Id=@first;
            END
            ELSE
            BEGIN
                SET @second=SCOPE_IDENTITY();
                INSERT study.BlockResults (AttemptId,VersionId,BlockId,ChoiceNo,IsCorrect,DoneAt)
                VALUES (@second,@version,@quizBlock,1,0,SYSUTCDATETIME());
                IF @extraQuiz IS NOT NULL
                    INSERT study.BlockResults (AttemptId,VersionId,BlockId,ChoiceNo,IsCorrect,DoneAt)
                    VALUES (@second,@version,@extraQuiz,1,1,SYSUTCDATETIME());
            END;
            SET @number+=1;
        END;

        IF @scenario LIKE 'test result %'
        BEGIN
            SET @testing=1;
            UPDATE study.BlockResults SET HintUsed=IIF(@scenario='test result hint',1,0),
                Revealed=IIF(@scenario='test result reveal',1,0) WHERE AttemptId=@second;
            THROW 52414, 'Test results recorded unauthorized assistance.', 1;
        END;
        IF @scenario LIKE 'receipt %'
        BEGIN
            INSERT study.AttemptActions (LearnerId,RequestKey,PayloadHash,AttemptId,VersionId,Kind,ResponseJson)
            VALUES (@minh,N'start-1',HASHBYTES('SHA2_256',N'start'),@second,@version,'Start',N'{}'),
                   (@minh,N'resume-1',HASHBYTES('SHA2_256',N'resume'),@second,@version,'Resume',N'{}');
            IF @scenario='receipt edited'
            BEGIN
                SET @testing=1;
                UPDATE study.AttemptActions SET ResponseJson=N'{"edited":true}' WHERE AttemptId=@second;
                THROW 52412, 'Existing command receipts changed.', 1;
            END;
            IF @scenario='receipt paused' UPDATE study.Attempts SET State='Paused' WHERE Id=@second;
            IF @scenario NOT IN ('receipt history','receipt after complete','receipt after abandon') SET @testing=1;
            DECLARE @action varchar(16)=CASE @scenario WHEN 'receipt test hint' THEN 'Hint'
                WHEN 'receipt test reveal' THEN 'Reveal' ELSE 'Answer' END;
            INSERT study.AttemptActions (LearnerId,RequestKey,PayloadHash,AttemptId,VersionId,Kind,BlockId,AnswerJson,ResponseJson)
            VALUES (@minh,IIF(@scenario='receipt reused',N'start-1',N'answer-1'),HASHBYTES('SHA2_256',N'answer'),
                    @second,@version,@action,IIF(@scenario='receipt wrong version',@textBlock,@quizBlock),
                    IIF(@action='Answer' AND @scenario<>'receipt no answer',N'{"choice":1}',NULL),N'{"correct":false}');
            IF @testing=1 THROW 52413, 'Invalid answer or assistance receipt succeeded.', 1;
        END;
        IF @scenario IN ('blocked restart','blocked resume')
            UPDATE catalog.LessonVersions SET State='Blocked' WHERE Id=@v1;
        IF @scenario='blocked restart'
        BEGIN
            UPDATE study.Attempts SET State='Abandoned',EndedAt=SYSUTCDATETIME() WHERE Id=@first;
            INSERT study.AttemptActions (LearnerId,RequestKey,PayloadHash,AttemptId,VersionId,Kind,ResponseJson)
            VALUES (@linh,N'abandon',HASHBYTES('SHA2_256',N'abandon'),@first,@v1,'Abandon',N'{}');
            INSERT study.Attempts (LearnerId,LessonId,Module,ClassId,VersionId,RequestId,Mode)
            VALUES (@linh,@lesson,@module,@class,@version,NEWID(),'Standard');
            IF NOT EXISTS (SELECT 1 FROM study.Attempts WHERE LearnerId=@linh AND State='Active' AND VersionId=@version)
                OR NOT EXISTS (SELECT 1 FROM study.Attempts a JOIN study.BlockResults b ON b.AttemptId=a.Id
                    WHERE a.Id=@first AND a.State='Abandoned' AND b.VersionId=@v1 AND b.PositionMs=30000)
                THROW 52403, 'Restart must preserve the original blocked attempt and its progress.', 1;
        END
        ELSE
        BEGIN
            IF @scenario='blocked resume' SET @testing=1;
            IF @scenario<>'paused result' UPDATE study.Attempts SET State='Active' WHERE Id=@first;
            IF @testing=1 THROW 52404, 'A blocked attempt resumed.', 1;

            -- Recheck authority after the attempt has opened and before recording or finalizing results.
            IF @scenario='blocked result' UPDATE catalog.LessonVersions SET State='Blocked' WHERE Id=@v1;
            IF @scenario='teacher suspended'
                UPDATE app.Teachers SET State='Suspended',Reason=N'Review',DecidedBy=@admin,DecidedAt=SYSUTCDATETIME()
                WHERE UserId=@teacher;
            IF @scenario='enrollment removed'
                UPDATE classroom.Enrollments SET State='Removed',EndedAt=JoinedAt WHERE ClassId=@class AND LearnerId=@linh;
            IF @scenario IN ('teacher suspended','enrollment removed','paused result','blocked result','move result','change request')
            BEGIN
                SET @testing=1;
                IF @scenario='change request' UPDATE study.Attempts SET RequestId=NEWID() WHERE Id=@first;
                ELSE IF @scenario='move result' UPDATE study.BlockResults SET BlockId=@textBlock WHERE AttemptId=@first;
                ELSE UPDATE study.BlockResults SET PositionMs=29000 WHERE AttemptId=@first;
                THROW 52405, 'A prohibited progress change succeeded.', 1;
            END;

            IF @scenario NOT IN ('incomplete content','skip all')
                INSERT study.BlockResults (AttemptId,VersionId,BlockId,DoneAt)
                VALUES (@first,@v1,@textBlock,SYSUTCDATETIME());
            IF @scenario='self complete'
                INSERT study.BlockResults (AttemptId,VersionId,BlockId,ChoiceNo,IsCorrect,DoneAt)
                VALUES (@first,@v1,@quizBlock,1,1,SYSUTCDATETIME());
            IF @scenario='hidden class' UPDATE classroom.Classes SET Gate='Hidden' WHERE Id=@class;
            IF @scenario='hidden lesson' UPDATE catalog.Lessons SET Visibility='Hidden' WHERE Id=@lesson;
            IF @scenario='learner suspended' UPDATE app.Profiles SET State='Suspended' WHERE UserId=@linh;
            IF @scenario IN ('hidden class','hidden lesson','learner suspended','self incomplete')
                SET @testing=1;
            UPDATE study.Attempts SET State='Completed',EndedAt=SYSUTCDATETIME() WHERE Id=@first;
            IF @testing=1 THROW 52406, 'An unauthorized or incomplete attempt finished.', 1;
            IF @self=0
            BEGIN
                IF @scenario='receipt after abandon'
                BEGIN
                    UPDATE study.Attempts SET State='Abandoned',EndedAt=SYSUTCDATETIME() WHERE Id=@second;
                    SET @testing=1;
                    INSERT study.AttemptActions (LearnerId,RequestKey,PayloadHash,AttemptId,VersionId,Kind,ResponseJson)
                    VALUES (@minh,N'finish',HASHBYTES('SHA2_256',N'finish'),@second,@version,'Complete',N'{}');
                    THROW 52414, 'An abandoned attempt accepted a completion receipt.', 1;
                END;
                UPDATE study.Attempts SET State='Completed',EndedAt=SYSUTCDATETIME()
                WHERE Id=@second;
                IF NOT EXISTS (SELECT 1 FROM study.vAttemptReadiness WHERE AttemptId=@first
                    AND ContentDone=CASE @scenario WHEN 'skip all' THEN 0 WHEN 'incomplete content' THEN 1 ELSE 2 END AND QuizDone=0 AND CanComplete=1)
                    OR NOT EXISTS (SELECT 1 FROM study.vAttemptReadiness WHERE AttemptId=@second
                    AND ContentDone=0 AND QuizDone=IIF(@extraQuiz IS NULL,1,2) AND CanComplete=1)
                    OR (SELECT COUNT(*) FROM study.vLessonProgress WHERE LessonId=@lesson AND ProgressState='Completed')<>2
                    THROW 52407, 'Both content and an answered but incorrect quiz must permit completion.', 1;
            END;
            IF @scenario LIKE 'retry %'
            BEGIN
                IF @scenario='retry wrong owner' SET @testing=1;
                INSERT study.Attempts (LearnerId,LessonId,Module,ClassId,VersionId,RequestId,Mode,Intent,RetryOfId)
                VALUES (IIF(@scenario='retry wrong owner',@linh,@minh),@lesson,@module,@class,@version,
                        NEWID(),'Standard','Practice',@second);
                DECLARE @retry bigint=SCOPE_IDENTITY();
                IF NOT EXISTS (SELECT 1 FROM study.vAttemptReadiness WHERE AttemptId=@retry
                    AND RequiredCount=0 AND QuizCount=1 AND QuizDone=0 AND CanComplete=1)
                    OR NOT EXISTS (SELECT 1 FROM study.vLessonProgress WHERE LearnerId=@minh
                        AND LessonId=@lesson AND OpenAttemptId=@retry AND BestScore IS NULL)
                    THROW 52409, 'Retry must select only the one missed quiz out of two.', 1;
                IF @scenario='retry correct block' SET @testing=1;
                INSERT study.BlockResults (AttemptId,VersionId,BlockId,ChoiceNo,IsCorrect,DoneAt)
                VALUES (@retry,@version,IIF(@scenario='retry correct block',@extraQuiz,@quizBlock),2,1,SYSUTCDATETIME());
                IF @testing=1 THROW 52410, 'Invalid retry or result succeeded.', 1;
                UPDATE study.Attempts SET State='Completed',EndedAt=SYSUTCDATETIME() WHERE Id=@retry;
                IF NOT EXISTS (SELECT 1 FROM study.vLessonProgress WHERE LearnerId=@minh AND LessonId=@lesson AND BestScore IS NULL)
                    THROW 52411, 'Class practice generated a final score.', 1;
            END;
            IF @scenario IN ('receipt history','receipt after complete')
            BEGIN
                IF @scenario='receipt after complete' SET @testing=1;
                INSERT study.AttemptActions (LearnerId,RequestKey,PayloadHash,AttemptId,VersionId,Kind,ResponseJson)
                VALUES (@minh,N'finish',HASHBYTES('SHA2_256',N'finish'),@second,@version,
                        IIF(@scenario='receipt after complete','Progress','Complete'),N'{}');
                IF (SELECT COUNT(*) FROM study.AttemptActions WHERE AttemptId=@second)<>4
                    THROW 52415, 'Start, resume, answer and completion receipts must coexist for one attempt.', 1;
            END;
            IF @scenario LIKE 'closed %' SET @testing=1;
            IF @scenario='closed attempt edit' UPDATE study.Attempts SET CursorNo=2 WHERE Id=@second;
            IF @scenario='closed result edit' UPDATE study.BlockResults SET ChoiceNo=2 WHERE AttemptId=@second;
        END;
        IF @expected<>0 THROW 52408, 'Invalid operation unexpectedly succeeded.', 1;
        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        IF @testing=0 OR ERROR_NUMBER()<>@expected
        BEGIN
            PRINT CONCAT('Failed attempt test: ',@scenario,', expected ',@expected);
            THROW;
        END;
    END CATCH;
    SET @n+=1;
END;
PRINT CONCAT('Attempt tests passed: ',@total);
