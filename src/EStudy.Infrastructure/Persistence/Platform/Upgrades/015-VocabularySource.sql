-- Keep the source cells for editorial review. Previously imported labels stay usable.
ALTER TABLE lex.ImportRows ADD Source nvarchar(max) NULL;
GO
ALTER TABLE lex.ImportRows ADD CONSTRAINT CK_ImportRows_Source CHECK (ISJSON(Source)=1 OR Source IS NULL);
