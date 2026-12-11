using System.ComponentModel.DataAnnotations;
using TaskHandler.Data.Constants;

namespace TaskHandler.Services.Projects.Models;

public class ProjectFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Изберете клиент.")]
    [Display(Name = "Клиент")]
    public int ClientId { get; set; }

    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(EntityConstants.Project.NameMaxLength, ErrorMessage = "Името може да е най-много {1} символа.")]
    [Display(Name = "Име")]
    public string Name { get; set; } = string.Empty;

    [StringLength(EntityConstants.Project.DescriptionMaxLength, ErrorMessage = "Описанието може да е най-много {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Range(typeof(decimal), EntityConstants.HourlyRateMin, EntityConstants.HourlyRateMax,
        ErrorMessage = "Ставката трябва да е между {1} и {2}.")]
    [Display(Name = "Почасова ставка (лв.)")]
    public decimal? HourlyRate { get; set; }

    [Display(Name = "Таксуем проект")]
    public bool IsBillable { get; set; } = true;
}
