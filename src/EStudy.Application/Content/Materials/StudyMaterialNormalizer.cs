using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy.Materials;
using static EStudy.Application.Content.Materials.StudyMaterialValidation;

namespace EStudy.Application.Content.Materials;

public static class StudyMaterialNormalizer
{
    private static readonly string[] Levels =
    [
        "A1",
        "A2",
        "B1",
        "B2",
        "C1",
        "C2",
        "—",
    ];
    private static readonly string[] VocabularyTopics =
    [
        "Travel",
        "Daily life",
        "Food and drink",
        "People",
        "Education",
        "Work",
        "Health",
        "Nature",
    ];

    public static StudyMaterialContent Normalize(
        string module,
        StudyMaterialContent data
    )
    {
        var level = OptionalText(data.Level, 3, "Trình độ");
        if (level is not null && !Levels.Contains(level))
            throw StudyMaterialErrors.Invalid("Trình độ không hợp lệ.");
        var topic = OptionalText(data.Topic, 120, "Chủ đề");
        if (module == "Vocabulary")
        {
            var word = data.Word
                ?? throw StudyMaterialErrors.Invalid("Nhập nội dung từ vựng.");
            var term = RequireText(word.Term, 200, "Từ tiếng Anh");
            try
            {
                VocabularyEntry.NormalizeTerm(term);
            }
            catch (DomainException)
            {
                throw StudyMaterialErrors.Invalid(
                    "Từ tiếng Anh có ký tự không hợp lệ."
                );
            }
            if (topic is not null && !VocabularyTopics.Contains(topic))
                throw StudyMaterialErrors.Invalid(
                    "Chủ đề từ vựng không hợp lệ."
                );
            return new(
                term,
                level,
                topic,
                Word: new(
                    term,
                    OptionalSingleLine(word.Meaning, 1000, "Nghĩa tiếng Việt"),
                    OptionalSingleLine(word.PartOfSpeech, 32, "Từ loại"),
                    OptionalSingleLine(word.Ipa, 120, "Phiên âm"),
                    OptionalSingleLine(word.Example, 800, "Ví dụ"),
                    OptionalSingleLine(
                        word.ExampleTranslation,
                        800,
                        "Bản dịch ví dụ"
                    )
                )
            );
        }

        var title = RequireText(data.Title, 160, "Tên bài");
        var pairs = LimitCount(data.Pairs, 40, "40 đoạn hoặc cặp câu")
            .Select(pair =>
            {
                if (pair is null)
                    throw StudyMaterialErrors.Invalid(
                        "Cặp nội dung không hợp lệ."
                    );
                return new StudyMaterialPair(
                    OptionalText(pair.En, 2000, "Nội dung tiếng Anh"),
                    OptionalText(pair.Vi, 2000, "Bản dịch hoặc từ đối chiếu"),
                    NormalizeLines(
                        pair.Alternates,
                        8,
                        2000,
                        "Đáp án tham chiếu"
                    )
                );
            })
            .ToArray();
        var questions = LimitCount(data.Questions, 40, "40 câu hỏi")
            .Select(question =>
            {
                if (question is null)
                    throw StudyMaterialErrors.Invalid("Câu hỏi không hợp lệ.");
                return new StudyMaterialQuestion(
                    OptionalText(question.Prompt, 1000, "Câu hỏi"),
                    NormalizeLines(question.Options, 6, 500, "Phương án"),
                    OptionalText(question.Correct, 500, "Đáp án"),
                    OptionalText(question.Explanation, 1500, "Giải thích")
                );
            })
            .ToArray();
        return new(
            title,
            level,
            topic,
            OptionalText(data.Body, 5000, "Nội dung bài"),
            OptionalText(data.Symbol, 24, "Ký hiệu âm"),
            NormalizeLines(data.Examples, 20, 500, "Ví dụ"),
            NormalizeLines(data.Notes, 20, 500, "Ghi chú"),
            pairs,
            questions,
            OptionalText(data.MediaKey, 90, "Video")
        );
    }
}
