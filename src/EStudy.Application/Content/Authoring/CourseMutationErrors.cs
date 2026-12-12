using EStudy.Application.Common;
using EStudy.Domain.Common;

namespace EStudy.Application.Content;

internal static class CourseMutationErrors
{
    public static void ApplyChange(Action change)
    {
        try
        {
            change();
        }
        catch (DomainException ex)
        {
            var status = ex.Code switch
            {
                "content.not_found" => 404,
                "content.reviewer_assigned" => 403,
                "content.invalid_order"
                or "content.invalid_position"
                or "content.invalid_exercise"
                or "content.invalid_block"
                or "content.invalid_threshold" => 400,
                _ => 409,
            };
            throw new UseCaseException(status, ex.Code, ex.Message);
        }
    }
}
