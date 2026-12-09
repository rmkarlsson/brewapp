using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrewApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTastingNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TastingNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "text", nullable: false),
                    BrewSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FinalGravityPlato = table.Column<decimal>(type: "numeric", nullable: true),
                    Ph = table.Column<decimal>(type: "numeric", nullable: true),
                    Aroma = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Flavour = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ColourAndAppearance = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    NextRecipeChanges = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TastingNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TastingNotes_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TastingNotes_BrewSessions_BrewSessionId",
                        column: x => x.BrewSessionId,
                        principalTable: "BrewSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TastingNotes_BrewSessionId",
                table: "TastingNotes",
                column: "BrewSessionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TastingNotes_OwnerId",
                table: "TastingNotes",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TastingNotes");
        }
    }
}
