using TaskHandler.Services.Rates;

namespace TaskHandler.Services.Projects.Members.Models;

public record ProjectMemberModel(
    string UserId,
    string DisplayName,
    string? Email,
    decimal? HourlyRate,
    bool IsProjectManager,
    decimal? DefaultHourlyRate,
    decimal? EffectiveHourlyRate,
    HourlyRateSource RateSource);
