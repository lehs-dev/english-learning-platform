using System.Text.Json;
using EStudy.Infrastructure.AcademicDemo.Contracts;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record CatalogFixture(
    CatalogActivity[] Activities,
    Word[] Words,
    JsonElement[][] Plan
);
