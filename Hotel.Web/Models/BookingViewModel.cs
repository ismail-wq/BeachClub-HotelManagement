using System.ComponentModel.DataAnnotations;

namespace Hotel.Web.Models;

public class BookingViewModel
{
    [Required]
    public int RoomId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date d'arrivée")]
    public DateTime CheckIn { get; set; } = DateTime.Today.AddDays(1);

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Date de départ")]
    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(2);

    [Range(1, 10)]
    [Display(Name = "Nombre de voyageurs")]
    public int Guests { get; set; } = 1;

    [MaxLength(500)]
    [Display(Name = "Notes / demandes spéciales")]
    public string? Notes { get; set; }
}
