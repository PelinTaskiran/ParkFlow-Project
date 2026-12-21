using ParkFlow.Business.Abstractions;
using ParkFlow.Domain.Enums;

namespace ParkFlow.Presentation.Auth;

public static class ParkFlowClaims
{
    public const string UserId = "sub";
    public const string Role = "role";
}

/// <summary>Proxy'nin ihtiyaç duyduğu kullanıcı bilgisini doğrulanmış JWT'den okur.</summary>
public class HttpContextCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public int? UserId => int.TryParse(Claim(ParkFlowClaims.UserId), out var id) ? id : null;
    public UserRole? Role => Enum.TryParse<UserRole>(Claim(ParkFlowClaims.Role), out var role) ? role : null;

    private string? Claim(string type) => accessor.HttpContext?.User.FindFirst(type)?.Value;
}
