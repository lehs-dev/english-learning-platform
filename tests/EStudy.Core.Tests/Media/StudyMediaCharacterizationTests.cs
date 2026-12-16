using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Media;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Media;

internal static class StudyMediaCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Study media characterization",
            (
                "Media rights preserve fixture precedence, exact types and declaration validation",
                RightsPolicy
            ),
            (
                "Upload validates the caller before staging and rights before the security transaction",
                UploadValidation
            ),
            (
                "Upload replay binds exact bytes and rights without saving twice",
                UploadReplay
            ),
            (
                "Failed upload save disposes staging and rolls metadata, bytes and audit back",
                UploadRollback
            ),
            (
                "Scanning quarantines invalid media but propagates scanner unavailability",
                ScanResults
            ),
            (
                "Scanning rereads revision after verification and leaves ready replay unchanged",
                ScanConcurrency
            ),
            (
                "Lesson attachment replay precedes stale revision and byte reads",
                AttachmentReplay
            ),
            (
                "Attach and detach preserve their distinct publication lock order",
                AuthoringLockOrder
            ),
            (
                "Editorial media reads require current assignment and independent accounts",
                EditorialAuthorization
            ),
            (
                "Quarantine checks both administrator scopes and commits an unchanged replay",
                QuarantineAuthority
            ),
            (
                "Learner media compares current security stamps with ordinal equality",
                LearnerSessionProof
            ),
            (
                "Playback rechecks current membership and assets for each content request",
                PlaybackEntitlement
            ),
            (
                "Completed sessions may read quiz audio while playback requires an open session",
                CompletedQuizRead
            ),
            (
                "Owner reads retain readiness, current rights and audio ownership checks",
                OwnerReads
            )
        );

    private static Task RightsPolicy() =>
        Sync(() =>
        {
            var environment = new InMemoryStudyMedia
            {
                TeacherUploadsAllowed = false,
            };
            environment.Approvals.Add(
                new(
                    "EStudyOwned",
                    "video/mp4",
                    "en",
                    " authored ",
                    " attribution "
                )
            );
            var rights = environment.Policy.RequireRights(
                new string('a', 64),
                "video/mp4",
                new(false, null)
            );
            Equal(StudyMediaPolicy.FixtureLicense, rights.License);
            Equal("EStudyOwned: authored", rights.Evidence);
            Equal("attribution", rights.Attribution);
            environment.BundledRights = new("bundled", "evidence", "source");
            Equal(
                "bundled",
                environment
                    .Policy.RequireRights(
                        new string('a', 64),
                        "video/mp4",
                        new(false)
                    )
                    .License
            );
            environment.BundledRights = null;
            environment.Approvals.Add(environment.Approvals[0]);
            UseCaseError(403, "media.rights_unapproved", () =>
                environment.Policy.RequireRights(
                    new string('a', 64),
                    "video/mp4",
                    new(false)
                )
            );
            environment.TeacherUploadsAllowed = true;
            environment.Approvals.Clear();
            UseCaseError(400, "media.attribution_required", () =>
                environment.Policy.RequireRights(
                    new string('a', 64),
                    "video/mp4",
                    new(true, "bad\nsource")
                )
            );
            Equal(false, StudyMediaPolicy.Matches("VIDEO/MP4", "video"));
            Equal(true, StudyMediaPolicy.Matches("audio/wav", "audio"));
            Equal(65536, StudyMediaPolicy.MaxBytes("text/vtt"));
            Equal(16 * 1024 * 1024, StudyMediaPolicy.MaxBytes("video/mp4"));
            var asset = environment.AddAsset();
            environment.MediaEnabled = false;
            Equal(false, environment.Policy.IsApproved(asset));
        });

    private static async Task UploadValidation()
    {
        var environment = new InMemoryStudyMedia();
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            environment.AssetService.UploadAsync(
                environment.Teacher,
                Guid.NewGuid(),
                Guid.NewGuid(),
                "video/mp4",
                Bytes(),
                new(true, "Author"),
                default
            )
        );
        Equal(0, environment.Events.Count);
        await UseCaseErrorAsync(400, "media.invalid_request", () =>
            environment.AssetService.UploadAsync(
                environment.Teacher,
                environment.Teacher.Id,
                Guid.Empty,
                "video/mp4",
                Bytes(),
                new(true, "Author"),
                default
            )
        );
        Equal(0, environment.Events.Count);
        environment.TeacherUploadsAllowed = false;
        await UseCaseErrorAsync(403, "media.rights_unapproved", () =>
            environment.AssetService.UploadAsync(
                environment.Teacher,
                environment.Teacher.Id,
                Guid.NewGuid(),
                "video/mp4",
                Bytes(),
                new(false),
                default
            )
        );
        Equal("stage,verify:upload", string.Join(',', environment.Events));
        Equal(false, environment.LastStaged!.CanRead);
        Equal(0, environment.Transactions.Count);
        environment.TeacherUploadsAllowed = true;
        environment.SecuredActor = environment.Teacher with
        {
            Permissions = new HashSet<string>(),
        };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            Upload(environment, Guid.NewGuid(), new(true, "Author"))
        );
        Equal(false, environment.Transactions.Single().Committed);
        Equal(true, environment.Transactions.Single().Disposed);
    }

    private static async Task UploadReplay()
    {
        var environment = new InMemoryStudyMedia();
        var request = Guid.NewGuid();
        var first = await Upload(environment, request, new(true, " Author "));
        Equal("PendingScan", first.Status);
        Equal(
            environment.Teacher.Id.ToString("N") + "/" + request.ToString("N"),
            environment.Assets[first.Id].ObjectKey
        );
        Equal("Author", first.Attribution);
        Before(environment.Events, "verify:upload", "begin");
        Before(environment.Events, "asset:add", "save");
        Equal(
            true,
            environment
                .Audits.Single()
                .Details.TryGetProperty("MimeType", out _)
        );
        Equal(
            false,
            environment
                .Audits.Single()
                .Details.TryGetProperty("mimeType", out _)
        );
        Equal(false, environment.LastStaged!.CanRead);
        var second = await Upload(environment, request, new(true, "Author"));
        Equal(first, second);
        Equal(1, environment.Saves);
        Equal(1, environment.Assets.Count);
        Equal(1, environment.Audits.Count);
        Equal(true, environment.Transactions[^1].Committed);
        await UseCaseErrorAsync(409, "media.request_conflict", () =>
            Upload(environment, request, new(true, "Other source"))
        );
        Equal(false, environment.Transactions[^1].Committed);
        await UseCaseErrorAsync(409, "media.request_conflict", () =>
            environment.AssetService.UploadAsync(
                environment.Teacher,
                environment.Teacher.Id,
                request,
                "video/mp4",
                Bytes(9),
                new(true, "Author"),
                default
            )
        );
        Equal(1, environment.Assets.Count);
    }

    private static async Task UploadRollback()
    {
        var environment = new InMemoryStudyMedia
        {
            SaveError = new InvalidOperationException("save failed"),
        };
        await ThrowsAsync<InvalidOperationException>(() =>
            Upload(environment, Guid.NewGuid(), new(true, "Author"))
        );
        Equal(false, environment.Transactions.Single().Committed);
        Equal(true, environment.Transactions.Single().Disposed);
        Equal(false, environment.LastStaged!.CanRead);
        Equal(0, environment.Assets.Count);
        Equal(0, environment.Payloads.Count);
        Equal(0, environment.Audits.Count);
    }

    private static async Task ScanResults()
    {
        foreach (var status in new[] { 400, 413, 415 })
        {
            var environment = new InMemoryStudyMedia
            {
                ScanError = new(status, "scan.invalid", "invalid"),
            };
            var asset = environment.AddAsset(ready: false);
            var result = await environment.AssetService.ScanAsync(
                environment.Teacher,
                asset.Id,
                new(environment.Teacher.Id, asset.Revision),
                default
            );
            Equal("Quarantined", result.Status);
            Equal(1, environment.Saves);
            Equal(
                "Quarantined",
                environment
                    .Audits.Single()
                    .Details.GetProperty("status")
                    .GetString()
            );
            Before(environment.Events, "verify:scan", "begin");
        }
        var busy = new InMemoryStudyMedia
        {
            ScanError = new(503, "media.scan_unavailable", "unavailable"),
        };
        var pending = busy.AddAsset(ready: false);
        await UseCaseErrorAsync(503, "media.scan_unavailable", () =>
            busy.AssetService.ScanAsync(
                busy.Teacher,
                pending.Id,
                new(busy.Teacher.Id, pending.Revision),
                default
            )
        );
        Equal(0, busy.Transactions.Count);
        Equal(MediaStatus.PendingScan, pending.Status);
        var mismatch = new InMemoryStudyMedia { WrongScanHash = true };
        var different = mismatch.AddAsset(ready: false);
        Equal(
            "Quarantined",
            (
                await mismatch.AssetService.ScanAsync(
                    mismatch.Teacher,
                    different.Id,
                    new(mismatch.Teacher.Id, different.Revision),
                    default
                )
            ).Status
        );
    }

    private static async Task ScanConcurrency()
    {
        var environment = new InMemoryStudyMedia();
        var asset = environment.AddAsset(ready: false);
        var revision = asset.Revision;
        environment.BeforeSecuredOperation = () =>
            asset.Quarantine(Guid.NewGuid());
        await UseCaseErrorAsync(409, "media.stale_revision", () =>
            environment.AssetService.ScanAsync(
                environment.Teacher,
                asset.Id,
                new(environment.Teacher.Id, revision),
                default
            )
        );
        Before(environment.Events, "verify:scan", "begin");
        Before(environment.Events, "begin", "asset:find");
        Equal(0, environment.Saves);
        Equal(false, environment.Transactions.Single().Committed);
        Equal(true, environment.Transactions.Single().Disposed);
        var ready = new InMemoryStudyMedia();
        var accepted = ready.AddAsset();
        var replay = await ready.AssetService.ScanAsync(
            ready.Teacher,
            accepted.Id,
            new(ready.Teacher.Id, accepted.Revision),
            default
        );
        Equal(accepted.Revision, replay.Revision);
        Equal(false, ready.Events.Contains("verify:scan"));
        Equal(0, ready.Saves);
        Equal(true, ready.Transactions.Single().Committed);
    }

    private static async Task AttachmentReplay()
    {
        var environment = new InMemoryStudyMedia();
        var asset = environment.AddAsset();
        var block = environment.PrepareCourse(asset);
        var course = environment.Course!;
        var input = new VideoAttachInput(
            environment.Teacher.Id,
            Guid.NewGuid(),
            asset.Id,
            Title: "Replay"
        );
        var result = await environment.Authoring.AddLessonMediaAsync(
            environment.Teacher,
            course.Id,
            course.Lessons[0].Id,
            block,
            input,
            default
        );
        Equal(course.Revision, result.Revision);
        Equal(0, environment.Saves);
        Equal(false, environment.Events.Contains("asset:read"));
        Equal(false, environment.Events.Contains("block:global"));
        Equal(true, environment.Transactions.Single().Committed);
        await UseCaseErrorAsync(409, "media.stale_revision", () =>
            environment.Authoring.AddLessonMediaAsync(
                environment.Teacher,
                course.Id,
                course.Lessons[0].Id,
                block,
                input with
                {
                    VideoAssetId = Guid.NewGuid(),
                },
                default
            )
        );
        environment.GlobalBlockExists = true;
        await UseCaseErrorAsync(409, "media.stale_revision", () =>
            environment.Authoring.AddLessonMediaAsync(
                environment.Teacher,
                course.Id,
                course.Lessons[0].Id,
                Guid.NewGuid(),
                input,
                default
            )
        );
        Equal(false, environment.Events.Contains("asset:read"));
    }

    private static async Task AuthoringLockOrder()
    {
        var environment = new InMemoryStudyMedia();
        var asset = environment.AddAsset();
        var block = environment.PrepareCourse();
        var course = environment.Course!;
        await environment.Authoring.AttachAsync(
            environment.Teacher,
            course.Id,
            block,
            new(environment.Teacher.Id, course.Revision, asset.Id),
            default
        );
        Before(environment.Events, "begin", "course:id");
        Before(environment.Events, "course:id", "publication:Exclusive");
        Before(environment.Events, "publication:Exclusive", "course:find");
        Equal("media.attach", environment.Audits.Single().Action);
        Equal(
            true,
            environment
                .Audits.Single()
                .Details.TryGetProperty("VideoAssetId", out _)
        );
        environment.Events.Clear();
        environment.MediaEnabled = false;
        await environment.Authoring.DetachAsync(
            environment.Teacher,
            course.Id,
            block,
            new(environment.Teacher.Id, course.Revision),
            default
        );
        Before(environment.Events, "course:find", "publication:Exclusive");
        Before(environment.Events, "course:author", "publication:Exclusive");
        Equal(true, environment.Events.Contains("attachment:remove"));
        Equal("media.detach", environment.Audits.Last().Action);
    }

    private static async Task EditorialAuthorization()
    {
        var environment = new InMemoryStudyMedia();
        var asset = environment.AddAsset();
        var block = environment.PrepareCourse(asset);
        var course = environment.Course!;
        course.SubmitForReview(
            Guid.NewGuid(),
            Guid.NewGuid(),
            InMemoryStudyMedia.Now
        );
        course
            .ReviewRequests.Single()
            .Assign(Guid.NewGuid(), null, Guid.NewGuid());
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Editorial.ReviewerContentAsync(
                environment.Admin,
                course.Id,
                block,
                "content",
                default
            )
        );
        Equal(false, environment.Events.Contains("publication:Shared"));
        Equal(false, environment.Events.Contains("bytes:read"));
        environment.Actors[environment.Admin.Id] = environment.Admin with
        {
            Permissions = new HashSet<string>
            {
                Permissions.AdminAccess,
                Permissions.Review,
                Permissions.AssignRoles,
            },
        };
        environment.LinkedAccount = environment.Teacher.Id;
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Editorial.ReviewerContentAsync(
                environment.Admin,
                course.Id,
                block,
                "content",
                default
            )
        );
        Equal(false, environment.Events.Contains("publication:Shared"));
        environment.LinkedAccount = null;
        var content = await environment.Editorial.ReviewerContentAsync(
            environment.Admin,
            course.Id,
            block,
            "content",
            default
        );
        Equal(asset.MimeType, content.MimeType);
        Before(environment.Events, "publication:Shared", "bytes:read");
        environment.Events.Clear();
        environment.Blocked = true;
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Editorial.ReviewerContentAsync(
                environment.Admin,
                course.Id,
                block,
                "content",
                default
            )
        );
        Equal(false, environment.Events.Contains("bytes:read"));
        Equal(false, environment.Transactions[^1].Committed);
    }

    private static async Task QuarantineAuthority()
    {
        var environment = new InMemoryStudyMedia();
        var asset = environment.AddAsset();
        environment.Scopes.Remove(UserManagementScope.AllLearners);
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            environment.AssetService.QuarantineAsync(
                asset.Id,
                new(InMemoryStudyMedia.AdminId, asset.Revision, null),
                default
            )
        );
        Equal(false, environment.Events.Contains("asset:find"));
        Equal(false, environment.Transactions.Single().Committed);
        environment.Scopes.Add(UserManagementScope.AllLearners);
        await UseCaseErrorAsync(400, "media.reason_required", () =>
            environment.AssetService.QuarantineAsync(
                asset.Id,
                new(InMemoryStudyMedia.AdminId, asset.Revision, " "),
                default
            )
        );
        var quarantined = await environment.AssetService.QuarantineAsync(
            asset.Id,
            new(InMemoryStudyMedia.AdminId, asset.Revision, " reason "),
            default
        );
        Equal("Quarantined", quarantined.Status);
        Equal(
            "reason",
            environment
                .Audits.Single()
                .Details.GetProperty("reason")
                .GetString()
        );
        Equal(1, environment.Saves);
        var replay = await environment.AssetService.QuarantineAsync(
            asset.Id,
            new(InMemoryStudyMedia.AdminId, quarantined.Revision, "reason"),
            default
        );
        Equal(quarantined, replay);
        Equal(1, environment.Saves);
        Equal(1, environment.Audits.Count);
        Equal(true, environment.Transactions[^1].Committed);
    }

    private static async Task LearnerSessionProof()
    {
        var environment = new InMemoryStudyMedia
        {
            CurrentStamp = "currentstamp",
        };
        await UseCaseErrorAsync(401, "identity.invalid_session", () =>
            environment.Sessions.PlaybackAsync(
                environment.Learner,
                Guid.NewGuid(),
                Guid.NewGuid(),
                default
            )
        );
        Equal(
            "begin,session:proof,session:stamp,rollback",
            string.Join(',', environment.Events)
        );
        Equal(true, environment.Transactions.Single().Disposed);
        environment.Events.Clear();
        await UseCaseErrorAsync(401, "identity.invalid_session", () =>
            environment.Sessions.PlaybackAsync(
                environment.Teacher,
                Guid.NewGuid(),
                Guid.NewGuid(),
                default
            )
        );
        Equal(false, environment.Events.Contains("session:stamp"));
        environment.CurrentStamp = "CurrentStamp";
        environment.Actors[environment.Learner.Id] = environment.Learner with
        {
            AccountKind = "Teacher",
        };
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Sessions.PlaybackAsync(
                environment.Learner,
                Guid.NewGuid(),
                Guid.NewGuid(),
                default
            )
        );
        Equal(
            false,
            environment.Events.Any(e =>
                e.StartsWith("pin:", StringComparison.Ordinal)
            )
        );
    }

    private static async Task PlaybackEntitlement()
    {
        var environment = new InMemoryStudyMedia();
        var asset = environment.AddAsset();
        var block = environment.PrepareCourse(asset);
        var pin = environment.Pin!;
        var playback = await environment.Sessions.PlaybackAsync(
            environment.Learner,
            pin.Id,
            block,
            default
        );
        Equal("Ready", playback.State);
        Equal(
            $"/api/v1/sessions/{pin.Id:D}/video/{block:D}/content",
            playback.VideoUrl
        );
        Equal(true, playback.AllowMissingCompanions);
        Equal(3, environment.Events.Count(e => e == "pin:False"));
        Before(environment.Events, "session:stamp", "publication:Shared");
        Before(environment.Events, "publication:Shared", "version:published");
        var content = await environment.Sessions.SessionContentAsync(
            environment.Learner,
            pin.Id,
            block,
            "content",
            default
        );
        Equal(4, content.Content.Length);
        environment.Assets[asset.Id].Quarantine(Guid.NewGuid());
        Equal(
            "Unavailable",
            (
                await environment.Sessions.PlaybackAsync(
                    environment.Learner,
                    pin.Id,
                    block,
                    default
                )
            ).State
        );
        Equal(true, environment.Transactions[^1].Committed);
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Sessions.SessionContentAsync(
                environment.Learner,
                pin.Id,
                block,
                "content",
                default
            )
        );
        Equal(false, environment.Transactions[^1].Committed);
        environment.PublishedReadable = false;
        await UseCaseErrorAsync(404, "content.not_found", () =>
            environment.Sessions.PlaybackAsync(
                environment.Learner,
                pin.Id,
                block,
                default
            )
        );
        environment.PublishedReadable = true;
        environment.SessionOwner = Guid.NewGuid();
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Sessions.PlaybackAsync(
                environment.Learner,
                pin.Id,
                block,
                default
            )
        );
    }

    private static async Task CompletedQuizRead()
    {
        var environment = new InMemoryStudyMedia();
        var audio = environment.AddAsset("audio/wav");
        var block = environment.PrepareCourse();
        environment.Pin = environment.Pin! with { Status = "Completed" };
        var pin = environment.Pin;
        environment.Quiz = new(
            JsonSerializer.Serialize(
                new
                {
                    prompt = "Listen",
                    questions = new[]
                    {
                        new
                        {
                            id = "q1",
                            prompt = "Choose",
                            options = new[]
                            {
                                new { id = "a1", text = "One" },
                                new { id = "a2", text = "Two" },
                            },
                            audioAssetId = audio.Id,
                        },
                    },
                }
            ),
            "{\"answers\":[{\"questionId\":\"q1\",\"optionId\":\"a1\"}]}",
            QuizExercise.Version
        );
        var bytes = await environment.Sessions.SessionQuizAudioAsync(
            environment.Learner,
            pin.Id,
            block,
            "q1",
            default
        );
        Equal("audio/wav", bytes.MimeType);
        Before(environment.Events, "pin:True", "publication:Shared");
        Before(environment.Events, "publication:Shared", "quiz:read");
        Equal(true, environment.Transactions.Single().Committed);
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Sessions.PlaybackAsync(
                environment.Learner,
                pin.Id,
                block,
                default
            )
        );
        environment.Quiz = environment.Quiz with { SchemaVersion = "quiz/2" };
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.Sessions.SessionQuizAudioAsync(
                environment.Learner,
                pin.Id,
                block,
                "q1",
                default
            )
        );
        Equal(false, environment.Transactions[^1].Committed);
    }

    private static async Task OwnerReads()
    {
        var environment = new InMemoryStudyMedia();
        var asset = environment.AddAsset("audio/wav");
        Equal(
            "audio/wav",
            (
                await environment.AssetService.OwnerContentAsync(
                    environment.Teacher,
                    asset.Id,
                    default
                )
            ).MimeType
        );
        await environment.AssetService.RequireOwnedAudioAsync(
            environment.Teacher.Id,
            asset.Id,
            default
        );
        await UseCaseErrorAsync(409, "media.question_audio_unavailable", () =>
            environment.AssetService.RequireOwnedAudioAsync(
                Guid.NewGuid(),
                asset.Id,
                default
            )
        );
        environment.TeacherUploadsAllowed = false;
        await UseCaseErrorAsync(404, "media.not_found", () =>
            environment.AssetService.OwnerContentAsync(
                environment.Teacher,
                asset.Id,
                default
            )
        );
        environment.TeacherUploadsAllowed = true;
        var pending = environment.AddAsset(ready: false);
        await UseCaseErrorAsync(409, "media.not_ready", () =>
            environment.AssetService.OwnerContentAsync(
                environment.Teacher,
                pending.Id,
                default
            )
        );
        environment.MediaEnabled = false;
        await UseCaseErrorAsync(503, "media.policy_unavailable", () =>
            environment.AssetService.RequireOwnedAudioAsync(
                environment.Teacher.Id,
                asset.Id,
                default
            )
        );
    }

    private static MemoryStream Bytes(byte value = 1) =>
        new([value, 2, 3, 4], writable: false);

    private static Task<MediaAssetView> Upload(
        InMemoryStudyMedia environment,
        Guid request,
        MediaUploadRights rights
    ) =>
        environment.AssetService.UploadAsync(
            environment.Teacher,
            environment.Teacher.Id,
            request,
            "video/mp4",
            Bytes(),
            rights,
            default
        );

    private static void Before(
        IReadOnlyList<string> events,
        string first,
        string second
    )
    {
        var values = events.ToList();
        var left = values.IndexOf(first);
        var right = values.IndexOf(second);
        if (left < 0 || right < 0 || left >= right)
            throw new InvalidOperationException(
                $"Expected {first} before {second}: {string.Join(',', events)}."
            );
    }
}
