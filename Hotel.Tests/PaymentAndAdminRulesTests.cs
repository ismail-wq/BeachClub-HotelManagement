using Xunit;
using Hotel.Domain.Entities;
using Hotel.Domain.Enums;
using Hotel.Infrastructure.Data;
using Hotel.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests;

public class PaymentAndAdminRulesTests
{
    private static HotelDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new HotelDbContext(options);
        var type = new RoomType { Name = "Std", Capacity = 2, BasePricePerNight = 50m };
        db.RoomTypes.Add(type);
        db.SaveChanges();
        db.Rooms.Add(new Room { Number = "1", RoomTypeId = type.Id, IsActive = true });
        db.Customers.Add(new Customer { FullName = "A", IdentityUserId = null });
        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task MarkPaid_Rejected_WhenReservationCancelled()
    {
        await using var db = CreateDb();
        var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
        var roomId = db.Rooms.Single().Id;
        var customerId = db.Customers.Single().Id;

        var created = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId, DateTime.Today.AddDays(15), DateTime.Today.AddDays(16), 1, null));
        Assert.True(created.Success, created.Error);

        Assert.True((await svc.CancelAsync(created.Reservation!.Id, customerId)).Success);

        var paymentId = db.Payments.Single().Id;
        var (ok, error) = await svc.MarkPaymentPaidAsync(paymentId, PaymentMethod.Cash, null);
        Assert.False(ok);
        Assert.Contains("annulée", error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WalkIn_Customer_Has_Null_Identity()
    {
        await using var db = CreateDb();
        var customers = new CustomerService(db);
        var c = await customers.CreateWalkInAsync("Passage", "p@test.local", null, null);
        Assert.Null(c.IdentityUserId);
        Assert.Equal("Passage", c.FullName);
    }
}
