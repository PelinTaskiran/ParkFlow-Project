using ParkFlow.Domain.Enums;

namespace ParkFlow.Domain.Entities;

public class User
{
    private User() { } // EF Core için

    public User(string userName, string passwordHash, UserRole role)
    {
        UserName = userName;
        PasswordHash = passwordHash;
        Role = role;
    }

    public int Id { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
}
