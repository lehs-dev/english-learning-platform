DECLARE @u uniqueidentifier=NEWID(),@date date='20261201';
INSERT dbo.AspNetUsers(Id) VALUES(@u);
INSERT app.Profiles(UserId,Handle,PublicCode,DisplayName,AccountKind)
 VALUES(@u,'legacy',REPLACE(CONVERT(char(36),@u),'-',''),N'Legacy','Learner');
INSERT app.Learners(UserId,CurrentLevel,TargetLevel,MinutesPerDay) VALUES(@u,2,3,30);
INSERT study.StudyDays(LearnerId,StudyDate,TimeZoneId,StartUtc,EndUtc,CheckedInAt) VALUES(@u,@date,N'UTC',@date,DATEADD(day,1,@date),@date);
INSERT study.XpEvents(LearnerId,StudyDate,Kind,Points,AwardedAt) VALUES(@u,@date,'CheckIn',15,@date);
INSERT study.Decks(LearnerId,Title) VALUES(@u,'First'),(@u,'Second');
INSERT study.Cards(LearnerId,CustomEn,CustomVi,IsPaused,Stage,DueAt,LastReviewedAt,AddedAt)
 VALUES(@u,'morning',N'buổi sáng',0,2,'20261204',@date,'20261127');
DECLARE @card bigint=SCOPE_IDENTITY();
INSERT study.DeckCards(DeckId,CardId,LearnerId,AddedAt) SELECT Id,@card,@u,@date FROM study.Decks;
INSERT study.Reviews(CardId,RequestId,Rating,ReviewedAt,OldStage,NewStage,OldDueAt,NextDueAt,Algorithm)
 VALUES(@card,NEWID(),'Good',@date,1,2,'20261130','20261204','legacy');
UPDATE study.Cards SET IsPaused=1 WHERE Id=@card;
