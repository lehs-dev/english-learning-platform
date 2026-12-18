ALTER TABLE study.Tasks ADD ReplacesTaskId bigint NULL REFERENCES study.Tasks(Id), SourceLessonId bigint NULL,
    Resolution varchar(10) NULL CHECK (Resolution IN ('Replaced','Exempt'));
GO
ALTER TABLE study.Tasks ADD PathLessonId AS ISNULL(SourceLessonId,LessonId) PERSISTED;
GO
ALTER TABLE study.Tasks DROP CONSTRAINT UQ_Tasks_01,UQ_Tasks_02,FK_Tasks_04_PathItems;
ALTER TABLE study.Tasks ADD CONSTRAINT FK_TaskOrigin FOREIGN KEY(GroupId,PathLessonId) REFERENCES catalog.PathItems(GroupId,LessonId),
    CONSTRAINT FK_TaskLesson FOREIGN KEY (LessonId) REFERENCES catalog.Lessons(Id),
    CONSTRAINT CK_TaskReplacement CHECK ((ReplacesTaskId IS NULL AND SourceLessonId IS NULL OR ReplacesTaskId IS NOT NULL AND SourceLessonId IS NOT NULL AND ReplacesTaskId<Id)
      AND (Resolution IS NULL OR CancelledAt IS NOT NULL));
CREATE UNIQUE INDEX UX_TaskSlot ON study.Tasks(PlanId,StudyDate,SortNo) WHERE CancelledAt IS NULL;
CREATE UNIQUE INDEX UX_TaskLesson ON study.Tasks(PlanId,StudyDate,LessonId) WHERE CancelledAt IS NULL;
CREATE UNIQUE INDEX UX_TaskReplacement ON study.Tasks(ReplacesTaskId) WHERE ReplacesTaskId IS NOT NULL;
GO
CREATE TRIGGER study.TR_TaskReplacement ON study.Tasks AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 IF EXISTS(SELECT 1 FROM inserted i JOIN study.Tasks t ON t.Id=i.ReplacesTaskId JOIN catalog.Lessons l ON l.Id=i.LessonId
 WHERE i.PlanId<>t.PlanId OR t.StudyDate<>i.StudyDate OR t.SortNo<>i.SortNo OR t.GroupId<>i.GroupId OR t.PathLessonId<>i.PathLessonId
 OR ISNULL(t.Resolution,'')<>'Replaced' OR t.CancelledAt IS NULL OR t.LessonId=i.LessonId OR l.ClassId IS NOT NULL)
 THROW 51031,'Invalid task replacement',1;
END;
