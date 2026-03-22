using FinanceApp.Domain.Common;
using FinanceApp.Domain.Entities;
using FinanceApp.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FinanceApp.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(
        AppDbContext db,
        IConfiguration configuration,
        ILoggerFactory loggerFactory,
        CancellationToken ct = default)
    {
        var logger = loggerFactory.CreateLogger("DbInitializer");

        await db.Database.MigrateAsync(ct);

        if (await db.Users.AnyAsync(ct))
            return;

        var adminPassword = configuration["Seed:AdminPassword"] ?? "Admin@123$";
        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            Username = "finananceadmin",
            Email = "finananceadmin@local.dev",
            Phone = null,
            FullName = "Administrator",
            PasswordHash = PasswordHasher.Hash(adminPassword),
            Role = Roles.Admin,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(adminUser);

        var systemCategories = new[]
        {
            new Category { Id = Guid.NewGuid(), Name = "Salary", IsSystem = true, UserId = null },
            new Category { Id = Guid.NewGuid(), Name = "Food", IsSystem = true, UserId = null },
            new Category { Id = Guid.NewGuid(), Name = "Transport", IsSystem = true, UserId = null },
            new Category { Id = Guid.NewGuid(), Name = "Utilities", IsSystem = true, UserId = null },
            new Category { Id = Guid.NewGuid(), Name = "Shopping", IsSystem = true, UserId = null },
            new Category { Id = Guid.NewGuid(), Name = "Healthcare", IsSystem = true, UserId = null }
        };
        db.Categories.AddRange(systemCategories);

        var cash = new Account
        {
            Id = Guid.NewGuid(),
            Name = "Cash (system)",
            Balance = 0,
            UserId = null,
            IsSystem = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Accounts.Add(cash);

        await db.SaveChangesAsync(ct);
        logger.LogWarning(
            "Seeded admin user (username: finananceadmin). Override password with Seed:AdminPassword in configuration for production.");
    }
}
