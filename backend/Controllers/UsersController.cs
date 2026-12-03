using backend.Data;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Coordinator))]
[Route("api/users")]
public class UsersController(AppDbContext db) : ControllerBase
{
    public sealed record AssigneeResponse(int Id, string Login, string FullName, UserRole Role);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AssigneeResponse>>> GetAll(
        [FromQuery] string? role, CancellationToken cancellationToken)
    {
        if (role is not null && role != nameof(UserRole.SysAdmin))
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Допустимая роль — SysAdmin.");

        return Ok(await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.SysAdmin)
            .OrderBy(u => u.FullName)
            .Select(u => new AssigneeResponse(u.Id, u.Login, u.FullName, u.Role))
            .ToListAsync(cancellationToken));
    }
}
