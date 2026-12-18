using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class AddPhoneProofAndTemporaryRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "requires_password_change",
                table: "asp_net_users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "temporary_password_expires_at",
                table: "asp_net_users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "phone_proof_verified_at",
                table: "account_recovery_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "request_kind",
                table: "account_recovery_requests",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "PasswordRecovery");

            migrationBuilder.AlterColumn<string>(
                name: "request_kind",
                table: "account_recovery_requests",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldDefaultValue: "PasswordRecovery");

            migrationBuilder.CreateTable(
                name: "account_recovery_verification_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    recovery_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    failed_attempts = table.Column<int>(type: "integer", nullable: false),
                    consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_by_admin_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    delivered_by_admin_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_recovery_verification_challenges", x => x.id);
                    table.CheckConstraint("ck_recovery_verification_code_hash", "length(btrim(code_hash)) > 0");
                    table.CheckConstraint("ck_recovery_verification_expiration", "expires_at > created_at");
                    table.CheckConstraint("ck_recovery_verification_failed_attempts", "failed_attempts BETWEEN 0 AND 5");
                    table.ForeignKey(
                        name: "fk_account_recovery_verification_challenges_account_recovery_r~",
                        column: x => x.recovery_request_id,
                        principalTable: "account_recovery_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_account_recovery_verification_challenges_asp_net_users_crea~",
                        column: x => x.created_by_admin_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_recovery_verification_challenges_asp_net_users_deli~",
                        column: x => x.delivered_by_admin_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_recovery_request_kind",
                table: "account_recovery_requests",
                sql: "request_kind IN ('PasswordRecovery', 'RecoveryCodeRenewal')");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_verification_challenges_created_by_admin_u~",
                table: "account_recovery_verification_challenges",
                column: "created_by_admin_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_verification_challenges_delivered_by_admin~",
                table: "account_recovery_verification_challenges",
                column: "delivered_by_admin_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_recovery_verification_request_created",
                table: "account_recovery_verification_challenges",
                columns: new[] { "recovery_request_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_recovery_verification_active_request",
                table: "account_recovery_verification_challenges",
                column: "recovery_request_id",
                unique: true,
                filter: "consumed_at IS NULL AND revoked_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_recovery_verification_challenges");

            migrationBuilder.DropCheckConstraint(
                name: "ck_account_recovery_request_kind",
                table: "account_recovery_requests");

            migrationBuilder.DropColumn(
                name: "requires_password_change",
                table: "asp_net_users");

            migrationBuilder.DropColumn(
                name: "temporary_password_expires_at",
                table: "asp_net_users");

            migrationBuilder.DropColumn(
                name: "phone_proof_verified_at",
                table: "account_recovery_requests");

            migrationBuilder.DropColumn(
                name: "request_kind",
                table: "account_recovery_requests");
        }
    }
}
