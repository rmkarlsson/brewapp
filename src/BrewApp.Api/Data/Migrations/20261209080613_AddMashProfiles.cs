using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrewApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMashProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MashProfileId",
                table: "Recipes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MashProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerId = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StepsJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MashProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MashProfiles_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recipes_MashProfileId",
                table: "Recipes",
                column: "MashProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_MashProfiles_OwnerId_NormalizedName",
                table: "MashProfiles",
                columns: new[] { "OwnerId", "NormalizedName" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Recipes_MashProfiles_MashProfileId",
                table: "Recipes",
                column: "MashProfileId",
                principalTable: "MashProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Recipes_MashProfiles_MashProfileId",
                table: "Recipes");

            migrationBuilder.DropTable(
                name: "MashProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Recipes_MashProfileId",
                table: "Recipes");

            migrationBuilder.DropColumn(
                name: "MashProfileId",
                table: "Recipes");
        }
    }
}
