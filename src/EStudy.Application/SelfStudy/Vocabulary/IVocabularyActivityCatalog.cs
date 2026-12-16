using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy.Vocabulary;

public interface IVocabularyActivityCatalog
{
    StudyActivityDefinition? FindTemplate(string mode);
    IReadOnlyDictionary<string, VocabularyWord> OriginalWords { get; }
}
