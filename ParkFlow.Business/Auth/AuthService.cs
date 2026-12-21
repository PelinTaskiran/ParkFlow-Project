using ParkFlow.Business.Abstractions;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Enums;
using ParkFlow.Domain.Exceptions;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.Business.Auth;

public class AuthService(IUnitOfWork unitOfWork, PasswordHasher passwordHasher, ITokenGenerator tokenGenerator)
{
    /// <summary>Dışarıdan kayıt her zaman Customer rolüyle açılır; istek rol belirleyemez.</summary>
    public async Task RegisterAsync(string userName, string password, CancellationToken ct = default)
    {
        userName = Normalize(userName);
        if (userName.Length is < 3 or > 50)
            throw new ValidationException("Kullanıcı adı 3-50 karakter olmalı.");
        if (password.Length < 8)
            throw new ValidationException("Parola en az 8 karakter olmalı.");

        // Aynı ad varsa benzersiz indeks yakalar; ön kontrol eşzamanlı kayıtta yetersiz kalırdı.
        unitOfWork.Users.Add(new User(userName, passwordHasher.Hash(password), UserRole.Customer));
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<AccessToken> LoginAsync(string userName, string password, CancellationToken ct = default)
    {
        var user = await unitOfWork.Users.GetByUserNameAsync(Normalize(userName), ct);
        if (user is null || !passwordHasher.Verify(password, user.PasswordHash))
            throw new UnauthenticatedException("Kullanıcı adı veya parola hatalı.");

        return tokenGenerator.Generate(user);
    }

    private static string Normalize(string userName) => userName.Trim().ToLowerInvariant();
}
