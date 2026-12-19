using EStudy.Application.Social;
using EStudy.Domain.Engagement.Planning;
using Microsoft.EntityFrameworkCore;

internal sealed class Mentoring(Month month)
{
    // The initial schema defines level one. XP is still awarded by StudyAwards.
    public async Task Populate()
    {
        long[] minima = [250, 600, 1000, 1500, 2200, 3000];
        for (short index = 0; index < minima.Length; index++)
            month.Db.Add(
                LevelThreshold.Define(
                    (short)(index + 2),
                    minima[index],
                    $"Cấp {index + 2}"
                )
            );
        await month.Db.SaveChangesAsync();

        // Pick students from the teacher's own open classes, excluding existing friendships.
        var pairs = await month
            .Db.Database.SqlQueryRaw<MentorPair>(
                """
                    WITH candidates AS (
                        SELECT c.TeacherId, a.LearnerId, c.Title, p.DisplayName,
                          ROW_NUMBER() OVER (PARTITION BY c.TeacherId, a.LearnerId ORDER BY a.JoinedAt) AS firstCourse
                        FROM classroom.Admissions a JOIN classroom.Classes c ON c.Id=a.ClassId
                        JOIN app.Profiles p ON p.UserId=a.LearnerId
                        WHERE a.State='Active' AND c.Gate='Open' AND NOT EXISTS (
                            SELECT 1 FROM social.Friendships f
                            WHERE (f.LowId=c.TeacherId AND f.HighId=a.LearnerId)
                               OR (f.HighId=c.TeacherId AND f.LowId=a.LearnerId))
                    ), ranked AS (
                        SELECT *, ROW_NUMBER() OVER (PARTITION BY TeacherId ORDER BY p.Handle) AS rn
                        FROM candidates c JOIN (SELECT UserId,Handle FROM app.Profiles) p ON c.LearnerId=p.UserId
                        WHERE firstCourse=1
                    )
                    SELECT TeacherId,LearnerId,Title,DisplayName FROM ranked WHERE rn<=3 ORDER BY rn,Title
                """
            )
            .ToArrayAsync();
        var ct = CancellationToken.None;
        int i = 0;
        foreach (var pair in pairs)
        {
            var (teacher, student, title, name) = pair;
            month.Clock.At(26, 1100 + i * 4);
            var request = await month
                .Use<SocialService>()
                .RequestAsync(student, teacher, ct);
            month.Clock.At(26, 1115 + i * 4);
            await month
                .Use<SocialService>()
                .AcceptAsync(teacher, student, request.Stamp, ct);
            string[] lines = (i % 3) switch
            {
                0 =>
                [
                    $"Em học lớp {title}. Em muốn luyện thêm phần nghe, nên bắt đầu từ đâu ạ?",
                    $"{name.Split(' ')[^1]} thử nghe từng câu rồi gõ lại trước khi xem lời nhé.",
                    "Nếu không nghe kịp thì em có thể phát lại nhiều lần không ạ?",
                    "Có nhé! Lần đầu nghe ý chính, lần sau chú ý âm cuối rồi mới đối chiếu.",
                    "Em thử rồi, lần hai nghe được rõ hơn hẳn ạ.",
                ],
                1 =>
                [
                    $"Em vừa bắt đầu học {title}. Mỗi ngày em có khoảng nửa tiếng, em nên chia thời gian thế nào ạ?",
                    "Em dành 10 phút ôn thẻ, 15 phút học bài mới và 5 phút tự đặt câu nhé.",
                    "Dạ em sẽ ghi lại các câu còn sai.",
                    "Tốt lắm. Em gửi ví dụ ở phần hỏi đáp trong bài để mọi người cùng góp ý nhé.",
                ],
                _ =>
                [
                    $"Em có thể dùng ví dụ của lớp {title} để luyện nói theo cặp không ạ?",
                    "Được em. Hai bạn thay nhau hỏi đáp, rồi đổi vai sau ba câu nhé.",
                    "Em định rủ bạn cùng lớp luyện vào cuối tuần ạ.",
                ],
            };
            for (int n = 0; n < lines.Length; n++)
            {
                var (from, to) =
                    n % 2 == 0 ? (student, teacher) : (teacher, student);
                int day = n < 2 ? 26 : 27;
                int minute = (day == 26 ? 1240 : 780) + i * 4 + n * 10;
                month.Clock.At(day, minute);
                var message = await month
                    .Use<SocialService>()
                    .SendAsync(from, to, Guid.NewGuid(), lines[n], ct);
                if (n + 1 < lines.Length)
                {
                    month.Clock.At(day, minute + 3);
                    await month
                        .Use<SocialService>()
                        .ReadAsync(to, from, message.Id, ct);
                }
            }
            i++;
        }
        // Notifications use SQL defaults, independent of the simulated TimeProvider.
        await month.Db.Database.ExecuteSqlRawAsync(
            """
            UPDATE e SET CreatedAt=m.SentAt,ReadAt=m.ReadAt
            FROM social.Events e JOIN social.Messages m ON m.Id=e.MessageId;
            UPDATE e SET CreatedAt=CASE WHEN f.RequestedBy=e.Peer THEN f.RequestedAt ELSE f.ChangedAt END,
             ReadAt=CASE WHEN f.State='Accepted' THEN f.ChangedAt END
            FROM social.Events e JOIN social.Friendships f ON
              (e.Peer=f.LowId AND e.Recipient=f.HighId) OR (e.Peer=f.HighId AND e.Recipient=f.LowId)
            WHERE e.Kind='Friendship';
            """
        );
    }
}
