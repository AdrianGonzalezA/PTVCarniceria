using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carnicerias.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCloverRegisterBindings : Migration
    {
        private static readonly string[] RegisterColumns = ["CompanyId", "BranchId", "PosTerminalId"];
        private static readonly string[] TerminalColumns = ["CompanyId", "BranchId", "Id"];
        private static readonly string[] DeviceColumns = ["MerchantId", "DeviceId"];
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "clover_register_settings",
                schema: "payments_cash",
                columns: table => new
                {
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    PosTerminalId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientId = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    MerchantId = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    RemoteApplicationId = table.Column<string>(type: "character varying(27)", maxLength: 27, nullable: false),
                    DeviceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clover_register_settings", x => new { x.CompanyId, x.PosTerminalId });
                    table.ForeignKey(
                        name: "FK_clover_register_settings_clover_gateway_settings_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "payments_cash",
                        principalTable: "clover_gateway_settings",
                        principalColumn: "CompanyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_register_settings_pos_terminals_CompanyId_BranchId_P~",
                        columns: x => new { x.CompanyId, x.BranchId, x.PosTerminalId },
                        principalSchema: "platform_access",
                        principalTable: "pos_terminals",
                        principalColumns: TerminalColumns,
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clover_register_settings_users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalSchema: "platform_access",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_clover_register_settings_CompanyId_BranchId_PosTerminalId",
                schema: "payments_cash",
                table: "clover_register_settings",
                columns: RegisterColumns,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_clover_register_settings_MerchantId_DeviceId",
                schema: "payments_cash",
                table: "clover_register_settings",
                columns: DeviceColumns,
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_clover_register_settings_UpdatedByUserId",
                schema: "payments_cash",
                table: "clover_register_settings",
                column: "UpdatedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clover_register_settings",
                schema: "payments_cash");
        }
    }
}
