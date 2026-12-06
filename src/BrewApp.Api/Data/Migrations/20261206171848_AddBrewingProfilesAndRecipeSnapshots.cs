using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrewApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBrewingProfilesAndRecipeSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CalculationProfileSnapshotJson",
                table: "RecipeVersions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SourceWaterProfileId",
                table: "Recipes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SystemProfileId",
                table: "Recipes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TargetWaterProfileId",
                table: "Recipes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SystemProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    MinMashVolumeL = table.Column<decimal>(type: "numeric", nullable: false),
                    MaxGrainPerMashKg = table.Column<decimal>(type: "numeric", nullable: false),
                    BoilOffLitersPerHour = table.Column<decimal>(type: "numeric", nullable: false),
                    TrubLossLiters = table.Column<decimal>(type: "numeric", nullable: false),
                    MashEfficiency = table.Column<decimal>(type: "numeric", nullable: false),
                    BoilerDiameterMm = table.Column<decimal>(type: "numeric", nullable: false),
                    SystemWeightKg = table.Column<decimal>(type: "numeric", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemProfiles", x => x.Id);
                    table.CheckConstraint("CK_SystemProfiles_Dimensions", "CAST(\"BoilerDiameterMm\" AS REAL) > 0 AND CAST(\"SystemWeightKg\" AS REAL) > 0");
                    table.CheckConstraint("CK_SystemProfiles_MashEfficiency", "CAST(\"MashEfficiency\" AS REAL) > 0 AND CAST(\"MashEfficiency\" AS REAL) <= 1");
                    table.CheckConstraint("CK_SystemProfiles_MashVolumes", "CAST(\"MinMashVolumeL\" AS REAL) > 0 AND CAST(\"MaxGrainPerMashKg\" AS REAL) > 0");
                    table.CheckConstraint("CK_SystemProfiles_NonNegativeLosses", "CAST(\"BoilOffLitersPerHour\" AS REAL) >= 0 AND CAST(\"TrubLossLiters\" AS REAL) >= 0");
                    table.ForeignKey(
                        name: "FK_SystemProfiles_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WaterProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IonsJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaterProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WaterProfiles_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_SourceWaterProfileId",
                table: "Recipes",
                column: "SourceWaterProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_SystemProfileId",
                table: "Recipes",
                column: "SystemProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_TargetWaterProfileId",
                table: "Recipes",
                column: "TargetWaterProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_SystemProfiles_OwnerId_NormalizedName",
                table: "SystemProfiles",
                columns: new[] { "OwnerId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WaterProfiles_OwnerId_NormalizedName",
                table: "WaterProfiles",
                columns: new[] { "OwnerId", "NormalizedName" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Recipes_SystemProfiles_SystemProfileId",
                table: "Recipes",
                column: "SystemProfileId",
                principalTable: "SystemProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Recipes_WaterProfiles_SourceWaterProfileId",
                table: "Recipes",
                column: "SourceWaterProfileId",
                principalTable: "WaterProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Recipes_WaterProfiles_TargetWaterProfileId",
                table: "Recipes",
                column: "TargetWaterProfileId",
                principalTable: "WaterProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Recipes_SystemProfiles_SystemProfileId",
                table: "Recipes");

            migrationBuilder.DropForeignKey(
                name: "FK_Recipes_WaterProfiles_SourceWaterProfileId",
                table: "Recipes");

            migrationBuilder.DropForeignKey(
                name: "FK_Recipes_WaterProfiles_TargetWaterProfileId",
                table: "Recipes");

            migrationBuilder.DropTable(
                name: "SystemProfiles");

            migrationBuilder.DropTable(
                name: "WaterProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Recipes_SourceWaterProfileId",
                table: "Recipes");

            migrationBuilder.DropIndex(
                name: "IX_Recipes_SystemProfileId",
                table: "Recipes");

            migrationBuilder.DropIndex(
                name: "IX_Recipes_TargetWaterProfileId",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "CalculationProfileSnapshotJson",
                table: "RecipeVersions");

            migrationBuilder.DropColumn(
                name: "SourceWaterProfileId",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "SystemProfileId",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "TargetWaterProfileId",
                table: "Recipes");
        }
    }
}
