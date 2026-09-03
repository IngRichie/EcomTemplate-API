using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcomTemplate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerAuthRecoveryFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmailVerificationToken",
                table: "customer_auth",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailVerificationTokenExpiresAt",
                table: "customer_auth",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailVerifiedAt",
                table: "customer_auth",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE customer_auth
                SET "EmailVerifiedAt" = COALESCE("CreatedAt", NOW())
                WHERE "EmailVerifiedAt" IS NULL
            """);

            migrationBuilder.AddColumn<string>(
                name: "PasswordResetToken",
                table: "customer_auth",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PasswordResetTokenExpiresAt",
                table: "customer_auth",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailVerificationToken",
                table: "customer_auth");

            migrationBuilder.DropColumn(
                name: "EmailVerificationTokenExpiresAt",
                table: "customer_auth");

            migrationBuilder.DropColumn(
                name: "EmailVerifiedAt",
                table: "customer_auth");

            migrationBuilder.DropColumn(
                name: "PasswordResetToken",
                table: "customer_auth");

            migrationBuilder.DropColumn(
                name: "PasswordResetTokenExpiresAt",
                table: "customer_auth");
        }
    }
}
