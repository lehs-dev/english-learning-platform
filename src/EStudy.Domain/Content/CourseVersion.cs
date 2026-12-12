using EStudy.Domain.Common;
using EStudy.Domain.Media;

namespace EStudy.Domain.Content;

public enum PublicationStatus { Draft, InReview, ChangesRequested, Approved, Published, Archived }
public enum ProficiencyLevel { A1, A2, B1, B2, C1, C2 }

// Course version aggregate; publication switching is a separate consistency boundary.
public sealed class CourseVersion
{
    private readonly List<Section> _sections = [];
    private readonly List<Lesson> _lessons = [];
    private readonly List<Topic> _topics = [];
    private readonly List<ReviewRequest> _reviewRequests = [];
    private readonly List<CourseContributor> _contributors = [];
    private CourseVersion() { }
    public Guid Id { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BasedOnVersionId { get; private set; }
    public Guid AuthorId { get; private set; }
    public bool ContributorProvenanceComplete { get; private set; }
    public IReadOnlyList<CourseContributor> Contributors => _contributors.AsReadOnly();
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
    // Flat lesson list, kept in sync with the section lists by the methods
    // below: EF maps it (with the CourseVersionId shadow FK) for reads, while
    // Section owns the per-section order. Only CourseVersion methods mutate
    // either list, so the two views cannot diverge.
    public IReadOnlyList<Lesson> Lessons => _lessons.AsReadOnly();
    public IReadOnlyList<Topic> Topics => _topics.AsReadOnly();
    public IReadOnlyList<ReviewRequest> ReviewRequests => _reviewRequests.AsReadOnly();
    public Guid? OpenReviewRequestId => OpenReviewRequest?.Id;
    public Guid? ApprovedReviewRequestId => ApprovedReviewRequest?.Id;
    public Section? DefaultSection => _sections.FirstOrDefault(s => s.IsDefault);

    private ReviewRequest? LatestReviewRequest => _reviewRequests.MaxBy(request => request.Round);
    private ReviewRequest? OpenReviewRequest =>
        Status == PublicationStatus.InReview && LatestReviewRequest is { Status: ReviewRequestStatus.Open } request
        && request.CourseVersionId == Id && request.SubmittedRevision == Revision && request.Revision == Revision
            ? request : null;
    private ReviewRequest? ApprovedReviewRequest =>
        Status == PublicationStatus.Approved && LatestReviewRequest is { Status: ReviewRequestStatus.Approved } request
        && request.CourseVersionId == Id && request.Revision == Revision && request.DecidedAt.HasValue
        && request.DecidedBy is { } reviewer && reviewer == ReviewerId && IsIndependent(reviewer)
        && request.Reason is null && ReviewNote is null
            ? request : null;

    public static CourseVersion Create(Guid courseId, Guid versionId, Guid authorId, string title, ProficiencyLevel level, Guid revision,
        string? summary = null, string? objective = null, IReadOnlyList<Topic>? topics = null, int priceVnd = 0,
        DateTimeOffset? createdAt = null)
    {
        if (courseId == Guid.Empty || versionId == Guid.Empty || authorId == Guid.Empty || revision == Guid.Empty)
            throw new DomainException("content.invalid_id", "Identifiers are required.");
        if (!Enum.IsDefined(level))
            throw new DomainException("content.invalid_level", "Invalid level.");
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
            Revision = revision
        };
        version._topics.AddRange(validatedTopics);
        version.RecordContribution(authorId);
        return version;
    }

