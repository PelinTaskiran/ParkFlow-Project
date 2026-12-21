using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ParkFlow.Business.Abstractions;
using ParkFlow.Domain.Entities;

namespace ParkFlow.Presentation.Auth;

public class JwtTokenGenerator(JwtSettings settings, TimeProvider clock) : ITokenGenerator
{
    public AccessToken Generate(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(settings.ExpiresMinutes);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(ParkFlowClaims.UserId, user.Id.ToString()),
                new Claim(ParkFlowClaims.Role, user.Role.ToString())
            ]),
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(settings.SigningKey, SecurityAlgorithms.HmacSha256)
        });
        return new AccessToken(token, expires);
    }
}
