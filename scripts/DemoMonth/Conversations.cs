using EStudy.Application.Social;

internal sealed class Conversations(Month month, LearningContent library)
{
    private readonly CancellationToken ct = CancellationToken.None;

    internal async Task Populate()
    {
        var people = month.learners.Concat(month.teachers).ToArray();
        var events =
            new List<(
                int Day,
                int Minute,
                Guid From,
                Guid To,
                int Kind,
                string Text,
                bool Read
            )>();
        for (int i = 0; i < people.Length; i++)
        {
            foreach (int gap in new[] { 1, 4, 9 })
            {
                int j = (i + gap) % people.Length;
                // Only learners receive new invitations.
                if (j >= month.learners.Length)
                    continue;
                var a = people[i];
                var b = people[j];
                var pending =
                    gap == 9 && i % 5 == 0
                    || i == people.Length - 1 && gap == 1;
                int start = pending
                    ? 26
                    : Math.Max(
                        i >= month.learners.Length ? 0 : month.joined[i],
                        month.joined[j]
                    );
                int minute = Daytime(i, gap, start);
                events.Add((start, minute, a, b, 0, "", false));
                if (pending)
                    continue;
                events.Add((start, minute + 15, b, a, 1, "", true));
                var item = library.texts[(i * 7 + gap) % library.texts.Count];
                string[] conversation =
                    i >= month.learners.Length
                        ?
                        [
                            $"Em đã xem bài {item.Name} chưa?",
                            "Dạ rồi, em còn chưa chắc cách chọn từ.",
                            $"Thử điền chỗ trống nhé. {item.Prompt}",
                            $"Em chọn {item.Yes} ạ.",
                            $"Đúng rồi! {item.En}",
                            "Em sẽ thêm câu này vào sổ ôn tập.",
                        ]
                        : ((i + gap) % 3) switch
                        {
                            0 =>
                            [
                                $"Đang ôn {item.Grammar.ToLowerInvariant()} mà mình cứ nhầm.",
                                $"Thử câu này xem. {item.Prompt}",
                                $"Dùng {item.Yes} phải không?",
                                $"Ừ, nguyên câu là “{item.En}”",
                                "Cảm ơn nha, mình vừa làm lại được rồi!",
                            ],
                            1 =>
                            [
                                $"Bạn học đến phần {item.Theme.ToLowerInvariant()} chưa?",
                                "Mình mới làm xong phần gõ câu.",
                                $"Có nhớ cách nói “{item.Vi}” không?",
                                item.En,
                                "Chuẩn rồi! Tối mai mình luyện nói tiếp nhé.",
                                "Hẹn 8 giờ nhé!",
                            ],
                            _ =>
                            [
                                $"Mình đang làm bộ thẻ cho bài {item.Name}.",
                                "Bạn cho mình xin một ví dụ được không?",
                                item.En,
                                $"Mình dịch là “{item.Vi}” được chứ?",
                                "Ừ, mai mình cùng ôn nhé!",
                            ],
                        };
                int end = month.random.Next(start, 28);
                for (int n = 0; n < conversation.Length; n++)
                {
                    int day =
                        start + (end - start) * n / (conversation.Length - 1);
                    events.Add(
                        (
                            day,
                            minute + 25 + n * 6,
                            n % 2 == 0 ? a : b,
                            n % 2 == 0 ? b : a,
                            2,
                            conversation[n],
                            n + 1 < conversation.Length || day < 25
                        )
                    );
                }
            }
        }
        var stamps = new Dictionary<(Guid, Guid), byte[]>();
        foreach (var e in events.OrderBy(e => e.Day).ThenBy(e => e.Minute))
        {
            month.Clock.At(e.Day, e.Minute);
            if (e.Kind == 0)
                stamps[(e.To, e.From)] = (
                    await month
                        .Use<SocialService>()
                        .RequestAsync(e.From, e.To, ct)
                ).Stamp;
            else if (e.Kind == 1)
                await month
                    .Use<SocialService>()
                    .AcceptAsync(e.From, e.To, stamps[(e.From, e.To)], ct);
            else
            {
                var m = await month
                    .Use<SocialService>()
                    .SendAsync(e.From, e.To, Guid.NewGuid(), e.Text, ct);
                if (e.Read)
                {
                    month.Clock.At(e.Day, e.Minute + 1);
                    await month
                        .Use<SocialService>()
                        .ReadAsync(e.To, e.From, m.Id, ct);
                }
            }
        }
        await new Mentoring(month).Populate();
        static int Daytime(int index, int gap, int day) =>
            day == 0 ? 1320 : 610 + (index * 49 + gap * 23) % 685;
    }
}