    // UC-24 / BR-014: build a detached draft using the caller's reserved
    // version number and new physical identifiers.
    public CourseVersion CloneAsDraft(int number, Guid revision, IReadOnlyDictionary<Guid, Guid> physicalIds, DateTimeOffset? createdAt = null)
    {
        if (Status != PublicationStatus.Published)
            throw new DomainException("content.invalid_transition", "Only a published version can be cloned.");
        if (number <= Number)
            throw new DomainException("content.invalid_version", "The new version number must be greater than the source.");
        CheckRevision(revision);

        ArgumentNullException.ThrowIfNull(physicalIds);
        var sourceIds = new List<Guid> { Id };
        var sectionLogicalIds = new HashSet<Guid>();
        var lessonLogicalIds = new HashSet<Guid>();
        foreach (var section in _sections)
        {
            RequireLogicalId(section.LogicalId, sectionLogicalIds);
            sourceIds.Add(section.Id);
            foreach (var lesson in section.Lessons)
            {
                RequireLogicalId(lesson.LogicalId, lessonLogicalIds);
                sourceIds.Add(lesson.Id);
                foreach (var block in lesson.Blocks)
                {
                    sourceIds.Add(block.Id);
                    if (block.Exercise is { } exercise)
                        sourceIds.Add(exercise.Id);
                }
            }
        }

        var reservedIds = new HashSet<Guid>(sourceIds) { Guid.Empty, CourseId };
        reservedIds.UnionWith(sectionLogicalIds);
        reservedIds.UnionWith(lessonLogicalIds);
        if (physicalIds.Count != sourceIds.Count || sourceIds.Distinct().Count() != sourceIds.Count
            || sourceIds.Any(id => !physicalIds.ContainsKey(id))
            || physicalIds.Values.Any(id => !reservedIds.Add(id)))
            throw new DomainException("content.invalid_id", "Each snapshot entity requires a distinct new physical identifier.");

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
            Revision = revision
        };

        // A clone incorporates its source's content; preserve contributor lineage.
        foreach (var contributor in _contributors)
            draft._contributors.Add(new CourseContributor(draft.Id, contributor.UserId, contributor.OriginVersionId));
        draft.RecordContribution(AuthorId);

        // Topics are immutable shared catalogue entries.
        draft._topics.AddRange(_topics);
        foreach (var section in _sections.OrderBy(s => s.Position))
        {
            var newSection = new Section(physicalIds[section.Id], section.Title, section.Objective, section.Position,
                section.IsDefault, section.LogicalId);
            draft._sections.Add(newSection);
            foreach (var lesson in section.Lessons.OrderBy(l => l.Position))
            {
                var newLesson = new Lesson(physicalIds[lesson.Id], newSection.Id, lesson.Title, lesson.Position, lesson.LogicalId);
                newLesson.SetPassThreshold(lesson.PassThresholdOverride);
                newSection.AddLesson(newLesson);
                draft._lessons.Add(newLesson);
                foreach (var block in lesson.Blocks.OrderBy(b => b.Position))
                {
                    var newBlock = new ContentBlock(physicalIds[block.Id], newLesson.Id, block.Type, block.Position,
                        block.Payload, block.SchemaVersion, block.RequiresAcknowledgment);
                    if (block.Exercise is { } exercise)
                        newBlock.AttachExercise(new Exercise(physicalIds[exercise.Id], newBlock.Id, exercise.EvaluatorVersion,
                            exercise.AnswerJson, exercise.Feedback, exercise.Required, exercise.MaxPoints, exercise.Hint));
                    if (block.Video is { } video)
                        newBlock.AttachVideo(video.CopyForBlock(newBlock.Id), block.IsAudio);
                    newLesson.AddBlock(newBlock);
                }
            }
        }

