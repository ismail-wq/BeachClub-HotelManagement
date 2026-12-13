namespace Hotel.Domain.Entities;

public class RoomType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Capacity { get; set; } = 2;
    public decimal BasePricePerNight { get; set; }
    public string? ImageUrl { get; set; }

    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}
