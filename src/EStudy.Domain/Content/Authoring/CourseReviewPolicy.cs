using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

// Review evidence is valid only for the latest round of the exact revision.
internal static class CourseReviewPolicy
{
    internal static int NextRound(
        IReadOnlyList<EditorialReviewRequest> requests
    )
    {
        if (
            requests.Any(request =>
                request.Status == EditorialReviewStatus.Open
            )
        )
            throw new DomainException(
                "content.invalid_transition",
                "A review request is already open."
            );
        return requests.Count == 0
            ? 1
            : checked(requests.Max(request => request.Round) + 1);
    }

    internal static EditorialReviewRequest? Current(CourseVersion version)
    {
        var latest = version.ReviewRequests.MaxBy(request => request.Round);
        if (
            latest is null
            || latest.CourseVersionId != version.Id
            || latest.Revision != version.Revision
        )
            return null;
        return version.Status switch
        {
            PublicationStatus.InReview
                when latest.Status == EditorialReviewStatus.Open
                    && latest.SubmittedRevision == version.Revision => latest,
            PublicationStatus.Approved
                when latest.Status == EditorialReviewStatus.Approved
                    && latest.DecidedAt.HasValue
                    && latest.DecidedBy is { } reviewer
                    && reviewer == version.ReviewerId
                    && version.IsIndependent(reviewer)
                    && latest.Reason is null
                    && version.ReviewNote is null => latest,
            _ => null,
        };
    }

    internal static EditorialReviewRequest RequireCurrent(
        CourseVersion version,
        Guid? requestId
    )
    {
        if (version.ReviewRequests.Count == 0 && !requestId.HasValue)
            throw new DomainException(
                "content.review_round_required",
                "Submit the version for a new review round."
            );
        var current = Current(version);
        if (
            current is null
            || (requestId.HasValue && requestId.Value != current.Id)
        )
            throw new DomainException(
                "content.review_request_mismatch",
                "The review request does not match the current version."
            );
        return current;
    }

    internal static void RequireReviewer(CourseVersion version, Guid reviewer)
    {
        if (version.Status != PublicationStatus.InReview)
            throw new DomainException(
                "content.invalid_transition",
                "Version is not under review."
            );
        if (!version.IsIndependent(reviewer))
            throw new DomainException(
                "content.self_review",
                "Contributors cannot review this content."
            );
        RequireContributorProvenance(version);
    }

    internal static void RequirePublisher(CourseVersion version, Guid publisher)
    {
        if (version.Status != PublicationStatus.Approved)
            throw new DomainException(
                "content.invalid_transition",
                "Approval is required before publication."
            );
        if (!version.IsIndependent(publisher))
            throw new DomainException(
                "content.self_publish",
                "Contributors cannot publish this content."
            );
        RequireContributorProvenance(version);
    }

    private static void RequireContributorProvenance(CourseVersion version)
    {
        if (
            !version.ContributorProvenanceComplete
            || !version.Contributors.Any(contributor =>
                contributor.UserId == version.AuthorId
            )
        )
            throw new DomainException(
                "content.contributor_provenance_required",
                "Contributor history requires verified remediation before review or publication."
            );
    }
}
