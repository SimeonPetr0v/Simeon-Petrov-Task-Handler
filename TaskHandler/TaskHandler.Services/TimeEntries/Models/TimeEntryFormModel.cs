using System.ComponentModel.DataAnnotations;
using TaskHandler.Data.Constants;

namespace TaskHandler.Services.TimeEntries.Models;

public class TimeEntryFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Изберете задача.")]
    [Display(Name = "Задача")]
    public int ProjectTaskId { get; set; }

    [Required(ErrorMessage = "Датата е задължителна.")]
    [Display(Name = "Дата")]
    public DateOnly WorkDate { get; set; }

    [Display(Name = "Начало")]
    public TimeOnly? StartTime { get; set; }

    [Display(Name = "Край")]
    public TimeOnly? EndTime { get; set; }

    [Range(0, 24, ErrorMessage = "Часовете трябва да са между {1} и {2}.")]
    [Display(Name = "Часове")]
    public int? Hours { get; set; }

    [Range(0, 59, ErrorMessage = "Минутите трябва да са между {1} и {2}.")]
    [Display(Name = "Минути")]
    public int? Minutes { get; set; }

    [StringLength(EntityConstants.TimeEntry.DescriptionMaxLength, ErrorMessage = "Описанието може да е най-много {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Таксуемо")]
    public bool IsBillable { get; set; } = true;
}
