using EStudy.Domain.SelfStudy.Materials;
using static EStudy.Application.Content.Materials.StudyMaterialValidation;

namespace EStudy.Application.Content.Materials;

public static class StudyMaterialPublicationPolicy
{
    public static void RequirePublishable(
        StudyMaterial material,
        IReadOnlyDictionary<string, StudyVideo> videos
    )
    {
        var data = material.Data;
        var pairs = data.Pairs ?? [];
        var questions = data.Questions ?? [];
        if (material.Module == "Vocabulary")
        {
            RequireText(data.Word?.Meaning, 1000, "Nghĩa tiếng Việt");
            return;
        }
        if (
            material.Module == "Grammar"
            && (string.IsNullOrWhiteSpace(data.Body) || questions.Length == 0)
        )
            throw StudyMaterialErrors.Invalid(
                "Bài ngữ pháp cần có lý thuyết và ít nhất một câu hỏi."
            );
        if (
            material.Module == "Pronunciation"
            && (
                string.IsNullOrWhiteSpace(data.Symbol)
                || string.IsNullOrWhiteSpace(data.Body)
            )
        )
            throw StudyMaterialErrors.Invalid(
                "Bài phát âm cần có ký hiệu và hướng dẫn."
            );
        if (
            material.Module
                is "Typing"
                    or "Reading"
                    or "Pronunciation"
                    or "Video"
            && pairs.Length == 0
        )
            throw StudyMaterialErrors.Invalid(
                "Thêm ít nhất một cặp nội dung trước khi công bố."
            );
        if (
            pairs.Any(pair =>
                string.IsNullOrWhiteSpace(pair.En)
                || material.Module != "Pronunciation"
                    && string.IsNullOrWhiteSpace(pair.Vi)
            )
        )
            throw StudyMaterialErrors.Invalid(
                "Nhập đủ nội dung tiếng Anh và bản dịch cho từng đoạn."
            );
        if (
            material.Module == "Pronunciation"
            && pairs.Any(pair => pair.Vi == pair.En)
        )
            throw StudyMaterialErrors.Invalid("Từ đối chiếu phải khác từ mẫu.");
        if (
            questions.Any(q =>
                string.IsNullOrWhiteSpace(q.Prompt)
                || q.Options is not { Length: >= 2 }
                || q.Options.Distinct(StringComparer.Ordinal).Count()
                    != q.Options.Length
                || !q.Options.Contains(q.Correct, StringComparer.Ordinal)
            )
        )
            throw StudyMaterialErrors.Invalid(
                "Mỗi câu hỏi cần từ hai lựa chọn khác nhau và một đáp án đúng."
            );
        if (
            material.Module == "Video"
            && (
                data.MediaKey is null
                || !videos.TryGetValue(data.MediaKey, out var video)
                || video.Cues.Length != pairs.Length
            )
        )
            throw StudyMaterialErrors.Invalid(
                "Chọn video có sẵn và nhập lời thoại theo số đoạn của video."
            );
    }
}
