CREATE TABLE study.SkippedSuggestions(
 LearnerId uniqueidentifier NOT NULL REFERENCES app.Learners(UserId),
 UnitId bigint NOT NULL REFERENCES catalog.KnowledgeUnits(Id),
 StudyDate date NOT NULL, PRIMARY KEY(LearnerId,StudyDate,UnitId));
