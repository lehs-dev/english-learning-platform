using EStudy.Domain.Retention.Lexicon;

namespace EStudy.Application.Retention.Lexicon;

public sealed record Lexeme(DictionaryEntry Entry, WordSense Sense);
