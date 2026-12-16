using System.Text.Json;
using EStudy.Application.Content.Materials;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.SelfStudy.Materials;
using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.QuestionBank;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;
using static EStudy.Infrastructure.SelfStudy.Catalog.EmbeddedStudyCatalog;

namespace EStudy.Infrastructure.Development.Seeding;

internal static class RehearsalSeed
{
    internal static async Task SeedRehearsalAsync(
        StudyDbContext db,
        EmbeddedMaterialCatalog source,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        // Keep this pack independent of the historical polish marker. Once a fixture exists,
        // its publication, edits and learning history belong to the running demo.
        await using var transaction =
            await GovernanceSecurityTransaction.BeginAsync(db, ct);
        foreach (var sample in RehearsalCourses())
        {
            var key = "rehearsal-course-" + sample.Key;
            var courseId = DemoBootstrap.Stable(key);
            if (
                await db.CourseVersions.AnyAsync(
                    version => version.CourseId == courseId,
                    ct
                )
            )
                continue;

            var version = CourseVersion.Create(
                courseId,
                DemoBootstrap.Stable(key + "-v1"),
                sample.Author,
                sample.Title,
                sample.Level,
                DemoBootstrap.Stable(key + "-draft"),
                sample.Summary,
                sample.Objective,
                createdAt: now
            );
            var chapterId = DemoBootstrap.Stable(key + "-chapter");
            version.AddSection(
                chapterId,
                sample.Chapter,
                null,
                DemoBootstrap.Stable(key + "-chapter-revision")
            );
            foreach (
                var (lesson, index) in sample.Lessons.Select(
                    (lesson, index) => (lesson, index)
                )
            )
                AddRehearsalLesson(
                    db,
                    version,
                    chapterId,
                    lesson,
                    $"{key}-lesson-{index + 1}",
                    now
                );

            var requestId = DemoBootstrap.Stable(key + "-review");
            version.SubmitForReview(
                DemoBootstrap.Stable(key + "-submit"),
                requestId,
                now
            );
            if (sample.Status == PublicationStatus.ChangesRequested)
                version.RequestChanges(
                    DemoBootstrap.Admin,
                    sample.ReviewNote!,
                    DemoBootstrap.Stable(key + "-return"),
                    now,
                    requestId
                );
            if (sample.Status == PublicationStatus.Published)
            {
                version.Approve(
                    DemoBootstrap.Admin,
                    DemoBootstrap.Stable(key + "-approve"),
                    now,
                    requestId
                );
                version.Publish(
                    DemoBootstrap.Admin,
                    now,
                    DemoBootstrap.Stable(key + "-publish")
                );
                db.Add(
                    PublicationWindow.Open(
                        DemoBootstrap.Stable(key + "-publication"),
                        version,
                        DemoBootstrap.Admin,
                        now
                    )
                );
                if (sample.Learner is Guid learner)
                    db.Enrollments.Add(
                        Enrollment.Create(
                            DemoBootstrap.Stable(key + "-enrollment"),
                            learner,
                            version.Id,
                            DemoBootstrap.Stable(key + "-enrollment-revision"),
                            now,
                            EnrollmentSource.DemoSeed
                        )
                    );
            }
            db.CourseVersions.Add(version);
        }

        foreach (var material in RehearsalMaterials())
        {
            if (
                await db.Set<StudyMaterialRow>()
                    .AnyAsync(row => row.Id == material.Id, ct)
            )
                continue;
            var normalized = material with
            {
                Data = StudyMaterialNormalizer.Normalize(
                    material.Module,
                    material.Data
                ),
            };
            StudyMaterialPublicationPolicy.RequirePublishable(
                normalized,
                source.Videos
            );
            db.Add(
                new StudyMaterialRow
                {
                    Id = material.Id,
                    Module = material.Module,
                    Version = 1,
                    Revision = DemoBootstrap.Stable(material.Id + "-revision"),
                    Published = JsonSerializer.Serialize(normalized.Data, Json),
                    UpdatedAt = now,
                }
            );
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static void AddRehearsalLesson(
        StudyDbContext db,
        CourseVersion version,
        Guid chapterId,
        RehearsalLesson lesson,
        string key,
        DateTimeOffset now
    )
    {
        var lessonId = DemoBootstrap.Stable(key);
        version.AddLesson(
            lessonId,
            lesson.Title,
            lesson.Instruction,
            DemoBootstrap.Stable(key + "-add"),
            chapterId,
            Guid.Empty,
            DemoBootstrap.Stable(key + "-instruction")
        );
        var questions = new List<QuizQuestion>();
        var answers = new List<QuizKey>();
        foreach (
            var (question, index) in lesson.Questions.Select(
                (question, index) => (question, index)
            )
        )
        {
            if (
                question.Options.Length != 4
                || question.CorrectIndex is < 0 or > 3
                || question
                    .Options.Select(option => option.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count() != 4
                || string.IsNullOrWhiteSpace(question.Explanation)
            )
                throw new InvalidOperationException(
                    $"Invalid quiz fixture {key}, question {index + 1}."
                );

            var id = DemoBootstrap.Stable($"{key}-question-{index + 1}");
            var questionId = id.ToString("N");
            var options = question
                .Options.Select(
                    (text, choice) =>
                        new QuizOption($"{questionId}-{choice}", text)
                )
                .ToArray();
            db.Add(
                new QuestionBankRow
                {
                    Id = id,
                    TeacherId = version.AuthorId,
                    Level = version.Level.ToString(),
                    Prompt = question.Prompt,
                    OptionsJson = JsonSerializer.Serialize(
                        question.Options,
                        Json
                    ),
                    CorrectIndex = question.CorrectIndex,
                    Explanation = question.Explanation,
                    UpdatedAt = now,
                    Revision = DemoBootstrap.Stable(
                        $"{key}-question-revision-{index + 1}"
                    ),
                }
            );
            questions.Add(new(questionId, question.Prompt, options));
            answers.Add(
                new(
                    questionId,
                    options[question.CorrectIndex].Id,
                    question.Explanation
                )
            );
        }
        version.AddExercise(
            lessonId,
            ExerciseType.Quiz,
            JsonSerializer.Serialize(
                new QuizPrompt(lesson.Title, questions.ToArray()),
                Json
            ),
            JsonSerializer.Serialize(new QuizRubric(answers.ToArray()), Json),
            null,
            questions.Count,
            false,
            DemoBootstrap.Stable(key + "-quiz-revision"),
            DemoBootstrap.Stable(key + "-quiz"),
            DemoBootstrap.Stable(key + "-exercise")
        );
    }

    private static RehearsalCourse[] RehearsalCourses() =>
        [
            new(
                "appointments",
                DemoBootstrap.Stable("polish-teacher-2"),
                "Hỏi giờ và hẹn gặp bằng tiếng Anh",
                ProficiencyLevel.A1,
                "Luyện hỏi giờ, đề xuất thời điểm và xác nhận cuộc hẹn với bạn bè.",
                "Đọc được giờ cơ bản và hẹn gặp bằng một câu hoàn chỉnh.",
                "Từ hỏi giờ đến xác nhận",
                PublicationStatus.Published,
                [
                    new(
                        "Hỏi và nói giờ",
                        "Dùng What time is it? để hỏi giờ hiện tại. 8:30 có thể đọc là eight thirty hoặc half past eight.",
                        [
                            new(
                                "Câu nào hỏi giờ hiện tại?",
                                [
                                    "Where is the clock?",
                                    "What time is it?",
                                    "How old is it?",
                                    "When is your birthday?",
                                ],
                                1,
                                "What time is it? hỏi giờ hiện tại. Where is the clock? hỏi đồng hồ ở đâu."
                            ),
                            new(
                                "Half past eight là mấy giờ?",
                                ["8:15", "7:30", "8:30", "9:30"],
                                2,
                                "Half past eight nghĩa là đã qua tám giờ nửa tiếng."
                            ),
                        ]
                    ),
                    new(
                        "Đề xuất thời điểm",
                        "Dùng at với giờ và on với ngày. Ví dụ Let's meet at two on Friday.",
                        [
                            new(
                                "Let's meet ___ two on Friday.",
                                ["on", "in", "for", "at"],
                                3,
                                "At đi với thời điểm cụ thể như at two."
                            ),
                            new(
                                "Câu nào đề xuất gặp vào thứ Sáu?",
                                [
                                    "Can we meet on Friday?",
                                    "Can we meet in the library?",
                                    "Is Friday a holiday?",
                                    "I met her last Friday.",
                                ],
                                0,
                                "Can we meet…? đề xuất gặp. On Friday cho biết ngày gặp."
                            ),
                        ]
                    ),
                    new(
                        "Xác nhận cuộc hẹn",
                        "Nhắc lại thời gian và địa điểm để tránh nhầm lẫn. Ví dụ See you at two at the library.",
                        [
                            new(
                                "Bạn đồng ý gặp ở thư viện lúc hai giờ. Bạn nói gì?",
                                [
                                    "The library is closed.",
                                    "See you at two at the library.",
                                    "See you at the station at two.",
                                    "Can we meet at three?",
                                ],
                                1,
                                "Câu này xác nhận cả giờ là two và địa điểm là the library."
                            ),
                            new(
                                "Does three work for you? hỏi điều gì?",
                                [
                                    "Bạn làm việc ở đâu?",
                                    "Bạn làm ba việc à?",
                                    "Bạn đã xong việc chưa?",
                                    "Ba giờ có tiện cho bạn không?",
                                ],
                                3,
                                "Work for you ở đây nghĩa là phù hợp với lịch của bạn."
                            ),
                        ]
                    ),
                ],
                DemoBootstrap.Student
            ),
            new(
                "airport-bag",
                DemoBootstrap.Teacher,
                "Báo hành lý thất lạc tại sân bay",
                ProficiencyLevel.A2,
                "Tập mô tả vali, đưa mã hành lý và hỏi bước tiếp theo ở quầy hỗ trợ.",
                "Báo thiếu hành lý và xác nhận cách nhận lại bằng tiếng Anh.",
                "Tại quầy hành lý",
                PublicationStatus.Published,
                [
                    new(
                        "Báo chưa thấy vali",
                        "Tại quầy hành lý, nói My suitcase hasn't arrived để báo vali chưa đến. Đưa số hiệu chuyến bay nếu được hỏi.",
                        [
                            new(
                                "Bạn chưa thấy vali trên băng chuyền. Chọn câu phù hợp.",
                                [
                                    "My suitcase hasn't arrived.",
                                    "I have already collected my suitcase.",
                                    "My suitcase is on the belt.",
                                    "I left my suitcase at the hotel.",
                                ],
                                0,
                                "Hasn't arrived diễn tả tình trạng vali chưa đến tính đến lúc báo."
                            ),
                            new(
                                "Where did you fly from? yêu cầu thông tin nào?",
                                [
                                    "Giờ lên máy bay",
                                    "Số ghế",
                                    "Nơi khởi hành",
                                    "Màu vali",
                                ],
                                2,
                                "From hỏi điểm xuất phát của chuyến bay."
                            ),
                        ]
                    ),
                    new(
                        "Mô tả đặc điểm hành lý",
                        "Nêu màu, kích thước và đặc điểm riêng. A medium-sized blue suitcase with a yellow ribbon mô tả vali xanh cỡ vừa có dải ruy băng vàng.",
                        [
                            new(
                                "Cụm nào mô tả một vali đen cỡ nhỏ có thẻ đỏ?",
                                [
                                    "a large red bag with a black tag",
                                    "a small black suitcase with a red tag",
                                    "a small red suitcase with a black tag",
                                    "a black backpack with a red handle",
                                ],
                                1,
                                "Small black suitcase nêu kích thước và màu. A red tag là thẻ đỏ."
                            ),
                            new(
                                "Nhân viên hỏi Do you have your baggage tag? Bạn đưa gì?",
                                [
                                    "Thẻ lên máy bay",
                                    "Hộ chiếu",
                                    "Biên lai khách sạn",
                                    "Phiếu gắn với kiện hành lý",
                                ],
                                3,
                                "Baggage tag có mã dùng để tra kiện hành lý đã ký gửi."
                            ),
                        ]
                    ),
                    new(
                        "Xác nhận cách nhận lại vali",
                        "Hỏi Could you deliver it to my hotel? nếu muốn được giao đến khách sạn. Giữ mã hồ sơ để tra cứu sau.",
                        [
                            new(
                                "Câu nào hỏi liệu vali có thể được giao tới khách sạn?",
                                [
                                    "Could you deliver it to my hotel?",
                                    "Could you book a hotel?",
                                    "Where is your hotel?",
                                    "May I leave my bag here?",
                                ],
                                0,
                                "Deliver it to my hotel nghĩa là giao vali đến khách sạn."
                            ),
                            new(
                                "Keep this reference number có nghĩa gì?",
                                [
                                    "Đổi số điện thoại",
                                    "Đọc số ghế",
                                    "Giữ mã hồ sơ này",
                                    "Bỏ phiếu hành lý",
                                ],
                                2,
                                "Reference number là mã tham chiếu dùng để tra hồ sơ báo thất lạc."
                            ),
                        ]
                    ),
                ],
                DemoBootstrap.Student
            ),
            new(
                "project-update",
                DemoBootstrap.Stable("polish-teacher-5"),
                "Cập nhật tiến độ dự án bằng tiếng Anh",
                ProficiencyLevel.B1,
                "Tập viết cập nhật ngắn về việc đã xong, trở ngại và bước kế tiếp.",
                "Viết được cập nhật ba ý và đề xuất hành động có thời hạn.",
                "Viết bản cập nhật ngắn",
                PublicationStatus.Published,
                [
                    new(
                        "Mô tả việc đã hoàn tất",
                        "Mở đầu bằng kết quả cụ thể. Ví dụ We finished testing the sign-up flow on Tuesday. Thêm thời điểm nếu nhóm cần đối chiếu.",
                        [
                            new(
                                "Câu nào báo một việc đã hoàn tất?",
                                [
                                    "We plan to test on Tuesday.",
                                    "We are waiting to start testing.",
                                    "We finished testing on Tuesday.",
                                    "We might test tomorrow.",
                                ],
                                2,
                                "Finished testing nói rõ việc thử nghiệm đã xong."
                            ),
                            new(
                                "Từ nào phù hợp trong We ___ the draft yesterday?",
                                ["sent", "send", "are sending", "will send"],
                                0,
                                "Yesterday chỉ thời điểm trong quá khứ nên dùng sent."
                            ),
                        ]
                    ),
                    new(
                        "Nêu trở ngại và ảnh hưởng",
                        "Nêu trở ngại cụ thể, sau đó cho biết việc nào bị ảnh hưởng. Ví dụ We are waiting for the figures, so the report will be one day late.",
                        [
                            new(
                                "Câu nào giải thích cả nguyên nhân và ảnh hưởng?",
                                [
                                    "The report is important.",
                                    "We need the figures.",
                                    "The figures look good.",
                                    "The figures are late, so the report will be delayed.",
                                ],
                                3,
                                "So nối nguyên nhân số liệu đến muộn với hệ quả báo cáo trễ."
                            ),
                            new(
                                "We are waiting for approval có nghĩa gì?",
                                [
                                    "Đã nhận phê duyệt",
                                    "Đang chờ phê duyệt",
                                    "Đã rút đơn",
                                    "Đang từ chối phê duyệt",
                                ],
                                1,
                                "Are waiting for mô tả điều đang chờ tại thời điểm viết."
                            ),
                        ]
                    ),
                    new(
                        "Chốt bước kế tiếp",
                        "Một bước kế tiếp rõ ràng ghi người phụ trách, việc cần làm và mốc thời gian. Ví dụ Linh will send the revised draft by Thursday.",
                        [
                            new(
                                "Cập nhật nào có đủ người phụ trách, việc và thời hạn?",
                                [
                                    "Linh will send the revision by Thursday.",
                                    "Someone will look into it.",
                                    "The revision should be ready soon.",
                                    "Thursday works for me.",
                                ],
                                0,
                                "Câu nêu Linh, việc gửi bản sửa và hạn chót Thursday."
                            ),
                            new(
                                "By Friday trong một hạn nộp có nghĩa gì?",
                                [
                                    "Chỉ sau thứ Sáu",
                                    "Trước thứ Sáu đúng bảy ngày",
                                    "Chậm nhất vào thứ Sáu",
                                    "Cứ mỗi thứ Sáu",
                                ],
                                2,
                                "By đặt hạn chót, nên người phụ trách có thể hoàn thành trước hoặc vào thứ Sáu."
                            ),
                        ]
                    ),
                ],
                DemoBootstrap.Ha
            ),
            new(
                "feedback",
                DemoBootstrap.Teacher,
                "Góp ý lịch sự trong nhóm",
                ProficiencyLevel.B1,
                "Luyện ghi nhận điểm tốt, nêu vấn đề cụ thể và đề nghị một bước cải thiện.",
                "Viết phản hồi tôn trọng người nhận, có ví dụ và đề xuất rõ ràng.",
                "Từ quan sát đến đề xuất",
                PublicationStatus.InReview,
                [
                    new(
                        "Góp ý từ quan sát cụ thể",
                        "Mô tả điều quan sát được thay vì phán xét con người. Ví dụ The last slide has no source for the chart.",
                        [
                            new(
                                "Câu nào mô tả được một vấn đề cụ thể?",
                                [
                                    "You never do this well.",
                                    "The chart on slide four is missing a source.",
                                    "This is all wrong.",
                                    "Your work is always careless.",
                                ],
                                1,
                                "Câu nêu biểu đồ nào và cụ thể phần thông tin bị thiếu."
                            ),
                            new(
                                "Câu nào ghi nhận điểm mạnh trước khi góp ý?",
                                [
                                    "Why are the figures missing?",
                                    "Stop using this layout.",
                                    "The layout is clear. Could you add sources for the figures?",
                                    "I have no comment.",
                                ],
                                2,
                                "The layout is clear ghi nhận điểm tốt trước khi đề nghị bổ sung nguồn."
                            ),
                        ]
                    ),
                    new(
                        "Đề xuất một thay đổi",
                        "Dùng Could we…? hoặc It would help to… để nêu cách sửa mà nhóm có thể thực hiện.",
                        [
                            new(
                                "Câu nào đề nghị hành động cụ thể và lịch sự?",
                                [
                                    "Could we add a short summary at the top?",
                                    "This needs work.",
                                    "You should know better.",
                                    "I wonder why this is here.",
                                ],
                                0,
                                "Could we mở một đề nghị hợp tác và nêu đúng việc cần làm."
                            ),
                            new(
                                "It would help to compare the two numbers đề xuất gì?",
                                [
                                    "Bỏ cả hai số",
                                    "Chờ có số mới",
                                    "Thay số bằng ảnh",
                                    "So sánh hai số",
                                ],
                                3,
                                "Compare the two numbers là đặt hai số cạnh nhau để thấy điểm giống và khác."
                            ),
                        ]
                    ),
                ]
            ),
            new(
                "plastic",
                DemoBootstrap.Teacher,
                "Thảo luận cách giảm rác nhựa",
                ProficiencyLevel.B2,
                "Luyện nêu quan điểm có dẫn chứng, cân nhắc hạn chế và đề xuất giải pháp khả thi.",
                "So sánh được hai phương án và giải thích điều kiện để mỗi phương án hiệu quả.",
                "Quan điểm và đánh đổi",
                PublicationStatus.ChangesRequested,
                [
                    new(
                        "Nêu quan điểm có dẫn chứng",
                        "Khi nêu một giải pháp, đưa ra dữ kiện và giới hạn của dữ kiện ấy. Ví dụ During a two-week trial, fewer cups were thrown away in the cafeteria.",
                        [
                            new(
                                "Câu nào dẫn một quan sát cụ thể?",
                                [
                                    "Everyone knows it works.",
                                    "Plastic is always bad.",
                                    "During the trial, fewer cups were thrown away in the cafeteria.",
                                    "People probably liked it.",
                                ],
                                2,
                                "Câu nêu rõ mốc quan sát và nơi xảy ra."
                            ),
                            new(
                                "Câu nào nêu đúng giới hạn của thử nghiệm?",
                                [
                                    "The trial proves this works everywhere.",
                                    "The trial only covered one cafeteria.",
                                    "No further evidence is needed.",
                                    "The result applies to all schools.",
                                ],
                                1,
                                "Only covered one cafeteria giới hạn phạm vi của dữ liệu."
                            ),
                        ]
                    ),
                    new(
                        "Cân nhắc hai phương án",
                        "Dùng while hoặc however để đối chiếu lợi ích và hạn chế. Refillable bottles reduce packaging, but students need convenient refill stations.",
                        [
                            new(
                                "Câu nào thể hiện một đánh đổi?",
                                [
                                    "Refill stations are new.",
                                    "Students bring bottles.",
                                    "The canteen sells water.",
                                    "Refill stations reduce packaging, but they cost money to install.",
                                ],
                                3,
                                "Câu đặt lợi ích giảm bao bì cạnh chi phí lắp trạm."
                            ),
                            new(
                                "Câu nào đề xuất một bước thử quy mô nhỏ?",
                                [
                                    "We could try one refill station for a month and record usage.",
                                    "We should install stations everywhere today.",
                                    "There is nothing left to discuss.",
                                    "The current bottles are blue.",
                                ],
                                0,
                                "One station for a month giới hạn thử nghiệm và record usage cho biết cần đo gì."
                            ),
                        ]
                    ),
                ],
                ReviewNote: "Bổ sung một ví dụ nêu rõ cách đo lượng rác trước và sau thử nghiệm để học viên đối chiếu hai phương án."
            ),
        ];

    private static StudyMaterial[] RehearsalMaterials() =>
        [
            new(
                "go-cau/kho-chung/rehearsal-directions",
                "Typing",
                new(
                    "Chỉ đường quanh khuôn viên",
                    "A1",
                    "Khuôn viên trường",
                    Pairs:
                    [
                        new("Turn left at the library.", "Rẽ trái ở thư viện."),
                        new(
                            "The map is next to the door.",
                            "Bản đồ ở cạnh cửa ra vào."
                        ),
                        new(
                            "Go straight past the café.",
                            "Đi thẳng qua quán cà phê."
                        ),
                    ]
                )
            ),
            new(
                "go-cau/kho-chung/rehearsal-check-in",
                "Typing",
                new(
                    "Hỏi thông tin khi nhận phòng",
                    "A2",
                    "Chỗ ở",
                    Pairs:
                    [
                        new(
                            "I have a reservation for two nights.",
                            "Tôi đã đặt phòng cho hai đêm."
                        ),
                        new(
                            "Could I leave my bag here?",
                            "Tôi có thể để túi ở đây không?"
                        ),
                        new(
                            "What time is breakfast served?",
                            "Bữa sáng được phục vụ lúc mấy giờ?"
                        ),
                    ]
                )
            ),
            new(
                "ngu-phap/rehearsal-at-on-in",
                "Grammar",
                new(
                    "Giới từ thời gian at, on, in",
                    "A1",
                    Body: "Dùng at với giờ, on với ngày hoặc thứ và in với tháng hoặc năm. Ví dụ at noon, on Friday và in December.",
                    Questions:
                    [
                        new(
                            "The class starts ___ nine.",
                            ["on", "at", "in"],
                            "at",
                            "At đi với giờ cụ thể."
                        ),
                        new(
                            "We have a quiz ___ Monday.",
                            ["in", "at", "on"],
                            "on",
                            "On đi với ngày trong tuần."
                        ),
                    ]
                )
            ),
            new(
                "ngu-phap/rehearsal-polite-requests",
                "Grammar",
                new(
                    "Lời nhờ vả với could",
                    "A2",
                    Body: "Dùng Could you + động từ nguyên mẫu để nhờ người khác. Dùng Could I + động từ nguyên mẫu khi xin phép cho chính mình.",
                    Questions:
                    [
                        new(
                            "Bạn muốn nhờ bạn học đóng cửa. Câu nào phù hợp?",
                            [
                                "Could you close the door?",
                                "Could I close the door?",
                                "You closed the door.",
                            ],
                            "Could you close the door?",
                            "You là người thực hiện việc đóng cửa được nhờ."
                        ),
                        new(
                            "Could I ___ this seat?",
                            ["takes", "take", "taking"],
                            "take",
                            "Sau could dùng động từ nguyên mẫu take."
                        ),
                    ]
                )
            ),
            new(
                "luyen-dich-thuat/bai-doc/rehearsal-library",
                "Reading",
                new(
                    "Thông báo đổi giờ thư viện",
                    "A2",
                    Pairs:
                    [
                        new(
                            "The campus library will close at four on Friday for staff training.",
                            "Thư viện trường sẽ đóng cửa lúc bốn giờ thứ Sáu để tập huấn nhân viên."
                        ),
                        new(
                            "You can still return books in the box by the entrance.",
                            "Bạn vẫn có thể trả sách vào thùng bên cạnh lối vào."
                        ),
                    ],
                    Questions:
                    [
                        new(
                            "What time will the library close on Friday?",
                            ["At three", "At four", "At five"],
                            "At four",
                            "Câu đầu ghi will close at four."
                        ),
                        new(
                            "Where can visitors return books?",
                            [
                                "At the café",
                                "At the reception desk",
                                "In the box by the entrance",
                            ],
                            "In the box by the entrance",
                            "Câu thứ hai nêu vị trí thùng trả sách."
                        ),
                    ]
                )
            ),
            new(
                "luyen-dich-thuat/bai-doc/rehearsal-project-note",
                "Reading",
                new(
                    "Ghi chú tiến độ nhóm",
                    "B1",
                    Pairs:
                    [
                        new(
                            "The team has completed the interviews but is still checking the survey results.",
                            "Nhóm đã hoàn tất các cuộc phỏng vấn nhưng vẫn đang kiểm tra kết quả khảo sát."
                        ),
                        new(
                            "Mina will share a short summary before the meeting on Thursday.",
                            "Mina sẽ chia sẻ một bản tóm tắt ngắn trước cuộc họp vào thứ Năm."
                        ),
                    ],
                    Questions:
                    [
                        new(
                            "What is still in progress?",
                            [
                                "Checking the survey results",
                                "Holding the interviews",
                                "Scheduling the meeting",
                            ],
                            "Checking the survey results",
                            "Still checking diễn tả việc đang tiếp tục."
                        ),
                        new(
                            "When will Mina share the summary?",
                            [
                                "After Thursday's meeting",
                                "Before Thursday's meeting",
                                "On Friday",
                            ],
                            "Before Thursday's meeting",
                            "Câu thứ hai ghi before the meeting on Thursday."
                        ),
                    ]
                )
            ),
        ];
}
