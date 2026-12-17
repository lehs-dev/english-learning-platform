using EStudy.Domain.Common;

namespace EStudy.Domain.Social;

public sealed record FriendPair
{
    private FriendPair(Guid lowId, Guid highId) =>
        (LowId, HighId) = (lowId, highId);

    public Guid LowId { get; }
    public Guid HighId { get; }

    public static FriendPair Between(Guid first, Guid second)
    {
        if (first == Guid.Empty || second == Guid.Empty || first == second)
            throw new DomainException(
                "social.invalid_pair",
                "Two distinct learners are required."
            );

        // Persist one direction using the significance of uniqueidentifier bytes.
        // Guid.CompareTo would reverse some pairs and split their history.
        ReadOnlySpan<byte> order =
        [
            10,
            11,
            12,
            13,
            14,
            15,
            8,
            9,
            6,
            7,
            4,
            5,
            0,
            1,
            2,
            3,
        ];
        Span<byte> left = stackalloc byte[16],
            right = stackalloc byte[16];
        first.TryWriteBytes(left);
        second.TryWriteBytes(right);
        foreach (var index in order)
            if (left[index] != right[index])
                return left[index] < right[index]
                    ? new(first, second)
                    : new(second, first);
        throw new InvalidOperationException(
            "Distinct learners must have different identifiers."
        );
    }
}
