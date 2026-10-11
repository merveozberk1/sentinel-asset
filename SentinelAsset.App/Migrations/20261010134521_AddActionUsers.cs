using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SentinelAsset.App.Migrations
{
    /// <inheritdoc />
    public partial class AddActionUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompletedByUserId",
                table: "MaintenanceRecords",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "MaintenanceRecords",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedByUserId",
                table: "Assignments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReturnedByUserId",
                table: "Assignments",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRecords_CompletedByUserId",
                table: "MaintenanceRecords",
                column: "CompletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRecords_CreatedByUserId",
                table: "MaintenanceRecords",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_AssignedByUserId",
                table: "Assignments",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_ReturnedByUserId",
                table: "Assignments",
                column: "ReturnedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_Users_AssignedByUserId",
                table: "Assignments",
                column: "AssignedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_Users_ReturnedByUserId",
                table: "Assignments",
                column: "ReturnedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MaintenanceRecords_Users_CompletedByUserId",
                table: "MaintenanceRecords",
                column: "CompletedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MaintenanceRecords_Users_CreatedByUserId",
                table: "MaintenanceRecords",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_Users_AssignedByUserId",
                table: "Assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_Users_ReturnedByUserId",
                table: "Assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_MaintenanceRecords_Users_CompletedByUserId",
                table: "MaintenanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_MaintenanceRecords_Users_CreatedByUserId",
                table: "MaintenanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceRecords_CompletedByUserId",
                table: "MaintenanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceRecords_CreatedByUserId",
                table: "MaintenanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_AssignedByUserId",
                table: "Assignments");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_ReturnedByUserId",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "CompletedByUserId",
                table: "MaintenanceRecords");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "MaintenanceRecords");

            migrationBuilder.DropColumn(
                name: "AssignedByUserId",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "ReturnedByUserId",
                table: "Assignments");
        }
    }
}
