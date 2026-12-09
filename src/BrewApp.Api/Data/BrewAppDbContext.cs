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

    internal DbSet<SystemProfileEntity> SystemProfiles => Set<SystemProfileEntity>();

    internal DbSet<WaterProfileEntity> WaterProfiles => Set<WaterProfileEntity>();

    internal DbSet<MashProfileEntity> MashProfiles => Set<MashProfileEntity>();

    internal DbSet<BrewSessionEntity> BrewSessions => Set<BrewSessionEntity>();

    internal DbSet<PhMeasurementEntity> PhMeasurements => Set<PhMeasurementEntity>();

    internal DbSet<TastingNoteEntity> TastingNotes => Set<TastingNoteEntity>();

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
            entity.HasOne(recipe => recipe.SystemProfile)
                .WithMany()
                .HasForeignKey(recipe => recipe.SystemProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(recipe => recipe.SourceWaterProfile)
                .WithMany()
                .HasForeignKey(recipe => recipe.SourceWaterProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(recipe => recipe.TargetWaterProfile)
                .WithMany()
                .HasForeignKey(recipe => recipe.TargetWaterProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(recipe => recipe.MashProfile)
                .WithMany()
                .HasForeignKey(recipe => recipe.MashProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(recipe => recipe.SystemProfileId);
            entity.HasIndex(recipe => recipe.SourceWaterProfileId);
            entity.HasIndex(recipe => recipe.TargetWaterProfileId);
            entity.HasIndex(recipe => recipe.MashProfileId);
        });

        builder.Entity<RecipeVersionEntity>(entity =>
        {
            entity.HasKey(version => version.Id);
            entity.Property(version => version.SnapshotJson).HasColumnType("jsonb").IsRequired();
            entity.Property(version => version.CalculationProfileSnapshotJson).HasColumnType("jsonb");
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

        builder.Entity<SystemProfileEntity>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Name).HasMaxLength(200).IsRequired();
            entity.Property(profile => profile.NormalizedName).HasMaxLength(200).IsRequired();
            entity.HasIndex(profile => new { profile.OwnerId, profile.NormalizedName }).IsUnique();
            entity.HasOne(profile => profile.Owner)
                .WithMany()
                .HasForeignKey(profile => profile.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_SystemProfiles_MashVolumes",
                    "CAST(\"MinMashVolumeL\" AS REAL) > 0 AND CAST(\"MaxGrainPerMashKg\" AS REAL) > 0");
                table.HasCheckConstraint(
                    "CK_SystemProfiles_MashEfficiency",
                    "CAST(\"MashEfficiency\" AS REAL) > 0 AND CAST(\"MashEfficiency\" AS REAL) <= 1");
                table.HasCheckConstraint(
                    "CK_SystemProfiles_NonNegativeLosses",
                    "CAST(\"BoilOffLitersPerHour\" AS REAL) >= 0 AND CAST(\"TrubLossLiters\" AS REAL) >= 0");
                table.HasCheckConstraint(
                    "CK_SystemProfiles_Dimensions",
                    "CAST(\"BoilerDiameterMm\" AS REAL) > 0 AND CAST(\"SystemWeightKg\" AS REAL) > 0");
            });
        });

        builder.Entity<WaterProfileEntity>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Name).HasMaxLength(200).IsRequired();
            entity.Property(profile => profile.NormalizedName).HasMaxLength(200).IsRequired();
            entity.Property(profile => profile.IonsJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(profile => new { profile.OwnerId, profile.NormalizedName }).IsUnique();
            entity.HasOne(profile => profile.Owner)
                .WithMany()
                .HasForeignKey(profile => profile.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<BrewSessionEntity>(entity =>
        {
            entity.HasKey(session => session.Id);
            entity.Property(session => session.BrewdayComment).HasMaxLength(4000);
            entity.HasIndex(session => new { session.OwnerId, session.BrewedAt });
            entity.HasIndex(session => session.RecipeVersionId);
            entity.HasOne(session => session.Owner)
                .WithMany()
                .HasForeignKey(session => session.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(session => session.Recipe)
                .WithMany()
                .HasForeignKey(session => session.RecipeId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(session => session.RecipeVersion)
                .WithMany(version => version.BrewSessions)
                .HasForeignKey(session => session.RecipeVersionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PhMeasurementEntity>(entity =>
        {
            entity.HasKey(measurement => measurement.Id);
            entity.Property(measurement => measurement.Phase).HasMaxLength(10).IsRequired();
            entity.HasIndex(measurement => new { measurement.BrewSessionId, measurement.Sequence }).IsUnique();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_PhMeasurements_Phase",
                "\"Phase\" IN ('mash', 'boil')"));
            entity.HasOne(measurement => measurement.BrewSession)
                .WithMany(session => session.PhMeasurements)
                .HasForeignKey(measurement => measurement.BrewSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TastingNoteEntity>(entity =>
        {
            entity.HasKey(note => note.Id);
            entity.HasIndex(note => note.BrewSessionId).IsUnique();
            entity.Property(note => note.Aroma).HasMaxLength(4000);
            entity.Property(note => note.Flavour).HasMaxLength(4000);
            entity.Property(note => note.ColourAndAppearance).HasMaxLength(4000);
            entity.Property(note => note.NextRecipeChanges).HasMaxLength(4000);
            entity.HasOne(note => note.Owner)
                .WithMany()
                .HasForeignKey(note => note.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(note => note.BrewSession)
                .WithOne(session => session.TastingNote)
                .HasForeignKey<TastingNoteEntity>(note => note.BrewSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MashProfileEntity>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Name).HasMaxLength(200).IsRequired();
            entity.Property(profile => profile.NormalizedName).HasMaxLength(200).IsRequired();
            entity.Property(profile => profile.StepsJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(profile => new { profile.OwnerId, profile.NormalizedName }).IsUnique();
            entity.HasOne(profile => profile.Owner)
                .WithMany()
                .HasForeignKey(profile => profile.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
