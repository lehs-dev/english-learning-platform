using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Application.Media;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Media;

namespace EStudy.Core.Tests.Media;

internal sealed class InMemoryStudyMedia
    : IMediaAssetStore,
        IStudyMediaUnitOfWork,
        IStudyMediaReadStore,
        IMediaSessionIdentity,
        IStudyMediaConfiguration,
        IMediaVerifier,
        IMediaUploadStager,
        IPrivilegedContentTransaction,
        IGovernedAdminRead,
        IIdentityAccess,
        ICourseRepository,
        ICoursePublications,
        IGovernanceAuthorityStore,
        IGovernanceProofSource
{
    internal static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    internal static readonly Guid TeacherId = Guid.Parse(
        "d6191469-fffa-4ce8-9037-4e02b7961c70"
    );
    internal static readonly Guid LearnerId = Guid.Parse(
        "a13d7902-7a22-466b-889c-b53c217c40fe"
    );
    internal static readonly Guid AdminId = Guid.Parse(
        "b031ce02-ef1a-4ed6-aa76-73c47e976b48"
    );
    internal readonly Actor Teacher = new(
        TeacherId,
        new HashSet<string> { Permissions.Create },
        "Teacher"
    );
    internal readonly Actor Learner = new(
        LearnerId,
        new HashSet<string>(),
        "Learner"
    );
    internal readonly Actor Admin = new(
        AdminId,
        new HashSet<string> { Permissions.AdminAccess, Permissions.Review },
        "Admin"
    );
    internal readonly List<string> Events = [];
    internal readonly List<TestApplicationTransaction> Transactions = [];
    internal readonly Dictionary<Guid, MediaAsset> Assets = [];
    internal readonly Dictionary<Guid, byte[]> Payloads = [];
    internal readonly List<(
        string Action,
        Guid Target,
        Guid Correlation,
        JsonElement Details
    )> Audits = [];
    private readonly List<(
        string Action,
        Guid Target,
        Guid Correlation,
        JsonElement Details
    )> pendingAudits = [];
    internal readonly Dictionary<Guid, Actor> Actors = [];
    internal readonly List<MediaFixtureApproval> Approvals = [];
    internal readonly HashSet<UserManagementScope> Scopes =
    [
        UserManagementScope.AllTeachers,
        UserManagementScope.AllLearners,
    ];
    internal readonly HashSet<string> AdminGrants = new(
        AccountAuthorizationPolicy.ProtectedCapabilities,
        StringComparer.Ordinal
    );
    internal bool MediaEnabled = true;
    internal bool TeacherUploadsAllowed = true;
    internal MediaUsageRights? BundledRights;
    internal UseCaseException? ScanError;
    internal bool WrongScanHash;
    internal Action? BeforeSecuredOperation;
    internal Actor? SecuredActor;
    internal Exception? SaveError;
    internal int Saves;
    internal MemoryStream? LastStaged;
    internal CourseVersion? Course;
    internal Guid? LinkedAccount;
    internal bool AuthorAllowed = true;
    internal bool GlobalBlockExists;
    internal bool Blocked;
    internal bool PublishedReadable = true;
    internal bool BlockExists = true;
    internal bool LessonExists = true;
    internal VideoSessionPin? Pin;
    internal Guid SessionOwner = LearnerId;
    internal string? InstructionPayload;
    internal VideoAttachment? Attachment;
    internal FrozenQuizMedia? Quiz;
    internal MediaSessionIdentity? SessionIdentity = new(
        LearnerId,
        "CurrentStamp"
    );
    internal string? CurrentStamp = "CurrentStamp";
    internal GovernanceSessionProof Proof = new(
        AdminId,
        Guid.NewGuid(),
        "admin-stamp",
        3,
        Now.AddHours(-1),
        Now.AddHours(1),
        Now
    );
    internal StudyMediaPolicy Policy { get; }
    internal MediaAssetService AssetService { get; }
    internal CourseMediaAuthoringService Authoring { get; }
    internal EditorialMediaService Editorial { get; }
    internal SessionMediaService Sessions { get; }

    internal InMemoryStudyMedia()
    {
        AdminGrants.Add(Permissions.Unpublish);
        Actors.Add(Teacher.Id, Teacher);
        Actors.Add(Learner.Id, Learner);
        Actors.Add(Admin.Id, Admin);
        Policy = new(this, this);
        var access = new StudyMediaReadAccess(this, Policy);
        var authority = new AccountGovernanceAuthority(
            this,
            this,
            new TestClock(Now)
        );
        AssetService = new(
            this,
            Policy,
            this,
            this,
            this,
            authority,
            access,
            new TestClock(Now)
        );
        Authoring = new(
            Policy,
            this,
            this,
            this,
            this,
            this,
            this,
            access,
            new TestClock(Now)
        );
        Editorial = new(Policy, this, this, this, this, access, this);
        var source = new MediaPlaybackSource(this, access);
        Sessions = new(
            Policy,
            this,
            this,
            this,
            this,
            this,
            access,
            source,
            new VideoPlaybackService(source, source)
        );
    }

    internal MediaAsset AddAsset(
        string mime = "video/mp4",
        bool ready = true,
        Guid? owner = null,
        byte[]? bytes = null
    )
    {
        bytes ??= [1, 2, 3, 4];
        var verified = Verify(bytes, mime);
        var rights = Policy.RequireRights(
            verified.ContentHash,
            mime,
            new(true, "Original author")
        );
        var asset = MediaAsset.RegisterPendingScan(
            Guid.NewGuid(),
            owner ?? TeacherId,
            Guid.NewGuid().ToString("N"),
            verified.ContentHash,
            mime,
            bytes.Length,
            rights.License,
            rights.Evidence,
            rights.Attribution,
            Now,
            Guid.NewGuid()
        );
        if (ready)
            asset.RecordCleanScan(asset.ContentHash, Guid.NewGuid());
        Assets.Add(asset.Id, asset);
        Payloads.Add(asset.Id, bytes.ToArray());
        return asset;
    }

    internal Guid PrepareCourse(MediaAsset? media = null)
    {
        Course = CourseVersion.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            TeacherId,
            "Course",
            ProficiencyLevel.A1,
            Guid.NewGuid()
        );
        var lesson = Guid.NewGuid();
        var block = Guid.NewGuid();
        Course.AddLesson(
            lesson,
            "Lesson",
            "Instruction",
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            block
        );
        if (media is not null)
            Course.AttachVideo(
                block,
                media.Id,
                null,
                null,
                Guid.NewGuid(),
                media.MimeType.StartsWith("audio/", StringComparison.Ordinal)
            );
        Pin = new(Guid.NewGuid(), Guid.NewGuid(), Course.Id, lesson, "Active");
        InstructionPayload = Course.Lessons[0].Blocks[0].Payload;
        Attachment = Course.Lessons[0].Blocks[0].Video;
        return block;
    }

    public bool Enabled => MediaEnabled;
    public bool AllowsTeacherUploads => TeacherUploadsAllowed;

    public MediaUsageRights? FindBundledRights(string hash, string mime) =>
        BundledRights;

    public IReadOnlyList<MediaFixtureApproval> FindConfiguredApprovals(
        string hash
    ) => Approvals;

    public async Task<VerifiedMedia> VerifyAsync(
        Stream bytes,
        string mime,
        bool decode,
        CancellationToken ct
    )
    {
        Events.Add(decode ? "verify:scan" : "verify:upload");
        if (decode && ScanError is { } error)
            throw error;
        using var copy = new MemoryStream();
        await bytes.CopyToAsync(copy, ct);
        var verified = Verify(copy.ToArray(), mime);
        return decode && WrongScanHash
            ? verified with
            {
                ContentHash = new string('f', 64),
            }
            : verified;
    }

    public async Task<StagedMediaUpload> StageAsync(
        Stream body,
        string? mime,
        CancellationToken ct
    )
    {
        Events.Add("stage");
        LastStaged = new MemoryStream();
        await body.CopyToAsync(LastStaged, ct);
        var verified = await Policy.VerifyAsync(LastStaged, mime, false, ct);
        return new(LastStaged, verified);
    }

    private static VerifiedMedia Verify(byte[] bytes, string mime) =>
        new(
            mime,
            bytes.Length,
            Convert.ToHexStringLower(SHA256.HashData(bytes))
        );

    public Task<MediaAsset?> ReadAsync(
        Guid id,
        CancellationToken ct,
        Guid? ownerId = null
    )
    {
        Events.Add("asset:read");
        var asset = Assets.GetValueOrDefault(id);
        return Task.FromResult(
            asset is not null && (!ownerId.HasValue || asset.OwnerId == ownerId)
                ? Copy(asset)
                : null
        );
    }

    public Task<MediaAsset?> FindAsync(
        Guid id,
        CancellationToken ct,
        Guid? ownerId = null
    )
    {
        Events.Add("asset:find");
        var asset = Assets.GetValueOrDefault(id);
        return Task.FromResult(
            asset is not null && (!ownerId.HasValue || asset.OwnerId == ownerId)
                ? asset
                : null
        );
    }

    public Task<MediaAsset?> FindByObjectKeyAsync(
        string key,
        CancellationToken ct
    )
    {
        Events.Add("asset:key");
        return Task.FromResult(
            Assets.Values.SingleOrDefault(asset => asset.ObjectKey == key)
        );
    }

    public async Task AddAsync(
        MediaAsset asset,
        VerifiedMedia verified,
        Stream staged,
        CancellationToken ct
    )
    {
        Events.Add("asset:add");
        staged.Position = 0;
        using var copy = new MemoryStream();
        await staged.CopyToAsync(copy, ct);
        Assets.Add(asset.Id, asset);
        Payloads.Add(asset.Id, copy.ToArray());
    }

    public Task<byte[]?> ReadForScanAsync(
        MediaAsset asset,
        CancellationToken ct
    )
    {
        Events.Add("bytes:scan");
        return Task.FromResult(Payloads.GetValueOrDefault(asset.Id)?.ToArray());
    }

    public Task<byte[]?> ReadVerifiedAsync(
        MediaAsset asset,
        CancellationToken ct
    )
    {
        Events.Add("bytes:read");
        return Task.FromResult(Payloads.GetValueOrDefault(asset.Id)?.ToArray());
    }

    private static MediaAsset Copy(MediaAsset asset)
    {
        var copy = MediaAsset.RegisterPendingScan(
            asset.Id,
            asset.OwnerId,
            asset.ObjectKey,
            asset.ContentHash,
            asset.MimeType,
            asset.ByteLength,
            asset.LicenseCode,
            asset.LicenseEvidence,
            asset.Attribution,
            asset.RightsConfirmedAt,
            asset.Status == MediaStatus.PendingScan
                ? asset.Revision
                : Guid.NewGuid()
        );
        if (asset.Status == MediaStatus.Ready)
            copy.RecordCleanScan(copy.ContentHash, asset.Revision);
        if (asset.Status == MediaStatus.Quarantined)
            copy.Quarantine(asset.Revision);
        return copy;
    }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
    {
        Events.Add("begin");
        var beforeAssets = Assets.ToDictionary(
            pair => pair.Key,
            pair => Copy(pair.Value)
        );
        var beforePayloads = Payloads.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.ToArray()
        );
        var transaction = new TestApplicationTransaction(
            () =>
            {
                Events.Add("commit");
                Audits.AddRange(pendingAudits);
                pendingAudits.Clear();
            },
            () =>
            {
                Events.Add("rollback");
                pendingAudits.Clear();
                Assets.Clear();
                foreach (var pair in beforeAssets)
                    Assets.Add(pair.Key, pair.Value);
                Payloads.Clear();
                foreach (var pair in beforePayloads)
                    Payloads.Add(pair.Key, pair.Value);
            }
        );
        Transactions.Add(transaction);
        return Task.FromResult<IApplicationTransaction>(transaction);
    }

    public async Task<T> ExecuteAsync<T>(
        Actor actor,
        string permission,
        Func<Actor, Task<T>> operation,
        CancellationToken ct
    )
    {
        Events.Add("security:" + permission);
        await using var transaction = await BeginAsync(ct);
        BeforeSecuredOperation?.Invoke();
        var result = await operation(SecuredActor ?? actor);
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<T> ExecuteAsync<T>(
        string permission,
        bool allLearners,
        Func<Task<T>> operation,
        CancellationToken ct
    )
    {
        Events.Add("admin-read:" + permission);
        await using var transaction = await BeginAsync(ct);
        var result = await operation();
        await transaction.CommitAsync(ct);
        return result;
    }

    public Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    )
    {
        Events.Add("publication:" + mode);
        return Task.CompletedTask;
    }

    public void Remove(VideoAttachment attachment) =>
        Events.Add("attachment:remove");

    public void AddAudit(
        Guid actorId,
        string action,
        Guid targetId,
        DateTimeOffset now,
        Guid correlationId,
        object details
    )
    {
        Events.Add("audit:" + action);
        pendingAudits.Add(
            (
                action,
                targetId,
                correlationId,
                JsonSerializer.SerializeToElement(details)
            )
        );
    }

    public Task SaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        return SaveError is { } error
            ? Task.FromException(error)
            : Task.CompletedTask;
    }

    public Task<bool> ContentBlockExistsAsync(
        Guid blockId,
        CancellationToken ct
    )
    {
        Events.Add("block:global");
        return Task.FromResult(
            GlobalBlockExists
                || Course
                    ?.Lessons.SelectMany(x => x.Blocks)
                    .Any(x => x.Id == blockId) == true
        );
    }

    public Task<bool> IsVersionBlockedAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        Events.Add("version:blocked");
        return Task.FromResult(Blocked);
    }

    public Task<VideoSessionPin?> ReadSessionPinAsync(
        Guid sessionId,
        Guid actorId,
        bool includeCompleted,
        CancellationToken ct
    )
    {
        Events.Add("pin:" + includeCompleted);
        return Task.FromResult(
            Pin is { } pin
            && pin.Id == sessionId
            && SessionOwner == actorId
            && (
                pin.Status is "Active" or "Paused"
                || includeCompleted && pin.Status == "Completed"
            )
                ? pin
                : null
        );
    }

    public Task<FrozenQuizMedia?> ReadSessionQuizAsync(
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    )
    {
        Events.Add("quiz:read");
        return Task.FromResult(Quiz);
    }

    public Task<bool> CanReadPublishedAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        Events.Add("version:published");
        return Task.FromResult(PublishedReadable);
    }

    public Task<string?> ReadSessionInstructionAsync(
        Guid sessionId,
        Guid blockId,
        CancellationToken ct
    )
    {
        Events.Add("instruction:read");
        return Task.FromResult(InstructionPayload);
    }

    public Task<bool> HasInstructionBlockAsync(
        Guid blockId,
        Guid lessonId,
        CancellationToken ct
    )
    {
        Events.Add("instruction:exists");
        return Task.FromResult(BlockExists);
    }

    public Task<bool> HasLessonAsync(
        Guid lessonId,
        Guid versionId,
        CancellationToken ct
    )
    {
        Events.Add("lesson:exists");
        return Task.FromResult(LessonExists);
    }

    public Task<VideoAttachment?> ReadAttachmentAsync(
        Guid blockId,
        CancellationToken ct
    )
    {
        Events.Add("attachment:read");
        return Task.FromResult(Attachment);
    }

    public MediaSessionIdentity? ReadCurrent()
    {
        Events.Add("session:proof");
        return SessionIdentity;
    }

    public Task<string?> ReadSecurityStampAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        Events.Add("session:stamp");
        return Task.FromResult(CurrentStamp);
    }

    public Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("actor:read");
        return Task.FromResult(Actors.GetValueOrDefault(userId));
    }

    public Task<bool> LoginAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task LogoutAsync(CancellationToken ct) =>
        throw new NotSupportedException();

    Task<CourseVersion?> ICourseRepository.FindAsync(
        Guid id,
        CancellationToken ct
    )
    {
        Events.Add("course:find");
        return Task.FromResult(Course?.Id == id ? Course : null);
    }

    public Task<bool> CanAuthorAsync(
        CourseVersion version,
        Actor actor,
        CancellationToken ct
    )
    {
        Events.Add("course:author");
        return Task.FromResult(AuthorAllowed);
    }

    public Task<int?> FindLatestOwnedVersionNumberAsync(
        Guid courseId,
        Guid authorId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public void Add(CourseVersion version) => throw new NotSupportedException();

    public Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct)
    {
        Events.Add("account:linked");
        return Task.FromResult(LinkedAccount);
    }

    public Task<Guid?> FindCourseIdAsync(Guid versionId, CancellationToken ct)
    {
        Events.Add("course:id");
        return Task.FromResult(
            Course?.Id == versionId ? (Guid?)Course.CourseId : null
        );
    }

    public Task<ActivePublication?> FindActiveAsync(
        Guid courseId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<T> InTransactionAsync<T>(
        Guid courseId,
        PublicationLock mode,
        Func<Task<T>> operation,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public void Add(PublicationWindow window) =>
        throw new NotSupportedException();

    public void RequireTransaction()
    {
        Events.Add("authority:transaction");
        if (Transactions.Count == 0 || Transactions[^1].Disposed)
            throw new InvalidOperationException();
    }

    public Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct)
    {
        Events.Add("authority:proof");
        return Task.FromResult<GovernanceSessionProof?>(Proof);
    }

    public Task<GovernanceAuthorityAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        Task.FromResult<GovernanceAuthorityAccount?>(
            new(
                AdminId,
                true,
                "admin-stamp",
                true,
                "Admin",
                "Active",
                Now.AddDays(-1),
                false,
                false,
                null,
                3,
                Scopes
            )
        );

    public Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult<IReadOnlySet<string>>(AdminGrants);

    public Task<
        IReadOnlyList<GovernanceAuthorityAccount>
    > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
        throw new NotSupportedException();
}
