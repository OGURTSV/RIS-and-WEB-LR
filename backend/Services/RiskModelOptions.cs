namespace backend.Services;

public sealed class RiskModelOptions
{
    public int PasswordAgeDays { get; init; }
    public int InactivityDays { get; init; }
    public double MediumThreshold { get; init; }
    public double HighThreshold { get; init; }
    public double[][] PairwiseComparisons { get; init; } = [];
}