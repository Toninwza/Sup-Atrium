using Microsoft.EntityFrameworkCore;
using SupalaiPavilions.Api.Models;

namespace SupalaiPavilions.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ProvisionRequest> ProvisionRequests => Set<ProvisionRequest>();
    public DbSet<TicketChat> TicketChats => Set<TicketChat>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
            e.Property(u => u.Role).HasConversion<string>();
        });

        modelBuilder.Entity<ProvisionRequest>(e =>
        {
            e.HasIndex(r => r.RequestCode).IsUnique();
            e.Property(r => r.InfraType).HasConversion<string>();
            e.Property(r => r.Status).HasConversion<string>();
            e.HasOne(r => r.SubmittedBy)
             .WithMany(u => u.ProvisionRequests)
             .HasForeignKey(r => r.SubmittedById)
             .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TicketChat>(e =>
        {
            e.HasOne(c => c.Request)
             .WithMany(r => r.TicketChats)
             .HasForeignKey(c => c.RequestId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Seed demo users
        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Username = "general.user", PasswordHash = BCrypt.Net.BCrypt.HashPassword("demo1234"), Role = UserRole.GeneralUser },
            new User { Id = 2, Username = "infra.ops", PasswordHash = BCrypt.Net.BCrypt.HashPassword("ops1234"), Role = UserRole.InfraOps }
        );
    }
}
