using System.Text.Json;
using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Application.Content.Materials;

public static class StudyMaterialContentCodec
{
    private static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );

    public static string Encode(StudyMaterialContent data) =>
        JsonSerializer.Serialize(data, Json);

    public static StudyMaterialContent? Decode(string? json) =>
        json is null
            ? null
            : JsonSerializer.Deserialize<StudyMaterialContent>(json, Json);
}