        return draft;
    }

    private static void RequireLogicalId(Guid? logicalId, HashSet<Guid> knownIds)
    {
        if (logicalId is not { } id || id == Guid.Empty || !knownIds.Add(id))
            throw new DomainException("content.logical_identity_required", "Every source section and lesson needs a known, unique logical identifier.");
    }

    private static List<Topic> ValidateTopics(IReadOnlyList<Topic>? topics)
    {
        if (topics is null || topics.Count == 0)
            return [];
        if (topics.Count > Topic.MaxPerCourse)
            throw new DomainException("content.invalid_topic", $"Choose at most {Topic.MaxPerCourse} topics.");
        if (topics.Any(t => t is null) || topics.Select(t => t.Id).Distinct().Count() != topics.Count)
            throw new DomainException("content.invalid_topic", "Topics must be distinct.");
        if (topics.Any(t => !Topic.IsCatalogueTopic(t)))
            throw new DomainException("content.invalid_topic", "Topics must come from the predefined list.");
        return topics.ToList();
    }

    public void AddSection(Guid id, string title, string? objective, Guid revision)
    {
        RequireEditable();
        if (id == Guid.Empty || _sections.Any(s => s.Id == id || s.LogicalId == id))
            throw new DomainException("content.invalid_section", "Section identifier is invalid or duplicated.");
        var section = new Section(id, Required(title, 160), Optional(objective, 1000), _sections.Count + 1, false);
        CheckRevision(revision);
        _sections.Add(section);
        Revision = revision;
    }

    public void RenameSection(Guid sectionId, string title, string? objective, Guid revision)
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
        RequireEditable();
        CheckRevision(revision);
        var section = FindSection(sectionId);
        if (section.Lessons.Count > 0)
            throw new DomainException("content.section_not_empty", "Chuyển hoặc xóa các bài học trước khi xóa chương.");
        _sections.Remove(section);
        _sections.Sort((left, right) => left.Position.CompareTo(right.Position));
        for (var index = 0; index < _sections.Count; index++)
            _sections[index].SetPosition(index + 1);
        Revision = revision;
        return section;
    }

    // defaultSectionId is required (no default value): a caller that adds a
    // lesson without a section must supply the id for the default section
    // that may have to be created. The revision is checked before the
    // default section is created, so a rejected call leaves no section
    // behind in the aggregate.
    public void AddLesson(Guid id, string title, string instruction, Guid revision, Guid? sectionId, Guid defaultSectionId, Guid instructionBlockId)
    {
        RequireEditable();
        if (id == Guid.Empty || instructionBlockId == Guid.Empty || _lessons.Any(l => l.Id == id || l.LogicalId == id))
            throw new DomainException("content.invalid_lesson", "Lesson identifier is invalid or duplicated.");
        var validatedTitle = Required(title, 160);
        var validatedInstruction = Required(instruction, 4000);
        CheckRevision(revision);
        var section = ResolveTargetSection(sectionId, defaultSectionId);
        var lesson = new Lesson(id, section.Id, validatedTitle, section.Lessons.Count + 1);
        // The lesson's instruction lives in its first instruction block
        // (position 1); the legacy single Instruction column is gone.
        lesson.AddBlock(new ContentBlock(instructionBlockId, lesson.Id, BlockType.Instruction, 1, ContentBlock.InstructionPayload(validatedInstruction), "instruction/1"));
        section.AddLesson(lesson);
        _lessons.Add(lesson);
        Revision = revision;
    }

    public void EditLesson(Guid lessonId, string title, string instruction, Guid revision, Guid instructionBlockId)
    {
        RequireEditable();
        var lesson = FindLesson(lessonId);
        var validatedTitle = Required(title, 160);
        var validatedInstruction = Required(instruction, 4000);
        CheckRevision(revision);
        lesson.Rename(validatedTitle);
        // The lesson's instruction is the text of its first instruction
        // block; a lesson without one (only possible for data created
        // outside AddLesson) gets one appended instead.
        var block = lesson.FirstInstructionBlock;
        if (block is null)
        {
            if (instructionBlockId == Guid.Empty)
                throw new DomainException("content.invalid_id", "Identifiers are required.");
            lesson.AddBlock(new ContentBlock(instructionBlockId, lesson.Id, BlockType.Instruction, lesson.Blocks.Count + 1, ContentBlock.InstructionPayload(validatedInstruction), "instruction/1"));
        }
        else
            block.UpdatePayload(ContentBlock.InstructionPayload(validatedInstruction));
        Revision = revision;
    }

    public void EditDetails(string title, string? summary, string? objective, Guid revision,
        ProficiencyLevel? level = null, int? priceVnd = null, IReadOnlyList<Topic>? topics = null)
    {
        RequireEditable();
        var validatedTitle = Required(title, 160);
        var validatedSummary = Optional(summary, 2000);
        var validatedObjective = Optional(objective, 1000);
        if (level.HasValue && !Enum.IsDefined(level.Value))
            throw new DomainException("content.invalid_level", "Chọn trình độ A1–C2.");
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
            _topics.RemoveAll(topic => !validatedTopics.Any(valid => valid.Id == topic.Id));
            _topics.AddRange(validatedTopics.Where(topic => !_topics.Any(existing => existing.Id == topic.Id)).ToArray());
        }
        Revision = revision;
    }

    private static void CheckPrice(int priceVnd)
    {
        if (priceVnd < 0)
            throw new DomainException("content.invalid_price", "Giá VND phải là số nguyên từ 0 trở lên.");
    }

    public Lesson RemoveLesson(Guid lessonId, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var lesson = FindLesson(lessonId);
        var section = FindSection(lesson.SectionId);
        section.RemoveLesson(lesson);
        section.SortByPosition();
        section.Renumber();
        _lessons.Remove(lesson);
        Revision = revision;
        return lesson;
    }

    public ContentBlock RemoveExercise(Guid lessonId, Guid blockId, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var lesson = FindLesson(lessonId);
        var block = ExerciseBlock(lesson, blockId);
        lesson.RemoveBlock(block);
        Revision = revision;
        return block;
    }

    public void EditTypingExercise(Guid lessonId, Guid blockId, string prompt, string expected, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var block = ExerciseBlock(FindLesson(lessonId), blockId);
        if (block.SchemaVersion is not ("typing/1" or "typing/2"))
            throw new DomainException("content.invalid_exercise", "This editor supports typing exercises.");
        var payload = System.Text.Json.JsonSerializer.Serialize(new { prompt });
        var answer = System.Text.Json.JsonSerializer.Serialize(new { expected });
        ExerciseSchema.Validate(ExerciseType.Typing, payload, answer);
        block.EditTyping(payload, answer);
        Revision = revision;
    }

    public QuizExercise ReadQuiz(Guid lessonId, Guid blockId)
    {
        var block = ExerciseBlock(FindLesson(lessonId), blockId);
        if (block.SchemaVersion != QuizExercise.Version)
            throw new DomainException("content.not_found", "Không tìm thấy Quiz trong bài học.");
        return QuizExercise.Read(block.Payload, block.Exercise!.AnswerJson);
    }

    public void EditQuiz(Guid lessonId, Guid blockId, string prompt, string rubric, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var block = ExerciseBlock(FindLesson(lessonId), blockId);
        if (block.SchemaVersion != QuizExercise.Version)
            throw new DomainException("content.not_found", "Không tìm thấy Quiz trong bài học.");
        var quiz = QuizExercise.Read(prompt, rubric);
        block.EditQuiz(prompt, rubric, quiz.Prompt.Questions.Length);
        Revision = revision;
    }

    private static ContentBlock ExerciseBlock(Lesson lesson, Guid blockId) =>
        lesson.Blocks.SingleOrDefault(b => b.Id == blockId && b.Exercise is not null)
        ?? throw new DomainException("content.not_found", "Exercise not found.");

    public void AddInstructionBlock(Guid lessonId, string text, Guid revision, Guid blockId,
        bool requiresAcknowledgment = false)
    {
        RequireEditable();
        var lesson = FindLesson(lessonId);
        var validatedText = Required(text, 4000);
        if (blockId == Guid.Empty || lesson.Blocks.Any(b => b.Id == blockId))
            throw new DomainException("content.invalid_block", "Block identifier is invalid or duplicated.");
        CheckRevision(revision);
        lesson.AddBlock(new ContentBlock(blockId, lesson.Id, BlockType.Instruction, lesson.Blocks.Count + 1,
            ContentBlock.InstructionPayload(validatedText), "instruction/1", requiresAcknowledgment));
        Revision = revision;
    }

    public void EditInstructionBlock(Guid lessonId, Guid blockId, string text, bool requiresAcknowledgment, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var block = FindLesson(lessonId).Blocks.FirstOrDefault(block => block.Id == blockId && block.Type == BlockType.Instruction)
            ?? throw new DomainException("content.not_found", "Instruction block not found.");
        block.EditInstruction(Required(text, 4000), requiresAcknowledgment);
        Revision = revision;
    }

    public ContentBlock RemoveInstructionBlock(Guid lessonId, Guid blockId, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var lesson = FindLesson(lessonId);
        var block = lesson.Blocks.FirstOrDefault(block => block.Id == blockId && block.Type == BlockType.Instruction)
            ?? throw new DomainException("content.not_found", "Instruction block not found.");
        lesson.RemoveBlock(block);
        Revision = revision;
        return block;
    }

    public void ReorderBlocks(Guid lessonId, IReadOnlyList<Guid> blockIds, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var blocks = FindLesson(lessonId).Blocks.ToDictionary(block => block.Id);
        if (blockIds.Count != blocks.Count || blockIds.Distinct().Count() != blocks.Count || !blockIds.All(blocks.ContainsKey))
            throw new DomainException("content.invalid_order", "The ordered list must contain each item exactly once.");
        for (var i = 0; i < blockIds.Count; i++)
            blocks[blockIds[i]].SetPosition(i + 1);
        Revision = revision;
    }

    public void AddExercise(Guid lessonId, ExerciseType type, string promptJson, string answerJson, string? feedback, int maxPoints, bool required, Guid revision, Guid blockId, Guid exerciseId,
        string? hint = null, bool normalizeTypingAnswer = false)
    {
        RequireEditable();
        var lesson = FindLesson(lessonId);
        var validatedFeedback = Optional(feedback, 2000);
        var validatedHint = Optional(hint, 2000);
        if (maxPoints < 1 || maxPoints > 100)
            throw new DomainException("content.invalid_exercise", "Max points must be between 1 and 100.");
        if (blockId == Guid.Empty || exerciseId == Guid.Empty || lesson.Blocks.Any(b => b.Id == blockId))
            throw new DomainException("content.invalid_block", "Block identifier is invalid or duplicated.");
        if (type == ExerciseType.Quiz && lesson.Blocks.Any(b => b.SchemaVersion == QuizExercise.Version))
            throw new DomainException("content.lesson_quiz_exists", "Mỗi bài học có tối đa một bộ trắc nghiệm.");
        ExerciseSchema.Validate(type, promptJson, answerJson);
        if (type == ExerciseType.Quiz && QuizExercise.Read(promptJson, answerJson).Prompt.Questions.Length != maxPoints)
            throw new DomainException("content.invalid_exercise", "Mỗi câu Quiz có đúng một điểm.");
        CheckRevision(revision);
        var version = type == ExerciseType.Typing && normalizeTypingAnswer ? "typing/2" : ExerciseSchema.SchemaVersion(type);
        var block = new ContentBlock(blockId, lesson.Id, BlockType.Exercise, lesson.Blocks.Count + 1, promptJson, version);
        block.AttachExercise(new Exercise(exerciseId, blockId, version, answerJson, validatedFeedback, required, maxPoints, validatedHint));
        lesson.AddBlock(block);
        Revision = revision;
    }

    public void ReorderSections(IReadOnlyList<Guid> sectionIds, Guid revision)
    {
        RequireEditable();
        ValidateOrder(sectionIds, _sections.Select(s => s.Id).ToArray());
        CheckRevision(revision);
        var ordered = sectionIds.Select(id => _sections.First(s => s.Id == id)).ToArray();
        for (var i = 0; i < ordered.Length; i++)
            ordered[i].SetPosition(i + 1);
        _sections.Sort((a, b) => a.Position.CompareTo(b.Position));
        Revision = revision;
    }

    public void ReorderLessons(Guid sectionId, IReadOnlyList<Guid> lessonIds, Guid revision)
    {
        RequireEditable();
        var section = FindSection(sectionId);
        ValidateOrder(lessonIds, section.Lessons.Select(l => l.Id).ToArray());
        CheckRevision(revision);
        section.Reorder(lessonIds);
        Revision = revision;
    }

    public void MoveLesson(Guid lessonId, Guid targetSectionId, int? position, Guid revision)
    {
        RequireEditable();
        var lesson = FindLesson(lessonId);
        var target = FindSection(targetSectionId);
        var source = _sections.First(s => s.Id == lesson.SectionId);
        var maxPosition = source == target ? target.Lessons.Count : target.Lessons.Count + 1;
        if (position.HasValue && (position.Value < 1 || position.Value > maxPosition))
            throw new DomainException("content.invalid_position", "Position is out of range.");
        var insertAt = position ?? target.Lessons.Count + 1;
        CheckRevision(revision);
        // EF may materialize a collection in key order, not Position order.
        // Preserve the relative order of all lessons not being moved.
        source.SortByPosition();
        if (source != target)
            target.SortByPosition();
        source.RemoveLesson(lesson);
        if (insertAt > target.Lessons.Count + 1)
            insertAt = target.Lessons.Count + 1;
        lesson.Relocate(target.Id, insertAt);
        target.InsertLesson(lesson, insertAt);
        source.Renumber();
        target.Renumber();
        Revision = revision;
    }

    // A lesson added without a section goes to the default section. The
    // default section is created lazily (with the caller-supplied id) so a
    // fresh course starts with no sections until its first lesson; the
    // migration backfill creates it for versions that already have lessons.
    private Section ResolveTargetSection(Guid? sectionId, Guid defaultSectionId)
    {
        if (sectionId.HasValue)
            return FindSection(sectionId.Value);
        if (DefaultSection is { } existing)
            return existing;
        if (defaultSectionId == Guid.Empty || _sections.Any(s => s.Id == defaultSectionId || s.LogicalId == defaultSectionId))
            throw new DomainException("content.invalid_section", "Default section identifier is invalid or duplicated.");
        var created = new Section(defaultSectionId, Section.DefaultTitle, null, _sections.Count + 1, true);
        _sections.Add(created);
        return created;
    }

    private Section FindSection(Guid sectionId) => _sections.FirstOrDefault(s => s.Id == sectionId)
        ?? throw new DomainException("content.not_found", "Section not found.");
    private Lesson FindLesson(Guid lessonId) => _lessons.FirstOrDefault(l => l.Id == lessonId)
        ?? throw new DomainException("content.not_found", "Lesson not found.");
    private static void ValidateOrder(IReadOnlyList<Guid>? ids, Guid[] existing)
    {
        if (ids is null || ids.Count != existing.Length || ids.Distinct().Count() != ids.Count || ids.Except(existing).Any())
            throw new DomainException("content.invalid_order", "The ordered list must contain each item exactly once.");
    }

    public void SubmitForReview(Guid revision, Guid requestId, DateTimeOffset now, Guid? submittedBy = null)
    {
        RequireEditable();
        if (_sections.Count == 0 || _lessons.Count == 0)
            throw new DomainException("content.empty_course", "Add at least one lesson before review.");
        foreach (var lesson in _lessons)
        {
            if (lesson.Blocks.Count == 0)
                throw new DomainException("content.invalid_review_content", "Every lesson needs content before review.");
            foreach (var block in lesson.Blocks)
                block.ValidateForReview();
        }
        CheckRevision(revision);
        if (_reviewRequests.Any(r => r.Status == ReviewRequestStatus.Open))
            throw new DomainException("content.invalid_transition", "A review request is already open.");
        var round = _reviewRequests.Count == 0 ? 1 : checked(_reviewRequests.Max(r => r.Round) + 1);
        var submitter = submittedBy ?? AuthorId;
        if (submitter == Guid.Empty)
            throw new DomainException("content.invalid_contributor", "Valid submitter required.");
        var request = new ReviewRequest(requestId, Id, round, submitter, now, revision);
        RecordContribution(submitter);
        _reviewRequests.Add(request);
        Status = PublicationStatus.InReview;
        ReviewNote = null;
        ReviewerId = null;
        Revision = revision;
    }

    public void Approve(Guid reviewer, Guid revision, DateTimeOffset now, Guid? requestId = null)
    {
        RequireReview(reviewer);
        CheckRevision(revision);
        RequireReviewRequest(OpenReviewRequest, requestId).Decide(reviewer, null, revision, now);
        Status = PublicationStatus.Approved;
        ReviewerId = reviewer;
        ReviewNote = null;
        Revision = revision;
    }

    public void RequestChanges(Guid reviewer, string note, Guid revision, DateTimeOffset now, Guid? requestId = null)
    {
        RequireReview(reviewer);
        var validated = Required(note, 2000);
        CheckRevision(revision);
        // A legacy return lets the author resubmit without fabricating a historical round.
        if (_reviewRequests.Count > 0 || requestId.HasValue)
            RequireReviewRequest(OpenReviewRequest, requestId).Decide(reviewer, validated, revision, now);
        Status = PublicationStatus.ChangesRequested;
        ReviewNote = validated;
        ReviewerId = reviewer;
        Revision = revision;
    }

    public void ReopenApprovedForEditing(Guid author, Guid revision)
    {
        if (author != AuthorId || ApprovedReviewRequest is null)
            throw new DomainException("content.invalid_transition", "Chỉ tác giả có thể mở lại bản đã duyệt để biên soạn.");
        CheckRevision(revision);
        Status = PublicationStatus.Draft;
        ReviewerId = null;
        Revision = revision;
    }

    private ReviewRequest RequireReviewRequest(ReviewRequest? current, Guid? requestId)
    {
        if (_reviewRequests.Count == 0 && !requestId.HasValue)
            throw new DomainException("content.review_round_required", "Submit the version for a new review round.");
        if (current is null || (requestId.HasValue && requestId.Value != current.Id))
            throw new DomainException("content.review_request_mismatch", "The review request does not match the current version.");
        return current;
    }

    public void Publish(Guid publisher, DateTimeOffset now, Guid revision, Guid? requestId = null)
    {
        if (Status != PublicationStatus.Approved)
            throw new DomainException("content.invalid_transition", "Approval is required before publication.");
        if (!IsIndependent(publisher))
            throw new DomainException("content.self_publish", "Contributors cannot publish this content.");
        RequireContributorProvenance();
        CheckRevision(revision);
        RequireReviewRequest(ApprovedReviewRequest, requestId);
        Status = PublicationStatus.Published;
        PublishedAt = now;
        Revision = revision;
    }

    public void Archive(DateTimeOffset now, Guid revision)
    {
        if (Status != PublicationStatus.Published || ArchivedAt.HasValue || PublishedAt > now)
            throw new DomainException("content.invalid_transition", "Chỉ lưu trữ được phiên bản đang công bố.");
        CheckRevision(revision);
        ArchivedAt = now;
        Revision = revision;
    }

    public void AttachVideo(Guid blockId, Guid videoId, Guid? captionsId, Guid? transcriptId, Guid revision,
        bool audio = false, bool replace = false)
    {
        RequireEditable();
        CheckRevision(revision);
        var block = _lessons.SelectMany(l => l.Blocks).SingleOrDefault(b => b.Id == blockId)
            ?? throw new DomainException("content.not_found", "Block not found.");
        block.AttachVideo(VideoAttachment.Create(blockId, videoId, captionsId, transcriptId), audio, replace);
        Revision = revision;
    }

    public VideoAttachment DetachMedia(Guid blockId, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        var block = _lessons.SelectMany(lesson => lesson.Blocks).SingleOrDefault(block => block.Id == blockId)
            ?? throw new DomainException("content.not_found", "Block not found.");
        var removed = block.DetachMedia();
        Revision = revision;
        return removed;
    }

    public void RestoreAccess(Guid expectedRevision, Guid revision, Guid moderator)
    {
        if (Status != PublicationStatus.Published || !IsIndependent(moderator))
            throw new DomainException("content.restore_forbidden", "An independent moderator must restore a published version.");
        if (Revision != expectedRevision)
            throw new DomainException("content.stale_revision", "Refresh the version and retry.");
        CheckRevision(revision);
        Revision = revision;
    }

    public void ConfigurePassThreshold(Guid? lessonId, decimal? threshold, Guid revision)
    {
        RequireEditable();
        CheckRevision(revision);
        if (threshold.HasValue && !EStudy.Domain.Learning.ScoringPolicyVersion.IsThresholdValid(threshold.Value))
            throw new DomainException("content.invalid_threshold", "Pass threshold must be 0–100 with at most six decimal places.");
        if (lessonId is { } id)
        {
            var lesson = _lessons.SingleOrDefault(l => l.Id == id) ?? throw new DomainException("content.not_found", "Lesson not found.");
            lesson.SetPassThreshold(threshold);
        }
        else
            PassThresholdOverride = threshold;
        Revision = revision;
    }

    private void RequireEditable()
    {
        if (Status is not (PublicationStatus.Draft or PublicationStatus.ChangesRequested))
            throw new DomainException("content.not_editable", "Only draft or returned versions can be edited.");
    }
    private void RequireReview(Guid reviewer)
    {
        if (Status != PublicationStatus.InReview)
            throw new DomainException("content.invalid_transition", "Version is not under review.");
        if (!IsIndependent(reviewer))
            throw new DomainException("content.self_review", "Contributors cannot review this content.");
        RequireContributorProvenance();
    }

    public bool IsIndependent(Guid actor) => actor != Guid.Empty && actor != AuthorId
        && !_contributors.Any(c => c.UserId == actor)
        && !_reviewRequests.Any(request => request.SubmittedBy == actor);

    // Application calls only for a successful authorized authoring mutation.
    // The first evidence remains immutable even after assignment revocation.
    public void RecordContribution(Guid actor)
    {
        if (actor == Guid.Empty || Status is PublicationStatus.Approved or PublicationStatus.Published or PublicationStatus.Archived)
            throw new DomainException("content.invalid_contributor", "A valid contribution to editable content is required.");
        if (!_contributors.Any(c => c.UserId == actor))
            _contributors.Add(new CourseContributor(Id, actor, Id));
    }

    private void RequireContributorProvenance()
    {
        if (!ContributorProvenanceComplete || !_contributors.Any(c => c.UserId == AuthorId))
            throw new DomainException("content.contributor_provenance_required", "Contributor history requires verified remediation before review or publication.");
    }
    private void CheckRevision(Guid revision)
    {
        if (revision == Guid.Empty || revision == Revision)
            throw new DomainException("content.invalid_revision", "A new revision is required.");
    }
    internal static string Required(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            throw new DomainException("content.invalid_text", $"Text must contain 1 to {max} characters.");
        return value.Trim();
    }
    internal static string? Optional(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (value.Trim().Length > max)
            throw new DomainException("content.invalid_text", $"Text must contain at most {max} characters.");
        return value.Trim();
    }
}

