using EStudy.Domain.Common;

namespace EStudy.Domain.Catalog;

public sealed class VersionTopic
{
    private VersionTopic() { }

    public long VersionId { get; private set; }
    public long TopicId { get; private set; }

    internal static VersionTopic Create(long versionId, long topicId)
    {
        if (topicId <= 0)
            throw new DomainException(
                "catalog.invalid_topic",
                "A topic identifier is required."
            );
        return new VersionTopic { VersionId = versionId, TopicId = topicId };
    }
}
