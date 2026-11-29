using Microsoft.EntityFrameworkCore;

namespace HealthcareMarketing.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Lead> Leads => Set<Lead>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Lead>(entity =>
        {
            entity.HasIndex(x => x.Email);
            entity.HasIndex(x => x.SubmittedAt);
            entity.Property(x => x.Status).HasMaxLength(40);
        });
    }
}
