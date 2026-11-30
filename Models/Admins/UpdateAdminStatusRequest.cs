using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.Admins;

public class UpdateAdminStatusRequest
{
    [Required]
    public bool IsActive { get; set; }
}