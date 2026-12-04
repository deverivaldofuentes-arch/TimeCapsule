using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class AddGoalProgressMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "progress_mode",
                table: "goals",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Manual");

            migrationBuilder.AddCheckConstraint(
                name: "ck_goals_completed_progress_100",
                table: "goals",
                sql: "status <> 'Completed' OR progress = 100");

            migrationBuilder.AddCheckConstraint(
                name: "ck_goals_progress_mode",
                table: "goals",
                sql: "progress_mode IN ('Manual', 'Automatic')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_goals_completed_progress_100",
                table: "goals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_goals_progress_mode",
                table: "goals");

            migrationBuilder.DropColumn(
                name: "progress_mode",
                table: "goals");
        }
    }
}
