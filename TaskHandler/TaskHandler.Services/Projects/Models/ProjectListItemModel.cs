namespace TaskHandler.Services.Projects.Models;

public record ProjectListItemModel(
    int Id,
    string Name,
    int ClientId,
    string ClientName,
    decimal? HourlyRate,
    bool IsBillable,
    bool IsArchived,
    int TaskCount,
    int MemberCount);
