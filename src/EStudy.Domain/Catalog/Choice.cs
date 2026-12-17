using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class Choice
{
    private Choice() { }

    public long BlockId { get; private set; }
    public short ChoiceNo { get; private set; }
    public string Label { get; private set; } = null!;
    public bool IsCorrect { get; private set; }

    internal static Choice Create(
        long blockId,
        short number,
        string label,
        bool isCorrect
    )
    {
        if (number <= 0)
            throw new DomainException(
                "catalog.invalid_choice",
                "Choice number must be positive."
            );
        return new Choice
        {
            BlockId = blockId,
            ChoiceNo = number,
            Label = CatalogRules.Required(label, 1200, "Choice"),
            IsCorrect = isCorrect,
        };
    }
}
