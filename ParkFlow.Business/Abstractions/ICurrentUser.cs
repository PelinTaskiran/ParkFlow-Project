using ParkFlow.Domain.Enums;

namespace ParkFlow.Business.Abstractions;

/// <summary>İsteği yapan kullanıcı. Oturum yoksa iki değer de null'dır.</summary>
public interface ICurrentUser
{
    int? UserId { get; }
    UserRole? Role { get; }
}
