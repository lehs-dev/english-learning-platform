namespace EStudy.Application.Identity;

public interface IIdentityTokenCodec
{
    string Encode(string token);
    string? Decode(string token);
}
