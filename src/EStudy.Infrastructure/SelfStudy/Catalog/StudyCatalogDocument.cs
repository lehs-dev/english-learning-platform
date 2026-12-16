using System.Text.Json;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.SelfStudy;

namespace EStudy.Infrastructure.SelfStudy.Catalog;

internal sealed record StudyCatalogDocument(
    StudyActivityDefinition[] Activities,
    VocabularyWord[] Words,
    JsonElement[][] Plan
);
