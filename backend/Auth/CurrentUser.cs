using System.Globalization;
using System.Security.Claims;
using backend.Models;

namespace backend.Auth;

public sealed record CurrentUser(int Id, string Login, string FullName, UserRole Role)
{
    public static CurrentUser FromUser(User user) => new(user.Id, user.Login, user.FullName, user.Role);

    public ClaimsPrincipal ToPrincipal(string scheme) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, Id.ToString(CultureInfo.InvariantCulture)),
        new Claim(ClaimTypes.Name, Login),
        new Claim(ClaimTypes.GivenName, FullName),
        new Claim(ClaimTypes.Role, Role.ToString()),
    ], scheme));

    public static CurrentUser FromPrincipal(ClaimsPrincipal principal) => new(
        int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture),
        principal.FindFirstValue(ClaimTypes.Name)!,
        principal.FindFirstValue(ClaimTypes.GivenName)!,
        Enum.Parse<UserRole>(principal.FindFirstValue(ClaimTypes.Role)!));
}
