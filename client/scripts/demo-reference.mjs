// Development only. Writes SQL to stdout for an empty demo dictionary.
// No learner, grade or progress rows. Audio is bundled in this repo.
import { readFileSync } from 'node:fs';
const wave = id =>
  readFileSync(
    new URL('../public/media/speech/' + id + '.wav', import.meta.url)
  ).toString('hex');
console.log(`
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DECLARE @admin uniqueidentifier=(SELECT UserId FROM app.Profiles WHERE Handle='admin' AND AccountKind='Admin');
IF @admin IS NULL OR EXISTS(SELECT 1 FROM lex.Sounds) OR EXISTS(SELECT 1 FROM lex.Entries WHERE Headword IN ('ship','sheep','write','writer','rewrite'))
 THROW 51000, 'Use an initialized demo database without these entries',1;
DECLARE @ship bigint,@sheep bigint;
`);
for (const [name, id] of [
  ['ship', 21],
  ['sheep', 18],
]) {
  const bytes = wave(id);
  const offset = bytes.indexOf('64617461') / 2;
  const wav = Buffer.from(bytes, 'hex');
  const duration = Math.round(
    (1000 * wav.readUInt32LE(offset + 4)) / wav.readUInt32LE(28)
  );
  console.log(`
INSERT catalog.Assets(UploadedBy,Kind,Location,State,DurationMs)
 VALUES(@admin,'Audio','Dictionary/demo-${name}.wav','Ready',${duration});
SET @${name}=SCOPE_IDENTITY();
INSERT catalog.Uploads(AssetId,Mime,Bytes) VALUES(@${name},'audio/wav',CAST(0x AS varbinary(max))+
0x${bytes.match(/.{1,1000}/g).join('+\n0x')});`);
}
console.log(`
INSERT lex.Entries(Headword,PartOfSpeech,EditedBy,AudioUsId,IpaUs,FamilyKey,PastSimple,PastParticiple) VALUES
 ('ship','noun',@admin,@ship,N'/ʃɪp/',NULL,NULL,NULL),
 ('sheep','noun',@admin,@sheep,N'/ʃiːp/',NULL,NULL,NULL),
 ('write','verb',@admin,NULL,N'/raɪt/','write','wrote','written'),
 ('writer','noun',@admin,NULL,N'/ˈraɪtər/','write',NULL,NULL),
 ('rewrite','verb',@admin,NULL,N'/ˌriːˈraɪt/','write','rewrote','rewritten');
INSERT lex.Senses(EntryId,SenseNo,Cefr,MeaningVi)
 SELECT Id,1,1,CASE Headword WHEN 'ship' THEN N'tàu thủy' WHEN 'sheep' THEN N'con cừu' WHEN 'write' THEN N'viết' WHEN 'rewrite' THEN N'viết lại' ELSE N'nhà văn' END FROM lex.Entries
 WHERE Headword IN ('ship','sheep','write','writer','rewrite');
INSERT lex.Usages(SenseId,Kind,TextEn,TextVi,SortNo)
 SELECT s.Id,u.Kind,u.En,u.Vi,1 FROM lex.Entries e JOIN lex.Senses s ON e.Id=s.EntryId CROSS JOIN
 (VALUES ('Example','I write to Mai every week.',N'Tôi viết thư cho Mai mỗi tuần.'),('Collocation','write a letter',N'viết thư')) u(Kind,En,Vi) WHERE e.Headword='write';
INSERT lex.Affixes(Kind,Form,MeaningVi) VALUES ('Suffix','-er',N'người thực hiện hành động'),('Prefix','re-',N'lại, một lần nữa');
INSERT lex.EntryAffixes(EntryId,AffixId,SortNo) SELECT e.Id,a.Id,1 FROM lex.Entries e CROSS JOIN lex.Affixes a WHERE (e.Headword='writer' AND a.Form='-er') OR (e.Headword='rewrite' AND a.Form='re-');
UPDATE lex.Entries SET State='Live' WHERE Headword IN ('ship','sheep','write','writer','rewrite');
INSERT lex.Sounds(Accent,Symbol,Category,GridRow,GridCol,GuideVi,AudioId,ExampleSenseId)
 SELECT v.Accent,CASE WHEN Headword='ship' THEN N'ɪ' ELSE N'iː' END,N'Nguyên âm',1,
 CASE WHEN Headword='ship' THEN 1 ELSE 2 END,
 CASE WHEN Headword='ship' THEN N'Thả lỏng môi, phát âm ngắn như trong ship.' ELSE N'Nâng lưỡi và kéo nhẹ khóe môi như trong sheep.' END,
 CASE WHEN v.Accent='US' THEN e.AudioUsId END,s.Id
 FROM lex.Entries e JOIN lex.Senses s ON e.Id=s.EntryId CROSS JOIN (VALUES ('US'),('UK')) v(Accent) WHERE Headword IN ('ship','sheep');
COMMIT;
`);
