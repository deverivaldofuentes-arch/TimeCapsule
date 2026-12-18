using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "asp_net_roles",
                columns: new[] { "id", "name", "normalized_name", "concurrency_stamp" },
                values: new object[,]
                {
                    {
                        new Guid("11111111-1111-1111-1111-111111111111"),
                        "Admin",
                        "ADMIN",
                        Guid.NewGuid().ToString()
                    },
                    {
                        new Guid("22222222-2222-2222-2222-222222222222"),
                        "Support",
                        "SUPPORT",
                        Guid.NewGuid().ToString()
                    }
                });

            migrationBuilder.CreateTable(
                name: "account_recovery_attempts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    identifier_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ip_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    attempted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_recovery_attempts", x => x.id);
                    table.CheckConstraint("ck_account_recovery_attempt_identifier_hash", "length(identifier_hash) = 64");
                    table.CheckConstraint("ck_account_recovery_attempt_ip_hash", "length(ip_hash) = 64");
                });

            migrationBuilder.CreateTable(
                name: "account_recovery_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    identifier_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    assigned_admin_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reviewed_by_admin_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    rejected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    rejection_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    token_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    token_used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    whatsapp_delivery_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    whatsapp_sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    whatsapp_provider_message_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    whatsapp_failure_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    whatsapp_failure_message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_recovery_requests", x => x.id);
                    table.CheckConstraint("ck_account_recovery_identifier_hash", "length(btrim(identifier_hash)) = 64");
                    table.CheckConstraint("ck_account_recovery_status", "status IN ('Pending', 'Approved', 'Rejected', 'Expired', 'Used', 'Cancelled')");
                    table.CheckConstraint("ck_account_recovery_token_hash", "token_hash IS NULL OR length(token_hash) = 64");
                    table.CheckConstraint("ck_account_recovery_used_consistency", "(status = 'Used' AND token_used_at IS NOT NULL) OR (status <> 'Used' AND token_used_at IS NULL)");
                    table.CheckConstraint("ck_account_recovery_whatsapp_status", "whatsapp_delivery_status IN ('Pending', 'Sent', 'Failed')");
                    table.ForeignKey(
                        name: "fk_account_recovery_requests_asp_net_users_assigned_admin_user~",
                        column: x => x.assigned_admin_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_recovery_requests_asp_net_users_requested_user_id",
                        column: x => x.requested_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_recovery_requests_asp_net_users_reviewed_by_admin_u~",
                        column: x => x.reviewed_by_admin_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "account_recovery_audit_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    recovery_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    details = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ip_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_recovery_audit_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_account_recovery_audit_events_account_recovery_requests_rec~",
                        column: x => x.recovery_request_id,
                        principalTable: "account_recovery_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_account_recovery_audit_events_asp_net_users_actor_user_id",
                        column: x => x.actor_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_attempts_identifier_time",
                table: "account_recovery_attempts",
                columns: new[] { "identifier_hash", "attempted_at" });

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_attempts_ip_time",
                table: "account_recovery_attempts",
                columns: new[] { "ip_hash", "attempted_at" });

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_audit_events_actor_user_id",
                table: "account_recovery_audit_events",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_audit_request_time",
                table: "account_recovery_audit_events",
                columns: new[] { "recovery_request_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_requests_assigned_admin_user_id",
                table: "account_recovery_requests",
                column: "assigned_admin_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_requests_requested_user",
                table: "account_recovery_requests",
                column: "requested_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_requests_reviewed_by_admin_user_id",
                table: "account_recovery_requests",
                column: "reviewed_by_admin_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_account_recovery_requests_status_requested",
                table: "account_recovery_requests",
                columns: new[] { "status", "requested_at" });

            migrationBuilder.CreateIndex(
                name: "ux_account_recovery_requests_token_hash",
                table: "account_recovery_requests",
                column: "token_hash",
                unique: true,
                filter: "token_hash IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "asp_net_roles",
                keyColumn: "id",
                keyColumnType: "uuid",
                keyValues: new object[]
                {
                    new Guid("11111111-1111-1111-1111-111111111111"),
                    new Guid("22222222-2222-2222-2222-222222222222")
                });

            migrationBuilder.DropTable(
                name: "account_recovery_attempts");

            migrationBuilder.DropTable(
                name: "account_recovery_audit_events");

            migrationBuilder.DropTable(
                name: "account_recovery_requests");
        }
    }
}
