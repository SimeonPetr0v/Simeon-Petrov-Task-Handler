using System.ComponentModel.DataAnnotations;
using TaskHandler.Data.Constants;

namespace TaskHandler.Services.Clients.Models;

public class ClientFormModel
{
    [Required(ErrorMessage = "Името е задължително.")]
    [StringLength(EntityConstants.Client.NameMaxLength, ErrorMessage = "Името може да е най-много {1} символа.")]
    [Display(Name = "Име")]
    public string Name { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Въведете валиден имейл адрес.")]
    [StringLength(EntityConstants.Client.EmailMaxLength, ErrorMessage = "Имейлът може да е най-много {1} символа.")]
    [Display(Name = "Имейл")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "Въведете валиден телефонен номер.")]
    [StringLength(EntityConstants.Client.PhoneMaxLength, ErrorMessage = "Телефонът може да е най-много {1} символа.")]
    [Display(Name = "Телефон")]
    public string? Phone { get; set; }
}
