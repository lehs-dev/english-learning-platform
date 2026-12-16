namespace EStudy.Application.Discussions;

// A duplicate insertion must escape the transaction before replay is checked.
public sealed class DuplicateDiscussionWriteException(Exception innerException)
    : Exception("A discussion request was already stored.", innerException) { }
