using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PGMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompositePerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ResidentStays_PropertyId_CheckInDate_IsActive",
                table: "ResidentStays",
                columns: new[] { "PropertyId", "CheckInDate", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Residents_TenantId_Status",
                table: "Residents",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_TenantId_Status",
                table: "Bookings",
                columns: new[] { "TenantId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ResidentStays_PropertyId_CheckInDate_IsActive",
                table: "ResidentStays");

            migrationBuilder.DropIndex(
                name: "IX_Residents_TenantId_Status",
                table: "Residents");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_TenantId_Status",
                table: "Bookings");
        }
    }
}
