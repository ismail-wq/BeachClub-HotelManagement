using Hotel.Domain.Entities;

namespace Hotel.Infrastructure.Services;

public interface ICustomerService
{
    Task<Customer> GetOrCreateForUserAsync(string identityUserId, string fullName, CancellationToken ct = default);
    Task<Customer?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken ct = default);
    Task UpdateProfileAsync(int customerId, string fullName, string? phone, string? address, CancellationToken ct = default);
    Task<Customer> CreateWalkInAsync(string fullName, string? email, string? phone, string? address, CancellationToken ct = default);
}
