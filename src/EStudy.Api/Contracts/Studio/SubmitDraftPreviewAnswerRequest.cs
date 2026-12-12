using System.Text.Json;

internal sealed record SubmitDraftPreviewAnswerRequest(
    Guid Revision,
    JsonElement Answer
);
