-- A finished plan is measured against the versions actually studied, including replacements.
CREATE VIEW study.PlanOutcomes AS
 SELECT DISTINCT t.PlanId,t.LearnerId,k.UnitId,k.Mode,k.VersionId,a.LessonId
 FROM study.Tasks t JOIN study.Attempts a ON a.Id=t.CompletedAttemptId AND a.LearnerId=t.LearnerId
 JOIN catalog.BlockKnowledge k ON k.VersionId=a.VersionId AND k.Mode=a.Mode AND k.Relation='Target'
 JOIN study.BlockResults r ON r.AttemptId=a.Id AND r.BlockId=k.BlockId AND r.DoneAt IS NOT NULL
 WHERE t.CancelledAt IS NULL;
GO
CREATE VIEW study.AssessmentEvidence AS
 SELECT p.Id PlanId,e.LearnerId,e.UnitId,e.Skill,e.AttemptId,e.BlockId,e.Outcome,e.VersionId,a.LessonId,
 ROW_NUMBER() OVER(PARTITION BY p.Id,e.UnitId,e.Skill,e.BlockId ORDER BY e.Id DESC) AS Latest
 FROM study.KnowledgeEvidence e JOIN study.Attempts a ON a.Id=e.AttemptId
 JOIN study.Plans p ON p.LearnerId=e.LearnerId AND p.CreatedAt<=a.StartedAt
 WHERE a.Intent='Test' AND a.State='Completed' AND a.ClassId IS NULL AND p.State='Finished'
 AND EXISTS(SELECT 1 FROM study.PlanOutcomes u WHERE u.PlanId=p.Id AND u.UnitId=e.UnitId)
 AND EXISTS(SELECT 1 FROM catalog.BlockKnowledge k WHERE k.BlockId=e.BlockId AND k.UnitId=e.UnitId AND k.Mode=a.Mode AND k.Relation='Target');
