using System.ComponentModel.DataAnnotations;

namespace Hotel.Web.Models;

public class RoomEditViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    [Display(Name = "Numéro")]
    public string Number { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    [Display(Name = "Étage")]
    public string Floor { get; set; } = "1";

    [Required]
    [Display(Name = "Type de chambre")]
    public int RoomTypeId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}
