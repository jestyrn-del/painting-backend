using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Engineering_backend.Models.DTOs.Requests;

public class CreateCalculationRequestDto
{
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(30)]
    public string Phone { get; set; } = null!;

    [EmailAddress]
    [MaxLength(254)]
    public string? Email { get; set; }

    public string? Comment { get; set; }

    [Required]
    [MaxLength(100)]
    public string Direction { get; set; } = null!;

    [MaxLength(150)]
    public string? EquipmentType { get; set; }

    [Required]
    public bool PrivacyConsent { get; set; }

    public bool AdvertisingConsent { get; set; }

    public List<IFormFile>? Files { get; set; }
}