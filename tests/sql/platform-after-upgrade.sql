IF (SELECT COUNT(*) FROM study.Cards)<>2 OR (SELECT COUNT(*) FROM study.SplitCards)<>1
 OR (SELECT COUNT(DISTINCT CardId) FROM study.DeckCards)<>2
 OR (SELECT COUNT(*) FROM study.Reviews)<>1
 OR NOT EXISTS(SELECT 1 FROM study.Reviews r JOIN study.SplitCards c ON r.CardId=c.OriginalCardId)
 OR EXISTS(SELECT 1 FROM study.Cards WHERE IsPaused<>1 OR Stage<>2 OR DueAt<>'20261204' OR LastReviewedAt<>'20261201')
 THROW 52001,'Legacy card ownership, history or schedule changed.',1;
IF (SELECT COUNT(*) FROM study.XpEvents)<>1 OR (SELECT SUM(Points) FROM study.XpEvents)<>15
 OR NOT EXISTS(SELECT 1 FROM app.Learners WHERE CurrentLevel=2 AND TargetLevel=3 AND MinutesPerDay=30)
 OR EXISTS(SELECT 1 FROM study.KnowledgeEvidence) OR EXISTS(SELECT 1 FROM app.WorkspaceUsers)
 THROW 52002,'Unexpected XP, profile or evidence after upgrade.',1;
