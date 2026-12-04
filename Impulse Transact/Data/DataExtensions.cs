using Impulse_Transact.Enums;
using Impulse_Transact.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace Impulse_Transact.Data;

public static class DataExtensions
{
    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ImpulseTransactContext>();
        // logger for logging database migration and seeding activities
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ImpulseTransactContext>>();

        try
        {
            logger.LogInformation("Applying database migrations...");
            dbContext.Database.Migrate();

            // Ensure initial administrator seed data exists for optimal operational readiness
            SeedInitialData(dbContext);
            logger.LogInformation("Database migration and seeding completed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while migrating or seeding the database.");
            throw;
        }
    }

    public static void CreateAndSeedDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("ImpulseTransactDb");
        builder.Services.AddSqlite<ImpulseTransactContext>(connString);
    }

    private static void SeedInitialData(ImpulseTransactContext context)
    {
        if (!context.Set<User>().Any())
        {
            var adminUser = new User
            {
                FirstName = "Database",
                LastName = "Admin",
                CreatedAt = DateTimeOffset.UtcNow,
                Email = "admin01@impulsetransactgroup.com",
                PasswordHash = new PasswordHasher<User>().HashPassword(null, "admin123"),
                UserType = UserType.Admin,
                Accounts = new List<Account>
                {
                    new Account
                    {
                        AccountNumber = "1234567890",
                        AccountType = AccountType.Savings,
                        Currency = CurrencyType.Naira,
                        CreatedAt = DateTimeOffset.UtcNow,
                        Balance = 100_000_000,
                        Status = AccountStatus.Active
                    }
                }
            };

            context.Set<User>().Add(adminUser);
            context.SaveChanges();
        }
    }
}