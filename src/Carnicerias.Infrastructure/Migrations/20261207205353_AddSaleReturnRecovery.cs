using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carnicerias.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleReturnRecovery : Migration
    {
        private static readonly string[] PieceSaleColumns = ["InventoryPieceId", "SaleId"];
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_sale_return_refunds_amount",
                schema: "pos_sales",
                table: "sale_return_refunds");

            migrationBuilder.DropIndex(
                name: "IX_confirmed_sale_lines_InventoryPieceId",
                schema: "pos_sales",
                table: "confirmed_sale_lines");

            migrationBuilder.AddCheckConstraint(
                name: "CK_sale_return_refunds_amount",
                schema: "pos_sales",
                table: "sale_return_refunds",
                sql: "\"Amount\" > 0 AND \"Status\" IN (0,1,2,3,4)");

            migrationBuilder.CreateIndex(
                name: "IX_confirmed_sale_lines_InventoryPieceId_SaleId",
                schema: "pos_sales",
                table: "confirmed_sale_lines",
                columns: PieceSaleColumns,
                unique: true,
                filter: "\"InventoryPieceId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_sale_return_refunds_amount",
                schema: "pos_sales",
                table: "sale_return_refunds");

            migrationBuilder.DropIndex(
                name: "IX_confirmed_sale_lines_InventoryPieceId_SaleId",
                schema: "pos_sales",
                table: "confirmed_sale_lines");

            migrationBuilder.AddCheckConstraint(
                name: "CK_sale_return_refunds_amount",
                schema: "pos_sales",
                table: "sale_return_refunds",
                sql: "\"Amount\" > 0 AND \"Status\" IN (0,1,2,3)");

            migrationBuilder.CreateIndex(
                name: "IX_confirmed_sale_lines_InventoryPieceId",
                schema: "pos_sales",
                table: "confirmed_sale_lines",
                column: "InventoryPieceId",
                unique: true,
                filter: "\"InventoryPieceId\" IS NOT NULL");
        }
    }
}
