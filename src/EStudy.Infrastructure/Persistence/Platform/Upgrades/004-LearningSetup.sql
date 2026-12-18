ALTER TABLE app.Learners DROP CONSTRAINT CK_Learners_01;
ALTER TABLE app.Learners ALTER COLUMN CurrentLevel tinyint NULL;
ALTER TABLE app.Learners ALTER COLUMN TargetLevel tinyint NULL;
ALTER TABLE app.Learners ADD CONSTRAINT CK_Learners_01 CHECK (
(CurrentLevel IS NULL OR CurrentLevel BETWEEN 1 AND 6 AND TargetLevel IS NOT NULL) AND
(TargetLevel IS NULL OR TargetLevel BETWEEN ISNULL(CurrentLevel,1) AND 6));
