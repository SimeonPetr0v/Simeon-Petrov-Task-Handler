using Microsoft.AspNetCore.Mvc.Rendering;
using TaskHandler.Services.TimeEntries.Models;

namespace TaskHandler.Web.Infrastructure;

public static class TaskOptionsExtensions
{
    public static IReadOnlyList<SelectListItem> ToGroupedSelectList(this IEnumerable<TaskOptionModel> options)
    {
        var groups = new Dictionary<string, SelectListGroup>();

        return options
            .Select(option =>
            {
                if (!groups.TryGetValue(option.Group, out var group))
                {
                    group = new SelectListGroup { Name = option.Group };
                    groups[option.Group] = group;
                }

                return new SelectListItem(option.TaskName, option.TaskId.ToString()) { Group = group };
            })
            .ToList();
    }
}
