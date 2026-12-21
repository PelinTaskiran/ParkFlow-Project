using Microsoft.AspNetCore.Mvc;
using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Auth;
using ParkFlow.Presentation.Contracts;

namespace ParkFlow.Presentation.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(CredentialsRequest request, CancellationToken ct)
    {
        await auth.RegisterAsync(request.UserName, request.Password, ct);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    public Task<AccessToken> Login(CredentialsRequest request, CancellationToken ct) =>
        auth.LoginAsync(request.UserName, request.Password, ct);
}
