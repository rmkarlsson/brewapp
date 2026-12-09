using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrewApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RefineBrewSessionLogging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MinutesIntoMash",
                table: "PhMeasurements",
                newName: "MinutesIntoPhase");

            migrationBuilder.AlterColumn<decimal>(
                name: "AcidAddedMl",
                table: "PhMeasurements",
                type: "numeric",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AddColumn<string>(
                name: "Phase",
                table: "PhMeasurements",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "mash");

            migrationBuilder.AddColumn<string>(
                name: "BrewdayComment",
                table: "BrewSessions",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InitialAcidAddedMl",
                table: "BrewSessions",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PhMeasurements_Phase",
                table: "PhMeasurements",
                sql: "\"Phase\" IN ('mash', 'boil')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PhMeasurements_Phase",
                table: "PhMeasurements");

            migrationBuilder.DropColumn(
                name: "Phase",
                table: "PhMeasurements");

            migrationBuilder.DropColumn(
                name: "BrewdayComment",
                table: "BrewSessions");

            migrationBuilder.DropColumn(
                name: "InitialAcidAddedMl",
                table: "BrewSessions");

            migrationBuilder.RenameColumn(
                name: "MinutesIntoPhase",
                table: "PhMeasurements",
                newName: "MinutesIntoMash");

            migrationBuilder.AlterColumn<decimal>(
                name: "AcidAddedMl",
                table: "PhMeasurements",
                type: "numeric",
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric",
                oldNullable: true);
        }
    }
}
