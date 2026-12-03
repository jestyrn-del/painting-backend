using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.DTOs.Requests;

public class CreateCallbackRequestDto
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(30)]
    public string Phone { get; set; } = null!;

    [Required]
    public bool PrivacyConsent { get; set; }

    public bool AdvertisingConsent { get; set; }
}