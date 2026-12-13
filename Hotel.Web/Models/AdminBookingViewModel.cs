using System.ComponentModel.DataAnnotations;

namespace Hotel.Web.Models;

public class AdminBookingViewModel
{
    [Required]
    [Display(Name = "Client")]
    public int CustomerId { get; set; }

    [Required]
    [Display(Name = "Chambre")]
    public int RoomId { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Arrivée")]
    public DateTime CheckIn { get; set; } = DateTime.Today;

    [Required, DataType(DataType.Date)]
    [Display(Name = "Départ")]
    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(1);

    [Range(1, 10)]
    public int Guests { get; set; } = 1;

    [MaxLength(500)]
    public string? Notes { get; set; }
}
