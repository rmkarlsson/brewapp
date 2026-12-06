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

    internal DbSet<FermentableEntity> Fermentables => Set<FermentableEntity>();

    internal DbSet<HopEntity> Hops => Set<HopEntity>();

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

        builder.Entity<FermentableEntity>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.NormalizedName).HasMaxLength(200).IsRequired();
            entity.HasIndex(item => item.NormalizedName).IsUnique();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Fermentables_ExtractPercent",
                    "CAST(\"ExtractPercent\" AS REAL) > 0 AND CAST(\"ExtractPercent\" AS REAL) <= 1");
                table.HasCheckConstraint(
                    "CK_Fermentables_ColorEbc",
                    "CAST(\"ColorEbc\" AS REAL) >= 0");
            });
            entity.HasData(FermentableSeeds.All);
        });

        builder.Entity<HopEntity>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.NormalizedName).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Comment).HasMaxLength(1000);
            entity.HasIndex(item => item.NormalizedName).IsUnique();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Hops_AlphaAcidFraction",
                "CAST(\"AlphaAcidFraction\" AS REAL) > 0 AND CAST(\"AlphaAcidFraction\" AS REAL) <= 1"));
            entity.HasData(HopSeeds.All);
        });
    }
}
