using Engineering_backend.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AdminLoginLink> AdminLoginLinks => Set<AdminLoginLink>();

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);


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

        // ADMIN LINKS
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

            // Один хеш токена не может принадлежать нескольким ссылкам.
            entity.HasIndex(link => link.TokenHash)
                .IsUnique();

            entity.HasIndex(link => link.UserId);
            entity.HasIndex(link => link.CreatedByUserId);
            entity.HasIndex(link => link.ExpiresAt);

            // Получатель ссылки.
            entity.HasOne(link => link.User)
                .WithMany()
                .HasForeignKey(link => link.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Администратор, создавший ссылку.
            entity.HasOne(link => link.CreatedByUser)
                .WithMany()
                .HasForeignKey(link => link.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}