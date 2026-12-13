using Xunit;
using Hotel.Domain.Entities;
using Hotel.Domain.Enums;
using Hotel.Infrastructure.Data;
using Hotel.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.MsSql;

namespace Hotel.Tests.Integration;

/// <summary>
/// Nécessite Docker. Lance un vrai SQL Server et vérifie qu'une seule
/// réservation concurrente réussit sous isolation Serializable.
/// </summary>
public class ConcurrentBookingTests : IAsyncLifetime
{
    private readonly MsSqlContainer _sql = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("Your_strong_Password123")
        .Build();

    public async Task InitializeAsync() => await _sql.StartAsync();
    public async Task DisposeAsync() => await _sql.DisposeAsync();

    private HotelDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseSqlServer(_sql.GetConnectionString())
            .Options;
        var db = new HotelDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private async Task<(int RoomId, int CustomerId)> SeedAsync(HotelDbContext db)
    {
        var type = new RoomType { Name = "Std", Capacity = 2, BasePricePerNight = 100m };
        db.RoomTypes.Add(type);
        await db.SaveChangesAsync();
        var room = new Room { Number = "101", RoomTypeId = type.Id, IsActive = true };
        db.Rooms.Add(room);
        var customer = new Customer { FullName = "Concurrent Client", IdentityUserId = null };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return (room.Id, customer.Id);
    }

    [Fact]
    public async Task Parallel_Creates_Only_One_Succeeds()
    {
        // Seed once
        await using (var setup = CreateDb())
        {
            await SeedAsync(setup);
        }

        var checkIn = DateTime.Today.AddDays(30);
        var checkOut = checkIn.AddDays(2);

        // 5 clients réservent la même chambre aux mêmes dates, en parallèle,
        // chacun avec son propre DbContext (comme des requêtes HTTP distinctes).
        async Task<CreateReservationResult> AttemptAsync()
        {
            await using var db = CreateDb();
            var roomId = await db.Rooms.Select(r => r.Id).FirstAsync();
            var customerId = await db.Customers.Select(c => c.Id).FirstAsync();
            var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
            return await svc.CreateAsync(new CreateReservationRequest(
                customerId, roomId, checkIn, checkOut, 1, null));
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => AttemptAsync()));

        var successes = results.Count(r => r.Success);
        Assert.Equal(1, successes);

        await using var verify = CreateDb();
        var count = await verify.Reservations
            .CountAsync(r => r.Status != ReservationStatus.Cancelled);
        Assert.Equal(1, count);
    }
}
