using Microsoft.AspNetCore.Identity;

namespace Hotel.Infrastructure.Data;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
}
