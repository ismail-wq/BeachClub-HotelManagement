using Hotel.Domain.Enums;

namespace Hotel.Infrastructure.Services;

public static class ReservationStatusRules
{
    private static readonly Dictionary<ReservationStatus, HashSet<ReservationStatus>> Allowed = new()
    {
        [ReservationStatus.Pending] = [ReservationStatus.Confirmed, ReservationStatus.Cancelled],
        [ReservationStatus.Confirmed] = [ReservationStatus.CheckedIn, ReservationStatus.Cancelled],
        [ReservationStatus.CheckedIn] = [ReservationStatus.CheckedOut],
        [ReservationStatus.CheckedOut] = [],
        [ReservationStatus.Cancelled] = []
    };

    public static bool CanTransition(ReservationStatus from, ReservationStatus to)
    {
        if (from == to) return false;
        return Allowed.TryGetValue(from, out var set) && set.Contains(to);
    }

    public static bool CanCheckInOn(DateTime checkInDate, DateTime today) =>
        checkInDate.Date <= today.Date.AddDays(1);

    public static IReadOnlyCollection<ReservationStatus> AllowedTargets(ReservationStatus from) =>
        Allowed.TryGetValue(from, out var set) ? set : Array.Empty<ReservationStatus>();
}
