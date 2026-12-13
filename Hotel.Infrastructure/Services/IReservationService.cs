using Hotel.Domain.Entities;
using Hotel.Domain.Enums;

namespace Hotel.Infrastructure.Services;

public record CreateReservationRequest(
    int CustomerId,
    int RoomId,
    DateTime CheckIn,
    DateTime CheckOut,
    int Guests,
    string? Notes);

public record CreateReservationResult(bool Success, Reservation? Reservation, string? Error);

public interface IReservationService
{
    Task<CreateReservationResult> CreateAsync(CreateReservationRequest request, CancellationToken ct = default);
    Task<(bool Success, string? Error)> CancelAsync(int reservationId, int customerId, CancellationToken ct = default);
    Task<(bool Success, string? Error)> ChangeStatusAsync(int reservationId, ReservationStatus newStatus, CancellationToken ct = default);
    Task<(bool Success, string? Error)> MarkPaymentPaidAsync(int paymentId, PaymentMethod method, string? reference, CancellationToken ct = default);
    Task<bool> IsRoomAvailableAsync(int roomId, DateTime checkIn, DateTime checkOut, int? excludeReservationId = null, CancellationToken ct = default);
}
