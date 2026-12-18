using System.ComponentModel.DataAnnotations;
using TaskHandler.Data.Constants;

namespace TaskHandler.Services.Timer.Models;

public class TimerStartModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Изберете задача.")]
    [Display(Name = "Задача")]
    public int ProjectTaskId { get; set; }

    [StringLength(EntityConstants.TimeEntry.DescriptionMaxLength, ErrorMessage = "Описанието може да е най-много {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Таксуемо")]
    public bool IsBillable { get; set; } = true;
}
