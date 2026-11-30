using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.Admins;

public class CreateAdminRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;
}