public sealed class Section
{
    public const string DefaultTitle = "Bài học";
    private readonly List<Lesson> _lessons = [];
    private Section() { }
    internal Section(Guid id, string title, string? objective, int position, bool isDefault, Guid? inheritedLogicalId = null)
    {
        Id = id;
        LogicalId = inheritedLogicalId ?? id;
        Title = title;
        Objective = objective;
        Position = position;
        IsDefault = isDefault;
    }
    public Guid Id { get; private set; }
    public Guid? LogicalId { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Objective { get; private set; }
    public int Position { get; private set; }
    public bool IsDefault { get; private set; }
    public IReadOnlyList<Lesson> Lessons => _lessons.AsReadOnly();
    internal void Rename(string title, string? objective)
    {
        Title = title;
        Objective = objective;
    }
    internal void SetPosition(int position) => Position = position;
    internal void AddLesson(Lesson lesson) => _lessons.Add(lesson);
    internal void SortByPosition() => _lessons.Sort((a, b) => a.Position.CompareTo(b.Position));
    internal void RemoveLesson(Lesson lesson) => _lessons.Remove(lesson);
    internal void InsertLesson(Lesson lesson, int position) => _lessons.Insert(position - 1, lesson);
    internal void Renumber()
    {
        for (var i = 0; i < _lessons.Count; i++)
            _lessons[i].SetPosition(i + 1);
    }
    internal void Reorder(IReadOnlyList<Guid> lessonIds)
    {
        var ordered = lessonIds.Select(id => _lessons.First(l => l.Id == id)).ToArray();
        _lessons.Clear();
        _lessons.AddRange(ordered);
        Renumber();
    }
}

public sealed class Lesson
{
    private readonly List<ContentBlock> _blocks = [];
    private Lesson() { }
    internal Lesson(Guid id, Guid sectionId, string title, int position, Guid? inheritedLogicalId = null)
    {
        Id = id;
        LogicalId = inheritedLogicalId ?? id;
        SectionId = sectionId;
        Title = title;
        Position = position;
    }
    public Guid Id { get; private set; }
    public Guid? LogicalId { get; private set; }
    public Guid SectionId { get; private set; }
    public string Title { get; private set; } = null!;
    public int Position { get; private set; }
    public IReadOnlyList<ContentBlock> Blocks => _blocks.AsReadOnly();
    public decimal? PassThresholdOverride { get; private set; }
    internal void SetPassThreshold(decimal? threshold) => PassThresholdOverride = threshold;
    internal void Rename(string title) => Title = title;
    internal void SetPosition(int position) => Position = position;
    internal void Relocate(Guid sectionId, int position)
    {
        SectionId = sectionId;
        Position = position;
    }
    internal void AddBlock(ContentBlock block) => _blocks.Add(block);
    internal void RemoveBlock(ContentBlock block)
    {
        _blocks.Remove(block);
        _blocks.Sort((a, b) => a.Position.CompareTo(b.Position));
        for (var i = 0; i < _blocks.Count; i++)
            _blocks[i].SetPosition(i + 1);
    }
    internal ContentBlock? FirstInstructionBlock => _blocks.Where(b => b.Type == BlockType.Instruction).OrderBy(b => b.Position).FirstOrDefault();
    // The lesson's instruction is the text of its first instruction block;
    // sessions freeze it at start, so it stays readable from the aggregate.
    public string InstructionText => FirstInstructionBlock is { } block ? ContentBlock.InstructionText(block.Payload) : "";
}
