namespace EStudy.Application.Common;

public sealed record CommandReceipt(
    byte[] Fingerprint,
    int StatusCode,
    string Body
);
