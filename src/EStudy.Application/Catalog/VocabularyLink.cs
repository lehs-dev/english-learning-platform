namespace EStudy.Application.Catalog;

public sealed record VocabularyLink(
    long WordId,
    string Level,
    long[] Topics,
    long[] Lessons
);
