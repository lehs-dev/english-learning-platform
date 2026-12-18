-- Each scenario owns a transaction. A trigger error may invalidate the entire transaction.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF @@TRANCOUNT<>0 THROW 52300, 'Run catalog checks outside a transaction.', 1;

DECLARE @cases TABLE (n int IDENTITY PRIMARY KEY, scenario varchar(40), expected int);
INSERT @cases (scenario,expected) VALUES
    ('topic ancestor',51010), ('topic batch',51010),
    ('path pinned',0), ('path two live',2601), ('path reset',51017),
    ('path hidden edit',51017), ('path move group',51018),
    ('path move out',51019), ('path move in',51019),
    ('audio revoked',0), ('audio wrong type',51022),
    ('audio republish',51022), ('audio pending IPA',51023),
    ('message exchange',0), ('message pending',51011), ('message removed',51011),
    ('message read after removal',51011), ('message outsider',547), ('message retry',2627),
    ('card shared schedule',0), ('card duplicate sense',2601), ('card mixed source',547),
    ('card wrong owner',547), ('card review retry',2627), ('card invalid interval',547);

DECLARE @n int=1, @total int=(SELECT COUNT(*) FROM @cases), @case varchar(40), @expected int;
WHILE @n<=@total
BEGIN
    SELECT @case=scenario,@expected=expected FROM @cases WHERE n=@n;
    DECLARE @testing bit=0;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @admin uniqueidentifier=NEWID(), @a uniqueidentifier=NEWID(), @b uniqueidentifier=NEWID(),
                @request uniqueidentifier=NEWID(), @at datetime2(3)=SYSUTCDATETIME();
        -- Use SQL Server's uniqueidentifier ordering for both directions of a conversation.
        DECLARE @lo uniqueidentifier=IIF(@a<@b,@a,@b), @hi uniqueidentifier=IIF(@a<@b,@b,@a);
        INSERT dbo.AspNetUsers (Id) VALUES (@admin),(@lo),(@hi);
        INSERT app.Profiles (UserId,Handle,PublicCode,DisplayName,AccountKind) VALUES
            (@admin,CONVERT(nvarchar(36),@admin),REPLACE(CONVERT(char(36),@admin),'-',''),N'Editor','Admin'),
            (@lo,CONVERT(nvarchar(36),@lo),REPLACE(CONVERT(char(36),@lo),'-',''),N'First','Learner'),
            (@hi,CONVERT(nvarchar(36),@hi),REPLACE(CONVERT(char(36),@hi),'-',''),N'Second','Learner');
        INSERT app.Learners (UserId,CurrentLevel,TargetLevel,MinutesPerDay)
        VALUES (@lo,1,2,20),(@hi,1,2,20);

        IF @case LIKE 'topic %'
        BEGIN
            INSERT catalog.Topics (Slug,Name) VALUES (CONVERT(varchar(36),@admin),N'Root');
            DECLARE @root bigint=SCOPE_IDENTITY();
            INSERT catalog.Topics (ParentId,Slug,Name) VALUES (@root,CONVERT(varchar(36),@lo),N'Branch');
            DECLARE @branch bigint=SCOPE_IDENTITY();
            INSERT catalog.Topics (ParentId,Slug,Name) VALUES (@branch,CONVERT(varchar(36),@hi),N'Leaf');
            DECLARE @leaf bigint=SCOPE_IDENTITY();
            SET @testing=1;
            IF @case='topic batch'
                UPDATE catalog.Topics SET ParentId=IIF(Id=@root,@leaf,@root) WHERE Id IN (@root,@leaf);
            ELSE
                UPDATE catalog.Topics SET ParentId=@leaf WHERE Id=@root;
        END;

        IF @case LIKE 'message %'
        BEGIN
            INSERT social.Friendships (LowId,HighId,RequestedBy,ChangedBy) VALUES (@lo,@hi,@hi,@hi);
            IF @case<>'message pending'
                UPDATE social.Friendships SET State='Accepted',ChangedBy=@lo WHERE LowId=@lo AND HighId=@hi;
            IF @case='message pending' SET @testing=1;
            INSERT social.Messages (LowId,HighId,SenderId,ClientId,Body)
            VALUES (@lo,@hi,@lo,@request,N'Hi'),(@lo,@hi,@hi,@request,N'Hello');
            IF @case IN ('message removed','message read after removal')
                UPDATE social.Friendships SET State='Removed' WHERE LowId=@lo AND HighId=@hi;
            SET @testing=1;
            IF @case IN ('message exchange','message read after removal')
            BEGIN
                UPDATE social.Messages SET ReadAt=SentAt WHERE LowId=@lo AND HighId=@hi;
                IF (SELECT COUNT(*) FROM social.Messages WHERE LowId=@lo AND HighId=@hi AND ReadAt IS NOT NULL)<>2
                    THROW 52301, 'Expected messages from both participants.', 1;
            END
            ELSE IF @case<>'message pending'
                INSERT social.Messages (LowId,HighId,SenderId,ClientId,Body)
                VALUES (@lo,@hi,IIF(@case='message outsider',@admin,@lo),IIF(@case='message retry',@request,NEWID()),N'Hi');
        END;

        IF @case LIKE 'path %' OR @case LIKE 'audio %' OR @case LIKE 'card %'
        BEGIN
            INSERT lex.Entries (Headword,PartOfSpeech,EditedBy,State)
            VALUES (CONVERT(nvarchar(36),@admin),'noun',@admin,'Live');
            DECLARE @entry bigint=SCOPE_IDENTITY();
            INSERT lex.Senses (EntryId,SenseNo,Cefr,MeaningVi) VALUES (@entry,1,1,N'Ngân hàng');
            DECLARE @sense bigint=SCOPE_IDENTITY();
        END;

        IF @case LIKE 'audio %'
        BEGIN
            INSERT catalog.Assets (UploadedBy,Kind,Location,State) VALUES (@admin,'Audio',N'voice.wav','Ready');
            DECLARE @audio bigint=SCOPE_IDENTITY();
            UPDATE lex.Entries SET AudioUsId=@audio WHERE Id=@entry;
            INSERT lex.Sounds (Accent,Symbol,Category,GridRow,GridCol,AudioId)
            VALUES ('US',CONVERT(nvarchar(36),@admin),N'Vowel',32000,32000,@audio);
            DECLARE @sound bigint=SCOPE_IDENTITY();
            IF @case='audio republish'
            BEGIN
                UPDATE lex.Entries SET State='Hidden' WHERE Id=@entry;
                UPDATE catalog.Assets SET State='Blocked' WHERE Id=@audio;
                SET @testing=1;
                UPDATE lex.Entries SET State='Live' WHERE Id=@entry;
            END;
            IF @case IN ('audio wrong type','audio pending IPA')
            BEGIN
                INSERT catalog.Assets (UploadedBy,Kind,Location,State)
                VALUES (@admin,IIF(@case='audio wrong type','Image','Audio'),N'other',
                        IIF(@case='audio wrong type','Ready','Pending'));
                DECLARE @other bigint=SCOPE_IDENTITY();
                SET @testing=1;
                IF @case='audio wrong type' UPDATE lex.Entries SET AudioUkId=@other WHERE Id=@entry;
                ELSE UPDATE lex.Sounds SET AudioId=@other WHERE Id=@sound;
            END;
        END;

        IF @case LIKE 'path %' OR @case='audio revoked'
        BEGIN
            INSERT catalog.Lessons (Module,CreatedBy) VALUES ('Vocab',@admin);
            DECLARE @lesson bigint=SCOPE_IDENTITY();
            INSERT catalog.LessonVersions (LessonId,VersionNo,Title,Cefr,Minutes,CreatedBy)
            VALUES (@lesson,1,N'Vocabulary',1,5,@admin);
            DECLARE @version bigint=SCOPE_IDENTITY();
            INSERT catalog.Blocks (VersionId,SortNo,Kind,SenseId) VALUES (@version,1,'Card',@sense);
            IF @case='audio revoked'
                INSERT catalog.Blocks (VersionId,SortNo,Kind,SoundId) VALUES (@version,2,'Sound',@sound);
            UPDATE catalog.LessonVersions SET State='Live',PublishedAt=CreatedAt,PublishedBy=@admin WHERE Id=@version;
            IF NOT EXISTS (SELECT 1 FROM catalog.vAvailableLessons WHERE VersionId=@version)
                THROW 52302, 'The published lesson should be available.', 1;
        END;

        IF @case='audio revoked'
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM catalog.vReadyAudio WHERE Id=@audio)
                THROW 52303, 'Ready audio is missing.', 1;
            UPDATE catalog.Assets SET State='Blocked' WHERE Id=@audio;
            IF EXISTS (SELECT 1 FROM catalog.vReadyAudio WHERE Id=@audio)
                OR EXISTS (SELECT 1 FROM catalog.vAvailableLessons WHERE VersionId=@version)
                OR NOT EXISTS (SELECT 1 FROM lex.Entries WHERE Id=@entry AND AudioUsId=@audio)
                OR NOT EXISTS (SELECT 1 FROM lex.Sounds WHERE Id=@sound AND AudioId=@audio)
                OR (SELECT COUNT(DISTINCT Issue) FROM catalog.vPublishIssues WHERE VersionId=@version
                    AND Issue IN ('EntryAudioUnavailable','SoundAudioUnavailable'))<>2
                THROW 52304, 'Revocation must hide the audio and lesson while retaining both references.', 1;
        END;

        IF @case LIKE 'path %'
        BEGIN
            DECLARE @code varchar(36)=CONVERT(varchar(36),@request);
            INSERT catalog.Paths (PathKey,VersionNo,Code,Title,Kind,MinLevel,MaxLevel,EditorId)
            VALUES (@request,1,@code,N'Path','Level',1,2,@admin);
            DECLARE @p1 bigint=SCOPE_IDENTITY();
            INSERT catalog.PathGroups (PathId,SortNo,Title) VALUES (@p1,1,N'First');
            DECLARE @g1 bigint=SCOPE_IDENTITY();
            IF @case<>'path move in'
                INSERT catalog.PathItems (GroupId,LessonId,Module,SortNo) VALUES (@g1,@lesson,'Vocab',1);
            UPDATE catalog.Paths SET State='Live',PublishedAt=@at WHERE Id=@p1;
            INSERT study.Plans (LearnerId,PathId,StartLevel,GoalLevel,DailyMinutes,StartsOn)
            VALUES (@lo,@p1,1,2,20,@at);
            INSERT catalog.Paths (PathKey,VersionNo,Code,Title,Kind,MinLevel,MaxLevel,EditorId)
            VALUES (@request,2,@code,N'Path revised','Level',1,2,@admin);
            DECLARE @p2 bigint=SCOPE_IDENTITY();
            INSERT catalog.PathGroups (PathId,SortNo,Title) VALUES (@p2,2,N'Second');
            DECLARE @g2 bigint=SCOPE_IDENTITY();
            IF @case IN ('path move in','path pinned')
                INSERT catalog.PathItems (GroupId,LessonId,Module,SortNo) VALUES (@g2,@lesson,'Vocab',1);
            IF @case<>'path two live'
                UPDATE catalog.Paths SET State=IIF(@case='path hidden edit','Hidden','Archived') WHERE Id=@p1;
            SET @testing=1;
            IF @case='path reset' UPDATE catalog.Paths SET State='Draft',PublishedAt=NULL WHERE Id=@p1;
            ELSE IF @case='path hidden edit' UPDATE catalog.Paths SET Title=N'path' WHERE Id=@p1;
            ELSE IF @case='path move group' UPDATE catalog.PathGroups SET PathId=@p2 WHERE Id=@g1;
            ELSE IF @case='path move out' UPDATE catalog.PathItems SET GroupId=@g2 WHERE GroupId=@g1;
            ELSE IF @case='path move in' UPDATE catalog.PathItems SET GroupId=@g1 WHERE GroupId=@g2;
            ELSE
            BEGIN
                UPDATE catalog.Paths SET State='Live',PublishedAt=@at WHERE Id=@p2;
                IF NOT EXISTS (SELECT 1 FROM study.Plans WHERE LearnerId=@lo AND PathId=@p1)
                    OR NOT EXISTS (SELECT 1 FROM catalog.Paths WHERE Id=@p2 AND PathKey=@request AND State='Live')
                    THROW 52305, 'Publishing a new path must preserve the previous plan.', 1;
            END;
        END;

        IF @case LIKE 'card %'
        BEGIN
            INSERT study.Cards (LearnerId,SenseId,DueAt) VALUES (@lo,@sense,@at);
            DECLARE @card bigint=SCOPE_IDENTITY();
            INSERT study.Decks (LearnerId,Title) VALUES (@lo,N'One');
            DECLARE @d1 bigint=SCOPE_IDENTITY();
            INSERT study.Decks (LearnerId,Title) VALUES (IIF(@case='card wrong owner',@hi,@lo),N'Two');
            DECLARE @d2 bigint=SCOPE_IDENTITY();
            IF @case='card wrong owner' SET @testing=1;
            INSERT study.DeckCards (DeckId,CardId,LearnerId) VALUES (@d1,@card,@lo),(@d2,@card,@lo);
            DECLARE @next datetime2(3)=DATEADD(day,3,@at);
            UPDATE study.Cards SET Stage=1,DueAt=@next,LastReviewedAt=@at WHERE Id=@card;
            IF @case='card invalid interval' SET @testing=1;
            INSERT study.Reviews (CardId,RequestId,Rating,ReviewedAt,OldStage,NewStage,OldDueAt,NextDueAt,Algorithm)
            VALUES (@card,@request,'Good',@at,0,1,@at,IIF(@case='card invalid interval',@at,@next),'P-05/v1');
            DELETE FROM study.DeckCards WHERE DeckId=@d1 AND CardId=@card;
            IF NOT EXISTS (
                SELECT 1 FROM study.DeckCards d JOIN study.Cards c ON c.Id=d.CardId
                JOIN study.Reviews r ON r.CardId=c.Id AND r.NewStage=c.Stage AND r.NextDueAt=c.DueAt
                WHERE d.DeckId=@d2 AND c.Id=@card AND c.DueAt=@next AND r.RequestId=@request
            ) THROW 52306, 'Removing a card from one deck lost the shared review schedule.', 1;
            SET @testing=1;
            IF @case='card duplicate sense' INSERT study.Cards (LearnerId,SenseId) VALUES (@lo,@sense);
            ELSE IF @case='card mixed source'
                INSERT study.Cards (LearnerId,SenseId,CustomEn,CustomVi) VALUES (@hi,@sense,N'bank',N'bờ');
            ELSE IF @case='card review retry'
                INSERT study.Reviews (CardId,RequestId,Rating,ReviewedAt,OldStage,NewStage,OldDueAt,NextDueAt,Algorithm)
                VALUES (@card,@request,'Good',@at,0,1,@at,@next,'P-05/v1');
        END;

        IF @expected<>0 THROW 52307, 'Invalid operation unexpectedly succeeded.', 1;
        ROLLBACK TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        IF @testing=0 OR ERROR_NUMBER()<>@expected
        BEGIN
            PRINT CONCAT('Failed catalog test: ',@case,', expected ',@expected);
            THROW;
        END;
    END CATCH;
    SET @n+=1;
END;
PRINT CONCAT('Catalog, social and review tests passed: ',@total);
