using EStudy.Application.Learning;
using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Persistence;

// Member-init projection keeps later filter/order/page expressions SQL-translatable.
internal sealed class PublicOfferingRow
{
    public Guid Id { get; init; }
    public Guid ProfileId { get; init; }
    public string Title { get; init; } = null!;
    public ProficiencyLevel Level { get; init; }
    public Guid CourseVersionId { get; init; }
    public Guid Revision { get; init; }
    public bool HasSeat { get; init; }

    public PublicOffering ToDto() =>
        new(
            Id,
            ProfileId,
            Title,
            Level.ToString(),
            CourseVersionId,
            Revision,
            HasSeat
        );
}
