using Hotel.Domain.Entities;
using Hotel.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Infrastructure.Services;

public class CustomerService(HotelDbContext db) : ICustomerService
{
    public async Task<Customer?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken ct = default) =>
        await db.Customers.FirstOrDefaultAsync(c => c.IdentityUserId == identityUserId, ct);

    public async Task<Customer> GetOrCreateForUserAsync(string identityUserId, string fullName, CancellationToken ct = default)
    {
        var existing = await GetByIdentityUserIdAsync(identityUserId, ct);
        if (existing is not null) return existing;

        var customer = new Customer
        {
            IdentityUserId = identityUserId,
            FullName = fullName
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return customer;
    }

    public async Task UpdateProfileAsync(int customerId, string fullName, string? phone, string? address, CancellationToken ct = default)
    {
        var customer = await db.Customers.FindAsync([customerId], ct)
            ?? throw new InvalidOperationException("Client introuvable.");

        customer.FullName = fullName.Trim();
        customer.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        customer.Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        await db.SaveChangesAsync(ct);
    }

    public async Task<Customer> CreateWalkInAsync(
        string fullName, string? email, string? phone, string? address, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Le nom est obligatoire.", nameof(fullName));

        var customer = new Customer
        {
            IdentityUserId = null,
            FullName = fullName.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim()
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return customer;
    }
}
