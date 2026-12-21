using ParkFlow.Domain.Entities;

namespace ParkFlow.Business.Abstractions;

public record AccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenGenerator
{
    AccessToken Generate(User user);
}
