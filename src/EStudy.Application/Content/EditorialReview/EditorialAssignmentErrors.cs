using EStudy.Application.Common;

namespace EStudy.Application.Content.EditorialReview;

internal static class EditorialAssignmentErrors
{
    // Keep the published API error codes while isolating this context's policy.
    internal static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);

    internal static UseCaseException Missing() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );
}
