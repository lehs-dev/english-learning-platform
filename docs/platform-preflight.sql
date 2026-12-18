-- Run read-only on the selected HTTP database, with the app stopped.
IF OBJECT_ID('app.CommandReceipts') IS NULL THROW 52010,'Expected the PlatformV2 HTTP database.',1;
IF OBJECT_ID('app.SchemaVersions') IS NOT NULL EXEC(N'SELECT Name,Digest,AppliedAt FROM app.SchemaVersions ORDER BY Name');
SELECT AccountKind,State,COUNT_BIG(*) AS Accounts FROM app.Profiles GROUP BY AccountKind,State;
SELECT PermissionCode,COUNT_BIG(*) AS UsersWithPermission FROM app.vRolePermissions GROUP BY PermissionCode;
SELECT LearnerId,Kind,COUNT_BIG(*) AS Grants,SUM(CONVERT(bigint,Points)) AS NetPoints FROM study.XpEvents GROUP BY LearnerId,Kind ORDER BY LearnerId,Kind;
SELECT State,COUNT_BIG(*) AS Attempts FROM study.Attempts GROUP BY State;
SELECT COUNT_BIG(*) AS Drafts FROM catalog.Paths WHERE State='Draft';
SELECT c.Id,c.LearnerId,c.Stage,c.DueAt,c.IsPaused,COUNT_BIG(*) AS Copies,
 CASE WHEN u.UserId IS NULL THEN 'BlockedOwner' ELSE 'Ready' END AS SplitStatus
FROM study.Cards c JOIN study.DeckCards d ON d.CardId=c.Id
LEFT JOIN app.vActiveLearners u ON u.UserId=c.LearnerId
GROUP BY c.Id,c.LearnerId,c.Stage,c.DueAt,c.IsPaused,u.UserId HAVING COUNT_BIG(*)>1;
SELECT d.DeckId,s.EntryId,COUNT_BIG(*) AS DuplicateWords
FROM study.DeckCards d JOIN study.Cards c ON d.CardId=c.Id JOIN lex.Senses s ON s.Id=c.SenseId
GROUP BY d.DeckId,s.EntryId HAVING COUNT_BIG(*)>1;
SELECT t.Id AS UnavailableTask,t.PlanId,t.LessonId,t.StudyDate FROM study.Tasks t
WHERE t.CancelledAt IS NULL AND t.CompletedAttemptId IS NULL
AND NOT EXISTS(SELECT 1 FROM catalog.vAvailableLessons l WHERE l.LessonId=t.LessonId);
