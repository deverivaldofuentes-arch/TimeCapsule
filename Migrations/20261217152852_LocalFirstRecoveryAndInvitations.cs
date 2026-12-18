using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class LocalFirstRecoveryAndInvitations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_account_recovery_status",
                table: "account_recovery_requests");

            migrationBuilder.AddColumn<string>(
                name: "review_justification",
                table: "account_recovery_requests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "version",
                table: "account_recovery_requests",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<Guid>(
                name: "recovery_request_id",
                table: "account_recovery_audit_events",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "target_user_id",
                table: "account_recovery_audit_events",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "account_recovery_codes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reserved_by_request_id = table.Column<Guid>(type: "uuid", nullable: true),
                    consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_recovery_codes", x => x.id);
                    table.CheckConstraint("ck_account_recovery_codes_hash", "length(btrim(code_hash)) > 0");
                    table.CheckConstraint("ck_account_recovery_codes_state", "consumed_at IS NULL OR reserved_by_request_id IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_account_recovery_codes_account_recovery_requests_reserved_b~",
                        column: x => x.reserved_by_request_id,
                        principalTable: "account_recovery_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_account_recovery_codes_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_recovery_status",
                table: "account_recovery_requests",
                sql: "status IN ('Pending', 'Approved', 'Rejected', 'Expired', 'Used', 'Cancelled', 'ManualReview')");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_audit_events_target_user_id",
                table: "account_recovery_audit_events",
                column: "target_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_codes_user_state",
                table: "account_recovery_codes",
                columns: new[] { "user_id", "revoked_at", "consumed_at" });

            migrationBuilder.CreateIndex(
                name: "ux_account_recovery_codes_reserved_request",
                table: "account_recovery_codes",
                column: "reserved_by_request_id",
                unique: true,
                filter: "reserved_by_request_id IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_account_recovery_audit_events_asp_net_users_target_user_id",
                table: "account_recovery_audit_events",
                column: "target_user_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                """
                UPDATE account_recovery_audit_events AS audit
                SET target_user_id = recovery.requested_user_id
                FROM account_recovery_requests AS recovery
                WHERE audit.recovery_request_id = recovery.id
                  AND recovery.requested_user_id IS NOT NULL;
                """);

            migrationBuilder.Sql(
                """
                UPDATE account_recovery_requests
                SET status = 'Cancelled',
                    token_hash = NULL,
                    token_expires_at = NULL,
                    updated_at = CURRENT_TIMESTAMP
                WHERE status IN ('Pending', 'Approved');
                """);

            migrationBuilder.Sql(
                """
                UPDATE invitations
                SET status = CASE
                        WHEN invited_user_id IS NULL THEN 'Revoked'
                        WHEN expires_at IS NULL OR expires_at <= CURRENT_TIMESTAMP THEN 'Expired'
                        ELSE status
                    END,
                    token_hash = NULL
                WHERE status = 'Pending';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_account_recovery_audit_events_asp_net_users_target_user_id",
                table: "account_recovery_audit_events");

            migrationBuilder.DropTable(
                name: "account_recovery_codes");

            migrationBuilder.DropCheckConstraint(
                name: "ck_account_recovery_status",
                table: "account_recovery_requests");

            migrationBuilder.DropIndex(
                name: "ix_account_recovery_audit_events_target_user_id",
                table: "account_recovery_audit_events");

            migrationBuilder.DropColumn(
                name: "review_justification",
                table: "account_recovery_requests");

            migrationBuilder.DropColumn(
                name: "version",
                table: "account_recovery_requests");

            migrationBuilder.DropColumn(
                name: "target_user_id",
                table: "account_recovery_audit_events");

            migrationBuilder.AlterColumn<Guid>(
                name: "recovery_request_id",
                table: "account_recovery_audit_events",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.Sql(
                """
                UPDATE account_recovery_requests
                SET status = 'Cancelled',
                    token_hash = NULL,
                    token_expires_at = NULL,
                    updated_at = CURRENT_TIMESTAMP
                WHERE status = 'ManualReview';
                """);

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_recovery_status",
                table: "account_recovery_requests",
                sql: "status IN ('Pending', 'Approved', 'Rejected', 'Expired', 'Used', 'Cancelled')");
        }
    }
}
