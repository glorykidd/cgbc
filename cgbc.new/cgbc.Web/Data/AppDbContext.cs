using cgbc.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace cgbc.Web.Data;

public class AppDbContext : IdentityDbContext<AdminUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ConnectionCard> ConnectionCards => Set<ConnectionCard>();
    public DbSet<ConnectionCardNote> ConnectionCardNotes => Set<ConnectionCardNote>();
    public DbSet<GriefShareInterest> GriefShareInterests => Set<GriefShareInterest>();
    public DbSet<GriefShareNote> GriefShareNotes => Set<GriefShareNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ConnectionCard>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.SubmittedAt).IsDescending();
            entity.HasIndex(e => e.IsRead);
        });

        modelBuilder.Entity<GriefShareInterest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.SubmittedAt).IsDescending();
            entity.HasIndex(e => e.IsRead);
            entity.Ignore(e => e.PreferredMonthName);
        });

        modelBuilder.Entity<GriefShareNote>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.GriefShareInterest)
                  .WithMany(i => i.Notes)
                  .HasForeignKey(e => e.GriefShareInterestId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ConnectionCardNote>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.ConnectionCard)
                  .WithMany(c => c.Notes)
                  .HasForeignKey(e => e.ConnectionCardId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
