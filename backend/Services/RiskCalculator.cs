using backend.Models;

namespace backend.Services;

/// <summary>Взвешенная оценка риска по семи факторам из docs/risk-model.md.</summary>
public sealed class RiskCalculator : IRiskCalculator
{
    private static readonly string[] Codes =
    [
        "NoOwner", "PasswordNeverExpires", "Privileged", "PasswordAge",
        "SpnPresent", "UnconstrainedDelegation", "Inactivity",
    ];

    private readonly RiskModelOptions _options;
    private readonly TimeProvider _clock;
    private readonly double[] _weights;

    public RiskCalculator(RiskModelOptions options, TimeProvider clock)
    {
        if (options.PasswordAgeDays <= 0 || options.InactivityDays <= 0 ||
            !(0 < options.MediumThreshold && options.MediumThreshold < options.HighThreshold &&
              options.HighThreshold <= 1))
        {
            throw new InvalidOperationException("RiskModel: проверьте пороги риска и периоды нормализации.");
        }

        _weights = CalculateWeights(options.PairwiseComparisons);
        _options = options;
        _clock = clock;
    }

    public RiskAssessment Assess(ServiceAccount account)
    {
        var today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
        double?[] values =
        [
            Flag(string.IsNullOrWhiteSpace(account.OwnerName)),
            Flag(account.PasswordNeverExpires),
            Flag(account.IsPrivileged),
            Age(account.PasswordChangedAt, today, _options.PasswordAgeDays),
            Flag(account.HasSpn),
            Flag(account.HasUnconstrainedDelegation),
            Age(account.LastLogonAt, today, _options.InactivityDays),
        ];

        var breakdown = Codes.Select((code, i) =>
            new RiskFactorAssessment(code, values[i], _weights[i], (values[i] ?? 0) * _weights[i]))
            .ToArray();

        var score = Math.Min(1, breakdown.Sum(factor => factor.Contribution));
        var level = score >= _options.HighThreshold ? RiskLevel.High
            : score >= _options.MediumThreshold ? RiskLevel.Medium
            : RiskLevel.Low;

        return new RiskAssessment(
            level, breakdown.Where(factor => factor.Value > 0).Select(factor => factor.Code).ToArray(),
            score, breakdown);
    }

    private static double? Flag(bool? flag) => flag.HasValue ? (flag.Value ? 1 : 0) : null;

    private static double? Age(DateTimeOffset? timestamp, DateOnly today, int limit)
    {
        if (timestamp is null)
            return null;

        var date = DateOnly.FromDateTime(timestamp.Value.UtcDateTime);
        return Math.Clamp((double)(today.DayNumber - date.DayNumber) / limit, 0, 1);
    }

    private static double[] CalculateWeights(double[][] comparisons)
    {
        var count = Codes.Length;
        if (comparisons.Length != count - 1)
            throw new InvalidOperationException("RiskModel: нужны шесть строк попарных сравнений.");

        var matrix = new double[count, count];
        for (var row = 0; row < count; row++)
        {
            matrix[row, row] = 1;
            if (row == count - 1)
                break;

            if (comparisons[row].Length != count - row - 1)
                throw new InvalidOperationException("RiskModel: неверная длина строки попарных сравнений.");

            for (var column = row + 1; column < count; column++)
            {
                var value = comparisons[row][column - row - 1];
                if (!(value >= 1.0 / 9 && value <= 9))
                    throw new InvalidOperationException("RiskModel: сравнения должны быть в диапазоне от 1/9 до 9.");
                matrix[row, column] = value;
                matrix[column, row] = 1 / value;
            }
        }

        var indices = Enumerable.Range(0, count).ToArray();
        var geometricMeans = indices.Select(row =>
            Math.Exp(indices.Average(column => Math.Log(matrix[row, column])))).ToArray();
        var sum = geometricMeans.Sum();
        var weights = geometricMeans.Select(mean => mean / sum).ToArray();

        var lambda = indices.Average(row =>
            indices.Sum(column => matrix[row, column] * weights[column]) / weights[row]);
        const double randomIndex = 1.32; // Случайный индекс Саати для матрицы 7 × 7.
        var consistencyRatio = (lambda - count) / (count - 1) / randomIndex;
        if (consistencyRatio >= 0.1)
            throw new InvalidOperationException($"RiskModel: матрица недостаточно согласована (CR = {consistencyRatio:F4}).");

        return weights;
    }
}