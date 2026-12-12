
using Engineering_backend.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace Engineering_backend.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    // NOTIFY
    public DbSet<EmailNotificationSettings> EmailNotificationSettings => Set<EmailNotificationSettings>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AdminLoginLink> AdminLoginLinks => Set<AdminLoginLink>();

    // REQUESTS
    public DbSet<ApplicationRequest> Requests => Set<ApplicationRequest>();
    public DbSet<CalculationRequest> CalculationRequests => Set<CalculationRequest>();
    public DbSet<ProductionVisitRequest> ProductionVisitRequests => Set<ProductionVisitRequest>();

    // FILES
    public DbSet<StoredFile> Files => Set<StoredFile>();
    public DbSet<RequestFile> RequestFiles => Set<RequestFile>();

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // NOTIFY
        builder.Entity<EmailNotificationSettings>(entity =>
        {
            entity.ToTable("EmailNotificationSettings");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.RecipientEmail)
                .HasMaxLength(254);

            entity.Property(x => x.UpdatedAt)
                .IsRequired();
        });

        // USERS
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.IsActive)
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(u => u.CreatedAt)
                .IsRequired();

            entity.HasIndex(u => u.CreatedAt);
            entity.HasIndex(u => u.LastLogin);
        });

        // ROLES
        builder.Entity<ApplicationRole>(entity =>
        {
            entity.Property(r => r.Description)
                .HasMaxLength(500);
        });

        // REFRESH TOKENS
        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(rt => rt.Id);

            entity.Property(rt => rt.TokenHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(rt => rt.ReplacedByTokenHash)
                .HasMaxLength(64);

            entity.Property(rt => rt.CreatedAt).IsRequired();
            entity.Property(rt => rt.ExpiresAt).IsRequired();

            entity.HasIndex(rt => rt.TokenHash)
                .IsUnique();

            entity.HasIndex(rt => rt.UserId);

            entity.HasOne(rt => rt.User)
                .WithMany()
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ADMIN LOGIN LINKS
        builder.Entity<AdminLoginLink>(entity =>
        {
            entity.HasKey(link => link.Id);

            entity.Property(link => link.TokenHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(link => link.CreatedAt)
                .IsRequired();

            entity.Property(link => link.ExpiresAt)
                .IsRequired();

            entity.HasIndex(link => link.TokenHash)
                .IsUnique();

            entity.HasIndex(link => link.UserId);
            entity.HasIndex(link => link.CreatedByUserId);
            entity.HasIndex(link => link.ExpiresAt);

            entity.HasOne(link => link.User)
                .WithMany()
                .HasForeignKey(link => link.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(link => link.CreatedByUser)
                .WithMany()
                .HasForeignKey(link => link.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // APPLICATION REQUESTS
        builder.Entity<ApplicationRequest>(entity =>
        {
            entity.ToTable("Requests");

            entity.HasKey(request => request.Id);

            entity.Property(request => request.FormType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(request => request.Name)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(request => request.Phone)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(request => request.Email)
                .HasMaxLength(254);

            entity.Property(request => request.Comment)
                .HasColumnType("text");

            entity.Property(request => request.Status)
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue("New");

            entity.Property(request => request.PrivacyConsent)
                .IsRequired();

            entity.Property(request => request.AdvertisingConsent)
                .IsRequired();

            entity.Property(request => request.CreatedAt)
                .IsRequired();

            entity.HasIndex(request => request.CreatedAt);
            entity.HasIndex(request => request.FormType);
            entity.HasIndex(request => request.Status);
            entity.HasIndex(request => request.Phone);
            entity.HasIndex(request => request.NotifyAfter)
                .HasFilter("\"ArchivedAt\" IS NULL AND \"NotifyAfter\" IS NOT NULL");
        });

        // CALCULATION REQUESTS
        builder.Entity<CalculationRequest>(entity =>
        {
            entity.ToTable("CalculationRequests");

            entity.HasKey(request => request.RequestId);

            entity.Property(request => request.Direction)
                .HasMaxLength(100);

            entity.Property(request => request.EquipmentType)
                .HasMaxLength(150);

            entity.HasOne(request => request.Request)
                .WithOne(request => request.CalculationDetails)
                .HasForeignKey<CalculationRequest>(request => request.RequestId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // PRODUCTION VISIT REQUESTS
        builder.Entity<ProductionVisitRequest>(entity =>
        {
            entity.ToTable("ProductionVisitRequests");

            entity.HasKey(request => request.RequestId);

            entity.Property(request => request.VisitDate)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(request => request.VisitTime)
                .HasMaxLength(20)
                .IsRequired()
                .HasDefaultValue("morning");

            entity.HasOne(request => request.Request)
                .WithOne(request => request.ProductionVisitDetails)
                .HasForeignKey<ProductionVisitRequest>(request => request.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(request => request.VisitDate);
        });

        // STORED FILES
        builder.Entity<StoredFile>(entity =>
        {
            entity.ToTable("Files");

            entity.HasKey(file => file.Id);

            entity.Property(file => file.FileName)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(file => file.ContentType)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(file => file.Size)
                .IsRequired();

            entity.Property(file => file.StorageKey)
                .HasMaxLength(1024)
                .IsRequired();

            entity.Property(file => file.CreatedAt)
                .IsRequired();

            entity.HasIndex(file => file.StorageKey)
                .IsUnique();
        });

        // REQUEST FILES
        builder.Entity<RequestFile>(entity =>
        {
            entity.ToTable("RequestFiles");

            entity.HasKey(requestFile => new
            {
                requestFile.RequestId,
                requestFile.FileId
            });

            entity.HasOne(requestFile => requestFile.Request)
                .WithMany(request => request.RequestFiles)
                .HasForeignKey(requestFile => requestFile.RequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(requestFile => requestFile.File)
                .WithMany(file => file.RequestFiles)
                .HasForeignKey(requestFile => requestFile.FileId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(requestFile => requestFile.FileId);
        });
    }
}
