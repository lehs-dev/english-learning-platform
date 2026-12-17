using EStudy.Domain.Common;

namespace EStudy.Domain.Engagement.Planning;

public sealed class LevelThreshold
{
    private LevelThreshold() { }

    public short LevelNo { get; private set; }
    public long MinXp { get; private set; }
    public string Label { get; private set; } = null!;

    public static LevelThreshold Define(short level, long minimum, string label)
    {
        if (
            level < 1
            || minimum < 0
            || (level == 1) != (minimum == 0)
            || string.IsNullOrWhiteSpace(label)
            || label.Length > 80
        )
            throw new DomainException(
                "xp.invalid_level",
                "Level one starts at zero. Higher levels require positive XP."
            );
        return new LevelThreshold
        {
            LevelNo = level,
            MinXp = minimum,
            Label = label.Trim(),
        };
    }
}
