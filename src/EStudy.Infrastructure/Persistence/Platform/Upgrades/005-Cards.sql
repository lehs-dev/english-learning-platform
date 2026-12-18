-- Split a formerly shared schedule once. All historical reviews keep their source id.
ALTER TABLE study.DeckCards ADD WordId bigint NULL REFERENCES lex.Entries(Id);
DROP INDEX UX_Cards_01_LearnerId ON study.Cards;
CREATE TABLE study.SplitCards(DeckId bigint NOT NULL, OriginalCardId bigint NOT NULL, NewCardId bigint PRIMARY KEY);
GO
WITH copies AS (
 SELECT d.DeckId,c.*,ROW_NUMBER() OVER(PARTITION BY c.Id ORDER BY d.AddedAt,d.DeckId) AS N
 FROM study.DeckCards d JOIN study.Cards c ON c.Id=d.CardId
)
MERGE study.Cards AS target
USING (SELECT * FROM copies WHERE N>1) AS old
ON 1=0 WHEN NOT MATCHED THEN INSERT(LearnerId,SenseId,CustomEn,CustomVi,Stage,DueAt,LastReviewedAt,IsPaused,AddedAt)
 VALUES(old.LearnerId,old.SenseId,old.CustomEn,old.CustomVi,old.Stage,old.DueAt,old.LastReviewedAt,old.IsPaused,old.AddedAt)
OUTPUT old.DeckId,old.Id,inserted.Id INTO study.SplitCards;
UPDATE d SET CardId=m.NewCardId FROM study.DeckCards d JOIN study.SplitCards m ON d.CardId=m.OriginalCardId AND d.DeckId=m.DeckId;
UPDATE d SET WordId=s.EntryId FROM study.DeckCards d JOIN study.Cards c ON c.Id=d.CardId JOIN lex.Senses s ON s.Id=c.SenseId;
CREATE UNIQUE INDEX UX_WordInDeck ON study.DeckCards(DeckId,WordId) WHERE WordId IS NOT NULL;
CREATE UNIQUE INDEX UX_IndependentCard ON study.DeckCards(CardId);
GO
CREATE TRIGGER study.TR_CardEntry ON study.DeckCards AFTER INSERT,UPDATE AS
BEGIN
 SET NOCOUNT ON;
 UPDATE d SET WordId=s.EntryId FROM study.DeckCards d JOIN inserted i ON i.CardId=d.CardId JOIN study.Cards c ON c.Id=i.CardId
 LEFT JOIN lex.Senses s ON s.Id=c.SenseId WHERE ISNULL(i.WordId,0)<>ISNULL(s.EntryId,0);
END;
