using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SentinelAsset.App.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonnelIdentityAndPhoneCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdentityNumber",
                table: "Personnel",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsTurkishCitizen",
                table: "Personnel",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PhoneCountryCode",
                table: "Personnel",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Personnel_IdentityNumber",
                table: "Personnel",
                column: "IdentityNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Personnel_IdentityNumber",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "IdentityNumber",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "IsTurkishCitizen",
                table: "Personnel");

            migrationBuilder.DropColumn(
                name: "PhoneCountryCode",
                table: "Personnel");
        }
    }
}
