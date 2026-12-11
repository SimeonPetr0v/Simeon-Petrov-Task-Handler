using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Clients.Contracts;
using TaskHandler.Services.Clients.Models;
using TaskHandler.Services.Common;

namespace TaskHandler.Services.Clients;

public class ClientService(ApplicationDbContext context) : IClientService
{
    public const string NotFoundError = "Клиентът не е намерен.";
    public const string DuplicateNameError = "Вече има клиент с това име.";
    public const string HasProjectsError = "Клиентът има проекти и не може да бъде изтрит. Архивирайте го.";

    public async Task<IReadOnlyList<ClientListItemModel>> GetAllAsync(
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        var query = context.Clients.AsNoTracking();

        if (!includeArchived)
        {
            query = query.Where(client => !client.IsArchived);
        }

        return await query
            .OrderBy(client => client.IsArchived)
            .ThenBy(client => client.Name)
            .Select(client => new ClientListItemModel(
                client.Id,
                client.Name,
                client.Email,
                client.Phone,
                client.IsArchived,
                client.Projects.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<ClientFormModel?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
    {
        return await context.Clients
            .AsNoTracking()
            .Where(client => client.Id == id)
            .Select(client => new ClientFormModel
            {
                Name = client.Name,
                Email = client.Email,
                Phone = client.Phone,
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ServiceResult<int>> CreateAsync(ClientFormModel model, CancellationToken cancellationToken = default)
    {
        var name = model.Name.Trim();

        if (await NameExistsAsync(name, excludeId: null, cancellationToken))
        {
            return ServiceResult<int>.Failure(DuplicateNameError);
        }

        var client = new Client
        {
            Name = name,
            Email = Normalize(model.Email),
            Phone = Normalize(model.Phone),
        };

        context.Clients.Add(client);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<int>.Success(client.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, ClientFormModel model, CancellationToken cancellationToken = default)
    {
        var client = await context.Clients.FindAsync([id], cancellationToken);

        if (client is null)
        {
            return ServiceResult.NotFound(NotFoundError);
        }

        var name = model.Name.Trim();

        if (await NameExistsAsync(name, excludeId: id, cancellationToken))
        {
            return ServiceResult.Failure(DuplicateNameError);
        }

        client.Name = name;
        client.Email = Normalize(model.Email);
        client.Phone = Normalize(model.Phone);

        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetArchivedAsync(int id, bool isArchived, CancellationToken cancellationToken = default)
    {
        var client = await context.Clients.FindAsync([id], cancellationToken);

        if (client is null)
        {
            return ServiceResult.NotFound(NotFoundError);
        }

        client.IsArchived = isArchived;
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var client = await context.Clients.FindAsync([id], cancellationToken);

        if (client is null)
        {
            return ServiceResult.NotFound(NotFoundError);
        }

        if (await context.Projects.AnyAsync(project => project.ClientId == id, cancellationToken))
        {
            return ServiceResult.Failure(HasProjectsError);
        }

        context.Clients.Remove(client);
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success();
    }

    private Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken)
    {
        var normalized = name.ToUpper();

        return context.Clients.AnyAsync(
            client => client.Name.ToUpper() == normalized && client.Id != excludeId,
            cancellationToken);
    }

    private static string? Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
