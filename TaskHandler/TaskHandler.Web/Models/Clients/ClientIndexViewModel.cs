using TaskHandler.Services.Clients.Models;

namespace TaskHandler.Web.Models.Clients;

public record ClientIndexViewModel(IReadOnlyList<ClientListItemModel> Clients, bool ShowArchived);
