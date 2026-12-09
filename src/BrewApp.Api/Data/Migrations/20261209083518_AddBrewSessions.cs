using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrewApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBrewSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BrewSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "text", nullable: false),
                    RecipeId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    BrewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PostMashVolumeL = table.Column<decimal>(type: "numeric", nullable: true),
                    PostMashOgPlato = table.Column<decimal>(type: "numeric", nullable: true),
                    PostBoilVolumeL = table.Column<decimal>(type: "numeric", nullable: true),
                    PostBoilOgPlato = table.Column<decimal>(type: "numeric", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BrewSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BrewSessions_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BrewSessions_RecipeVersions_RecipeVersionId",
                        column: x => x.RecipeVersionId,
                        principalTable: "RecipeVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BrewSessions_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PhMeasurements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BrewSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Ph = table.Column<decimal>(type: "numeric", nullable: false),
                    MinutesIntoMash = table.Column<decimal>(type: "numeric", nullable: false),
                    AcidAddedMl = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhMeasurements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PhMeasurements_BrewSessions_BrewSessionId",
                        column: x => x.BrewSessionId,
                        principalTable: "BrewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BrewSessions_OwnerId_BrewedAt",
                table: "BrewSessions",
                columns: new[] { "OwnerId", "BrewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BrewSessions_RecipeId",
                table: "BrewSessions",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_BrewSessions_RecipeVersionId",
                table: "BrewSessions",
                column: "RecipeVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_PhMeasurements_BrewSessionId_Sequence",
                table: "PhMeasurements",
                columns: new[] { "BrewSessionId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PhMeasurements");

            migrationBuilder.DropTable(
                name: "BrewSessions");
        }
    }
}
