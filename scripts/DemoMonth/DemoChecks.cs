using Microsoft.EntityFrameworkCore;

internal sealed class DemoChecks(
    EStudy.Infrastructure.Persistence.PlatformDbContext db
)
{
    public async Task Check()
    {
        var results = await db
            .Database.SqlQueryRaw<string>(
                """
                SELECT CONCAT(AccountKind COLLATE DATABASE_DEFAULT,' ',COUNT(*)) AS Value FROM app.Profiles GROUP BY AccountKind
                UNION ALL SELECT CONCAT('Classes ',COUNT(*)) FROM classroom.Classes
                UNION ALL SELECT CONCAT('Enrollments ',COUNT(*)) FROM classroom.Admissions WHERE State='Active'
                UNION ALL SELECT CONCAT('Open requests ',COUNT(*)) FROM classroom.Admissions WHERE State='Pending'
                UNION ALL SELECT CONCAT('Comments ',COUNT(*)) FROM classroom.Comments
                UNION ALL SELECT CONCAT('Self-study lessons ',COUNT(*)) FROM catalog.Lessons WHERE ClassId IS NULL
                UNION ALL SELECT CONCAT('Paths ',COUNT(*)) FROM catalog.Paths
                UNION ALL SELECT CONCAT('Class lessons ',COUNT(*)) FROM catalog.Lessons WHERE ClassId IS NOT NULL
                UNION ALL SELECT CONCAT('Dictionary ',COUNT(*)) FROM lex.Entries
                UNION ALL SELECT CONCAT('Oxford ', State COLLATE DATABASE_DEFAULT,' ',COUNT(*)) FROM lex.ImportRows GROUP BY State
                UNION ALL SELECT CONCAT('Plans ',COUNT(*)) FROM study.Plans
                UNION ALL SELECT CONCAT('Check-ins ',COUNT(*)) FROM study.StudyDays WHERE CheckedInAt IS NOT NULL
                UNION ALL SELECT CONCAT('Completed ',COUNT(*)) FROM study.Attempts WHERE State='Completed'
                UNION ALL SELECT CONCAT('Class completions ',COUNT(*)) FROM study.Attempts WHERE ClassId IS NOT NULL AND State='Completed'
                UNION ALL SELECT CONCAT('Decks ',COUNT(*)) FROM study.Decks
                UNION ALL SELECT CONCAT('Evidence ',COUNT(*)) FROM study.KnowledgeEvidence
                UNION ALL SELECT CONCAT('Reviews ',COUNT(*)) FROM study.Reviews
                UNION ALL SELECT CONCAT('XP ',SUM(Points),' across ',COUNT(DISTINCT StudyDate),' dates') FROM study.XpEvents
                UNION ALL SELECT CONCAT('Account levels ',COUNT(DISTINCT LevelNo)) FROM study.vAccountLevels
                UNION ALL SELECT CONCAT('Friends ',COUNT(*)) FROM social.Friendships WHERE State='Accepted'
                UNION ALL SELECT CONCAT('Messages ',COUNT(*)) FROM social.Messages
                """
            )
            .ToListAsync();
        foreach (var r in results)
            Console.WriteLine(r);
        await db.Database.ExecuteSqlRawAsync(
            """
            IF EXISTS (SELECT 1 FROM study.XpEvents x JOIN study.Attempts a ON a.Id=x.AttemptId WHERE a.ClassId IS NOT NULL OR a.State<>'Completed' OR a.LearnerId<>x.LearnerId)
              THROW 52000, 'Invalid XP',1;
            IF EXISTS (SELECT 1 FROM study.Tasks t JOIN study.Attempts a ON t.CompletedAttemptId=a.Id WHERE a.LessonId<>t.LessonId OR a.State<>'Completed' OR a.LearnerId<>t.LearnerId)
              THROW 52000, 'Inconsistent plan',1;
            IF EXISTS (SELECT 1 FROM social.Messages m WHERE m.SentAt>SYSUTCDATETIME() OR m.ReadAt<m.SentAt)
              THROW 52000, 'Invalid message dates',1;
            IF EXISTS(SELECT 1 FROM study.Attempts WHERE EndedAt<StartedAt OR StartedAt>SYSUTCDATETIME())
                OR EXISTS(SELECT 1 FROM study.XpEvents WHERE AwardedAt>SYSUTCDATETIME())
                THROW 52000, 'Invalid activity dates',1;
            IF (SELECT COUNT(DISTINCT LevelNo) FROM study.vAccountLevels)<3
              OR (SELECT COUNT(*) FROM app.Profiles)<101
              OR (SELECT COUNT(*) FROM classroom.Classes)<20
              OR (SELECT COUNT(*) FROM study.Attempts WHERE State='Completed' AND ClassId IS NOT NULL)<100
              OR (SELECT COUNT(*) FROM study.Reviews)<100
              OR (SELECT COUNT(*) FROM study.Plans)<70
              THROW 52000, 'Missing activity or profiles',1;
            IF (SELECT COUNT(DISTINCT StudyDate) FROM study.XpEvents)<27 OR (SELECT COUNT(*) FROM study.KnowledgeEvidence)<50
              OR (SELECT COUNT(*) FROM social.Messages)<800 OR (SELECT COUNT(*) FROM classroom.Comments)<150
              THROW 52000, 'Incomplete demo',1;
            """
        );
        Console.WriteLine("PASS · Demo month");
    }
}
