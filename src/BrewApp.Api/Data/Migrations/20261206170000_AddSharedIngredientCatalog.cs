using System;
using BrewApp.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrewApp.Api.Data.Migrations;

/// <inheritdoc />
[DbContext(typeof(BrewAppDbContext))]
[Migration("20261206170000_AddSharedIngredientCatalog")]
public partial class AddSharedIngredientCatalog : Migration
{
    /// <inheritdoc />
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder
            .HasAnnotation("ProductVersion", "10.0.4")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);

        modelBuilder.Entity("BrewApp.Api.Data.Entities.FermentableEntity", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            entity.Property<string>("Name")
                .IsRequired().HasMaxLength(200).HasColumnType("character varying(200)");
            entity.Property<string>("NormalizedName")
                .IsRequired().HasMaxLength(200).HasColumnType("character varying(200)");
            entity.Property<decimal>("ExtractPercent").HasColumnType("numeric");
            entity.Property<decimal>("ColorEbc").HasColumnType("numeric");
            entity.HasKey("Id");
            entity.HasIndex("NormalizedName").IsUnique();
            entity.ToTable("Fermentables", table =>
            {
                table.HasCheckConstraint(
                    "CK_Fermentables_ExtractPercent",
                    "CAST(\"ExtractPercent\" AS REAL) > 0 AND CAST(\"ExtractPercent\" AS REAL) <= 1");
                table.HasCheckConstraint("CK_Fermentables_ColorEbc", "CAST(\"ColorEbc\" AS REAL) >= 0");
            });
            entity.HasData(FermentableSeeds.All);
        });

        modelBuilder.Entity("BrewApp.Api.Data.Entities.HopEntity", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            entity.Property<string>("Name")
                .IsRequired().HasMaxLength(200).HasColumnType("character varying(200)");
            entity.Property<string>("NormalizedName")
                .IsRequired().HasMaxLength(200).HasColumnType("character varying(200)");
            entity.Property<decimal>("AlphaAcidFraction").HasColumnType("numeric");
            entity.Property<string>("Comment")
                .HasMaxLength(1000).HasColumnType("character varying(1000)");
            entity.HasKey("Id");
            entity.HasIndex("NormalizedName").IsUnique();
            entity.ToTable("Hops", table => table.HasCheckConstraint(
                "CK_Hops_AlphaAcidFraction",
                "CAST(\"AlphaAcidFraction\" AS REAL) > 0 AND CAST(\"AlphaAcidFraction\" AS REAL) <= 1"));
            entity.HasData(HopSeeds.All);
        });
    }

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Fermentables",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                ExtractPercent = table.Column<decimal>(type: "numeric", nullable: false),
                ColorEbc = table.Column<decimal>(type: "numeric", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Fermentables", item => item.Id);
                table.CheckConstraint(
                    "CK_Fermentables_ExtractPercent",
                    "CAST(\"ExtractPercent\" AS REAL) > 0 AND CAST(\"ExtractPercent\" AS REAL) <= 1");
                table.CheckConstraint("CK_Fermentables_ColorEbc", "CAST(\"ColorEbc\" AS REAL) >= 0");
            });

        migrationBuilder.CreateTable(
            name: "Hops",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                AlphaAcidFraction = table.Column<decimal>(type: "numeric", nullable: false),
                Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Hops", item => item.Id);
                table.CheckConstraint(
                    "CK_Hops_AlphaAcidFraction",
                    "CAST(\"AlphaAcidFraction\" AS REAL) > 0 AND CAST(\"AlphaAcidFraction\" AS REAL) <= 1");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Fermentables_NormalizedName",
            table: "Fermentables",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Hops_NormalizedName",
            table: "Hops",
            column: "NormalizedName",
            unique: true);

        migrationBuilder.InsertData(
            table: "Fermentables",
            columns: ["Id", "Name", "NormalizedName", "ExtractPercent", "ColorEbc"],
            values: new object[,]
            {
                { Guid.Parse("10000000-0000-0000-0000-000000000001"), "Pale Ale Malt", "PALE ALE MALT", 0.80m, 6m },
                { Guid.Parse("10000000-0000-0000-0000-000000000002"), "Best a-xl", "BEST A-XL", 0.80m, 3m },
                { Guid.Parse("10000000-0000-0000-0000-000000000003"), "Caramunich 3", "CARAMUNICH 3", 0.73m, 150m },
                { Guid.Parse("10000000-0000-0000-0000-000000000004"), "Simpson T50", "SIMPSON T50", 0.70m, 130m },
                { Guid.Parse("10000000-0000-0000-0000-000000000005"), "Crisp 240", "CRISP 240", 0.71m, 240m },
                { Guid.Parse("10000000-0000-0000-0000-000000000006"), "Caramunich 2", "CARAMUNICH 2", 0.73m, 120m },
                { Guid.Parse("10000000-0000-0000-0000-000000000007"), "Carapils", "CARAPILS", 0.72m, 4m },
                { Guid.Parse("10000000-0000-0000-0000-000000000008"), "Munich I", "MUNICH I", 0.78m, 15m },
                { Guid.Parse("10000000-0000-0000-0000-000000000009"), "Munich II", "MUNICH II", 0.78m, 22m },
                { Guid.Parse("10000000-0000-0000-0000-000000000010"), "Carafa special 2", "CARAFA SPECIAL 2", 0.72m, 1150m },
                { Guid.Parse("10000000-0000-0000-0000-000000000011"), "Brunmalt", "BRUNMALT", 0.69m, 450m },
                { Guid.Parse("10000000-0000-0000-0000-000000000012"), "Brunmalt Crisp", "BRUNMALT CRISP", 0.69m, 150m },
                { Guid.Parse("10000000-0000-0000-0000-000000000013"), "Amber malt", "AMBER MALT", 0.74m, 80m },
                { Guid.Parse("10000000-0000-0000-0000-000000000014"), "Low color chocolate malt", "LOW COLOR CHOCOLATE MALT", 0.72m, 580m },
                { Guid.Parse("10000000-0000-0000-0000-000000000015"), "Wheat malt", "WHEAT MALT", 0.78m, 3m },
                { Guid.Parse("10000000-0000-0000-0000-000000000016"), "Unmalted wheat", "UNMALTED WHEAT", 0.73m, 3m },
                { Guid.Parse("10000000-0000-0000-0000-000000000017"), "Socker", "SOCKER", 1.0m, 0m }
            });

        migrationBuilder.InsertData(
            table: "Hops",
            columns: ["Id", "Name", "NormalizedName", "AlphaAcidFraction", "Comment"],
            values: new object[,]
            {
                { Guid.Parse("20000000-0000-0000-0000-000000000001"), "Cascade", "CASCADE", 0.065m, null },
                { Guid.Parse("20000000-0000-0000-0000-000000000002"), "Centennial", "CENTENNIAL", 0.10m, null },
                { Guid.Parse("20000000-0000-0000-0000-000000000003"), "East Kent golding", "EAST KENT GOLDING", 0.04m, null },
                { Guid.Parse("20000000-0000-0000-0000-000000000004"), "Saaz", "SAAZ", 0.035m, null },
                {
                    Guid.Parse("20000000-0000-0000-0000-000000000005"),
                    "Mandarina bavaria, oxidized",
                    "MANDARINA BAVARIA, OXIDIZED",
                    0.02m,
                    "Oxiderade humlekottar har kraftigt reducerat alfasyra-innehåll"
                },
                { Guid.Parse("20000000-0000-0000-0000-000000000006"), "Magnum", "MAGNUM", 0.17m, null },
                { Guid.Parse("20000000-0000-0000-0000-000000000007"), "Idaho 7", "IDAHO 7", 0.12m, null },
                { Guid.Parse("20000000-0000-0000-0000-000000000008"), "Simco", "SIMCO", 0.132m, null },
                { Guid.Parse("20000000-0000-0000-0000-000000000009"), "Styrian golding", "STYRIAN GOLDING", 0.032m, null }
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Fermentables");
        migrationBuilder.DropTable(name: "Hops");
    }
}
