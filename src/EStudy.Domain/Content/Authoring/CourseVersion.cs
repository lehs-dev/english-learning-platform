using EStudy.Domain.Common;
using EStudy.Domain.Media;

namespace EStudy.Domain.Content;

// Course version aggregate; publication switching is a separate consistency boundary.
public sealed class CourseVersion
{
    private readonly List<Section> _sections = [];
    private readonly List<Lesson> _lessons = [];
    private readonly List<Topic> _topics = [];
    private readonly List<EditorialReviewRequest> _reviewRequests = [];
    private readonly List<CourseContributor> _contributors = [];

    private CourseVersion() { }

    public Guid Id { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BasedOnVersionId { get; private set; }
    public Guid AuthorId { get; private set; }
    public bool ContributorProvenanceComplete { get; private set; }
    public IReadOnlyList<CourseContributor> Contributors =>
        _contributors.AsReadOnly();
    public int Number { get; private set; }
    public string Title { get; private set; } = null!;
    public ProficiencyLevel Level { get; private set; }
    public int PriceVnd { get; private set; }
    public string? Summary { get; private set; }
    public string? Objective { get; private set; }
    public PublicationStatus Status { get; private set; }
    public string? ReviewNote { get; private set; }
    public Guid? ReviewerId { get; private set; }
    public DateTimeOffset? CreatedAt { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? ArchivedAt { get; private set; }
    public Guid Revision { get; private set; }
    public decimal? PassThresholdOverride { get; private set; }
    public IReadOnlyList<Section> Sections => _sections.AsReadOnly();

    // EF maps a flat collection using the CourseVersionId shadow key. Section owns lesson order.
    // Keep the same lesson instances in both collections when adding, removing or cloning.
    public IReadOnlyList<Lesson> Lessons => _lessons.AsReadOnly();
    public IReadOnlyList<Topic> Topics => _topics.AsReadOnly();
    public IReadOnlyList<EditorialReviewRequest> ReviewRequests =>
        _reviewRequests.AsReadOnly();
    public Guid? OpenReviewRequestId => OpenReviewRequest?.Id;
    public Guid? ApprovedReviewRequestId => ApprovedReviewRequest?.Id;
    public Section? DefaultSection =>
        _sections.FirstOrDefault(s => s.IsDefault);

    private EditorialReviewRequest? LatestReviewRequest =>
        _reviewRequests.MaxBy(request => request.Round);
    private EditorialReviewRequest? OpenReviewRequest =>
        Status == PublicationStatus.InReview
        && LatestReviewRequest is { Status: EditorialReviewStatus.Open } request
        && request.CourseVersionId == Id
        && request.SubmittedRevision == Revision
        && request.Revision == Revision
            ? request
            : null;
    private EditorialReviewRequest? ApprovedReviewRequest =>
        Status == PublicationStatus.Approved
        && LatestReviewRequest
            is { Status: EditorialReviewStatus.Approved } request
        && request.CourseVersionId == Id
        && request.Revision == Revision
        && request.DecidedAt.HasValue
        && request.DecidedBy is { } reviewer
        && reviewer == ReviewerId
        && IsIndependent(reviewer)
        && request.Reason is null
        && ReviewNote is null
            ? request
            : null;

    public static CourseVersion Create(
        Guid courseId,
        Guid versionId,
        Guid authorId,
        string title,
        ProficiencyLevel level,
        Guid revision,
        string? summary = null,
        string? objective = null,
        IReadOnlyList<Topic>? topics = null,
        int priceVnd = 0,
        DateTimeOffset? createdAt = null
    )
    {
        if (
            courseId == Guid.Empty
            || versionId == Guid.Empty
            || authorId == Guid.Empty
            || revision == Guid.Empty
        )
            throw new DomainException(
                "content.invalid_id",
                "Identifiers are required."
            );
        if (!Enum.IsDefined(level))
            throw new DomainException(
                "content.invalid_level",
                "Invalid level."
            );
        CheckPrice(priceVnd);
        var validatedTopics = ValidateTopics(topics);
        var version = new CourseVersion
        {
            Id = versionId,
            CourseId = courseId,
            AuthorId = authorId,
            ContributorProvenanceComplete = true,
            Number = 1,
            Title = Required(title, 160),
            Level = level,
            PriceVnd = priceVnd,
            Summary = Optional(summary, 2000),
            Objective = Optional(objective, 1000),
            Status = PublicationStatus.Draft,
            CreatedAt = createdAt,
            Revision = revision,
        };
        version._topics.AddRange(validatedTopics);
        version.RecordContribution(authorId);
        return version;
    }

    public IEnumerable<Guid> SnapshotEntityIds() =>
        CourseSnapshotIds.Enumerate(this);

    public CourseVersion CloneAsDraft(
        int number,
        Guid revision,
        IReadOnlyDictionary<Guid, Guid> physicalIds,
        DateTimeOffset? createdAt = null
    )
    {
        if (Status != PublicationStatus.Published)
            throw new DomainException(
                "content.invalid_transition",
                "Only a published version can be cloned."
            );
        if (number <= Number)
            throw new DomainException(
                "content.invalid_version",
                "The new version number must be greater than the source."
            );
        CheckRevision(revision);
        CourseSnapshotIds.Validate(this, physicalIds);

        var draft = new CourseVersion
        {
            Id = physicalIds[Id],
            CourseId = CourseId,
            BasedOnVersionId = Id,
            AuthorId = AuthorId,
            ContributorProvenanceComplete = ContributorProvenanceComplete,
            Number = number,
            Title = Title,
            Level = Level,
            PriceVnd = PriceVnd,
            PassThresholdOverride = PassThresholdOverride,
            Summary = Summary,
            Objective = Objective,
            Status = PublicationStatus.Draft,
            CreatedAt = createdAt,
            Revision = revision,
        };

        // Preserve contributor lineage across versions.
        foreach (var contributor in _contributors)
            draft._contributors.Add(
                new CourseContributor(
                    draft.Id,
                    contributor.UserId,
                    contributor.OriginVersionId
                )
            );
        draft.RecordContribution(AuthorId);

        // Topics are immutable shared catalogue entries.
        draft._topics.AddRange(_topics);
        foreach (var section in _sections.OrderBy(s => s.Position))
        {
            var copy = section.CopyForDraft(physicalIds);
            draft._sections.Add(copy);
            draft._lessons.AddRange(copy.Lessons);
        }

        return draft;
    }

    private static List<Topic> ValidateTopics(IReadOnlyList<Topic>? topics)
    {
        if (topics is null || topics.Count == 0)
            return [];
        if (topics.Count > Topic.MaxPerCourse)
            throw new DomainException(
                "content.invalid_topic",
                $"Choose at most {Topic.MaxPerCourse} topics."
            );
        if (
            topics.Any(t => t is null)
            || topics.Select(t => t.Id).Distinct().Count() != topics.Count
        )
            throw new DomainException(
                "content.invalid_topic",
                "Topics must be distinct."
            );
        if (topics.Any(t => !Topic.IsCatalogueTopic(t)))
            throw new DomainException(
                "content.invalid_topic",
                "Topics must come from the predefined list."
            );
        return topics.ToList();
    }

    public void AddSection(
        Guid id,
        string title,
        string? objective,
        Guid revision
    )
    {
        RequireEditable();
        if (
            id == Guid.Empty
            || _sections.Any(s => s.Id == id || s.LogicalId == id)
        )
            throw new DomainException(
                "content.invalid_section",
                "Section identifier is invalid or duplicated."
            );
        var section = new Section(
            id,
            Required(title, 160),
            Optional(objective, 1000),
            _sections.Count + 1,
            false
        );
        CheckRevision(revision);
        _sections.Add(section);
        Revision = revision;
    }

    public void RenameSection(
        Guid sectionId,
        string title,
        string? objective,
        Guid revision
    )
    {
        RequireEditable();
        var section = FindSection(sectionId);
        var validatedTitle = Required(title, 160);
        var validatedObjective = Optional(objective, 1000);
        CheckRevision(revision);
        section.Rename(validatedTitle, validatedObjective);
        Revision = revision;
    }

    public Section RemoveEmptySection(Guid sectionId, Guid revision)
    {
        RequireEditable(revision);
        var section = FindSection(sectionId);
        if (section.Lessons.Count > 0)
            throw new DomainException(
                "content.section_not_empty",
                "Chuyển hoặc xóa các bài học trước khi xóa chương."
            );
        _sections.Remove(section);
        _sections.Sort(
            (left, right) => left.Position.CompareTo(right.Position)
        );
        for (var index = 0; index < _sections.Count; index++)
            _sections[index].SetPosition(index + 1);
        Revision = revision;
        return section;
    }

    // Validate the revision before creating the default section to keep rejected edits atomic.
    public void AddLesson(
        Guid id,
        string title,
        string instruction,
        Guid revision,
        Guid? sectionId,
        Guid defaultSectionId,
        Guid instructionBlockId
    )
    {
        RequireEditable();
        if (
            id == Guid.Empty
            || instructionBlockId == Guid.Empty
            || _lessons.Any(l => l.Id == id || l.LogicalId == id)
        )
            throw new DomainException(
                "content.invalid_lesson",
                "Lesson identifier is invalid or duplicated."
            );
        var validatedTitle = Required(title, 160);
        var validatedInstruction = Required(instruction, 4000);
        CheckRevision(revision);
        var section = ResolveTargetSection(sectionId, defaultSectionId);
        var lesson = new Lesson(
            id,
            section.Id,
            validatedTitle,
            section.Lessons.Count + 1
        );
        lesson.AddInstruction(instructionBlockId, validatedInstruction);
        section.AddLesson(lesson);
        _lessons.Add(lesson);
        Revision = revision;
    }

    public void EditLesson(
        Guid lessonId,
        string title,
        string instruction,
        Guid revision,
        Guid instructionBlockId
    )
    {
        RequireEditable();
        var lesson = FindLesson(lessonId);
        var validatedTitle = Required(title, 160);
        var validatedInstruction = Required(instruction, 4000);
        CheckRevision(revision);
        lesson.Edit(validatedTitle, validatedInstruction, instructionBlockId);
        Revision = revision;
    }

    public void EditDetails(
        string title,
        string? summary,
        string? objective,
        Guid revision,
        ProficiencyLevel? level = null,
        int? priceVnd = null,
        IReadOnlyList<Topic>? topics = null
    )
    {
        RequireEditable();
        var validatedTitle = Required(title, 160);
        var validatedSummary = Optional(summary, 2000);
        var validatedObjective = Optional(objective, 1000);
        if (level.HasValue && !Enum.IsDefined(level.Value))
            throw new DomainException(
                "content.invalid_level",
                "Chọn trình độ A1–C2."
            );
        if (priceVnd.HasValue)
            CheckPrice(priceVnd.Value);
        var validatedTopics = topics is null ? null : ValidateTopics(topics);
        CheckRevision(revision);
        Title = validatedTitle;
        Summary = validatedSummary;
        Objective = validatedObjective;
        if (level.HasValue)
            Level = level.Value;
        if (priceVnd.HasValue)
            PriceVnd = priceVnd.Value;
        if (validatedTopics is not null)
        {
            _topics.RemoveAll(topic =>
                !validatedTopics.Any(valid => valid.Id == topic.Id)
            );
            _topics.AddRange(
                validatedTopics
                    .Where(topic =>
                        !_topics.Any(existing => existing.Id == topic.Id)
                    )
                    .ToArray()
            );
        }
        Revision = revision;
    }

    private static void CheckPrice(int priceVnd)
    {
        if (priceVnd < 0)
            throw new DomainException(
                "content.invalid_price",
                "Giá VND phải là số nguyên từ 0 trở lên."
            );
    }

    public Lesson RemoveLesson(Guid lessonId, Guid revision)
    {
        RequireEditable(revision);
        var lesson = FindLesson(lessonId);
        var section = FindSection(lesson.SectionId);
        section.RemoveLesson(lesson);
        _lessons.Remove(lesson);
        Revision = revision;
        return lesson;
    }

    public ContentBlock RemoveExercise(
        Guid lessonId,
        Guid blockId,
        Guid revision
    )
    {
        RequireEditable(revision);
        var lesson = FindLesson(lessonId);
        var block = lesson.FindExercise(blockId);
        lesson.RemoveBlock(block);
        Revision = revision;
        return block;
    }

    public void EditTypingExercise(
        Guid lessonId,
        Guid blockId,
        string prompt,
        string expected,
        Guid revision
    )
    {
        RequireEditable(revision);
        FindLesson(lessonId).FindExercise(blockId).EditTyping(prompt, expected);
        Revision = revision;
    }

    public QuizExercise ReadQuiz(Guid lessonId, Guid blockId) =>
        FindLesson(lessonId).FindExercise(blockId).ReadQuiz();

    public void EditQuiz(
        Guid lessonId,
        Guid blockId,
        string prompt,
        string rubric,
        Guid revision
    )
    {
        RequireEditable(revision);
        FindLesson(lessonId).FindExercise(blockId).EditQuiz(prompt, rubric);
        Revision = revision;
    }

    public void AddInstructionBlock(
        Guid lessonId,
        string text,
        Guid revision,
        Guid blockId,
        bool requiresAcknowledgment = false
    )
    {
        RequireEditable();
        var lesson = FindLesson(lessonId);
        var validatedText = Required(text, 4000);
        lesson.RequireNewBlockId(blockId);
        CheckRevision(revision);
        lesson.AddInstruction(blockId, validatedText, requiresAcknowledgment);
        Revision = revision;
    }

    public void EditInstructionBlock(
        Guid lessonId,
        Guid blockId,
        string text,
        bool requiresAcknowledgment,
        Guid revision
    )
    {
        RequireEditable(revision);
        var block = FindLesson(lessonId).FindInstruction(blockId);
        block.EditInstruction(Required(text, 4000), requiresAcknowledgment);
        Revision = revision;
    }

    public ContentBlock RemoveInstructionBlock(
        Guid lessonId,
        Guid blockId,
        Guid revision
    )
    {
        RequireEditable(revision);
        var lesson = FindLesson(lessonId);
        var block = lesson.FindInstruction(blockId);
        lesson.RemoveBlock(block);
        Revision = revision;
        return block;
    }

    public void ReorderBlocks(
        Guid lessonId,
        IReadOnlyList<Guid> blockIds,
        Guid revision
    )
    {
        var ordered = CourseOrder.Resolve(
            FindLesson(lessonId).Blocks,
            blockIds,
            block => block.Id
        );
        RequireEditable(revision);
        for (var i = 0; i < ordered.Length; i++)
            ordered[i].SetPosition(i + 1);
        Revision = revision;
    }

    public void AddExercise(
        Guid lessonId,
        ExerciseType type,
        string promptJson,
        string answerJson,
        string? feedback,
        int maxPoints,
        bool required,
        Guid revision,
        Guid blockId,
        Guid exerciseId,
        string? hint = null,
        bool normalizeTypingAnswer = false
    )
    {
        RequireEditable();
        var lesson = FindLesson(lessonId);
        var block = lesson.PrepareExercise(
            blockId,
            exerciseId,
            type,
            promptJson,
            answerJson,
            Optional(feedback, 2000),
            maxPoints,
            required,
            Optional(hint, 2000),
            normalizeTypingAnswer
        );
        CheckRevision(revision);
        lesson.AddBlock(block);
        Revision = revision;
    }

    public void ReorderSections(IReadOnlyList<Guid> sectionIds, Guid revision)
    {
        var ordered = CourseOrder.Resolve(_sections, sectionIds, section =>
            section.Id
        );
        RequireEditable(revision);
        for (var i = 0; i < ordered.Length; i++)
            ordered[i].SetPosition(i + 1);
        _sections.Clear();
        _sections.AddRange(ordered);
        Revision = revision;
    }

    public void ReorderLessons(
        Guid sectionId,
        IReadOnlyList<Guid> lessonIds,
        Guid revision
    )
    {
        var section = FindSection(sectionId);
        var ordered = CourseOrder.Resolve(section.Lessons, lessonIds, lesson =>
            lesson.Id
        );
        RequireEditable(revision);
        section.Reorder(ordered);
        Revision = revision;
    }

    public void MoveLesson(
        Guid lessonId,
        Guid targetSectionId,
        int? position,
        Guid revision
    )
    {
        var lesson = FindLesson(lessonId);
        var target = FindSection(targetSectionId);
        var source = FindSection(lesson.SectionId);
        var insertAt = target.InsertionPosition(lesson, position);
        RequireEditable(revision);
        source.MoveLessonTo(lesson, target, insertAt);
        Revision = revision;
    }

    // A course without sections acquires its default section on the first unassigned lesson.
    private Section ResolveTargetSection(Guid? sectionId, Guid defaultSectionId)
    {
        if (sectionId.HasValue)
            return FindSection(sectionId.Value);
        if (DefaultSection is { } existing)
            return existing;
        if (
            defaultSectionId == Guid.Empty
            || _sections.Any(s =>
                s.Id == defaultSectionId || s.LogicalId == defaultSectionId
            )
        )
            throw new DomainException(
                "content.invalid_section",
                "Default section identifier is invalid or duplicated."
            );
        var created = new Section(
            defaultSectionId,
            Section.DefaultTitle,
            null,
            _sections.Count + 1,
            true
        );
        _sections.Add(created);
        return created;
    }

    private Section FindSection(Guid sectionId) =>
        _sections.FirstOrDefault(s => s.Id == sectionId)
        ?? throw new DomainException("content.not_found", "Section not found.");

    private Lesson FindLesson(Guid lessonId) =>
        _lessons.FirstOrDefault(l => l.Id == lessonId)
        ?? throw new DomainException("content.not_found", "Lesson not found.");

    private ContentBlock FindBlock(Guid blockId) =>
        _lessons
            .SelectMany(lesson => lesson.Blocks)
            .SingleOrDefault(block => block.Id == blockId)
        ?? throw new DomainException("content.not_found", "Block not found.");

    public void SubmitForReview(
        Guid revision,
        Guid requestId,
        DateTimeOffset now,
        Guid? submittedBy = null
    )
    {
        RequireEditable();
        if (_sections.Count == 0 || _lessons.Count == 0)
            throw new DomainException(
                "content.empty_course",
                "Add at least one lesson before review."
            );
        foreach (var lesson in _lessons)
            lesson.ValidateForReview();
        CheckRevision(revision);
        if (_reviewRequests.Any(r => r.Status == EditorialReviewStatus.Open))
            throw new DomainException(
                "content.invalid_transition",
                "A review request is already open."
            );
        var round =
            _reviewRequests.Count == 0
                ? 1
                : checked(_reviewRequests.Max(r => r.Round) + 1);
        var submitter = submittedBy ?? AuthorId;
        if (submitter == Guid.Empty)
            throw new DomainException(
                "content.invalid_contributor",
                "Valid submitter required."
            );
        var request = new EditorialReviewRequest(
            requestId,
            Id,
            round,
            submitter,
            now,
            revision
        );
        RecordContribution(submitter);
        _reviewRequests.Add(request);
        Status = PublicationStatus.InReview;
        ReviewNote = null;
        ReviewerId = null;
        Revision = revision;
    }

    public void Approve(
        Guid reviewer,
        Guid revision,
        DateTimeOffset now,
        Guid? requestId = null
    )
    {
        RequireReview(reviewer);
        CheckRevision(revision);
        RequireReviewRequest(OpenReviewRequest, requestId)
            .Decide(reviewer, null, revision, now);
        Status = PublicationStatus.Approved;
        ReviewerId = reviewer;
        ReviewNote = null;
        Revision = revision;
    }

    public void RequestChanges(
        Guid reviewer,
        string note,
        Guid revision,
        DateTimeOffset now,
        Guid? requestId = null
    )
    {
        RequireReview(reviewer);
        var validated = Required(note, 2000);
        CheckRevision(revision);
        // A legacy return lets the author resubmit without fabricating a historical round.
        if (_reviewRequests.Count > 0 || requestId.HasValue)
            RequireReviewRequest(OpenReviewRequest, requestId)
                .Decide(reviewer, validated, revision, now);
        Status = PublicationStatus.ChangesRequested;
        ReviewNote = validated;
        ReviewerId = reviewer;
        Revision = revision;
    }

    public void ReopenApprovedForEditing(Guid author, Guid revision)
    {
        if (author != AuthorId || ApprovedReviewRequest is null)
            throw new DomainException(
                "content.invalid_transition",
                "Chỉ tác giả có thể mở lại bản đã duyệt để biên soạn."
            );
        CheckRevision(revision);
        Status = PublicationStatus.Draft;
        ReviewerId = null;
        Revision = revision;
    }

    private EditorialReviewRequest RequireReviewRequest(
        EditorialReviewRequest? current,
        Guid? requestId
    )
    {
        if (_reviewRequests.Count == 0 && !requestId.HasValue)
            throw new DomainException(
                "content.review_round_required",
                "Submit the version for a new review round."
            );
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

    public void Publish(
        Guid publisher,
        DateTimeOffset now,
        Guid revision,
        Guid? requestId = null
    )
    {
        if (Status != PublicationStatus.Approved)
            throw new DomainException(
                "content.invalid_transition",
                "Approval is required before publication."
            );
        if (!IsIndependent(publisher))
            throw new DomainException(
                "content.self_publish",
                "Contributors cannot publish this content."
            );
        RequireContributorProvenance();
        CheckRevision(revision);
        RequireReviewRequest(ApprovedReviewRequest, requestId);
        Status = PublicationStatus.Published;
        PublishedAt = now;
        Revision = revision;
    }

    public void Archive(DateTimeOffset now, Guid revision)
    {
        if (
            Status != PublicationStatus.Published
            || ArchivedAt.HasValue
            || PublishedAt > now
        )
            throw new DomainException(
                "content.invalid_transition",
                "Chỉ lưu trữ được phiên bản đang công bố."
            );
        CheckRevision(revision);
        ArchivedAt = now;
        Revision = revision;
    }

    public void AttachVideo(
        Guid blockId,
        Guid videoId,
        Guid? captionsId,
        Guid? transcriptId,
        Guid revision,
        bool audio = false,
        bool replace = false
    )
    {
        RequireEditable(revision);
        var block = FindBlock(blockId);
        block.AttachVideo(
            VideoAttachment.Create(blockId, videoId, captionsId, transcriptId),
            audio,
            replace
        );
        Revision = revision;
    }

    public VideoAttachment DetachMedia(Guid blockId, Guid revision)
    {
        RequireEditable(revision);
        var removed = FindBlock(blockId).DetachMedia();
        Revision = revision;
        return removed;
    }

    public void RestoreAccess(
        Guid expectedRevision,
        Guid revision,
        Guid moderator
    )
    {
        if (Status != PublicationStatus.Published || !IsIndependent(moderator))
            throw new DomainException(
                "content.restore_forbidden",
                "An independent moderator must restore a published version."
            );
        if (Revision != expectedRevision)
            throw new DomainException(
                "content.stale_revision",
                "Refresh the version and retry."
            );
        CheckRevision(revision);
        Revision = revision;
    }

    public void ConfigurePassThreshold(
        Guid? lessonId,
        decimal? threshold,
        Guid revision
    )
    {
        RequireEditable(revision);
        if (
            threshold.HasValue
            && !EStudy.Domain.Learning.ScoringPolicyVersion.IsThresholdValid(
                threshold.Value
            )
        )
            throw new DomainException(
                "content.invalid_threshold",
                "Pass threshold must be 0–100 with at most six decimal places."
            );
        if (lessonId is { } id)
            FindLesson(id).SetPassThreshold(threshold);
        else
            PassThresholdOverride = threshold;
        Revision = revision;
    }

    private void RequireEditable(Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
    }

    private void RequireEditable()
    {
        if (
            Status
            is not (
                PublicationStatus.Draft
                or PublicationStatus.ChangesRequested
            )
        )
            throw new DomainException(
                "content.not_editable",
                "Only draft or returned versions can be edited."
            );
    }

    private void RequireReview(Guid reviewer)
    {
        if (Status != PublicationStatus.InReview)
            throw new DomainException(
                "content.invalid_transition",
                "Version is not under review."
            );
        if (!IsIndependent(reviewer))
            throw new DomainException(
                "content.self_review",
                "Contributors cannot review this content."
            );
        RequireContributorProvenance();
    }

    public bool IsIndependent(Guid actor) =>
        actor != Guid.Empty
        && actor != AuthorId
        && !_contributors.Any(c => c.UserId == actor)
        && !_reviewRequests.Any(request => request.SubmittedBy == actor);

    // Application calls only for a successful authorized authoring mutation.
    // The first evidence remains immutable even after assignment revocation.
    public void RecordContribution(Guid actor)
    {
        if (
            actor == Guid.Empty
            || Status
                is PublicationStatus.Approved
                    or PublicationStatus.Published
                    or PublicationStatus.Archived
        )
            throw new DomainException(
                "content.invalid_contributor",
                "A valid contribution to editable content is required."
            );
        if (!_contributors.Any(c => c.UserId == actor))
            _contributors.Add(new CourseContributor(Id, actor, Id));
    }

    private void RequireContributorProvenance()
    {
        if (
            !ContributorProvenanceComplete
            || !_contributors.Any(c => c.UserId == AuthorId)
        )
            throw new DomainException(
                "content.contributor_provenance_required",
                "Contributor history requires verified remediation before review or publication."
            );
    }

    private void CheckRevision(Guid revision)
    {
        if (revision == Guid.Empty || revision == Revision)
            throw new DomainException(
                "content.invalid_revision",
                "A new revision is required."
            );
    }

    private static string Required(string? value, int max)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > max)
            throw new DomainException(
                "content.invalid_text",
                $"Text must contain 1 to {max} characters."
            );
        return trimmed;
    }

    private static string? Optional(string? value, int max)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;
        if (trimmed.Length > max)
            throw new DomainException(
                "content.invalid_text",
                $"Text must contain at most {max} characters."
            );
        return trimmed;
    }
}
