using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carnicerias.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AllowPieceSaleReturnEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_piece_state_events_kind",
                schema: "inventory",
                table: "piece_state_events");

            migrationBuilder.AddCheckConstraint(
                name: "CK_piece_state_events_kind",
                schema: "inventory",
                table: "piece_state_events",
                sql: "\"Kind\" BETWEEN 0 AND 13");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_piece_state_events_kind",
                schema: "inventory",
                table: "piece_state_events");

            migrationBuilder.AddCheckConstraint(
                name: "CK_piece_state_events_kind",
                schema: "inventory",
                table: "piece_state_events",
                sql: "\"Kind\" BETWEEN 0 AND 12");
        }
    }
}
