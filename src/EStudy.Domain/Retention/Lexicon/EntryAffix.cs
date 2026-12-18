using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Lexicon;

public sealed class EntryAffix
{
    private EntryAffix() { }

    public long EntryId { get; private set; }
    public long AffixId { get; private set; }
    public short SortNo { get; private set; }

    public static EntryAffix Attach(long entryId, long affixId, short sortNo)
    {
        if (entryId <= 0 || affixId <= 0 || sortNo < 1)
            throw new DomainException(
                "lexicon.invalid_affix_link",
                "Specify the entry, affix and position."
            );
        return new EntryAffix
        {
            EntryId = entryId,
            AffixId = affixId,
            SortNo = sortNo,
        };
    }
}
