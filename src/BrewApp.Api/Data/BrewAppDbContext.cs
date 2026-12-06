using BrewApp.Api.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BrewApp.Api.Data;

/// <summary>EF Core database context for identity accounts and recipe data.</summary>
/// <param name="options">Options configuring the database provider.</param>
public sealed class BrewAppDbContext(DbContextOptions<BrewAppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    internal DbSet<RecipeEntity> Recipes => Set<RecipeEntity>();

    internal DbSet<RecipeVersionEntity> RecipeVersions => Set<RecipeVersionEntity>();

    /// <summary>Configures recipe ownership and immutable version storage.</summary>
    /// <param name="builder">The model builder used to configure database mappings.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<RecipeEntity>(entity =>
        {
            entity.HasKey(recipe => recipe.Id);
            entity.Property(recipe => recipe.Name).HasMaxLength(200).IsRequired();
            entity.Property(recipe => recipe.DraftJson).HasColumnType("jsonb");
            entity.Property(recipe => recipe.Revision).IsConcurrencyToken();
            entity.HasIndex(recipe => recipe.OwnerId);
            entity.HasOne(recipe => recipe.Owner)
                .WithMany()
                .HasForeignKey(recipe => recipe.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RecipeVersionEntity>(entity =>
        {
            entity.HasKey(version => version.Id);
            entity.Property(version => version.SnapshotJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(version => new { version.RecipeId, version.VersionNumber }).IsUnique();
            entity.HasOne(version => version.Recipe)
                .WithMany(recipe => recipe.Versions)
                .HasForeignKey(version => version.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
