namespace Engineering_backend.Models.DTOs.Requests;

public class SetEmailRecipientDto
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress, System.ComponentModel.DataAnnotations.MaxLength(254)]
    public string Email { get; set; } = null!;
}