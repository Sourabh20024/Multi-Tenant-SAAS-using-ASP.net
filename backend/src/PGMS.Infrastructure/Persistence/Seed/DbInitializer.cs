using Microsoft.EntityFrameworkCore;
using PGMS.Domain.Entities;
using PGMS.Domain.Enums;
using BCryptNet = BCrypt.Net.BCrypt;

namespace PGMS.Infrastructure.Persistence.Seed;

public static class DbInitializer
{
    public static async Task SeedSuperAdminAsync(PGMSDbContext db)
    {
        var adminEmail = "superadmin@pgms.com";
        var hasSuperAdmin = await db.Users.AnyAsync(u => u.NormalizedEmail == adminEmail.ToUpperInvariant());
        if (!hasSuperAdmin)
        {
            var passwordHash = BCryptNet.HashPassword("SuperAdmin@123");
            var adminUser = ApplicationUser.Create(
                email: "superadmin@pgms.com",
                userName: "superadmin",
                passwordHash: passwordHash,
                role: "SuperAdmin",
                tenantId: null,
                firstName: "Super",
                lastName: "Admin",
                phoneNumber: "1111111111"
            );

            db.Users.Add(adminUser);
            await db.SaveChangesAsync();
        }
    }
}
