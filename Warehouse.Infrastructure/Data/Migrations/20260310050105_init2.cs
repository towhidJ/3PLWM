using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Warehouse.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class init2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InboundOrderLines_Locations_ActualLocationID",
                table: "InboundOrderLines");

            migrationBuilder.AddForeignKey(
                name: "FK_InboundOrderLines_Locations_ActualLocationID",
                table: "InboundOrderLines",
                column: "ActualLocationID",
                principalTable: "Locations",
                principalColumn: "LocationID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InboundOrderLines_Locations_ActualLocationID",
                table: "InboundOrderLines");

            migrationBuilder.AddForeignKey(
                name: "FK_InboundOrderLines_Locations_ActualLocationID",
                table: "InboundOrderLines",
                column: "ActualLocationID",
                principalTable: "Locations",
                principalColumn: "LocationID",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
