using Complaint.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Complaint.API.Data;

/// <summary>Settings bound from the "Seed:StateAdmin" section (user secrets or environment).</summary>
public class StateAdminSeedOptions
{
    public const string SectionName = "Seed:StateAdmin";

    public string Name { get; set; } = "State Admin";
    public string Mobile { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Creates the State unit and the first State Admin on first run. Safe to run on every start:
/// it adds nothing that already exists. The admin's credentials never live in code.
/// </summary>
public static class DbSeeder
{
    public const string StateName = "Uttar Pradesh";
    public const string StateNameHi = "उत्तर प्रदेश";

    public static async Task SeedAsync(ApplicationDbContext db, StateAdminSeedOptions options, ILogger logger)
    {
        var state = await db.AdminUnits.FirstOrDefaultAsync(u => u.Type == UnitType.State && u.Name == StateName);
        if (state is null)
        {
            // LgdCode left empty on purpose: fill it from the official LGD directory, do not guess.
            state = new AdminUnit { Name = StateName, NameHi = StateNameHi, Type = UnitType.State };
            db.AdminUnits.Add(state);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded state unit {State}.", StateName);
        }

        if (await db.Users.AnyAsync(u => u.Role == UserRole.StateAdmin))
        {
            return;
        }

        if (!IsValidMobile(options.Mobile) || options.Password.Length < 8)
        {
            logger.LogWarning(
                "State Admin not seeded: set Seed:StateAdmin:Mobile (10 digits, starting 6-9) and Seed:StateAdmin:Password (8+ characters) in user secrets or environment variables.");
            return;
        }

        var admin = new User
        {
            Name = options.Name,
            Mobile = options.Mobile,
            Role = UserRole.StateAdmin,
            AdminUnitId = state.Id,
            PreferredLanguage = "hi"
        };
        admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, options.Password);

        db.Users.Add(admin);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded State Admin for {State}.", StateName);
    }

    /// <summary>10 digits, first digit 6 to 9.</summary>
    public static bool IsValidMobile(string? mobile) =>
        mobile is { Length: 10 } && mobile[0] is >= '6' and <= '9' && mobile.All(char.IsAsciiDigit);
}
