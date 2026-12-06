using backend.Data;
using backend.Dtos;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

/// <summary>
/// Читает справочник из PostgreSQL и вычисляет уровень риска при каждом запросе.
/// </summary>
public class ServiceAccountService(AppDbContext db, IRiskCalculator riskCalculator) : IServiceAccountService
{
    public async Task<IReadOnlyList<ServiceAccountResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var accounts = await db.ServiceAccounts.AsNoTracking().OrderBy(a => a.Id).ToListAsync(cancellationToken);
        return accounts.Select(a =>
        {
            var risk = riskCalculator.Assess(a);
            return new ServiceAccountResponse(
                a.Id, a.SamAccountName, a.OwnerName, a.RelatedSystems,
                a.IsPrivileged, a.PasswordNeverExpires, a.IsGmsaCompatible, a.IsEnabled,
                risk.Level, risk.Factors, risk.Score, risk.Breakdown);
        }).ToList();
    }
}
