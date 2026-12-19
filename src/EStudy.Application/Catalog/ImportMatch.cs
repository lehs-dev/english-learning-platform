namespace EStudy.Application.Catalog;

// SQL compares headwords with the same collation as the unique dictionary key.
public sealed record ImportMatch(
    long Id,
    int Copies,
    int Matches,
    long? LiveId,
    long? EntryStamp
);
