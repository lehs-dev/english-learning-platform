namespace EStudy.Application.Content.Materials;

internal static class StudyMaterialValidation
{
    internal static T[] LimitCount<T>(
        T[]? values,
        int max,
        string description
    ) =>
        (values?.Length ?? 0) <= max
            ? values ?? []
            : throw StudyMaterialErrors.Invalid("Tối đa " + description + ".");

    internal static string[] NormalizeLines(
        string[]? values,
        int count,
        int max,
        string name
    ) =>
        LimitCount(values, count, $"{count} mục cho {name}")
            .Select(value => OptionalText(value, max, name))
            .OfType<string>()
            .ToArray();

    internal static string RequireText(string? value, int max, string name) =>
        OptionalText(value, max, name)
        ?? throw StudyMaterialErrors.Invalid(name + " là bắt buộc.");

    internal static string? OptionalSingleLine(
        string? value,
        int max,
        string name
    )
    {
        var text = OptionalText(value, max, name);
        if (text?.Any(char.IsControl) == true)
            throw StudyMaterialErrors.Invalid(
                name + " chỉ nhận văn bản một dòng."
            );
        return text;
    }

    internal static string? OptionalText(string? value, int max, string name)
    {
        var text = value?.Trim();
        if (
            text is { Length: > 0 }
            && (
                text.Length > max
                || text.Any(c =>
                    char.IsControl(c) && c is not ('\n' or '\r' or '\t')
                )
            )
        )
            throw StudyMaterialErrors.Invalid(
                $"{name} tối đa {max} ký tự và phải là văn bản."
            );
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
