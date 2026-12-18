using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordResetAuthorization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "password_reset_authorization_expires_at",
                table: "account_recovery_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "password_reset_authorization_hash",
                table: "account_recovery_requests",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_account_recovery_requests_password_reset_authorization_hash",
                table: "account_recovery_requests",
                column: "password_reset_authorization_hash",
                unique: true,
                filter: "password_reset_authorization_hash IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_recovery_password_reset_authorization_hash",
                table: "account_recovery_requests",
                sql: "password_reset_authorization_hash IS NULL OR length(password_reset_authorization_hash) = 64");

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_recovery_password_reset_authorization_pair",
                table: "account_recovery_requests",
                sql: "(password_reset_authorization_hash IS NULL) = (password_reset_authorization_expires_at IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_account_recovery_requests_password_reset_authorization_hash",
                table: "account_recovery_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_account_recovery_password_reset_authorization_hash",
                table: "account_recovery_requests");

            migrationBuilder.DropCheckConstraint(
                name: "ck_account_recovery_password_reset_authorization_pair",
                table: "account_recovery_requests");

            migrationBuilder.DropColumn(
                name: "password_reset_authorization_expires_at",
                table: "account_recovery_requests");

            migrationBuilder.DropColumn(
                name: "password_reset_authorization_hash",
                table: "account_recovery_requests");
        }
    }
}
