using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class AddGoalInvitationsAndParticipants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "goal_invitations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    goal_id = table.Column<int>(type: "integer", nullable: false),
                    invited_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invited_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    responded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_goal_invitations", x => x.id);
                    table.CheckConstraint("ck_goal_invitations_expiry", "expires_at > created_at");
                    table.CheckConstraint("ck_goal_invitations_no_self", "invited_user_id <> invited_by_user_id");
                    table.CheckConstraint("ck_goal_invitations_role", "role IN ('Editor', 'Reader')");
                    table.CheckConstraint("ck_goal_invitations_status", "status IN ('Pending', 'Accepted', 'Rejected', 'Revoked', 'Expired')");
                    table.ForeignKey(
                        name: "fk_goal_invitations_asp_net_users_invited_by_user_id",
                        column: x => x.invited_by_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_goal_invitations_asp_net_users_invited_user_id",
                        column: x => x.invited_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_goal_invitations_goals_goal_id",
                        column: x => x.goal_id,
                        principalTable: "goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "goal_participants",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    goal_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    joined_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_goal_participants", x => x.id);
                    table.CheckConstraint("ck_goal_participants_role", "role IN ('Owner', 'Editor', 'Reader')");
                    table.ForeignKey(
                        name: "fk_goal_participants_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_goal_participants_goals_goal_id",
                        column: x => x.goal_id,
                        principalTable: "goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_goal_invitations_goal_user_status",
                table: "goal_invitations",
                columns: new[] { "goal_id", "invited_user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_goal_invitations_invited_by_user_id",
                table: "goal_invitations",
                column: "invited_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_goal_invitations_invited_user_status",
                table: "goal_invitations",
                columns: new[] { "invited_user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_goal_invitations_pending_goal_user",
                table: "goal_invitations",
                columns: new[] { "goal_id", "invited_user_id" },
                unique: true,
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_goal_participants_user_id",
                table: "goal_participants",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_goal_participants_goal_user",
                table: "goal_participants",
                columns: new[] { "goal_id", "user_id" },
                unique: true);

            migrationBuilder.Sql(
                """
                INSERT INTO goal_participants (goal_id, user_id, role, joined_at)
                SELECT g.id, g.owner_id, 'Owner', g.created_at
                FROM goals g
                WHERE g.shared_journey_id IS NOT NULL
                  AND NOT EXISTS (
                      SELECT 1
                      FROM goal_participants p
                      WHERE p.goal_id = g.id
                        AND p.user_id = g.owner_id
                  );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "goal_invitations");

            migrationBuilder.DropTable(
                name: "goal_participants");
        }
    }
}
