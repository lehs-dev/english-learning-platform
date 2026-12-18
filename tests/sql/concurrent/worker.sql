-- The harness sets @scenario and @side for two independent SQL connections.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET LOCK_TIMEOUT 20000;
DECLARE @teacher uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle=N'parallel.teacher'),
        @learner uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle=N'parallel.learner'),
        @day date='20260518', @at datetime2(3)='20260518 10:10', @class bigint, @start datetime2(3);
INSERT dbo.TestWorkers VALUES (@scenario,@side,@@SPID);
DECLARE @limit datetime2=DATEADD(second,15,SYSUTCDATETIME());
WHILE (SELECT COUNT(*) FROM dbo.TestWorkers WHERE Scenario=@scenario)<2
BEGIN
    IF SYSUTCDATETIME()>@limit THROW 52601,'Second worker did not start.',1;
    WAITFOR DELAY '00:00:00.040';
END;

BEGIN TRANSACTION;
IF @scenario='class'
    SELECT @class=Id FROM classroom.Classes WITH (UPDLOCK,HOLDLOCK) WHERE TeacherId=@teacher;
ELSE
    SELECT @start=StartUtc FROM study.StudyDays WITH (UPDLOCK,HOLDLOCK)
    WHERE LearnerId=@learner AND StudyDate=@day;

-- Verify actual contention before allowing the first transaction to commit.
IF (@scenario='class' AND NOT EXISTS (SELECT 1 FROM classroom.ClassReviews WHERE ClassId=@class))
   OR (@scenario='day' AND NOT EXISTS (
        SELECT 1 FROM study.StudyDays WHERE LearnerId=@learner AND CheckedInAt IS NOT NULL
        UNION ALL SELECT 1 FROM study.Tasks WHERE LearnerId=@learner AND CompletedAttemptId IS NOT NULL))
BEGIN
    WHILE NOT EXISTS (
        SELECT 1 FROM sys.dm_exec_requests AS r JOIN dbo.TestWorkers AS w ON w.SessionId=r.session_id
        WHERE w.Scenario=@scenario AND w.Side<>@side AND r.blocking_session_id=@@SPID
    )
    BEGIN
        IF SYSUTCDATETIME()>@limit THROW 52602,'Expected real lock contention.',1;
        WAITFOR DELAY '00:00:00.040';
    END;
END;

IF @scenario='class'
BEGIN
    IF NOT EXISTS (SELECT 1 FROM classroom.ClassReviews WHERE ClassId=@class AND IsCurrent=1)
        INSERT classroom.ClassReviews (ClassId,TeacherId,RoundNo) VALUES (@class,@teacher,1);
END
ELSE
BEGIN
    IF @side=1
        UPDATE study.StudyDays SET CheckedInAt=@at WHERE LearnerId=@learner AND StudyDate=@day AND CheckedInAt IS NULL;
    ELSE
    BEGIN
        DECLARE @attempt bigint=(SELECT Id FROM study.Attempts WHERE LearnerId=@learner AND State='Active');
        UPDATE study.Attempts SET State='Completed',EndedAt=@at,UpdatedAt=@at WHERE Id=@attempt;
        UPDATE study.Tasks SET CompletedAttemptId=@attempt WHERE LearnerId=@learner AND StudyDate=@day;
    END;
    IF EXISTS (
        SELECT 1 FROM study.StudyDays AS d JOIN study.vDailyProgress AS p
        ON p.LearnerId=d.LearnerId AND p.StudyDate=d.StudyDate
        WHERE d.LearnerId=@learner AND d.StudyDate=@day AND d.CheckedInAt IS NOT NULL AND p.AllDone=1
    ) AND NOT EXISTS (
        SELECT 1 FROM study.XpEvents WHERE LearnerId=@learner AND StudyDate=@day AND Kind='Daily'
    )
        INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points,AwardedAt) VALUES (@learner,@day,'Daily',15,@at);
END;
COMMIT;
