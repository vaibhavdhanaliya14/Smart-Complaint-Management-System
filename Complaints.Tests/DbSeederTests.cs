using Complaint.API.Data;
using Complaint.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Complaints.Tests;

public class DbSeederTests
{
    private static readonly StateAdminSeedOptions ValidOptions = new()
    {
        Name = "Test Admin",
        Mobile = "9000000001",
        Password = "Test-Password-123"
    };

    [Fact]
    public async Task Seed_CreatesStateAndAdmin()
    {
        using var testDb = new TestDb();
        await using var db = testDb.CreateContext();

        await DbSeeder.SeedAsync(db, ValidOptions, NullLogger.Instance);

        var state = await db.AdminUnits.SingleAsync();
        Assert.Equal(UnitType.State, state.Type);
        Assert.Equal(DbSeeder.StateName, state.Name);
        Assert.Null(state.ParentId);

        var admin = await db.Users.SingleAsync();
        Assert.Equal(UserRole.StateAdmin, admin.Role);
        Assert.Equal(state.Id, admin.AdminUnitId);
        Assert.Equal("9000000001", admin.Mobile);
        Assert.NotEqual(ValidOptions.Password, admin.PasswordHash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(admin, admin.PasswordHash!, ValidOptions.Password));
    }

    [Fact]
    public async Task Seed_RunTwice_AddsNothingNew()
    {
        using var testDb = new TestDb();
        await using var db = testDb.CreateContext();

        await DbSeeder.SeedAsync(db, ValidOptions, NullLogger.Instance);
        await DbSeeder.SeedAsync(db, ValidOptions, NullLogger.Instance);

        Assert.Equal(1, await db.AdminUnits.CountAsync());
        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Theory]
    [InlineData("", "Test-Password-123")]          // no mobile
    [InlineData("12345", "Test-Password-123")]     // too short
    [InlineData("5000000001", "Test-Password-123")] // must start 6-9
    [InlineData("9000000001", "short")]            // password under 8
    public async Task Seed_WithMissingOrBadConfig_CreatesStateButNoAdmin(string mobile, string password)
    {
        using var testDb = new TestDb();
        await using var db = testDb.CreateContext();

        await DbSeeder.SeedAsync(db, new StateAdminSeedOptions { Mobile = mobile, Password = password }, NullLogger.Instance);

        Assert.Equal(1, await db.AdminUnits.CountAsync());
        Assert.Equal(0, await db.Users.CountAsync());
    }

    [Theory]
    [InlineData("9876543210", true)]
    [InlineData("6000000000", true)]
    [InlineData("5876543210", false)]
    [InlineData("987654321", false)]
    [InlineData("98765432100", false)]
    [InlineData("98765a3210", false)]
    [InlineData(null, false)]
    public void IsValidMobile(string? mobile, bool expected)
    {
        Assert.Equal(expected, DbSeeder.IsValidMobile(mobile));
    }
}
