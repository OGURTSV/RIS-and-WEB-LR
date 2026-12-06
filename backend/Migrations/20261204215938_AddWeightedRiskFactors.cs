using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddWeightedRiskFactors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "has_spn",
                schema: "public",
                table: "service_accounts",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "has_unconstrained_delegation",
                schema: "public",
                table: "service_accounts",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_logon_at",
                schema: "public",
                table: "service_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "password_changed_at",
                schema: "public",
                table: "service_accounts",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "has_spn",
                schema: "public",
                table: "service_accounts");

            migrationBuilder.DropColumn(
                name: "has_unconstrained_delegation",
                schema: "public",
                table: "service_accounts");

            migrationBuilder.DropColumn(
                name: "last_logon_at",
                schema: "public",
                table: "service_accounts");

            migrationBuilder.DropColumn(
                name: "password_changed_at",
                schema: "public",
                table: "service_accounts");
        }
    }
}
