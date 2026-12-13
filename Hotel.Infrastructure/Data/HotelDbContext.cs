using Hotel.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Data;

public class HotelDbContext(DbContextOptions<HotelDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<HotelAlert> Alerts => Set<HotelAlert>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<RoomType>(e =>
        {
            e.Property(x => x.BasePricePerNight).HasPrecision(12, 2);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
        });

        builder.Entity<Room>(e =>
        {
            e.Property(x => x.Number).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.RoomType).WithMany(x => x.Rooms)
                .HasForeignKey(x => x.RoomTypeId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Customer>(e =>
        {
            e.Property(x => x.IdentityUserId).HasMaxLength(450);
            e.HasIndex(x => x.IdentityUserId).IsUnique()
                .HasFilter("[IdentityUserId] IS NOT NULL");
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.Phone).HasMaxLength(40);
            e.Property(x => x.Address).HasMaxLength(300);
        });

        builder.Entity<Reservation>(e =>
        {
            e.Property(x => x.TotalAmount).HasPrecision(12, 2);
            e.Property(x => x.ConfirmationCode).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.ConfirmationCode).IsUnique();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => new { x.RoomId, x.CheckIn, x.CheckOut, x.Status });
            e.HasOne(x => x.Customer).WithMany(x => x.Reservations)
                .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Room).WithMany(x => x.Reservations)
                .HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.TransactionReference).HasMaxLength(100);
            e.HasOne(x => x.Reservation).WithMany(x => x.Payments)
                .HasForeignKey(x => x.ReservationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<HotelAlert>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Message).HasMaxLength(2000);
        });
    }
}
