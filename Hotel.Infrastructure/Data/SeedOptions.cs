namespace Hotel.Infrastructure.Data;

/// <summary>
/// Comptes de seed lus depuis la configuration (jamais hardcodés en production).
/// </summary>
public class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; } = true;
    public string AdminEmail { get; set; } = "admin@hotel.local";
    public string AdminPassword { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = "reception@hotel.local";
    public string EmployeePassword { get; set; } = string.Empty;
}
