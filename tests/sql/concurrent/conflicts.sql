-- The first transaction holds the resource while the second connection attempts an invalid write.
SET XACT_ABORT ON;
SET NOCOUNT ON;
SET LOCK_TIMEOUT 20000;
DECLARE @learner uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle=N'parallel.learner'),
        @other uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle=N'parallel.other'),
        @limit datetime2=DATEADD(second,15,SYSUTCDATETIME()),
        @day date='20260518', @path bigint, @first bigint, @second bigint, @attempt bigint;

IF @scenario='path' SELECT @path=Id FROM catalog.Paths WHERE Code='parallel';
IF @scenario='topics'
BEGIN
    SELECT @first=Id FROM catalog.Topics WHERE Slug='race-parent';
    SELECT @second=Id FROM catalog.Topics WHERE Slug='race-child';
END;
IF @scenario='task' SELECT @attempt=Id FROM study.Attempts WHERE LearnerId=@other;

IF @side=1
BEGIN
    BEGIN TRANSACTION;
    IF @scenario='path' UPDATE catalog.Paths SET State='Hidden' WHERE Id=@path;
    IF @scenario='topics' UPDATE catalog.Topics SET ParentId=@second WHERE Id=@first;
    IF @scenario='social' UPDATE social.Friendships SET State='Removed' WHERE RequestedBy=@learner;
    IF @scenario='task' UPDATE study.Tasks SET CompletedAttemptId=@attempt WHERE LearnerId=@other;
    IF @scenario='xp' INSERT study.XpEvents (LearnerId,StudyDate,Kind,Points,AwardedAt) VALUES (@other,@day,'Daily',15,'20260518 10:01');
    INSERT dbo.TestWorkers VALUES (@scenario,@side,@@SPID);
    WHILE NOT EXISTS (SELECT 1 FROM sys.dm_exec_requests WHERE blocking_session_id=@@SPID)
    BEGIN
        IF SYSUTCDATETIME()>@limit THROW 52605,'The conflicting write never waited on a lock.',1;
        WAITFOR DELAY '00:00:00.040';
    END;
    COMMIT;
    RETURN;
END;

-- Only the test barrier can see uncommitted data. Business tables still use READ COMMITTED.
WHILE NOT EXISTS (SELECT 1 FROM dbo.TestWorkers WITH (READUNCOMMITTED) WHERE Scenario=@scenario AND Side=1)
BEGIN
    IF SYSUTCDATETIME()>@limit THROW 52606,'Missing synchronization signal.',1;
    WAITFOR DELAY '00:00:00.040';
END;
DECLARE @expected int=CASE @scenario WHEN 'path' THEN 51018 WHEN 'topics' THEN 51010
    WHEN 'social' THEN 51011 WHEN 'task' THEN 51013 WHEN 'xp' THEN 51021 END;
BEGIN TRY
    IF @scenario='path' UPDATE catalog.PathGroups SET Title=N'Changed' WHERE PathId=@path;
    IF @scenario='topics' UPDATE catalog.Topics SET ParentId=@first WHERE Id=@second;
    IF @scenario='social'
        INSERT social.Messages (LowId,HighId,SenderId,ClientId,Body)
        VALUES (IIF(@learner<@other,@learner,@other),IIF(@learner<@other,@other,@learner),@learner,NEWID(),N'Hello');
    IF @scenario='task' UPDATE study.Attempts SET State='Active',EndedAt=NULL WHERE Id=@attempt;
    IF @scenario='xp' UPDATE study.StudyDays SET CheckedInAt=NULL WHERE LearnerId=@other AND StudyDate=@day;
    THROW 52607,'The conflicting write unexpectedly succeeded.',1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>@expected THROW;
END CATCH;
