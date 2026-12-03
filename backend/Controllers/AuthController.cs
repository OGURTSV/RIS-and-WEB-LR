using backend.Auth;
using backend.Data;
using backend.Dtos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(AppDbContext db, IPasswordHasher<Models.User> hasher) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [Consumes("application/json")]
    public async Task<ActionResult<CurrentUser>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var login = request.Login.Trim();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Login == login, cancellationToken);
        if (user is null)
            return WrongCredentials();

        var verified = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verified == PasswordVerificationResult.Failed)
            return WrongCredentials();
        if (verified == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(cancellationToken);
        }

        var currentUser = CurrentUser.FromUser(user);
        var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        await HttpContext.SignInAsync(scheme, currentUser.ToPrincipal(scheme));
        return currentUser;
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<CurrentUser> Me() => CurrentUser.FromPrincipal(User);

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private ObjectResult WrongCredentials() => Problem(
        statusCode: StatusCodes.Status401Unauthorized, title: "Неверный логин или пароль.");
}
