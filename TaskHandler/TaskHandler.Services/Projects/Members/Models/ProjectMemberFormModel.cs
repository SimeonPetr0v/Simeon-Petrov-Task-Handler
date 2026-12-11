using System.ComponentModel.DataAnnotations;
using TaskHandler.Data.Constants;

namespace TaskHandler.Services.Projects.Members.Models;

public class ProjectMemberFormModel
{
    [Display(Name = "Служител")]
    public string? UserId { get; set; }

    [Range(typeof(decimal), EntityConstants.HourlyRateMin, EntityConstants.HourlyRateMax,
        ErrorMessage = "Ставката трябва да е между {1} и {2}.")]
    [Display(Name = "Ставка в проекта (лв.)")]
    public decimal? HourlyRate { get; set; }

    [Display(Name = "Мениджър на проекта")]
    public bool IsProjectManager { get; set; }
}
