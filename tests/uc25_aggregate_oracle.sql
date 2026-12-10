-- UC-25 independent SQL Server oracle. Synthetic normalized fixture only.
-- Run with sqlcmd -b in an isolated DB; no production tables or writes.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Start datetime2(0) = '20261101', @End datetime2(0) = '20261201';
CREATE TABLE #Versions (VersionId int PRIMARY KEY);
CREATE TABLE #Sessions (
    SessionId int PRIMARY KEY, VersionId int NOT NULL, LearnerKey int NOT NULL,
    StartedAt datetime2(0) NOT NULL, CompletedAt datetime2(0) NULL
);
CREATE TABLE #StartKeys (SessionId int NOT NULL, RequestKey int PRIMARY KEY);
CREATE TABLE #Attempts (
    SessionId int NOT NULL, ExerciseId int NOT NULL, AttemptNumber int NOT NULL,
    IsFinal bit NOT NULL, IsGraded bit NOT NULL, IsCorrect bit NULL, OccurredAt datetime2(0) NOT NULL,
    PRIMARY KEY (SessionId, ExerciseId, AttemptNumber)
);
INSERT #Versions VALUES (1),(2),(3);
-- Five distinct learners, seven sessions (five completed within the window).
-- Explicit retake is a new session; resume keys do not create a new session.
INSERT #Sessions VALUES
 (1,1,1,'20261101','20261102'), (2,1,2,'20261103','20261104'),
 (3,1,3,'20261103','20261104'), (4,1,4,'20261103','20261104'),
 (5,1,5,'20261103','20261104'), (6,1,1,'20261105',NULL),
 (7,1,2,'20261130','20261201'),
 (8,1,6,'20261031','20261101'), (9,1,7,'20261201','20261202'),
 (10,2,1,'20261103','20261104'), (11,2,2,'20261103','20261104'),
 (12,2,3,'20261103','20261104'), (13,2,4,'20261103','20261104'),
 (14,2,4,'20261104','20261105');
INSERT #StartKeys VALUES (1,100),(1,101),(1,102),(2,103),(6,104);
-- correct -> wrong; wrong -> correct; no first/best, no pending/ungraded,
-- no answers from sessions outside the completed cohort.
INSERT #Attempts VALUES
 (1,1,1,1,1,1,'20261101'),(1,1,2,1,1,0,'20261102'),
 (1,2,1,1,1,1,'20261102'),
 (2,1,1,1,1,0,'20261103'),(2,1,2,1,1,1,'20261104'),
 (3,1,1,1,1,0,'20261104'),(4,1,1,1,1,1,'20261104'),
 (5,1,1,1,1,1,'20261104'),
 (5,2,1,0,1,NULL,'20261104'),(5,3,1,1,0,NULL,'20261104'),
 (6,1,1,1,1,0,'20261105'),(7,1,1,1,1,0,'20261130'),
 (8,1,1,1,1,0,'20261101'),(9,1,1,1,1,0,'20261201'),
 (10,1,1,1,1,0,'20261104'),(11,1,1,1,1,1,'20261104'),
 (12,1,1,1,1,1,'20261104'),(13,1,1,1,1,1,'20261104'),
 (14,1,1,1,1,1,'20261105');

-- Reference query: group at session grain before joining attempt grain.
-- The eventual production adapter must use the committed accepted-submission
-- invariant/relationship, not assume these fixture column names.
;WITH Cohort AS (
    SELECT SessionId, VersionId, LearnerKey, CompletedAt
    FROM #Sessions WHERE StartedAt >= @Start AND StartedAt < @End
), SessionCounts AS (
    SELECT VersionId, COUNT_BIG(*) AS Started,
        COUNT_BIG(CASE WHEN CompletedAt < @End THEN 1 END) AS Completed,
        COUNT_BIG(DISTINCT LearnerKey) AS CompletionLearners
    FROM Cohort GROUP BY VersionId
), RankedFinal AS (
    SELECT c.VersionId, c.LearnerKey, a.IsGraded, a.IsCorrect,
        ROW_NUMBER() OVER (PARTITION BY a.SessionId, a.ExerciseId ORDER BY a.AttemptNumber DESC) AS rn
    FROM Cohort c JOIN #Attempts a ON a.SessionId = c.SessionId
    WHERE c.CompletedAt < @End AND a.IsFinal = 1 AND a.OccurredAt <= c.CompletedAt
), ErrorCounts AS (
    SELECT VersionId, COUNT_BIG(*) AS Graded,
        COUNT_BIG(CASE WHEN IsCorrect = 0 THEN 1 END) AS Incorrect,
        COUNT_BIG(DISTINCT LearnerKey) AS ErrorLearners
    FROM RankedFinal WHERE rn = 1 AND IsGraded = 1 AND IsCorrect IS NOT NULL
    GROUP BY VersionId
)
SELECT v.VersionId, COALESCE(s.Started,0) AS Started, COALESCE(s.Completed,0) AS Completed,
    COALESCE(s.CompletionLearners,0) AS CompletionLearners,
    COALESCE(e.Graded,0) AS Graded, COALESCE(e.Incorrect,0) AS Incorrect,
    COALESCE(e.ErrorLearners,0) AS ErrorLearners
INTO #Actual
FROM #Versions v LEFT JOIN SessionCounts s ON s.VersionId=v.VersionId
LEFT JOIN ErrorCounts e ON e.VersionId=v.VersionId;

CREATE TABLE #Expected (VersionId int, Started bigint, Completed bigint,
    CompletionLearners bigint, Graded bigint, Incorrect bigint, ErrorLearners bigint);
INSERT #Expected VALUES (1,7,5,5,6,2,5), (2,5,5,4,5,1,4), (3,0,0,0,0,0,0);
IF EXISTS (SELECT * FROM #Actual EXCEPT SELECT * FROM #Expected)
    OR EXISTS (SELECT * FROM #Expected EXCEPT SELECT * FROM #Actual)
    THROW 51000, 'UC-25 independent aggregate counts mismatch', 1;

SELECT VersionId, CASE WHEN CompletionLearners >= 5 AND ErrorLearners >= 5
    THEN CAST(100.0 * Completed / NULLIF(Started,0) AS decimal(5,2)) END AS CompletionRate,
    CASE WHEN CompletionLearners >= 5 AND ErrorLearners >= 5
    THEN CAST(100.0 * Incorrect / NULLIF(Graded,0) AS decimal(5,2)) END AS ErrorRate
INTO #Rates FROM #Actual;
IF NOT EXISTS (SELECT 1 FROM #Rates WHERE VersionId=1 AND CompletionRate=71.43 AND ErrorRate=33.33)
    OR EXISTS (SELECT 1 FROM #Rates WHERE VersionId IN (2,3) AND (CompletionRate IS NOT NULL OR ErrorRate IS NOT NULL))
    THROW 51001, 'UC-25 independent rate or suppression mismatch', 1;
SELECT * FROM #Actual ORDER BY VersionId;
SELECT * FROM #Rates ORDER BY VersionId;
PRINT 'UC-25 independent SQL fixture passed';
