using backend.Models;

namespace backend.Services;

public interface IRiskCalculator
{
    RiskAssessment Assess(ServiceAccount account);
}