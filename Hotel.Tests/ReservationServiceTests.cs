using Xunit;
using Hotel.Domain.Entities;
using Hotel.Domain.Enums;
using Hotel.Infrastructure.Data;
using Hotel.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests;

public class ReservationServiceTests
{
    private static HotelDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new HotelDbContext(options);

        var type = new RoomType { Name = "Standard", Capacity = 2, BasePricePerNight = 100m };
        db.RoomTypes.Add(type);
        db.SaveChanges();

        db.Rooms.Add(new Room { Number = "101", RoomTypeId = type.Id, IsActive = true });
        db.Customers.Add(new Customer { IdentityUserId = "user-1", FullName = "Test Client" });
        db.SaveChanges();
        return db;
    }

    [Fact]
    public async Task Create_Succeeds_WhenAvailable()
    {
        await using var db = CreateDb();
        var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
        var roomId = db.Rooms.Single().Id;
        var customerId = db.Customers.Single().Id;

        var result = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId,
            DateTime.Today.AddDays(1), DateTime.Today.AddDays(3),
            2, null));

        Assert.True(result.Success, result.Error);
        Assert.NotNull(result.Reservation);
        Assert.Equal(200m, result.Reservation!.TotalAmount);
        Assert.Equal(ReservationStatus.Confirmed, result.Reservation.Status);
        Assert.Single(db.Payments);
        Assert.Equal(PaymentStatus.Pending, db.Payments.Single().Status);
    }

    [Fact]
    public async Task Create_Fails_WhenOverCapacity()
    {
        await using var db = CreateDb();
        var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
        var roomId = db.Rooms.Single().Id;
        var customerId = db.Customers.Single().Id;

        var result = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId,
            DateTime.Today.AddDays(1), DateTime.Today.AddDays(2),
            5, null));

        Assert.False(result.Success);
        Assert.Contains("Capacité", result.Error);
    }

    [Fact]
    public async Task Create_Fails_OnDoubleBooking()
    {
        await using var db = CreateDb();
        var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
        var roomId = db.Rooms.Single().Id;
        var customerId = db.Customers.Single().Id;

        var first = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId,
            DateTime.Today.AddDays(5), DateTime.Today.AddDays(8),
            1, null));
        Assert.True(first.Success, first.Error);

        var second = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId,
            DateTime.Today.AddDays(6), DateTime.Today.AddDays(7),
            1, null));
        Assert.False(second.Success);
        Assert.Contains("disponible", second.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cancel_Works_ForConfirmedFuture()
    {
        await using var db = CreateDb();
        var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
        var roomId = db.Rooms.Single().Id;
        var customerId = db.Customers.Single().Id;

        var created = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId,
            DateTime.Today.AddDays(10), DateTime.Today.AddDays(12),
            1, null));
        Assert.True(created.Success, created.Error);

        var (ok, error) = await svc.CancelAsync(created.Reservation!.Id, customerId);
        Assert.True(ok, error);
        Assert.Equal(ReservationStatus.Cancelled, db.Reservations.Single().Status);
        // Pending payment stays Pending (not fake Refunded)
        Assert.Equal(PaymentStatus.Pending, db.Payments.Single().Status);
    }

    [Fact]
    public async Task CheckOut_DoesNotAutoMarkPaid()
    {
        await using var db = CreateDb();
        var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
        var roomId = db.Rooms.Single().Id;
        var customerId = db.Customers.Single().Id;

        var created = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId,
            DateTime.Today, DateTime.Today.AddDays(1),
            1, null));
        Assert.True(created.Success, created.Error);

        var id = created.Reservation!.Id;
        Assert.True((await svc.ChangeStatusAsync(id, ReservationStatus.CheckedIn)).Success);
        Assert.True((await svc.ChangeStatusAsync(id, ReservationStatus.CheckedOut)).Success);

        Assert.Equal(PaymentStatus.Pending, db.Payments.Single().Status);
    }

    [Fact]
    public async Task MarkPaid_ThenCancel_Refunds()
    {
        await using var db = CreateDb();
        var svc = new ReservationService(db, NullLogger<ReservationService>.Instance);
        var roomId = db.Rooms.Single().Id;
        var customerId = db.Customers.Single().Id;

        var created = await svc.CreateAsync(new CreateReservationRequest(
            customerId, roomId,
            DateTime.Today.AddDays(20), DateTime.Today.AddDays(22),
            1, null));
        var paymentId = db.Payments.Single().Id;

        Assert.True((await svc.MarkPaymentPaidAsync(paymentId, PaymentMethod.Cash, null)).Success);
        Assert.Equal(PaymentStatus.Paid, db.Payments.Single().Status);

        Assert.True((await svc.CancelAsync(created.Reservation!.Id, customerId)).Success);
        Assert.Equal(PaymentStatus.Refunded, db.Payments.Single().Status);
    }
}
