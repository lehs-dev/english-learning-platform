SET NOCOUNT ON;
DECLARE @teacher uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle=N'parallel.teacher'),
        @learner uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle=N'parallel.learner');
IF (SELECT COUNT(*) FROM classroom.ClassReviews WHERE TeacherId=@teacher)<>1
    OR NOT EXISTS (SELECT 1 FROM classroom.vClassState WHERE TeacherId=@teacher AND EffectiveState='Pending')
    THROW 52603,'Concurrent submissions must create one pending round.',1;
IF (SELECT COUNT(*) FROM study.XpEvents WHERE LearnerId=@learner AND Kind='Daily' AND Points=15)<>1
    OR NOT EXISTS (SELECT 1 FROM study.vDailyProgress WHERE LearnerId=@learner AND TaskCount=1 AND AllDone=1)
    OR NOT EXISTS (SELECT 1 FROM study.StudyDays WHERE LearnerId=@learner AND CheckedInAt IS NOT NULL)
    THROW 52604,'Concurrent completion and check-in must produce one daily award.',1;
PRINT 'Two-connection checks passed: class submission, daily check-in and completion.';
DECLARE @other uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle=N'parallel.other');
IF NOT EXISTS (SELECT 1 FROM catalog.Paths p JOIN catalog.PathGroups g ON g.PathId=p.Id
    WHERE p.Code='parallel' AND p.State='Hidden' AND g.Title=N'English')
    OR NOT EXISTS (SELECT 1 FROM catalog.Topics a JOIN catalog.Topics b ON b.Id=a.ParentId
    WHERE a.Slug='race-parent' AND b.Slug='race-child' AND b.ParentId IS NULL)
    OR NOT EXISTS (SELECT 1 FROM social.Friendships WHERE RequestedBy=@learner AND State='Removed')
    OR EXISTS (SELECT 1 FROM social.Messages WHERE SenderId=@learner)
    OR NOT EXISTS (SELECT 1 FROM study.vDailyProgress WHERE LearnerId=@other AND AllDone=1)
    OR NOT EXISTS (SELECT 1 FROM study.XpEvents x JOIN study.StudyDays d
        ON d.LearnerId=x.LearnerId AND d.StudyDate=x.StudyDate
        WHERE x.LearnerId=@other AND x.Kind='Daily' AND d.CheckedInAt IS NOT NULL)
    THROW 52608,'Inconsistent state after simultaneous writes.',1;
PRINT 'Two-connection checks passed: path, topics, friendship, attempt, daily grant.';
