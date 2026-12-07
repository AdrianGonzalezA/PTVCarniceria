using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Carnicerias.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleReturns : Migration
    {
        private static readonly string[] KeyColumns1 = ["CompanyId", "Id"];
        private static readonly string[] KeyColumns2 = ["CompanyId", "BranchId", "Id"];
        private static readonly string[] KeyColumns3 = ["CompanyId", "SaleId"];
        private static readonly string[] KeyColumns4 = ["CompanyId", "SaleId", "SaleReturnId"];
        private static readonly string[] KeyColumns5 = ["CompanyId", "SaleReturnId"];
        private static readonly string[] KeyColumns6 = ["SaleReturnId", "SaleLineId"];
        private static readonly string[] KeyColumns7 = ["SaleReturnId", "SalePaymentId"];
        private static readonly string[] KeyColumns8 = ["CompanyId", "BranchId", "CreatedAtUtc"];
        private static readonly string[] KeyColumns9 = ["CompanyId", "BranchId", "PosTerminalId"];
        private static readonly string[] KeyColumns10 = ["CompanyId", "CashierShiftId"];
        private static readonly string[] KeyColumns11 = ["CompanyId", "OperationId"];
        private static readonly string[] KeyColumns12 = ["CompanyId", "SaleId", "Id"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_inventory_movements_kind",
                schema: "inventory",
                table: "inventory_movements");

            migrationBuilder.DropIndex(
                name: "IX_fiscal_documents_CompanyId_SaleId",
                schema: "pos_sales",
                table: "fiscal_documents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_cash_ledger_kind",
                schema: "payments_cash",
                table: "cash_ledger");

            migrationBuilder.AddColumn<Guid>(
                name: "SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sale_returns",
                schema: "pos_sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashierId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashierShiftId = table.Column<Guid>(type: "uuid", nullable: false),
                    PosTerminalId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Reason = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                    Total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    AccountAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    FiscalRequired = table.Column<bool>(type: "boolean", nullable: false),
                    CreditNoteId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CanceledAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CanceledByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_returns", x => x.Id);
                    table.UniqueConstraint("AK_sale_returns_CompanyId_SaleId_Id", x => new { x.CompanyId, x.SaleId, x.Id });
                    table.CheckConstraint("CK_sale_returns_total", "\"Total\" > 0 AND \"AccountAmount\" >= 0 AND \"AccountAmount\" <= \"Total\"");
                    table.ForeignKey(
                        name: "FK_sale_returns_cashier_shifts_CompanyId_CashierShiftId",
                        columns: x => new { x.CompanyId, x.CashierShiftId },
                        principalSchema: "payments_cash",
                        principalTable: "cashier_shifts",
                        principalColumns: KeyColumns1,
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_returns_confirmed_sales_CompanyId_SaleId",
                        columns: x => new { x.CompanyId, x.SaleId },
                        principalSchema: "pos_sales",
                        principalTable: "confirmed_sales",
                        principalColumns: KeyColumns1,
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_returns_pos_terminals_CompanyId_BranchId_PosTerminalId",
                        columns: x => new { x.CompanyId, x.BranchId, x.PosTerminalId },
                        principalSchema: "platform_access",
                        principalTable: "pos_terminals",
                        principalColumns: KeyColumns2,
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_returns_users_CashierId",
                        column: x => x.CashierId,
                        principalSchema: "platform_access",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_return_lines",
                schema: "pos_sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    Restock = table.Column<bool>(type: "boolean", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TaxableBase = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TaxTreatment = table.Column<int>(type: "integer", nullable: true),
                    TaxRatePercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_return_lines", x => x.Id);
                    table.CheckConstraint("CK_sale_return_lines_amount", "\"Quantity\" > 0 AND \"Total\" > 0 AND \"TaxAmount\" >= 0 AND \"TaxableBase\" >= 0");
                    table.ForeignKey(
                        name: "FK_sale_return_lines_confirmed_sale_lines_SaleLineId",
                        column: x => x.SaleLineId,
                        principalSchema: "pos_sales",
                        principalTable: "confirmed_sale_lines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_return_lines_sale_returns_SaleReturnId",
                        column: x => x.SaleReturnId,
                        principalSchema: "pos_sales",
                        principalTable: "sale_returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_return_refunds",
                schema: "pos_sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    SalePaymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Method = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Reference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ConfirmedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_return_refunds", x => x.Id);
                    table.CheckConstraint("CK_sale_return_refunds_amount", "\"Amount\" > 0 AND \"Status\" IN (0,1,2,3)");
                    table.ForeignKey(
                        name: "FK_sale_return_refunds_sale_payments_SalePaymentId",
                        column: x => x.SalePaymentId,
                        principalSchema: "payments_cash",
                        principalTable: "sale_payments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sale_return_refunds_sale_returns_SaleReturnId",
                        column: x => x.SaleReturnId,
                        principalSchema: "pos_sales",
                        principalTable: "sale_returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_inventory_movements_kind",
                schema: "inventory",
                table: "inventory_movements",
                sql: "\"Kind\" IN (0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10)");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_documents_CompanyId_SaleId",
                schema: "pos_sales",
                table: "fiscal_documents",
                columns: KeyColumns3,
                unique: true,
                filter: "\"Status\" <> 2 AND \"SaleReturnId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_documents_CompanyId_SaleId_SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents",
                columns: KeyColumns4);

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_documents_CompanyId_SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents",
                columns: KeyColumns5,
                unique: true,
                filter: "\"Status\" <> 2 AND \"SaleReturnId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_cash_ledger_kind",
                schema: "payments_cash",
                table: "cash_ledger",
                sql: "\"Kind\" IN (0, 1, 2, 3, 4, 5, 6, 7)");

            migrationBuilder.CreateIndex(
                name: "IX_sale_return_lines_SaleLineId",
                schema: "pos_sales",
                table: "sale_return_lines",
                column: "SaleLineId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_return_lines_SaleReturnId_SaleLineId",
                schema: "pos_sales",
                table: "sale_return_lines",
                columns: KeyColumns6,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sale_return_refunds_SalePaymentId",
                schema: "pos_sales",
                table: "sale_return_refunds",
                column: "SalePaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_return_refunds_SaleReturnId_SalePaymentId",
                schema: "pos_sales",
                table: "sale_return_refunds",
                columns: KeyColumns7,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_CashierId",
                schema: "pos_sales",
                table: "sale_returns",
                column: "CashierId");

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_CompanyId_BranchId_CreatedAtUtc",
                schema: "pos_sales",
                table: "sale_returns",
                columns: KeyColumns8);

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_CompanyId_BranchId_PosTerminalId",
                schema: "pos_sales",
                table: "sale_returns",
                columns: KeyColumns9);

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_CompanyId_CashierShiftId",
                schema: "pos_sales",
                table: "sale_returns",
                columns: KeyColumns10);

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_CompanyId_OperationId",
                schema: "pos_sales",
                table: "sale_returns",
                columns: KeyColumns11,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sale_returns_Number",
                schema: "pos_sales",
                table: "sale_returns",
                column: "Number",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_fiscal_documents_sale_returns_CompanyId_SaleId_SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents",
                columns: KeyColumns4,
                principalSchema: "pos_sales",
                principalTable: "sale_returns",
                principalColumns: KeyColumns12,
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_fiscal_documents_sale_returns_CompanyId_SaleId_SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents");

            migrationBuilder.DropTable(
                name: "sale_return_lines",
                schema: "pos_sales");

            migrationBuilder.DropTable(
                name: "sale_return_refunds",
                schema: "pos_sales");

            migrationBuilder.DropTable(
                name: "sale_returns",
                schema: "pos_sales");

            migrationBuilder.DropCheckConstraint(
                name: "CK_inventory_movements_kind",
                schema: "inventory",
                table: "inventory_movements");

            migrationBuilder.DropIndex(
                name: "IX_fiscal_documents_CompanyId_SaleId",
                schema: "pos_sales",
                table: "fiscal_documents");

            migrationBuilder.DropIndex(
                name: "IX_fiscal_documents_CompanyId_SaleId_SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents");

            migrationBuilder.DropIndex(
                name: "IX_fiscal_documents_CompanyId_SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_cash_ledger_kind",
                schema: "payments_cash",
                table: "cash_ledger");

            migrationBuilder.DropColumn(
                name: "SaleReturnId",
                schema: "pos_sales",
                table: "fiscal_documents");

            migrationBuilder.AddCheckConstraint(
                name: "CK_inventory_movements_kind",
                schema: "inventory",
                table: "inventory_movements",
                sql: "\"Kind\" IN (0, 1, 2, 3, 4, 5, 6, 7, 8, 9)");

            migrationBuilder.CreateIndex(
                name: "IX_fiscal_documents_CompanyId_SaleId",
                schema: "pos_sales",
                table: "fiscal_documents",
                columns: KeyColumns3,
                unique: true,
                filter: "\"Status\" <> 2");

            migrationBuilder.AddCheckConstraint(
                name: "CK_cash_ledger_kind",
                schema: "payments_cash",
                table: "cash_ledger",
                sql: "\"Kind\" IN (0, 1, 2, 3, 4, 5, 6)");
        }
    }
}
