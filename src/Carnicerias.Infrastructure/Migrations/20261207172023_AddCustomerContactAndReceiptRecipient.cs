using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Carnicerias.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerContactAndReceiptRecipient : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArcaDataJson",
                schema: "customers_credit",
                table: "customers",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ArcaUpdatedAtUtc",
                schema: "customers_credit",
                table: "customers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "customers_credit",
                table: "customers",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FiscalDocumentType",
                schema: "customers_credit",
                table: "customers",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FiscalPostalCode",
                schema: "customers_credit",
                table: "customers",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                schema: "customers_credit",
                table: "customers",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ProfileUpdatedAtUtc",
                schema: "customers_credit",
                table: "customers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailCopyRequested",
                schema: "pos_sales",
                table: "confirmed_sales",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RecipientDocumentType",
                schema: "pos_sales",
                table: "confirmed_sales",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientEmail",
                schema: "pos_sales",
                table: "confirmed_sales",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientPhone",
                schema: "pos_sales",
                table: "confirmed_sales",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArcaDataJson",
                schema: "customers_credit",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "ArcaUpdatedAtUtc",
                schema: "customers_credit",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Email",
                schema: "customers_credit",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "FiscalDocumentType",
                schema: "customers_credit",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "FiscalPostalCode",
                schema: "customers_credit",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "Phone",
                schema: "customers_credit",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "ProfileUpdatedAtUtc",
                schema: "customers_credit",
                table: "customers");

            migrationBuilder.DropColumn(
                name: "EmailCopyRequested",
                schema: "pos_sales",
                table: "confirmed_sales");

            migrationBuilder.DropColumn(
                name: "RecipientDocumentType",
                schema: "pos_sales",
                table: "confirmed_sales");

            migrationBuilder.DropColumn(
                name: "RecipientEmail",
                schema: "pos_sales",
                table: "confirmed_sales");

            migrationBuilder.DropColumn(
                name: "RecipientPhone",
                schema: "pos_sales",
                table: "confirmed_sales");
        }
    }
}
