using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.Admins;

public class AdminMagicLoginRequest
{
    [Required]
    public string Token { get; set; } = string.Empty;
}