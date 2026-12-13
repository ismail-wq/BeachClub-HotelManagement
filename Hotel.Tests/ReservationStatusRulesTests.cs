using Xunit;
using Hotel.Domain.Enums;
using Hotel.Infrastructure.Services;

namespace Hotel.Tests;

public class ReservationStatusRulesTests
{
    [Theory]
    [InlineData(ReservationStatus.Pending, ReservationStatus.Confirmed, true)]
    [InlineData(ReservationStatus.Pending, ReservationStatus.Cancelled, true)]
    [InlineData(ReservationStatus.Pending, ReservationStatus.CheckedIn, false)]
    [InlineData(ReservationStatus.Confirmed, ReservationStatus.CheckedIn, true)]
    [InlineData(ReservationStatus.Confirmed, ReservationStatus.CheckedOut, false)]
    [InlineData(ReservationStatus.CheckedIn, ReservationStatus.CheckedOut, true)]
    [InlineData(ReservationStatus.CheckedOut, ReservationStatus.Confirmed, false)]
    [InlineData(ReservationStatus.Cancelled, ReservationStatus.Confirmed, false)]
    public void CanTransition_RespectsRules(ReservationStatus from, ReservationStatus to, bool expected)
    {
        Assert.Equal(expected, ReservationStatusRules.CanTransition(from, to));
    }

    [Fact]
    public void SameStatus_IsNotAllowed()
    {
        Assert.False(ReservationStatusRules.CanTransition(ReservationStatus.Confirmed, ReservationStatus.Confirmed));
        Assert.False(ReservationStatusRules.CanTransition(ReservationStatus.Cancelled, ReservationStatus.Cancelled));
    }

    [Fact]
    public void CheckIn_TooEarly_Blocked()
    {
        var checkIn = DateTime.Today.AddDays(10);
        Assert.False(ReservationStatusRules.CanCheckInOn(checkIn, DateTime.Today));
    }

    [Fact]
    public void CheckIn_OnArrivalDay_Allowed()
    {
        Assert.True(ReservationStatusRules.CanCheckInOn(DateTime.Today, DateTime.Today));
    }
}
