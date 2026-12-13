using Hotel.Domain.Entities;
using Hotel.Domain.Enums;
using Hotel.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Infrastructure.Services;

public class ReservationService(HotelDbContext db, ILogger<ReservationService> logger) : IReservationService
{
    public async Task<bool> IsRoomAvailableAsync(
        int roomId, DateTime checkIn, DateTime checkOut, int? excludeReservationId = null, CancellationToken ct = default)
    {
        var cin = checkIn.Date;
        var cout = checkOut.Date;

        var query = db.Reservations.Where(r =>
            r.RoomId == roomId &&
            r.Status != ReservationStatus.Cancelled &&
            r.CheckIn < cout &&
            r.CheckOut > cin);

        if (excludeReservationId.HasValue)
            query = query.Where(r => r.Id != excludeReservationId.Value);

        return !await query.AnyAsync(ct);
    }

    public async Task<CreateReservationResult> CreateAsync(CreateReservationRequest request, CancellationToken ct = default)
    {
        if (request.CheckIn.Date < DateTime.Today)
            return new(false, null, "La date d'arrivée ne peut pas être dans le passé.");

        if (request.CheckOut.Date <= request.CheckIn.Date)
            return new(false, null, "La date de départ doit être postérieure à l'arrivée.");

        var nights = (request.CheckOut.Date - request.CheckIn.Date).Days;
        if (nights > 30)
            return new(false, null, "La durée maximale de séjour est de 30 nuits.");

        if (request.Guests < 1 || request.Guests > 10)
            return new(false, null, "Nombre de voyageurs invalide.");

        // Toujours tenter une transaction Serializable (protection double-booking).
        // Les tests unitaires InMemory doivent mocker/éviter CreateAsync concurrent,
        // ou utiliser les tests d'intégration SQL Server.
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction = null;
        try
        {
            if (db.Database.IsRelational())
            {
                transaction = await db.Database.BeginTransactionAsync(
                    System.Data.IsolationLevel.Serializable, ct);
            }
        }
        catch (InvalidOperationException)
        {
            // Provider sans transactions (ex. InMemory) : pas de transaction, tests unitaires seulement.
            transaction = null;
        }

        try
        {
            var room = await db.Rooms
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == request.RoomId && r.IsActive, ct);

            if (room?.RoomType is null)
                return new(false, null, "Chambre introuvable ou inactive.");

            if (request.Guests > room.RoomType.Capacity)
                return new(false, null, $"Capacité maximale : {room.RoomType.Capacity} personne(s).");

            if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct))
                return new(false, null, "Client introuvable.");

            if (!await IsRoomAvailableAsync(request.RoomId, request.CheckIn, request.CheckOut, null, ct))
                return new(false, null, "Cette chambre n'est plus disponible pour ces dates.");

            var reservation = new Reservation
            {
                CustomerId = request.CustomerId,
                RoomId = room.Id,
                CheckIn = request.CheckIn.Date,
                CheckOut = request.CheckOut.Date,
                Guests = request.Guests,
                TotalAmount = room.RoomType.BasePricePerNight * nights,
                Status = ReservationStatus.Confirmed,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
            };

            db.Reservations.Add(reservation);
            db.Payments.Add(new Payment
            {
                Reservation = reservation,
                Amount = reservation.TotalAmount,
                Method = PaymentMethod.Pending,
                Status = PaymentStatus.Pending
            });

            await db.SaveChangesAsync(ct);
            if (transaction is not null)
                await transaction.CommitAsync(ct);

            logger.LogInformation("Réservation {Code} créée pour chambre {Room}",
                reservation.ConfirmationCode, room.Number);

            await db.Entry(reservation).Reference(r => r.Room).LoadAsync(ct);
            if (reservation.Room is not null)
                await db.Entry(reservation.Room).Reference(r => r.RoomType).LoadAsync(ct);
            await db.Entry(reservation).Reference(r => r.Customer).LoadAsync(ct);

            return new(true, reservation, null);
        }
        catch (DbUpdateException ex) when (IsDeadlock(ex))
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            logger.LogWarning(ex, "Deadlock création réservation");
            return new(false, null, "Conflit temporaire (charge élevée). Veuillez réessayer.");
        }
        catch (DbUpdateException ex)
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            logger.LogWarning(ex, "Conflit création réservation");
            return new(false, null, "Conflit de réservation, veuillez réessayer.");
        }
        catch (Exception ex)
        {
            if (transaction is not null) await transaction.RollbackAsync(ct);
            logger.LogError(ex, "Erreur création réservation");
            return new(false, null, "Une erreur technique est survenue.");
        }
        finally
        {
            if (transaction is not null)
                await transaction.DisposeAsync();
        }
    }

    private static bool IsDeadlock(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 1205 };

    public async Task<(bool Success, string? Error)> CancelAsync(int reservationId, int customerId, CancellationToken ct = default)
    {
        var item = await db.Reservations
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.CustomerId == customerId, ct);

        if (item is null)
            return (false, "Réservation introuvable.");

        if (!ReservationStatusRules.CanTransition(item.Status, ReservationStatus.Cancelled))
            return (false, $"Impossible d'annuler une réservation au statut {item.Status}.");

        if (item.CheckIn.Date <= DateTime.Today)
            return (false, "Impossible d'annuler le jour même ou après l'arrivée.");

        item.Status = ReservationStatus.Cancelled;
        ApplyCancelPaymentLogic(item);

        try
        {
            await db.SaveChangesAsync(ct);
            return (true, null);
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "La réservation a été modifiée par un autre utilisateur. Réessayez.");
        }
    }

    public async Task<(bool Success, string? Error)> ChangeStatusAsync(
        int reservationId, ReservationStatus newStatus, CancellationToken ct = default)
    {
        var item = await db.Reservations
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == reservationId, ct);

        if (item is null)
            return (false, "Réservation introuvable.");

        if (!ReservationStatusRules.CanTransition(item.Status, newStatus))
            return (false, $"Transition interdite : {item.Status} → {newStatus}.");

        if (newStatus == ReservationStatus.CheckedIn &&
            !ReservationStatusRules.CanCheckInOn(item.CheckIn, DateTime.Today))
        {
            return (false, "Le check-in n'est possible qu'à partir de la veille de l'arrivée.");
        }

        item.Status = newStatus;

        // Check-out : PAS d'encaissement automatique (utiliser MarkPaymentPaidAsync).

        if (newStatus == ReservationStatus.Cancelled)
            ApplyCancelPaymentLogic(item);

        try
        {
            await db.SaveChangesAsync(ct);
            return (true, null);
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Conflit de concurrence. Rechargez et réessayez.");
        }
    }

    private static void ApplyCancelPaymentLogic(Reservation item)
    {
        foreach (var p in item.Payments)
        {
            // Seuls les paiements déjà encaissés passent en Refunded
            if (p.Status == PaymentStatus.Paid)
                p.Status = PaymentStatus.Refunded;
        }
    }

    public async Task<(bool Success, string? Error)> MarkPaymentPaidAsync(
        int paymentId, PaymentMethod method, string? reference, CancellationToken ct = default)
    {
        var payment = await db.Payments
            .Include(p => p.Reservation)
            .FirstOrDefaultAsync(p => p.Id == paymentId, ct);
        if (payment is null)
            return (false, "Paiement introuvable.");

        if (payment.Reservation?.Status == ReservationStatus.Cancelled)
            return (false, "Impossible d'encaisser une réservation annulée.");

        if (payment.Status == PaymentStatus.Paid)
            return (false, "Ce paiement est déjà encaissé.");

        if (payment.Status == PaymentStatus.Refunded)
            return (false, "Ce paiement a été remboursé.");

        if (method == PaymentMethod.Pending)
            return (false, "Choisissez un mode de paiement réel (Cash, Card, etc.).");

        payment.Status = PaymentStatus.Paid;
        payment.Method = method;
        payment.TransactionReference = string.IsNullOrWhiteSpace(reference)
            ? $"{method}-{DateTime.UtcNow:yyyyMMddHHmmss}"
            : reference.Trim();

        await db.SaveChangesAsync(ct);
        return (true, null);
    }
}
