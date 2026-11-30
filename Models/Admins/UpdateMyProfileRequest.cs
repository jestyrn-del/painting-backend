using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.Admins;

public class UpdateMyProfileRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;
}