using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dashop.Api.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueStationMac : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_stations_Mac",
                table: "stations",
                column: "Mac",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_stations_Mac",
                table: "stations");
        }
    }
}
