using Microsoft.EntityFrameworkCore;
using Complaint.API.Models;

namespace Complaint.API.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) {}

    public DbSet<AdminUnit> AdminUnits { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<ComplaintModel> Complaints { get; set; } = null!;
    public DbSet<ComplaintStatusHistory> ComplaintStatusHistory { get; set; } = null!;
    public DbSet<OtpCode> OtpCodes { get; set; } = null!;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Store every enum as readable text, not as a number.
        configurationBuilder.Properties<UnitType>().HaveConversion<string>().HaveMaxLength(30);
        configurationBuilder.Properties<UrbanBodyKind>().HaveConversion<string>().HaveMaxLength(30);
        configurationBuilder.Properties<UserRole>().HaveConversion<string>().HaveMaxLength(30);
        configurationBuilder.Properties<ComplaintCategory>().HaveConversion<string>().HaveMaxLength(30);
        configurationBuilder.Properties<ComplaintStatus>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AdminUnit>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Name).IsRequired().HasMaxLength(150);
            entity.Property(u => u.NameHi).IsRequired().HasMaxLength(150);
            entity.Property(u => u.LgdCode).HasMaxLength(20);
            entity.HasIndex(u => u.ParentId);

            entity.HasOne(u => u.Parent)
                  .WithMany(u => u.Children)
                  .HasForeignKey(u => u.ParentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Name).IsRequired().HasMaxLength(150);
            entity.Property(u => u.Mobile).IsRequired().HasMaxLength(10);
            entity.HasIndex(u => u.Mobile).IsUnique();
            entity.Property(u => u.Email).HasMaxLength(256);
            entity.Property(u => u.PreferredLanguage).IsRequired().HasMaxLength(5);

            entity.HasOne(u => u.AdminUnit)
                  .WithMany()
                  .HasForeignKey(u => u.AdminUnitId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ComplaintModel>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Landmark).HasMaxLength(200);
            entity.Property(c => c.BeforePhotoPath).IsRequired().HasMaxLength(260);
            entity.Property(c => c.AfterPhotoPath).HasMaxLength(260);
            entity.Property(c => c.RejectionReason).HasMaxLength(500);

            // A complaint is never deleted along with a user or unit: the trail must stay.
            entity.HasOne(c => c.User)
                  .WithMany(u => u.Complaints)
                  .HasForeignKey(c => c.UserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.AssignedWorker)
                  .WithMany()
                  .HasForeignKey(c => c.AssignedWorkerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.AdminUnit)
                  .WithMany()
                  .HasForeignKey(c => c.AdminUnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.CurrentOwnerUnit)
                  .WithMany()
                  .HasForeignKey(c => c.CurrentOwnerUnitId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(c => new { c.Status, c.DueAt });
            entity.HasIndex(c => c.CurrentOwnerUnitId);
            entity.HasIndex(c => c.UserId);
            entity.HasIndex(c => c.AssignedWorkerId);
        });

        modelBuilder.Entity<ComplaintStatusHistory>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.Note).HasMaxLength(500);
            entity.Property(h => h.PhotoPath).HasMaxLength(260);

            entity.HasOne(h => h.Complaint)
                  .WithMany(c => c.History)
                  .HasForeignKey(h => h.ComplaintId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.ChangedBy)
                  .WithMany()
                  .HasForeignKey(h => h.ChangedById)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(h => h.ComplaintId);
        });

        modelBuilder.Entity<OtpCode>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Mobile).IsRequired().HasMaxLength(10);
            entity.Property(o => o.CodeHash).IsRequired().HasMaxLength(200);
            entity.HasIndex(o => new { o.Mobile, o.CreatedAt });
        });
    }
}
