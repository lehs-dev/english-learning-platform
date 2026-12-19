using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

internal sealed class Month(
    IServiceProvider services,
    PlatformDbContext db,
    DemoClock clock
)
{
    private readonly CancellationToken ct = CancellationToken.None;
    internal readonly Guid[] learners = new Guid[84],
        teachers = new Guid[10];
    internal readonly int[] joined = new int[84];
    internal Guid admin { get; private set; }
    internal Guid editor { get; private set; }
    internal Guid reviewer { get; private set; }
    internal DemoClock Clock => clock;
    internal PlatformDbContext Db => db;
    internal readonly Random random = new(1707);

    // The seed transaction encloses service transactions. Drop tracked snapshots
    // between operations as the HTTP boundary does after each normal request.
    internal T Use<T>()
        where T : notnull
    {
        db.ChangeTracker.Clear();
        return services.GetRequiredService<T>();
    }

    private static string Password(string role) =>
        Environment.GetEnvironmentVariable("LocalDemo__" + role + "Password")
        ?? throw new InvalidOperationException(
            "Missing local demo password for " + role
        );

    private async Task<Guid> Staff(
        string handle,
        string name,
        string group,
        string[] codes
    )
    {
        var permissions = await Use<GroupService>()
            .ChangeAsync(admin, null, group, codes, null, ct);
        var id = Guid.NewGuid();
        await Use<IPlatformCredentials>()
            .CreateAsync(
                id,
                handle + "@example.test",
                Password("Admin"),
                ct,
                true
            );
        Use<IProfileStore>()
            .Add(
                AccountProfile.ProvisionAdmin(
                    id,
                    handle,
                    name,
                    clock.Instant.UtcDateTime
                )
            );
        await db.SaveChangesAsync();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT app.AdminGroups(UserId,GroupId) VALUES({id},{permissions.Id})"
        );
        return id;
    }

    internal async Task Extend()
    {
        clock.At(27, 1439);
        editor = await db
            .Database.SqlQueryRaw<Guid>(
                "SELECT UserId AS [Value] FROM app.Profiles WHERE Handle='editor' AND AccountKind='Admin'"
            )
            .SingleAsync();
        await new AdvancedCurriculum(this).Add();
    }

    public async Task Run(string reference, string? workbook)
    {
        Console.WriteLine("1/5 · Tài khoản và phân quyền");
        clock.At(0, 360);
        admin = (
            await Use<AccountService>()
                .BootstrapAdminAsync(
                    "admin@example.test",
                    Password("Admin"),
                    "admin",
                    "Nguyễn Minh Triết",
                    ct
                )
        ).UserId;
        editor = await Staff(
            "editor",
            "Trần Yến Chi",
            "Ban học liệu",
            [
                "admin.access",
                "selfstudy.edit",
                "selfstudy.publish",
                "lesson.read.all",
                "lesson.hide",
            ]
        );
        reviewer = await Staff(
            "reviewer",
            "Vũ Khánh An",
            "Điều phối lớp",
            [
                "admin.access",
                "class.approve",
                "class.hide",
                "teacher.manage",
                "lesson.read.all",
                "comment.moderate.all",
            ]
        );
        await db.Database.ExecuteSqlRawAsync(reference);
        var staff = new[]
        {
            "Lê Thu Hà",
            "Trần Hoàng Anh",
            "Phạm Minh Thư",
            "Đặng Quang Huy",
            "Bùi Tú Linh",
            "Đỗ Ngọc Mai",
            "Phan Việt Anh",
            "Lý Phương Uyên",
            "Võ Đức Long",
            "Hồ Bảo Châu",
        };
        var specialties = new[]
        {
            "Ngữ pháp thực hành",
            "Giao tiếp nơi công sở",
            "Phát âm Anh Mỹ",
            "Tiếng Anh du lịch",
            "Đọc hiểu theo chủ đề",
            "Viết email",
            "Tiếng Anh học thuật",
            "Kỹ năng nghe",
            "Thuyết trình",
            "Tiếng Anh cho người mới",
        };
        for (int i = 0; i < teachers.Length; i++)
        {
            clock.At(0, 390 + i * 17);
            var handle = i == 0 ? "teacher" : $"teacher{i + 1:00}";
            var id = teachers[i] = (
                await Use<AccountService>()
                    .RegisterAsync(
                        handle + "@example.test",
                        Password("Teacher"),
                        handle,
                        staff[i],
                        ct
                    )
            ).UserId;
            await Use<AccountService>()
                .SetPreferencesAsync(id, new(2, 3, 30), null, ct);
            var request = await Use<AccountService>()
                .ApplyAsync(
                    id,
                    i % 2 == 0
                        ? "Thạc sĩ Ngôn ngữ Anh"
                        : "Cử nhân Sư phạm tiếng Anh",
                    specialties[i]
                        + ". Lớp học theo nhóm nhỏ, có chữa bài và phản hồi sau mỗi buổi.",
                    null,
                    ct
                );
            clock.At(0, 405 + i * 17);
            await Use<AccountService>()
                .DecideAsync(reviewer, id, "Active", null, request.Stamp, ct);
        }
        string[] family =
        [
            "Nguyễn",
            "Trần",
            "Phạm",
            "Đặng",
            "Võ",
            "Đỗ",
            "Bùi",
            "Hoàng",
            "Hồ",
            "Lê",
            "Đinh",
            "Phan",
            "Lý",
            "Dương",
        ];
        string[] names =
        [
            "Ngọc Mai",
            "Minh Khoa",
            "Gia Hân",
            "Quốc Bảo",
            "Hải Yến",
            "Việt Dũng",
            "Phương Nhi",
            "Tuấn Kiệt",
            "Anh Thư",
            "Đức Minh",
            "Thanh Tâm",
            "Ngọc Huyền",
            "Bảo Nam",
            "Kim Ngân",
            "Khánh Linh",
            "Đình Phúc",
            "Hoài An",
            "Thảo Vy",
            "Gia Huy",
            "Thiên Kim",
            "Duy Anh",
            "Bích Trâm",
            "Xuân Tùng",
            "Hồng Nhung",
            "Hữu Nghĩa",
            "Nhật Lệ",
            "Thùy Dương",
            "Hoàng Sơn",
            "Quỳnh Anh",
        ];
        for (int i = 0; i < learners.Length + 4; i++)
        {
            int day =
                i >= learners.Length ? 27
                : i == 0 ? 0
                : i * 26 / learners.Length;
            clock.At(day, day == 0 ? 1190 + i * 3 : 350 + i);
            string handle =
                i >= learners.Length ? "fresh" + (i - learners.Length + 1)
                : i == 0 ? "learner"
                : $"learner{i + 1:00}";
            var id = (
                await Use<AccountService>()
                    .RegisterAsync(
                        handle + "@example.test",
                        Password("Learner"),
                        handle,
                        family[i % family.Length]
                            + " "
                            + names[i % names.Length],
                        ct
                    )
            ).UserId;
            if (i >= learners.Length)
                continue;
            learners[i] = id;
            joined[i] = day;
            await Use<AccountService>()
                .SetPreferencesAsync(
                    id,
                    new(
                        1,
                        2,
                        30,
                        Accent: i % 3 == 1 ? "UK" : "US",
                        InRanking: i % 9 != 5
                    ),
                    null,
                    ct
                );
        }
        await db.Database.ExecuteSqlRawAsync(
            "UPDATE dbo.AspNetUsers SET EmailConfirmed=1 WHERE EmailConfirmed=0"
        );
        for (int i = 0; i < 6; i++)
        {
            clock.At(25 + i % 2, 900 + i * 19);
            var id = learners[40 + i];
            var proposal = await Use<AccountService>()
                .ApplyAsync(
                    id,
                    "Cử nhân Ngôn ngữ Anh",
                    "Hướng dẫn học viên luyện phản xạ qua tình huống đời sống.",
                    null,
                    ct
                );
            if (i < 2)
                await Use<AccountService>()
                    .DecideAsync(
                        admin,
                        id,
                        "Rejected",
                        "Bổ sung minh chứng giảng dạy và đề cương buổi đầu.",
                        proposal.Stamp,
                        ct
                    );
        }
        Console.WriteLine("2/5 · Kho học liệu và lộ trình");
        var library = new LearningContent(this);
        await library.Populate(workbook);
        clock.At(0, 1160);
        await new AdvancedCurriculum(this).Add();
        Console.WriteLine("3/5 · Lớp, ghi danh và hỏi đáp");
        var classes = new Classrooms(this, library);
        await classes.Populate();
        Console.WriteLine("4/5 · Lịch học, bài làm và ôn thẻ");
        await new LearningHistory(this, library, classes).Populate();
        Console.WriteLine("5/5 · Kết bạn và tin nhắn");
        await new Conversations(this, library).Populate();
    }
}
