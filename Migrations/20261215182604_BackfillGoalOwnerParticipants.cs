using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class BackfillGoalOwnerParticipants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

        }
    }
}
