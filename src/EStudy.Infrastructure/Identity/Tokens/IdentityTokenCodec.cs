using System.Text;
using EStudy.Application.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace EStudy.Infrastructure.Identity;

internal sealed class IdentityTokenCodec : IIdentityTokenCodec
{
    public string Encode(string token) =>
        WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    public string? Decode(string token)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
