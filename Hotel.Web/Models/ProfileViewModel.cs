using System.ComponentModel.DataAnnotations;

namespace Hotel.Web.Models;

public class ProfileViewModel
{
    [Required, MaxLength(200)]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = string.Empty;

    [Phone, MaxLength(40)]
    [Display(Name = "Téléphone")]
    public string? Phone { get; set; }

    [MaxLength(300)]
    [Display(Name = "Adresse")]
    public string? Address { get; set; }

    [EmailAddress]
    [Display(Name = "Email")]
    public string? Email { get; set; }
}
