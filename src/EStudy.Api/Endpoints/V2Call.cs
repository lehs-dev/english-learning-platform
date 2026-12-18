using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EStudy.Application.Common;
using EStudy.Domain.Common;
using Microsoft.AspNetCore.DataProtection;

internal sealed class V2Call(HttpContext context, PlatformCommand command)
{
    internal PlatformCommand Command => command;
    internal Guid Actor =>
        Guid.TryParse(
            context.User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var actor
        )
            ? actor
            : Guid.Empty;
    internal Guid Key { get; private set; }
    internal int Status { get; set; } = 200;
    internal CancellationToken Ct => context.RequestAborted;
    internal JsonElement Body { get; private set; }

    internal T Get<T>()
        where T : notnull => context.RequestServices.GetRequiredService<T>();

    internal Task<IFormCollection> FormAsync() =>
        context.Request.ReadFormAsync(Ct);

    internal string? IfMatch =>
        context.Request.Headers.IfMatch.FirstOrDefault();

    internal void RequireMatch(byte[] stamp)
    {
        if (
            context.Request.Headers.IfMatch.ToString()
            != "\"" + Convert.ToBase64String(stamp) + "\""
        )
            throw new UseCaseException(
                412,
                "resource.changed",
                "Refresh the resource."
            );
    }

    internal string? Query(string name) =>
        context.Request.Query[name].FirstOrDefault();

    internal string Route(string name) =>
        context.Request.RouteValues[name]!.ToString()!;

    internal long Id(string name) => Parse(Route(name));

    internal static long Parse(string s) =>
        s.Length > 0
        && s[0] != '0'
        && s.All(char.IsAsciiDigit)
        && long.TryParse(s, out var id)
        && id > 0
            ? id
            : throw Invalid();

    internal static string? Str(long? id) =>
        id?.ToString(System.Globalization.CultureInfo.InvariantCulture);

    internal static DateTime? Utc(DateTime? t) =>
        t is DateTime at ? DateTime.SpecifyKind(at, DateTimeKind.Utc) : null;

    internal static readonly string[] Levels =
    [
        "A1",
        "A2",
        "B1",
        "B2",
        "C1",
        "C2",
    ];

    internal static string Level(byte n) => Levels[n - 1];

    internal static byte Number(string name) =>
        Array.IndexOf(Levels, name) is int i && i >= 0
            ? (byte)(i + 1)
            : throw Invalid();

    internal string? Optional(string name) =>
        Body.TryGetProperty(name, out var v) ? v.GetString() : null;

    internal string Text(string name) => Optional(name) ?? throw Invalid();

    internal long? Ref(string name) =>
        Optional(name) is string s ? Parse(s) : null;

    internal int? Int(string name) =>
        Body.TryGetProperty(name, out var v) ? v.GetInt32() : null;

    internal bool? Flag(string name) =>
        Body.TryGetProperty(name, out var v) ? v.GetBoolean() : null;

    internal byte[] Stamp =>
        Optional("expectedStamp") is string s
            ? Convert.FromBase64String(s)
            : throw Invalid();

    internal static UseCaseException Invalid() =>
        new(422, "validation.failed", "Check input.");

    internal static UseCaseException Missing() =>
        new(404, "content.not_found", "Not found.");

    internal static DateOnly Date(string s) =>
        DateOnly.ParseExact(
            s,
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture
        );

    internal IDataProtector Protector(string purpose) =>
        Get<IDataProtectionProvider>()
            .CreateProtector("EStudy.PlatformV2", purpose, Actor.ToString());

    internal (T[] items, string? nextCursor) Slice<T>(IEnumerable<T> rows)
    {
        var limit = Query("limit") is { } size ? int.Parse(size) : 20;
        if (limit is < 1 or > 100)
            throw Invalid();
        var scope = JsonSerializer.Serialize(
            context
                .Request.Query.Where(p => p.Key != "cursor")
                .OrderBy(p => p.Key)
                .ToDictionary(p => p.Key, p => p.Value.ToString())
        );
        var protector = Protector(context.Request.Path + scope);
        var offset = Query("cursor") is { } cursor
            ? int.Parse(protector.Unprotect(cursor))
            : 0;
        var window = rows.Skip(offset).Take(limit + 1).ToArray();
        return (
            window.Take(limit).ToArray(),
            window.Length > limit
                ? protector.Protect((offset + limit).ToString())
                : null
        );
    }

    internal object Page<T>(IEnumerable<T> rows)
    {
        var (items, nextCursor) = Slice(rows);
        return new { items, nextCursor };
    }

    internal static void Map(
        RouteGroupBuilder api,
        string name,
        Func<V2Call, Task<object?>> handler,
        Func<V2Call, CommandReceipt, Task>? replay = null
    )
    {
        var (method, path, spec) = V2Contract.Routes.TryGetValue(
            name,
            out var route
        )
            ? route
            : V2Contract.Extensions[name];
        var endpoint = api.MapMethods(
                path,
                [method],
                async (HttpContext http, PlatformCommand operation) =>
                {
                    var call = new V2Call(http, operation);
                    return await call.Execute(spec, handler, replay);
                }
            )
            .WithName(name);
        if (name == "acceptAdminInvite")
            endpoint.RequireRateLimiting("credentials");
    }

