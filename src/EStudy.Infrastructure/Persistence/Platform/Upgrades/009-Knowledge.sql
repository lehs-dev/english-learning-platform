CREATE TABLE catalog.KnowledgeUnits (
 Id bigint IDENTITY PRIMARY KEY, Label nvarchar(180) NOT NULL, Kind varchar(12) NOT NULL CHECK(Kind IN ('Grammar','Phrase','Sense','Sound')),
 SenseId bigint REFERENCES lex.Senses(Id), SoundId bigint REFERENCES lex.Sounds(Id),
 CONSTRAINT CK_KnowledgeSource CHECK((Kind='Sense' AND SenseId IS NOT NULL AND SoundId IS NULL) OR (Kind='Sound' AND SenseId IS NULL AND SoundId IS NOT NULL) OR (Kind IN ('Grammar','Phrase') AND SoundId IS NULL AND SenseId IS NULL)));
CREATE UNIQUE INDEX UX_KnowledgeSense ON catalog.KnowledgeUnits(SenseId) WHERE SenseId IS NOT NULL;
CREATE UNIQUE INDEX UX_KnowledgeSound ON catalog.KnowledgeUnits(SoundId) WHERE SoundId IS NOT NULL;
CREATE UNIQUE INDEX UX_KnowledgeLabel ON catalog.KnowledgeUnits(Kind,Label) WHERE SenseId IS NULL AND SoundId IS NULL;
CREATE TABLE catalog.KnowledgePrerequisites(UnitId bigint PRIMARY KEY REFERENCES catalog.KnowledgeUnits(Id),PrerequisiteId bigint NOT NULL REFERENCES catalog.KnowledgeUnits(Id),CHECK(PrerequisiteId<UnitId));
CREATE TABLE catalog.BlockKnowledge(
 BlockId bigint NOT NULL,VersionId bigint NOT NULL,UnitId bigint NOT NULL REFERENCES catalog.KnowledgeUnits(Id),
 Mode varchar(16) NOT NULL,Relation varchar(10) NOT NULL CHECK(Relation IN ('Target','Support','Mention')),ErrorPattern nvarchar(500),
 PRIMARY KEY(BlockId,Mode,UnitId),FOREIGN KEY(BlockId,VersionId) REFERENCES catalog.Blocks(Id,VersionId) ON DELETE CASCADE);
CREATE UNIQUE INDEX UX_BlockTarget ON catalog.BlockKnowledge(BlockId,Mode) WHERE Relation='Target';
CREATE INDEX IX_KnowledgeReuse ON catalog.BlockKnowledge(UnitId,Mode) INCLUDE(VersionId);
GO
CREATE TRIGGER catalog.TR_MappingDraft ON catalog.BlockKnowledge AFTER INSERT,UPDATE,DELETE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM (SELECT VersionId FROM inserted UNION SELECT VersionId FROM deleted) x JOIN catalog.LessonVersions v ON v.Id=x.VersionId WHERE v.State<>'Draft')
 THROW 51051,'Knowledge mappings require a draft.',1;
END;
GO
CREATE VIEW catalog.PathOutcomes AS
SELECT DISTINCT i.GroupId,g.PathId,i.LessonId,k.UnitId,k.Mode,k.VersionId
FROM catalog.PathItems i JOIN catalog.PathGroups g ON g.Id=i.GroupId
JOIN catalog.vAvailableLessons l ON l.LessonId=i.LessonId
JOIN catalog.BlockKnowledge k ON k.VersionId=l.VersionId AND k.Relation='Target';
