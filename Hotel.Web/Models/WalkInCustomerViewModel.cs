using System.ComponentModel.DataAnnotations;

namespace Hotel.Web.Models;

public class WalkInCustomerViewModel
{
    [Required, MaxLength(200)]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = "";

    [EmailAddress, MaxLength(256)]
    public string? Email { get; set; }

    [Phone, MaxLength(40)]
    public string? Phone { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }
}
