using System.ComponentModel.DataAnnotations;
using TaskHandler.Data.Constants;

namespace TaskHandler.Services.Projects.Tasks.Models;

public class ProjectTaskFormModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(EntityConstants.ProjectTask.NameMaxLength, ErrorMessage = "Името може да е най-много {1} символа.")]
    [Display(Name = "Име")]
    public string Name { get; set; } = string.Empty;

    [StringLength(EntityConstants.ProjectTask.DescriptionMaxLength, ErrorMessage = "Описанието може да е най-много {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }
}
