namespace backend.Models;

/// <summary>Уровень риска учётной записи.</summary>
public enum RiskLevel
{
    Low,
    Medium,
    High,
}

/// <summary>Расчёт риска при чтении справочника.</summary>
public record RiskAssessment(
    RiskLevel Level,
    IReadOnlyList<string> Factors,
    double Score,
    IReadOnlyList<RiskFactorAssessment> Breakdown);

/// <summary>Вклад одного фактора. Пустое значение Value означает отсутствие данных.</summary>
public record RiskFactorAssessment(string Code, double? Value, double Weight, double Contribution);