using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carnicerias.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCloverPaymentIntents : Migration
    {
        private static readonly string[] Columns0 = [ "CompanyId", "BranchId", "Id" ];
        private static readonly string[] Columns1 = [ "CompanyId", "BranchId", "PosTerminalId" ];
        private static readonly string[] Columns2 = [ "MerchantId", "DeviceId" ];
        private static readonly string[] Columns3 = [ "MerchantId", "ExternalReferenceId" ];
        private static readonly string[] Columns4 = [ "MerchantId", "ProviderPaymentId" ];
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CloverPaymentIntentId",
                schema: "payments_cash",
                table: "sale_payment_instruments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "clover_payment_intents",
                schema: "payments_cash",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleDraftId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashierShiftId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashierId = table.Column<Guid>(type: "uuid", nullable: false),
                    PosTerminalId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleCheckoutId = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckoutInstrumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientId = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    MerchantId = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    DeviceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RemoteApplicationId = table.Column<string>(type: "character varying(27)", maxLength: 27, nullable: false),
                    ExternalId = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ExternalReferenceId = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProviderPaymentId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ConfirmedSaleId = table.Column<Guid>(type: "uuid", nullable: true),
                    LastReason = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clover_payment_intents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_clover_payment_intents_cashier_shifts_CashierShiftId",
                        column: x => x.CashierShiftId,
                        principalSchema: "payments_cash",
                        principalTable: "cashier_shifts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_payment_intents_confirmed_sales_ConfirmedSaleId",
                        column: x => x.ConfirmedSaleId,
                        principalSchema: "pos_sales",
                        principalTable: "confirmed_sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_payment_intents_pos_terminals_CompanyId_BranchId_Pos~",
                        columns: x => new { x.CompanyId, x.BranchId, x.PosTerminalId },
                        principalSchema: "platform_access",
                        principalTable: "pos_terminals",
                        principalColumns: Columns0,
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_payment_intents_sale_drafts_SaleDraftId",
                        column: x => x.SaleDraftId,
                        principalSchema: "pos_sales",
                        principalTable: "sale_drafts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_payment_intents_sale_payment_instruments_CheckoutIns~",
                        column: x => x.CheckoutInstrumentId,
                        principalSchema: "payments_cash",
                        principalTable: "sale_payment_instruments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_payment_intents_sale_payment_processes_SaleCheckoutId",
                        column: x => x.SaleCheckoutId,
                        principalSchema: "payments_cash",
                        principalTable: "sale_payment_processes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_payment_intents_users_CashierId",
                        column: x => x.CashierId,
                        principalSchema: "platform_access",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_CashierId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                column: "CashierId");

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_CashierShiftId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                column: "CashierShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_CheckoutInstrumentId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                column: "CheckoutInstrumentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_CompanyId_BranchId_PosTerminalId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                columns: Columns1);

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_ConfirmedSaleId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                column: "ConfirmedSaleId");

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_ExternalId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                column: "ExternalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_MerchantId_DeviceId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                columns: Columns2,
                unique: true,
                filter: "\"ConfirmedSaleId\" IS NULL AND \"Status\" <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_MerchantId_ExternalReferenceId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                columns: Columns3,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_MerchantId_ProviderPaymentId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                columns: Columns4,
                unique: true,
                filter: "\"ProviderPaymentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_SaleCheckoutId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                column: "SaleCheckoutId");

            migrationBuilder.CreateIndex(
                name: "IX_clover_payment_intents_SaleDraftId",
                schema: "payments_cash",
                table: "clover_payment_intents",
                column: "SaleDraftId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clover_payment_intents",
                schema: "payments_cash");

            migrationBuilder.DropColumn(
                name: "CloverPaymentIntentId",
                schema: "payments_cash",
                table: "sale_payment_instruments");
        }
    }
}
