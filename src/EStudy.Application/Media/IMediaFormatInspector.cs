namespace EStudy.Application.Media;

// A future approved adapter must validate the full format from bytes, not
// the filename, HTTP Content-Type or magic bytes alone. Null means invalid.
// No adapter is registered until P-14 provider/format decisions are approved.
public interface IMediaFormatInspector
{
    Task<string?> InspectAsync(Stream privateStaging, CancellationToken ct);
}
