using EStudy.Application.Catalog;
using EStudy.Application.Classroom;
using EStudy.Domain.Catalog;

internal sealed class Classrooms(Month month, LearningContent library)
{
    private readonly CancellationToken ct = CancellationToken.None;
    internal EStudy.Domain.Classroom.TeachingClass? archive
    {
        get;
        private set;
    }
    internal readonly List<(int Learner, int Day, long Lesson)> courseWork = [];

    internal async Task Populate()
    {
        string[] titles =
        [
            "Tiếng Anh quanh sân trường",
            "Vào bếp cùng tiếng Anh",
            "Dạo phố và hỏi đường",
            "Kể chuyện cuối tuần",
            "Câu lạc bộ thể thao",
            "Đọc sách cùng nhau",
            "English for Teams",
            "Du lịch tự túc",
            "Thành phố xanh",
            "Tiếng Anh cho tân sinh viên",
            "Kitchen English",
            "Một vòng trung tâm",
            "Nhật ký chuyến đi",
            "Sports Corner",
            "Góc sách tiếng Anh",
            "Viết email nhóm",
            "Travel Club",
            "Green English",
            "Lớp nhập môn buổi tối",
            "Tiếng Anh gia đình",
        ];
        string[] questions =
        [
            "Em nên nhấn giọng ở từ nào trong câu này?",
            "Em có thể đặt câu tương tự với tên của mình không?",
            "Em thường quên phần cuối câu, nên luyện thế nào ạ?",
            "Em muốn dùng câu này trong hội thoại, em nên ôn theo cách nào?",
            "Có cách nào để em nhớ dạng đúng của động từ không ạ?",
            "Mình có cần dịch từng từ theo thứ tự không ạ?",
        ];
        string[] replies =
        [
            "Em đọc chậm trước, nhấn vào động từ và từ mang thông tin mới nhé.",
            "Được em, nhớ kiểm tra chủ ngữ và chia lại động từ cho phù hợp.",
            "Em thử đọc từ cụm cuối, rồi ghép thêm từng cụm ở phía trước.",
            "Em hãy đổi một chi tiết và thực hành hỏi đáp với bạn cùng lớp.",
            "Gạch chân chủ ngữ, tìm dấu hiệu thời gian rồi chọn dạng động từ.",
            "Em đọc cả cụm trước, sau đó diễn đạt lại cho tự nhiên.",
        ];
        for (int k = 0; k < titles.Length; k++)
        {
            var owner = month.teachers[k % month.teachers.Length];
            var day = k < 14 ? 1 + k : 20 + k % 7;
            var mode =
                k % 5 == 3 ? "Code"
                : k % 2 == 0 ? "Approval"
                : "Direct";
            month.Clock.At(day, 440);
            var group = library.texts.Skip(k % 9 * 4).Take(4).ToArray();
            var level = (byte)(k % 9 < 6 ? 2 : 3);
            var course = await month
                .Use<ClassroomService>()
                .CreateAsync(
                    owner,
                    group[0].Topic,
                    titles[k],
                    $"Luyện {group[0].Grammar.ToLowerInvariant()} qua chủ đề {group[0].Theme.ToLowerInvariant()}. Đọc tình huống, làm câu hỏi và gửi một ví dụ của bạn.",
                    (byte)(level - 1),
                    level,
                    ct
                );
            var id = course.Id;
            await month
                .Use<IEnrollmentQueries>()
                .SetPolicyAsync(id, mode, null, ct);
            course = (await month.Use<IClassroomStore>().FindAsync(id, ct))!;
            var drafts = new List<(long Lesson, LessonVersion Version)>();
            Guid section = default;
            for (int j = 0; j < 4; j++)
            {
                month.Clock.At(day, 460 + j * 19);
                if (j % 2 == 0)
                    section = (
                        await month
                            .Use<ClassroomService>()
                            .AddSectionAsync(
                                owner,
                                id,
                                j == 0
                                    ? "Nhận diện mẫu câu"
                                    : "Áp dụng trong giao tiếp",
                                j / 2 + 1,
                                ct
                            )
                    ).SectionKey;
                var item = group[j];
                var lesson = await month
                    .Use<LessonService>()
                    .CreateAsync(owner, "Class", id, j + 1, section, ct);
                var blocks = new List<BlockDraft>
                {
                    new(
                        "Document",
                        $"## {item.Name}\n\n**{item.En}**\n\n{item.Vi}\n\nHãy tìm từ **{item.Yes}** rồi đặt một câu khác theo mẫu.",
                        Required: false
                    ),
                };
                if (j == 0)
                {
                    var video = await library.Upload(
                        owner,
                        new[]
                        {
                            "school-intro.mp4",
                            "cafe.mp4",
                            "greetings.mp4",
                            "work.mp4",
                        }[k % 4],
                        true
                    );
                    blocks.Add(new("Video", AssetId: video, Required: false));
                }
                blocks.Add(
                    LearningContent.Quiz(
                        item.Prompt,
                        item.Yes,
                        item.No,
                        j % 2 == 0
                    )
                );
                var version = await month
                    .Use<LessonService>()
                    .DraftAsync(
                        owner,
                        lesson.Id,
                        new(
                            item.Name,
                            level,
                            15,
                            "Manual",
                            blocks,
                            [item.Topic]
                        ),
                        ct
                    );
                drafts.Add((lesson.Id, version));
                library.answers[lesson.Id] = (
                    "Standard",
                    "",
                    "",
                    (short)(j % 2 == 0 ? 2 : 1)
                );
            }
            if (k == 19)
                continue;
            month.Clock.At(day, 575);
            var review = await month
                .Use<ClassroomService>()
                .SubmitAsync(owner, id, course.Stamp, ct);
            if (k is 16 or 17)
                continue;
            month.Clock.At(day, 620);
            if (k % 6 == 0)
            {
                await month
                    .Use<ClassroomService>()
                    .DecideAsync(
                        month.reviewer,
                        id,
                        review.Id,
                        review.Stamp,
                        false,
                        "Vui lòng ghi rõ cách đánh giá cuối buổi.",
                        ct
                    );
                if (k == 18)
                    continue;
                month.Clock.At(day, 652);
                course = await month
                    .Use<ClassroomService>()
                    .EditAsync(
                        owner,
                        id,
                        course.Stamp,
                        course.TopicId,
                        course.Title,
                        course.Description + " Cuối buổi có trắc nghiệm.",
                        course.MinLevel,
                        course.MaxLevel,
                        ct
                    );
                review = await month
                    .Use<ClassroomService>()
                    .SubmitAsync(owner, id, course.Stamp, ct);
            }
            month.Clock.At(day, 700);
            await month
                .Use<ClassroomService>()
                .DecideAsync(
                    k % 2 == 0 ? month.reviewer : month.admin,
                    id,
                    review.Id,
                    review.Stamp,
                    true,
                    null,
                    ct
                );
            foreach (var (lesson, v) in drafts)
                await month
                    .Use<LessonService>()
                    .PublishAsync(owner, lesson, v.Id, v.Stamp, ct);
            if (k == 14)
                continue;
            if (k == 15)
            {
                await month
                    .Use<ClassroomService>()
                    .SetHiddenAsync(
                        month.admin,
                        id,
                        course.Stamp,
                        true,
                        "Chờ rà soát học liệu.",
                        ct
                    );
                continue;
            }
            var opened = await month
                .Use<ClassroomService>()
                .SetGateAsync(owner, id, course.Stamp, "Open", ct);
            string? code =
                mode == "Code"
                    ? await month
                        .Use<AdmissionService>()
                        .IssueAsync(owner, id, opened.Stamp, ct)
                    : null;
            int size = month.random.Next(10, 20);
            for (int j = 0; j < size; j++)
            {
                int student = (k * 13 + j * 11) % month.learners.Length;
                var learner = month.learners[student];
                int enrolled =
                    Math.Max(month.joined[student], day)
                    + month.random.Next(0, 2);
                bool pending = mode == "Approval" && j >= size - 2;
                if (pending)
                    enrolled = 26;
                month.Clock.At(enrolled, 780 + j * 8);
                var record = await month
                    .Use<AdmissionService>()
                    .EnrollAsync(learner, id, code, ct);
                if (pending)
                    continue;
                if (mode == "Approval")
                {
                    month.Clock.At(enrolled, 970 + j);
                    await month
                        .Use<AdmissionService>()
                        .DecideAsync(
                            owner,
                            id,
                            learner,
                            "Approve",
                            null,
                            record.Stamp,
                            ct
                        );
                }
                var count = month.random.Next(0, 5);
                for (int n = 0; n < count; n++)
                    courseWork.Add(
                        (
                            student,
                            Math.Min(27, enrolled + 1 + n),
                            drafts[n].Lesson
                        )
                    );
                if (j % 3 == 2)
                    continue;
                var block = j % 4;
                var q = (j + k) % questions.Length;
                var on = Math.Min(27, enrolled + month.random.Next(1, 7));
                month.Clock.At(on, 1080 + j * 4);
                var message = await month
                    .Use<LessonCommentService>()
                    .WriteAsync(
                        learner,
                        id,
                        drafts[block].Lesson,
                        $"Bài “{group[block].Name}” · {questions[q]}",
                        null,
                        ct
                    );
                await month.Use<IEnrollmentQueries>().MarkAsync(message.Id, ct);
                if (j % 5 != 1)
                {
                    month.Clock.At(on, 1170 + j * 4);
                    await month
                        .Use<LessonCommentService>()
                        .WriteAsync(
                            owner,
                            id,
                            drafts[block].Lesson,
                            replies[q],
                            message.Id,
                            ct
                        );
                    if (j % 3 == 0)
                    {
                        month.Clock.At(on, 1275 + j * 3);
                        await month
                            .Use<LessonCommentService>()
                            .WriteAsync(
                                learner,
                                id,
                                drafts[block].Lesson,
                                "Em cảm ơn, em sẽ thử luyện lại phần này!",
                                message.Id,
                                ct
                            );
                    }
                }
            }
            month.Clock.At(27, 1400);
            if (k == 13)
                archive = (
                    await month.Use<IClassroomStore>().FindAsync(id, ct)
                )!;
            if (k == 12)
                await month
                    .Use<ClassroomService>()
                    .SetGateAsync(owner, id, opened.Stamp, "Closed", ct);
        }
    }
}
