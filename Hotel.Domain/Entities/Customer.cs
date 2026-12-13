namespace Hotel.Domain.Entities;

public class Customer
{
    public int Id { get; set; }

    /// <summary>Null = client de passage (réception).</summary>
    public string? IdentityUserId { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
