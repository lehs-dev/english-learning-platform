using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.UnitTests;

public sealed class AdminReviewQueueTests
{
    private static Actor ActorWith(params string[] permissions) => new(Guid.NewGuid(), permissions.ToHashSet());

    [Theory]
    [InlineData(Permissions.AdminAccess)]
    [InlineData(Permissions.Review)]
    [InlineData(Permissions.Approve)]
    public async Task BothGrantsAreRequiredBeforeAnyRead(string permission)
    {
        var store = new Queries();
        var queue = new AdminReviewQueue(store);
        var actor = ActorWith(permission);
        Assert.Equal(403, (await Assert.ThrowsAsync<UseCaseException>(() => queue.ListAsync(actor, null, 1, 20, default))).Status);
        Assert.Equal(403, (await Assert.ThrowsAsync<UseCaseException>(() => queue.DetailAsync(actor, Guid.NewGuid(), Guid.NewGuid(), null, default))).Status);
        Assert.Equal(0, store.Calls);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1000001, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public async Task InvalidPaginationDoesNotQuery(int page, int size)
    {
        var store = new Queries();
        var queue = new AdminReviewQueue(store);
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            queue.ListAsync(ActorWith(Permissions.AdminAccess, Permissions.Review), null, page, size, default));
        Assert.Equal(400, error.Status);
        Assert.Equal(0, store.Calls);
    }

    [Theory]
    [InlineData("InReview", PublicationStatus.InReview)]
    [InlineData("Approved", PublicationStatus.Approved)]
    [InlineData(null, null)]
    public async Task ValidFilterReachesReadPort(string? status, PublicationStatus? expected)
    {
        var store = new Queries();
        var queue = new AdminReviewQueue(store);
        var result = await queue.ListAsync(ActorWith(Permissions.AdminAccess, Permissions.Review), status, 2, 50, default);
        Assert.Equal(new AdminReviewQueueFilter(expected, 2, 50), store.Filter);
        Assert.Empty(result.Items);
        Assert.Equal(2, result.Page);
        Assert.Equal(0, result.TotalPages);
    }

    [Theory]
    [InlineData("Published")]
    [InlineData("Draft")]
    [InlineData("0")]
    public async Task UnsupportedStatusIsRejected(string status)
    {
        var store = new Queries();
        var queue = new AdminReviewQueue(store);
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            queue.ListAsync(ActorWith(Permissions.AdminAccess, Permissions.Review), status, 1, 20, default));
        Assert.Equal(400, error.Status);
        Assert.Equal(0, store.Calls);
    }

    [Fact]
    public async Task LegacyDetailPreservesActualVersionAndRejectsStaleRevision()
    {
        var store = new Queries();
        var queue = new AdminReviewQueue(store);
        var actor = ActorWith(Permissions.AdminAccess, Permissions.Review);
        var id = Guid.NewGuid();
        var revision = Guid.NewGuid();
        var item = new AdminReviewQueueItem(id, Guid.NewGuid(), 1, "Course", "A1", "InReview", revision, null, null, "LegacyVersion");
        var content = new CourseDto(id, item.CourseId, item.Title, item.Level, item.Status, revision, null, []);
        store.Detail = new AdminReviewDetail(item, content, null);
        Assert.Equal(store.Detail, await queue.DetailAsync(actor, id, revision, null, default));
        Assert.Equal(409, (await Assert.ThrowsAsync<UseCaseException>(() => queue.DetailAsync(actor, id, Guid.NewGuid(), null, default))).Status);
        Assert.Equal(404, (await Assert.ThrowsAsync<UseCaseException>(() => queue.DetailAsync(actor, Guid.NewGuid(), revision, null, default))).Status);
        Assert.Equal(1, store.ContentReads);
    }

    [Fact]
    public async Task DurableDetailRequiresCurrentRoundBeforeReadingContent()
    {
        var store = new Queries();
        var queue = new AdminReviewQueue(store);
        var actor = ActorWith(Permissions.AdminAccess, Permissions.Review);
        var id = Guid.NewGuid();
        var revision = Guid.NewGuid();
        var request = Guid.NewGuid();
        var item = new AdminReviewQueueItem(id, Guid.NewGuid(), 1, "Course", "A1", "InReview", revision, request, 2, "ReviewRequest");
        var content = new CourseDto(id, item.CourseId, item.Title, item.Level, item.Status, revision, null, []);
        store.Detail = new AdminReviewDetail(item, content, null);

        var missing = await Assert.ThrowsAsync<UseCaseException>(() => queue.DetailAsync(actor, id, revision, null, default));
        Assert.Equal("content.review_request_required", missing.Code);
        Assert.Equal(404, (await Assert.ThrowsAsync<UseCaseException>(() => queue.DetailAsync(actor, id, revision, Guid.NewGuid(), default))).Status);
        Assert.Equal(0, store.ContentReads);
        Assert.Equal(store.Detail, await queue.DetailAsync(actor, id, revision, request, default));

        store.ContentChanged = true;
        Assert.Equal("content.stale_revision", (await Assert.ThrowsAsync<UseCaseException>(
            () => queue.DetailAsync(actor, id, revision, request, default))).Code);
    }

    private sealed class Queries : IAdminReviewQueries
    {
        public int Calls { get; private set; }
        public AdminReviewQueueFilter? Filter { get; private set; }
        public AdminReviewDetail? Detail { get; set; }
        public int ContentReads { get; private set; }
        public bool ContentChanged { get; set; }

        public Task<AdminReviewQueuePage> ListAsync(AdminReviewQueueFilter filter, CancellationToken ct)
        {
            Calls++;
            Filter = filter;
            return Task.FromResult(new AdminReviewQueuePage([], 0, filter.Page, filter.PageSize, 0));
        }

        public Task<AdminReviewQueueItem?> FindItemAsync(Guid versionId, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(Detail?.Item.CourseVersionId == versionId ? Detail.Item : null);
        }

        public Task<AdminReviewDetail?> DetailAsync(AdminReviewQueueItem item, CancellationToken ct)
        {
            Calls++;
            ContentReads++;
            return Task.FromResult(!ContentChanged && Detail?.Item == item ? Detail : null);
        }
    }
}
