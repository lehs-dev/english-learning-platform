using System.Text.Json;
using System.Text.RegularExpressions;

internal static class V2Contract
{
    private static readonly JsonElement Root = Load();

    private static JsonElement Load(string resource = "EStudy.Http.json")
    {
        using var stream =
            typeof(V2Contract).Assembly.GetManifestResourceStream(resource)!;
        return JsonSerializer.Deserialize<JsonElement>(stream);
    }

    internal static readonly Dictionary<
        string,
        (string Method, string Path, JsonElement Spec)
    > Routes = Root.GetProperty("paths")
        .EnumerateObject()
        .SelectMany(p =>
            p.Value.EnumerateObject()
                .Where(m => m.Value.TryGetProperty("operationId", out _))
                .Select(m =>
                    (
                        m.Name.ToUpperInvariant(),
                        p.Name["/api/v2".Length..],
                        m.Value
                    )
                )
        )
        .ToDictionary(r => r.Value.GetProperty("operationId").GetString()!);

    internal static readonly Dictionary<
        string,
        (string Method, string Path, JsonElement Spec)
    > Extensions = Load("EStudy.Learning.json")
        .GetProperty("paths")
        .EnumerateObject()
        .SelectMany(p =>
            p.Value.EnumerateObject()
                .Select(m => (m.Name.ToUpperInvariant(), p.Name[7..], m.Value))
        )
        .ToDictionary(x => x.Value.GetProperty("operationId").GetString()!);

    internal static void Verify(IEndpointRouteBuilder app)
    {
        var routes = app
            .DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(x =>
                x.RoutePattern.RawText?.StartsWith(
                    "/api/v2/",
                    StringComparison.Ordinal
                ) == true
                || x.RoutePattern.RawText?.StartsWith(
                    "/api/v3/",
                    StringComparison.Ordinal
                ) == true
            )
            .ToDictionary(x =>
                x
                    .Metadata.GetRequiredMetadata<IEndpointNameMetadata>()
                    .EndpointName!
            );
        foreach (var (name, (method, path, _)) in Routes.Concat(Extensions))
            if (
                !routes.TryGetValue(name, out var endpoint)
                || endpoint.RoutePattern.RawText
                    != (Extensions.ContainsKey(name) ? "/api/v3" : "/api/v2")
                        + path
                || endpoint
                    .Metadata.GetRequiredMetadata<IHttpMethodMetadata>()
                    .HttpMethods.Single() != method
            )
                throw new InvalidOperationException(
                    $"Missing or mismatched API operation {name}."
                );
    }

    internal static bool Valid(JsonElement value, JsonElement schema)
    {
        if (schema.TryGetProperty("$ref", out var reference))
        {
            var name = reference.GetString()!.Split('/')[^1];
            if (
                name == "Id"
                && (
                    value.ValueKind != JsonValueKind.String
                    || !long.TryParse(value.GetString(), out _)
                )
            )
                return false;
            return Valid(
                value,
                Root.GetProperty("components")
                    .GetProperty("schemas")
                    .GetProperty(name)
            );
        }
        if (
            schema.TryGetProperty("oneOf", out var one)
            && one.EnumerateArray().Count(s => Valid(value, s)) != 1
        )
            return false;
        if (
            schema.TryGetProperty("anyOf", out var any)
            && !any.EnumerateArray().Any(s => Valid(value, s))
        )
            return false;
        if (schema.TryGetProperty("not", out var no) && Valid(value, no))
            return false;
        if (
            schema.TryGetProperty("const", out var constant)
            && !JsonElement.DeepEquals(value, constant)
        )
            return false;
        if (
            schema.TryGetProperty("enum", out var options)
            && !options
                .EnumerateArray()
                .Any(o => JsonElement.DeepEquals(value, o))
        )
            return false;
        var kind = value.ValueKind switch
        {
            JsonValueKind.String => "string",
            JsonValueKind.Object => "object",
            JsonValueKind.Array => "array",
            JsonValueKind.Number => value.TryGetInt64(out _)
                ? "integer"
                : "number",
            JsonValueKind.True or JsonValueKind.False => "boolean",
            _ => "null",
        };
        if (
            schema.TryGetProperty("type", out var type)
            && !(
                type.ValueKind == JsonValueKind.Array
                    ? type.EnumerateArray().Any(t => t.GetString() == kind)
                    : type.GetString() == kind
            )
        )
            return false;
        bool Range(string min, string max, long n) =>
            (!schema.TryGetProperty(min, out var lo) || n >= lo.GetInt64())
            && (!schema.TryGetProperty(max, out var hi) || n <= hi.GetInt64());
        if (kind == "integer")
            return Range("minimum", "maximum", value.GetInt64());
        if (kind == "string")
        {
            var text = value.GetString()!;
            return Range("minLength", "maxLength", text.Length)
                && (
                    !schema.TryGetProperty("pattern", out var pattern)
                    || Regex.IsMatch(
                        text,
                        pattern.GetString()!,
                        RegexOptions.CultureInvariant,
                        TimeSpan.FromMilliseconds(100)
                    )
                );
        }
        if (kind == "array")
            return Range("minItems", "maxItems", value.GetArrayLength())
                && (
                    !schema.TryGetProperty("items", out var items)
                    || value.EnumerateArray().All(v => Valid(v, items))
                )
                && (
                    !schema.TryGetProperty("uniqueItems", out var unique)
                    || !unique.GetBoolean()
                    || value
                        .EnumerateArray()
                        .Select(v => v.GetRawText())
                        .Distinct()
                        .Count() == value.GetArrayLength()
                );
        if (kind != "object")
            return true;
        if (
            schema.TryGetProperty("required", out var required)
            && required
                .EnumerateArray()
                .Any(k => !value.TryGetProperty(k.GetString()!, out _))
        )
            return false;
        var names = new HashSet<string>();
        foreach (var prop in value.EnumerateObject())
        {
            if (!names.Add(prop.Name))
                return false;
            if (
                schema.TryGetProperty("properties", out var props)
                && props.TryGetProperty(prop.Name, out var child)
            )
            {
                if (!Valid(prop.Value, child))
                    return false;
            }
            else if (
                schema.TryGetProperty("additionalProperties", out var more)
                && more.ValueKind == JsonValueKind.False
            )
                return false;
        }
        return Range("minProperties", "maxProperties", names.Count);
    }
}
