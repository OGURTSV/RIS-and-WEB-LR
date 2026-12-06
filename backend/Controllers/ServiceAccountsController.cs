using backend.Dtos;
using Microsoft.AspNetCore.Authorization;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

/// <summary>Справочник сервисных учётных записей AD (только чтение).</summary>
[ApiController]
[Authorize]
[Route("api/service-accounts")]
[Produces("application/json")]
public class ServiceAccountsController : ControllerBase
{
    private readonly IServiceAccountService _accounts;

    public ServiceAccountsController(IServiceAccountService accounts)
    {
        _accounts = accounts;
    }

    /// <summary>Список учётных записей с уровнем риска.</summary>
    /// <remarks>
    /// Сервер возвращает балл, уровень и вклады семи факторов по модели из docs/risk-model.md.
    /// </remarks>
    /// <response code="200">Массив учётных записей; если их нет — [].</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ServiceAccountResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ServiceAccountResponse>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await _accounts.GetAllAsync(cancellationToken));
}
