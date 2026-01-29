using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FleetManagement.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingAndDriverToFuelLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BookingID",
                table: "FuelLogs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DriverID",
                table: "FuelLogs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FuelLogs_BookingID",
                table: "FuelLogs",
                column: "BookingID");

            migrationBuilder.CreateIndex(
                name: "IX_FuelLogs_DriverID",
                table: "FuelLogs",
                column: "DriverID");

            migrationBuilder.AddForeignKey(
                name: "FK_FuelLogs_Bookings_BookingID",
                table: "FuelLogs",
                column: "BookingID",
                principalTable: "Bookings",
                principalColumn: "BookingID");

            migrationBuilder.AddForeignKey(
                name: "FK_FuelLogs_Drivers_DriverID",
                table: "FuelLogs",
                column: "DriverID",
                principalTable: "Drivers",
                principalColumn: "DriverID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FuelLogs_Bookings_BookingID",
                table: "FuelLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_FuelLogs_Drivers_DriverID",
                table: "FuelLogs");

            migrationBuilder.DropIndex(
                name: "IX_FuelLogs_BookingID",
                table: "FuelLogs");

            migrationBuilder.DropIndex(
                name: "IX_FuelLogs_DriverID",
                table: "FuelLogs");

            migrationBuilder.DropColumn(
                name: "BookingID",
                table: "FuelLogs");

            migrationBuilder.DropColumn(
                name: "DriverID",
                table: "FuelLogs");
        }
    }
}
