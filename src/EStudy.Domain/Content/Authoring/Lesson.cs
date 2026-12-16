using EStudy.Domain.Common;

namespace EStudy.Domain.Content;

public sealed class Lesson
{
    private readonly List<ContentBlock> _blocks = [];

    private Lesson() { }

    internal Lesson(
        Guid id,
        Guid sectionId,
        string title,
        int position,
        Guid? inheritedLogicalId = null
    )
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

    // Sessions freeze the first instruction at the start of a lesson.
    public string InstructionText =>
        FirstInstructionBlock is { } block
            ? ContentBlock.InstructionText(block.Payload)
            : "";

    private ContentBlock? FirstInstructionBlock =>
        _blocks
            .Where(block => block.Type == BlockType.Instruction)
            .MinBy(block => block.Position);

    internal Lesson CopyForDraft(
        Guid sectionId,
        IReadOnlyDictionary<Guid, Guid> ids
    )
    {
        var copy = new Lesson(ids[Id], sectionId, Title, Position, LogicalId);
        copy.SetPassThreshold(PassThresholdOverride);
        foreach (var block in _blocks.OrderBy(block => block.Position))
            copy.AddBlock(block.CopyForDraft(copy.Id, ids));
        return copy;
    }

    internal void Edit(
        string title,
        string instruction,
        Guid instructionBlockId
    )
    {
        if (FirstInstructionBlock is { } block)
            block.EditInstruction(instruction, block.RequiresAcknowledgment);
        else
        {
            if (instructionBlockId == Guid.Empty)
                throw new DomainException(
                    "content.invalid_id",
                    "Identifiers are required."
                );
            AddInstruction(instructionBlockId, instruction);
        }
        Title = title;
    }

    internal void SetPassThreshold(decimal? threshold) =>
        PassThresholdOverride = threshold;

    internal void SetPosition(int position) => Position = position;

    internal void Relocate(Guid sectionId, int position)
    {
        SectionId = sectionId;
        Position = position;
    }

    internal void RequireNewBlockId(Guid id)
    {
        if (id == Guid.Empty || _blocks.Any(block => block.Id == id))
            throw new DomainException(
                "content.invalid_block",
                "Block identifier is invalid or duplicated."
            );
    }

    internal void AddInstruction(
        Guid id,
        string text,
        bool requiresAcknowledgment = false
    ) =>
        AddBlock(
            ContentBlock.CreateInstruction(
                id,
                Id,
                _blocks.Count + 1,
                text,
                requiresAcknowledgment
            )
        );

    internal ContentBlock PrepareExercise(
        Guid blockId,
        Guid exerciseId,
        ExerciseType type,
        string promptJson,
        string answerJson,
        string? feedback,
        int maxPoints,
        bool required,
        string? hint,
        bool normalizeTypingAnswer
    )
    {
        if (maxPoints is < 1 or > 100)
            throw new DomainException(
                "content.invalid_exercise",
                "Max points must be between 1 and 100."
            );
        RequireNewBlockId(blockId);
        if (exerciseId == Guid.Empty)
            throw new DomainException(
                "content.invalid_block",
                "Block identifier is invalid or duplicated."
            );
        if (
            type == ExerciseType.Quiz
            && _blocks.Any(block => block.SchemaVersion == QuizExercise.Version)
        )
            throw new DomainException(
                "content.lesson_quiz_exists",
                "Mỗi bài học có tối đa một bộ trắc nghiệm."
            );

        ExerciseSchema.Validate(type, promptJson, answerJson, maxPoints);
        var version = ExerciseSchema.SchemaVersion(type, normalizeTypingAnswer);
        var exercise = new Exercise(
            exerciseId,
            blockId,
            version,
            answerJson,
            feedback,
            required,
            maxPoints,
            hint
        );
        return ContentBlock.CreateExercise(
            Id,
            _blocks.Count + 1,
            promptJson,
            exercise
        );
    }

    internal ContentBlock FindExercise(Guid blockId) =>
        _blocks.SingleOrDefault(block =>
            block.Id == blockId && block.Exercise is not null
        )
        ?? throw new DomainException(
            "content.not_found",
            "Exercise not found."
        );

    internal ContentBlock FindInstruction(Guid blockId) =>
        _blocks.FirstOrDefault(block =>
            block.Id == blockId && block.Type == BlockType.Instruction
        )
        ?? throw new DomainException(
            "content.not_found",
            "Instruction block not found."
        );

    internal void AddBlock(ContentBlock block) => _blocks.Add(block);

    internal void RemoveBlock(ContentBlock block)
    {
        _blocks.Remove(block);
        _blocks.Sort((left, right) => left.Position.CompareTo(right.Position));
        for (var i = 0; i < _blocks.Count; i++)
            _blocks[i].SetPosition(i + 1);
    }

    internal void ValidateForReview()
    {
        if (_blocks.Count == 0)
            throw new DomainException(
                "content.invalid_review_content",
                "Every lesson needs content before review."
            );
        foreach (var block in _blocks)
            block.ValidateForReview();
    }
}
