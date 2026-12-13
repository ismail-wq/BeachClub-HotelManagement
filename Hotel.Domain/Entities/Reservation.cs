using Hotel.Domain.Enums;

namespace Hotel.Domain.Entities;

public class Reservation
{
    public int Id { get; set; }

    public string ConfirmationCode { get; set; } =
        Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

    public int CustomerId { get; set; }
    public int RoomId { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public int Guests { get; set; } = 1;
    public decimal TotalAmount { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }

    /// <summary>Token de concurrence optimiste.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public Room? Room { get; set; }
    public Customer? Customer { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
