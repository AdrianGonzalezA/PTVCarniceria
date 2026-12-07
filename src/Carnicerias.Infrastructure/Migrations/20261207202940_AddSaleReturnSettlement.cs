using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carnicerias.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleReturnSettlement : Migration
    {
        private static readonly string[] KeyColumns1 = ["CompanyId", "Id"];
        private static readonly string[] KeyColumns2 = ["CompanyId", "SaleId", "Id"];
        private static readonly string[] KeyColumns3 = ["CompanyId", "CustomerId"];
        private static readonly string[] KeyColumns4 = ["CompanyId", "SaleId", "SaleReturnId"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO platform_access.permissions ("Id","Code","Description")
                VALUES ('98df1c03-3f57-4ef2-bfd9-7089f8bded31','pos.sales.return','Registrar devoluciones, notas de crédito y reintegros de ventas') ON CONFLICT ("Code") DO NOTHING;
                INSERT INTO platform_access.role_permissions ("RoleId","PermissionId")
                SELECT r."Id",p."Id" FROM platform_access.roles r CROSS JOIN platform_access.permissions p
                WHERE lower(r."Code")='administrator' AND p."Code"='pos.sales.return' ON CONFLICT DO NOTHING;
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "CompletedByUserId",
                schema: "pos_sales",
                table: "sale_returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CompletedCashierShiftId",
                schema: "pos_sales",
                table: "sale_returns",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConfirmedByUserId",
                schema: "pos_sales",
                table: "sale_return_refunds",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProcessingShiftId",
                schema: "pos_sales",
                table: "sale_return_refunds",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderRefundId",
                schema: "pos_sales",
                table: "sale_return_refunds",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartedAtUtc",
                schema: "pos_sales",
                table: "sale_return_refunds",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sale_return_credits",
                schema: "customers_credit",
                columns: table => new
                {
                    SaleReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    DebtReduction = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    CreditIncrease = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_return_credits", x => x.SaleReturnId);
                    table.CheckConstraint("CK_sale_return_credits_amount", "\"DebtReduction\" >= 0 AND \"CreditIncrease\" >= 0 AND \"DebtReduction\" + \"CreditIncrease\" > 0");
                    table.ForeignKey(
                        name: "FK_sale_return_credits_customers_CompanyId_CustomerId",
                        columns: x => new { x.CompanyId, x.CustomerId },
                        principalSchema: "customers_credit",
                        principalTable: "customers",
                        principalColumns: KeyColumns1,
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_return_credits_sale_returns_CompanyId_SaleId_SaleRetur~",
                        columns: x => new { x.CompanyId, x.SaleId, x.SaleReturnId },
                        principalSchema: "pos_sales",
                        principalTable: "sale_returns",
                        principalColumns: KeyColumns2,
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sale_return_credits_CompanyId_CustomerId",
                schema: "customers_credit",
                table: "sale_return_credits",
                columns: KeyColumns3);

            migrationBuilder.CreateIndex(
                name: "IX_sale_return_credits_CompanyId_SaleId_SaleReturnId",
                schema: "customers_credit",
                table: "sale_return_credits",
                columns: KeyColumns4,
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM platform_access.company_role_permission_overrides WHERE "PermissionId" IN (SELECT "Id" FROM platform_access.permissions WHERE "Code"='pos.sales.return');
                DELETE FROM platform_access.role_permissions WHERE "PermissionId" IN (SELECT "Id" FROM platform_access.permissions WHERE "Code"='pos.sales.return');
                DELETE FROM platform_access.permissions WHERE "Code"='pos.sales.return';
                """);

            migrationBuilder.DropTable(
                name: "sale_return_credits",
                schema: "customers_credit");

            migrationBuilder.DropColumn(
                name: "CompletedByUserId",
                schema: "pos_sales",
                table: "sale_returns");

            migrationBuilder.DropColumn(
                name: "CompletedCashierShiftId",
                schema: "pos_sales",
                table: "sale_returns");

            migrationBuilder.DropColumn(
                name: "ConfirmedByUserId",
                schema: "pos_sales",
                table: "sale_return_refunds");

            migrationBuilder.DropColumn(
                name: "ProcessingShiftId",
                schema: "pos_sales",
                table: "sale_return_refunds");

            migrationBuilder.DropColumn(
                name: "ProviderRefundId",
                schema: "pos_sales",
                table: "sale_return_refunds");

            migrationBuilder.DropColumn(
                name: "StartedAtUtc",
                schema: "pos_sales",
                table: "sale_return_refunds");
        }
    }
}