    private async Task<IResult> Execute(
        JsonElement spec,
        Func<V2Call, Task<object?>> handler,
        Func<V2Call, CommandReceipt, Task>? replay
    )
    {
        context.Response.Headers.CacheControl = "no-store";
        var request = context.Request;
        try
        {
            var access = spec.GetProperty("x-access").GetString()!;
            var device =
                spec.TryGetProperty("x-study-device", out var needed)
                && needed.GetBoolean();
            Guid.TryParse(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var actor
            );
            Guid.TryParse(
                context.User.FindFirstValue("estudy.browser"),
                out var browser
            );
            string? json = null;
            if (
                request.Method != "GET"
                && spec.GetProperty("operationId").GetString()
                    is not ("uploadAsset" or "importVocabulary")
            )
            {
                if (
                    !Guid.TryParseExact(
                        request.Headers["Idempotency-Key"],
                        "D",
                        out var id
                    )
                    || id == Guid.Empty
                )
                    throw new UseCaseException(
                        400,
                        "request.invalid",
                        "Missing request key."
                    );
                Key = id;
                if (request.Method != "DELETE")
                {
                    if (!request.HasJsonContentType())
                        throw Invalid();
                    Body = await request.ReadFromJsonAsync<JsonElement>(Ct);
                    if (
                        !V2Contract.Valid(
                            Body,
                            spec.GetProperty("requestBody")
                                .GetProperty("content")
                                .GetProperty("application/json")
                                .GetProperty("schema")
                        )
                    )
                        throw Invalid();
                    json = Body.GetRawText();
                }
            }
            var hash = SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        request.Method,
                        path = request.Path.Value,
                        query = request.QueryString.Value,
                        stamp = request.Headers.IfMatch.ToString(),
                        json,
                    }
                )
            );
            EStudy.Application.Catalog.AssetContent? file = null;
            var result = await command.ExecuteAsync(
                actor,
                browser,
                access,
                device,
                Key == Guid.Empty || access == "public" ? null : Key,
                hash,
                async () =>
                {
                    var payload = await handler(this);
                    if (
                        payload is EStudy.Application.Catalog.AssetContent bytes
                    )
                    {
                        file = bytes;
                        return new CommandReceipt(hash, 200, "");
                    }
                    return new CommandReceipt(
                        hash,
                        Status,
                        Status == 204
                            ? ""
                            : JsonSerializer.Serialize(
                                payload,
                                JsonSerializerOptions.Web
                            )
                    );
                },
                replay == null ? null : receipt => replay(this, receipt),
                Ct
            );
            if (file != null)
            {
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return Results.File(
                    file.Bytes,
                    file.Mime,
                    enableRangeProcessing: true
                );
            }
            return result.StatusCode == 204
                ? Results.NoContent()
                : Results.Content(
                    result.Body,
                    "application/json",
                    Encoding.UTF8,
                    result.StatusCode
                );
        }
        catch (DomainException ex)
        {
            return Problem(context, 422, ex.Code, ex.Message);
        }
        catch (UseCaseException ex)
        {
            return Problem(context, ex.Status, ex.Code, ex.Message, ex.Details);
        }
        catch (Exception ex)
            when (ex
                    is FormatException
                        or JsonException
                        or OverflowException
                        or CryptographicException
                        or RegexMatchTimeoutException
            )
        {
            return Problem(context, 400, "request.invalid", "Invalid request.");
        }
    }

    internal static IResult Problem(
        HttpContext context,
        int status,
        string code,
        string title,
        IReadOnlyDictionary<string, object?>? details = null
    )
    {
        if (
            code
            is "platform.stale_revision"
                or "platform.stale"
                or "learning.session_concurrent_update"
        )
            code = "resource.changed";
        if (code == "learning.session_mode_conflict")
            code = "learning.active_attempt";
        if (code == "planning.incomplete")
        {
            status = 409;
            code = "resource.invalid_state";
        }
        code = status switch
        {
            400 => "request.invalid",
            401 when code != "auth.invalid_credentials" => "session.expired",
            403
                when code
                    is not (
                        "csrf.invalid"
                        or "account.email_unverified"
                        or "learner.onboarding_required"
                        or "account.suspended"
                    ) => "platform.forbidden",
            422 when code == "learning.required_activity_incomplete" =>
                "learning.incomplete",
            503 => "server.unavailable",
            404 => "content.not_found",
            409
                when code
                    is not (
                        "day.changed"
                        or "resource.changed"
                        or "request.key_conflict"
                        or "learning.active_attempt"
                        or "learning.device_in_use"
                        or "learning.transfer_expired"
                        or "account.already_exists"
                        or "auth.link_expired"
                        or "auth.handle_taken"
                        or "planning.task_replaced"
                        or "deck.last_card_confirmation_required"
                        or "class.enrollment_changed"
                    ) => "resource.invalid_state",
            422
                when code
                    is not (
                        "studio.invalid_asset"
                        or "class.invalid_join_code"
                        or "learning.invalid_mode"
                        or "planning.invalid_task"
                        or "planning.no_matching_path"
                        or "planning.invalid_minutes"
                        or "learning.incomplete"
                        or "class.leave_confirmation_required"
                        or "auth.invalid_token"
                    ) => "validation.failed",
            _ => code,
        };
        var body = new Dictionary<string, object?>
        {
            { "status", status },
            { "code", code },
            { "title", title },
            { "traceId", context.TraceIdentifier },
            { "errors", new { } },
        };
        if (
            details != null
            && details.TryGetValue("transferToken", out var token)
        )
            body["transferToken"] = token;
        return Results.Json(
            body,
            statusCode: status,
            contentType: "application/problem+json"
        );
    }
}
