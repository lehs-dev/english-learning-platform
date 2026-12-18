using EStudy.Application.Catalog;
using EStudy.Domain.Catalog;
using static V2Call;

internal static class V2UploadEndpoints
{
    private static object Row(Asset a) =>
        new
        {
            assetId = Str(a.Id),
            a.Kind,
            purpose = a.Location.Split('/')[0],
            a.State,
            a.DurationMs,
        };

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "uploadAsset", async c =>
        {
            var form = await c.FormAsync();
            var file = form.Files.GetFile("file") ?? throw Invalid();
            if (file.Length is < 1 or > 28000000 || form.Files.Count != 1)
                throw Invalid();
            using var data = new MemoryStream();
            await file.CopyToAsync(data, c.Ct);
            c.Status = 202;
            return Row(
                await c.Get<PlatformMedia>()
                    .UploadAsync(
                        c.Command.User,
                        form["kind"].ToString(),
                        form["purpose"].ToString(),
                        file.ContentType,
                        data.ToArray(),
                        c.Ct
                    )
            );
        });
        V2Call.Map(api, "getAssetStatus", async c =>
            Row(
                await c.Get<PlatformMedia>()
                    .StatusAsync(c.Command.User, c.Id("assetId"), c.Ct)
            )
        );
        V2Call.Map(api, "blockAsset", async c =>
            Row(
                await c.Get<CatalogService>()
                    .BlockAssetAsync(
                        c.Actor,
                        c.Id("assetId"),
                        c.Text("reason"),
                        c.Ct
                    )
            )
        );
        V2Call.Map(api, "getCredentialImage", async c =>
            await c.Get<PlatformMedia>()
                .CredentialAsync(
                    c.Command.User,
                    Guid.Parse(c.Route("userId")),
                    c.Id("assetId"),
                    c.Ct
                )
        );
        V2Call.Map(api, "getAttemptAsset", async c =>
            await c.Get<PlatformMedia>()
                .LessonAsync(c.Actor, c.Id("attemptId"), c.Id("assetId"), c.Ct)
        );
        V2Call.Map(api, "getDictionaryAudio", async c =>
            await c.Get<PlatformMedia>().AudioAsync(c.Id("assetId"), c.Ct)
        );
    }
}
