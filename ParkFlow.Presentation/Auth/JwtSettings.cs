using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ParkFlow.Presentation.Auth;

public class JwtSettings
{
    public string Key { get; init; } = string.Empty;
    public string Issuer { get; init; } = "ParkFlow";
    public string Audience { get; init; } = "ParkFlow";
    public int ExpiresMinutes { get; init; } = 60;

    public SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(Key));
}
