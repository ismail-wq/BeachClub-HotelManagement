namespace Hotel.Domain.Entities;

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Floor { get; set; } = "1";
    public bool IsActive { get; set; } = true;
    public int RoomTypeId { get; set; }

    /// <summary>Token de concurrence optimiste.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public RoomType? RoomType { get; set; }
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
