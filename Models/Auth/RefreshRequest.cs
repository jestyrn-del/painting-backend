using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.Auth;

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}
