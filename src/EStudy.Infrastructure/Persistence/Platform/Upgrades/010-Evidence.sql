CREATE TABLE study.KnowledgeEvidence(
 Id bigint IDENTITY PRIMARY KEY,LearnerId uniqueidentifier NOT NULL REFERENCES app.Learners(UserId),
 UnitId bigint NOT NULL REFERENCES catalog.KnowledgeUnits(Id), Skill varchar(24) NOT NULL,
 AttemptId bigint NULL,VersionId bigint NULL,BlockId bigint NULL,ReviewId bigint NULL REFERENCES study.Reviews(Id),
 Outcome varchar(16) NOT NULL CHECK(Outcome IN('Seen','Assisted','Miss','Correct','Practice','Again','Hard','Good','Easy')),
 OccurredAt datetime2(3) NOT NULL,StudyDate date NOT NULL,PolicyVersion int NOT NULL DEFAULT 1,
 FOREIGN KEY(AttemptId,LearnerId,VersionId) REFERENCES study.Attempts(Id,LearnerId,VersionId),
 FOREIGN KEY(AttemptId,BlockId) REFERENCES study.BlockResults(AttemptId,BlockId),
 CHECK((AttemptId IS NOT NULL AND VersionId IS NOT NULL AND BlockId IS NOT NULL AND ReviewId IS NULL)
 OR (AttemptId IS NULL AND ReviewId IS NOT NULL AND BlockId IS NULL AND VersionId IS NULL)));
CREATE UNIQUE INDEX UX_SourceBlock ON study.KnowledgeEvidence(AttemptId,BlockId,UnitId,Skill) WHERE AttemptId IS NOT NULL;
CREATE UNIQUE INDEX UX_SourceReview ON study.KnowledgeEvidence(ReviewId,UnitId,Skill) WHERE ReviewId IS NOT NULL;
CREATE INDEX IX_EvidenceOwner ON study.KnowledgeEvidence(LearnerId,UnitId,Skill,Id);
CREATE TABLE study.KnowledgeStates(
 LearnerId uniqueidentifier NOT NULL REFERENCES app.Learners(UserId),UnitId bigint NOT NULL REFERENCES catalog.KnowledgeUnits(Id),Skill varchar(24) NOT NULL,
 Stage varchar(20) NOT NULL,Correct int NOT NULL,Misses int NOT NULL,DistinctDays int NOT NULL,NextReview date NOT NULL,LastSeen date NOT NULL,LastOutcome varchar(16) NOT NULL,PolicyVersion int NOT NULL DEFAULT 1,
 PRIMARY KEY (LearnerId,UnitId,Skill));
CREATE INDEX IX_ReviewDue ON study.KnowledgeStates(LearnerId,NextReview);
