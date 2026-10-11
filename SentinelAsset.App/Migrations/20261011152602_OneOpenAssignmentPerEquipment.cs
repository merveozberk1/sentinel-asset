using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SentinelAsset.App.Migrations
{
    /// <inheritdoc />
    public partial class OneOpenAssignmentPerEquipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_Assignments_OneOpenPerEquipment",
                table: "Assignments",
                column: "EquipmentId",
                unique: true,
                filter: "\"ReturnDate\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Assignments_OneOpenPerEquipment",
                table: "Assignments");
        }
    }
}
