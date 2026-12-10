using TaskHandler.Services.Clients.Models;
using TaskHandler.Services.Common;

namespace TaskHandler.Services.Clients.Contracts;

public interface IClientService
{
    Task<IReadOnlyList<ClientListItemModel>> GetAllAsync(bool includeArchived, CancellationToken cancellationToken = default);

    Task<ClientFormModel?> GetForEditAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<int>> CreateAsync(ClientFormModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> UpdateAsync(int id, ClientFormModel model, CancellationToken cancellationToken = default);

    Task<ServiceResult> SetArchivedAsync(int id, bool isArchived, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
