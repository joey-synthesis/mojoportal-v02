using Microsoft.EntityFrameworkCore;
using mojoPortal.Data.EFCore.Entities;

namespace mojoPortal.Data.EFCore;

/// <summary>
/// Database context for mojoPortal EF Core migration
/// </summary>
public class MojoPortalDbContext : DbContext
{
    public MojoPortalDbContext(DbContextOptions<MojoPortalDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Comments collection
    /// </summary>
    public DbSet<CommentEntity> Comments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all entity configurations from this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MojoPortalDbContext).Assembly);
    }
}
