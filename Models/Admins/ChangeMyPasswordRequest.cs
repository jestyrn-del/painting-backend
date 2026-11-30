using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.Admins;

public class ChangeMyPasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Пароли не совпадают.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}