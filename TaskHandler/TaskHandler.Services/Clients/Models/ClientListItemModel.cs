namespace TaskHandler.Services.Clients.Models;

public record ClientListItemModel(
    int Id,
    string Name,
    string? Email,
    string? Phone,
    bool IsArchived,
    int ProjectCount);
