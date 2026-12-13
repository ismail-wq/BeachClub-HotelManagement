using Hotel.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hotel.Infrastructure.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");
        var options = sp.GetRequiredService<IOptions<SeedOptions>>().Value;
        var env = sp.GetRequiredService<IHostEnvironment>();

        try
        {
            var db = sp.GetRequiredService<HotelDbContext>();

            var hasMigrations = db.Database.GetMigrations().Any();
            if (hasMigrations)
            {
                await db.Database.MigrateAsync();
            }
            else if (env.IsDevelopment())
            {
                await db.Database.EnsureCreatedAsync();
                logger.LogWarning(
                    "Aucune migration EF dans l'assembly — EnsureCreated (DEV uniquement). " +
                    "Générez: dotnet ef migrations add InitialCreate --project Hotel.Infrastructure --startup-project Hotel.Web --output-dir Data/Migrations");
            }
            else
            {
                throw new InvalidOperationException(
                    "Aucune migration EF trouvée. Impossible de démarrer hors Development. " +
                    "Générez et déployez les migrations avant la production.");
            }

            if (!options.Enabled)
            {
                logger.LogInformation("Seeding désactivé (Seed:Enabled=false).");
                return;
            }

            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

            await EnsureRolesAsync(roleManager);

            if (string.IsNullOrWhiteSpace(options.AdminPassword))
            {
                logger.LogWarning(
                    "Seed:AdminPassword vide — compte admin non créé. " +
                    "Définir via User Secrets ou variable Seed__AdminPassword.");
            }
            else
            {
                await EnsureUserAsync(userManager, db, options.AdminEmail, options.AdminPassword,
                    "Administrateur", "Admin", logger);
            }

            if (!string.IsNullOrWhiteSpace(options.EmployeePassword))
            {
                await EnsureUserAsync(userManager, db, options.EmployeeEmail, options.EmployeePassword,
                    "Réceptionniste", "Employee", logger);
            }

            if (!await db.RoomTypes.AnyAsync())
            {
                await SeedRoomsAsync(db);
                logger.LogInformation("Types de chambres et chambres créés.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erreur pendant le seeding.");
            throw;
        }
    }

    private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { "Admin", "Employee" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        HotelDbContext db,
        string email,
        string password,
        string fullName,
        string role,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError("Impossible de créer {Email}: {Errors}",
                    email, string.Join(", ", result.Errors.Select(e => e.Description)));
                return;
            }
            logger.LogInformation("Compte seed créé : {Email} ({Role})", email, role);
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        if (!await db.Customers.AnyAsync(c => c.IdentityUserId == user.Id))
        {
            db.Customers.Add(new Customer
            {
                IdentityUserId = user.Id,
                FullName = fullName
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedRoomsAsync(HotelDbContext db)
    {
        var types = new[]
        {
            new RoomType { Name = "Standard", Description = "Chambre confortable avec lit double.", Capacity = 2, BasePricePerNight = 89.00m, ImageUrl = "https://placehold.co/600x350/1e3a5f/ffffff?text=Standard" },
            new RoomType { Name = "Supérieure", Description = "Vue jardin, lit king-size.", Capacity = 2, BasePricePerNight = 129.00m, ImageUrl = "https://placehold.co/600x350/2c5282/ffffff?text=Superieure" },
            new RoomType { Name = "Suite", Description = "Salon séparé, baignoire.", Capacity = 4, BasePricePerNight = 219.00m, ImageUrl = "https://placehold.co/600x350/1a365d/ffffff?text=Suite" },
            new RoomType { Name = "Familiale", Description = "Deux chambres communicantes.", Capacity = 5, BasePricePerNight = 179.00m, ImageUrl = "https://placehold.co/600x350/2b6cb0/ffffff?text=Familiale" }
        };
        db.RoomTypes.AddRange(types);
        await db.SaveChangesAsync();

        var rooms = new List<Room>();
        for (int i = 1; i <= 5; i++)
            rooms.Add(new Room { Number = $"10{i}", Floor = "1", RoomTypeId = types[0].Id, IsActive = true });
        for (int i = 1; i <= 4; i++)
            rooms.Add(new Room { Number = $"20{i}", Floor = "2", RoomTypeId = types[1].Id, IsActive = true });
        for (int i = 1; i <= 2; i++)
            rooms.Add(new Room { Number = $"30{i}", Floor = "3", RoomTypeId = types[2].Id, IsActive = true });
        for (int i = 1; i <= 2; i++)
            rooms.Add(new Room { Number = $"40{i}", Floor = "4", RoomTypeId = types[3].Id, IsActive = true });
        db.Rooms.AddRange(rooms);
        await db.SaveChangesAsync();
    }
}
