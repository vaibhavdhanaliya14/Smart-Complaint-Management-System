using Complaint.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Complaints.Tests;

public class DbModelTests
{
    [Fact]
    public async Task Migration_CreatesAllTables()
    {
        using var testDb = new TestDb();
        await using var db = testDb.CreateContext();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await db.AdminUnits.CountAsync());
        Assert.Equal(0, await db.Users.CountAsync());
        Assert.Equal(0, await db.Complaints.CountAsync());
        Assert.Equal(0, await db.ComplaintStatusHistory.CountAsync());
    }

    [Fact]
    public async Task DuplicateMobile_IsRefused()
    {
        using var testDb = new TestDb();
        await using var db = testDb.CreateContext();

        db.Users.Add(new User { Name = "A", Mobile = "9876543210" });
        await db.SaveChangesAsync();

        db.Users.Add(new User { Name = "B", Mobile = "9876543210" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task DeletingUnitWithChildren_IsRefused()
    {
        using var testDb = new TestDb();
        await using (var db = testDb.CreateContext())
        {
            var state = new AdminUnit { Name = "S", NameHi = "S", Type = UnitType.State };
            db.AdminUnits.Add(state);
            db.AdminUnits.Add(new AdminUnit { Name = "D", NameHi = "D", Type = UnitType.District, Parent = state });
            await db.SaveChangesAsync();
        }

        // Fresh context so EF does not fix up the child in memory; the database must refuse.
        await using (var db = testDb.CreateContext())
        {
            var state = await db.AdminUnits.SingleAsync(u => u.Type == UnitType.State);
            db.AdminUnits.Remove(state);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task DeletingUserWithComplaints_IsRefused()
    {
        using var testDb = new TestDb();
        await using (var db = testDb.CreateContext())
        {
            var citizen = new User { Name = "C", Mobile = "9123456780" };
            db.Complaints.Add(new ComplaintModel
            {
                User = citizen,
                Category = ComplaintCategory.GarbageDump,
                Latitude = 28.98,
                Longitude = 77.70,
                LocationAccuracyM = 10,
                BeforePhotoPath = "uploads/a.jpg"
            });
            await db.SaveChangesAsync();
        }

        await using (var db = testDb.CreateContext())
        {
            db.Users.Remove(await db.Users.SingleAsync());
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Enums_AreStoredAsText()
    {
        using var testDb = new TestDb();
        await using var db = testDb.CreateContext();

        db.AdminUnits.Add(new AdminUnit
        {
            Name = "Meerut",
            NameHi = "Meerut",
            Type = UnitType.UrbanBody,
            UrbanBodyKind = UrbanBodyKind.NagarNigam
        });
        db.Users.Add(new User { Name = "W", Mobile = "9000000002", Role = UserRole.Worker });
        await db.SaveChangesAsync();

        var unitRow = await db.Database
            .SqlQueryRaw<string>("SELECT Type || '/' || UrbanBodyKind AS Value FROM AdminUnits")
            .SingleAsync();
        var roleRow = await db.Database
            .SqlQueryRaw<string>("SELECT Role AS Value FROM Users")
            .SingleAsync();

        Assert.Equal("UrbanBody/NagarNigam", unitRow);
        Assert.Equal("Worker", roleRow);
    }

    [Fact]
    public async Task Complaint_WithHistory_RoundTrips()
    {
        using var testDb = new TestDb();
        await using (var db = testDb.CreateContext())
        {
            var citizen = new User { Name = "C", Mobile = "9123456780" };
            var complaint = new ComplaintModel
            {
                User = citizen,
                Category = ComplaintCategory.OverflowingBin,
                Latitude = 28.98,
                Longitude = 77.70,
                LocationAccuracyM = 12.5,
                BeforePhotoPath = "uploads/b.jpg"
            };
            complaint.History.Add(new ComplaintStatusHistory
            {
                FromStatus = ComplaintStatus.Pending,
                ToStatus = ComplaintStatus.Assigned,
                ChangedBy = citizen,
                Note = "test"
            });
            db.Complaints.Add(complaint);
            await db.SaveChangesAsync();
        }

        await using (var db = testDb.CreateContext())
        {
            var loaded = await db.Complaints.Include(c => c.History).SingleAsync();
            Assert.Equal(ComplaintStatus.Pending, loaded.Status);
            Assert.Equal(0, loaded.EscalationLevel);
            var history = Assert.Single(loaded.History);
            Assert.Equal(ComplaintStatus.Assigned, history.ToStatus);
        }
    }
}
