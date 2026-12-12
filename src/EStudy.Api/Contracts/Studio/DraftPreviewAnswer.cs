using System.Text.Json;

internal sealed record DraftPreviewAnswer(Guid Revision, JsonElement Answer);
