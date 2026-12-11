using Microsoft.AspNetCore.Mvc.Rendering;
using TaskHandler.Services.Projects.Models;

namespace TaskHandler.Web.Models.Projects;

public record ProjectIndexViewModel(
    IReadOnlyList<ProjectListItemModel> Projects,
    bool ShowArchived,
    int? ClientId,
    IEnumerable<SelectListItem> ClientOptions);
