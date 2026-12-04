using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "asp_net_roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asp_net_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "asp_net_users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    first_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    last_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    profile_image_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    time_zone_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, defaultValue: "UTC"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asp_net_users", x => x.id);
                    table.CheckConstraint("ck_asp_net_users_display_name_not_empty", "length(btrim(display_name)) > 0");
                    table.CheckConstraint("ck_asp_net_users_time_zone_id_not_empty", "length(btrim(time_zone_id)) > 0");
                    table.CheckConstraint("ck_asp_net_users_updated_after_created", "updated_at >= created_at");
                });

            migrationBuilder.CreateTable(
                name: "asp_net_role_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asp_net_role_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_asp_net_role_claims_asp_net_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "asp_net_roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "asp_net_user_claims",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asp_net_user_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_asp_net_user_claims_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "asp_net_user_logins",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asp_net_user_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_asp_net_user_logins_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "asp_net_user_roles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asp_net_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_asp_net_user_roles_asp_net_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "asp_net_roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_asp_net_user_roles_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "asp_net_user_tokens",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asp_net_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_asp_net_user_tokens_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "shared_journeys",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_archived = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shared_journeys", x => x.id);
                    table.CheckConstraint("ck_shared_journeys_name_not_empty", "length(btrim(name)) > 0");
                    table.CheckConstraint("ck_shared_journeys_updated_after_created", "updated_at >= created_at");
                    table.ForeignKey(
                        name: "fk_shared_journeys_asp_net_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tags",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    normalized_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, computedColumnSql: "lower(btrim(name))", stored: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tags", x => x.id);
                    table.CheckConstraint("ck_tags_name_not_empty", "length(btrim(name)) > 0");
                    table.ForeignKey(
                        name: "fk_tags_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "goals",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shared_journey_id = table.Column<int>(type: "integer", nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    target_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Active"),
                    progress = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_goals", x => x.id);
                    table.CheckConstraint("ck_goals_completed_at_consistency", "(status = 'Completed' AND completed_at IS NOT NULL) OR (status <> 'Completed' AND completed_at IS NULL)");
                    table.CheckConstraint("ck_goals_progress_range", "progress >= 0 AND progress <= 100");
                    table.CheckConstraint("ck_goals_status", "status IN ('Active', 'Paused', 'Completed')");
                    table.CheckConstraint("ck_goals_target_date_after_start", "target_date IS NULL OR target_date >= start_date");
                    table.CheckConstraint("ck_goals_title_not_empty", "length(btrim(title)) > 0");
                    table.CheckConstraint("ck_goals_updated_after_created", "updated_at >= created_at");
                    table.ForeignKey(
                        name: "fk_goals_asp_net_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_goals_shared_journeys_shared_journey_id",
                        column: x => x.shared_journey_id,
                        principalTable: "shared_journeys",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invitations",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    shared_journey_id = table.Column<int>(type: "integer", nullable: false),
                    invited_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invited_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    invited_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    token_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invitations", x => x.id);
                    table.CheckConstraint("ck_invitations_accepted_at_consistency", "(status = 'Accepted' AND accepted_at IS NOT NULL) OR (status <> 'Accepted' AND accepted_at IS NULL)");
                    table.CheckConstraint("ck_invitations_expires_after_created", "expires_at IS NULL OR expires_at > created_at");
                    table.CheckConstraint("ck_invitations_invited_email_normalized", "length(btrim(invited_email)) > 0 AND invited_email = lower(btrim(invited_email))");
                    table.CheckConstraint("ck_invitations_no_self_invite", "invited_user_id IS NULL OR invited_user_id <> invited_by_user_id");
                    table.CheckConstraint("ck_invitations_role", "role IN ('Editor', 'Reader')");
                    table.CheckConstraint("ck_invitations_status", "status IN ('Pending', 'Accepted', 'Rejected', 'Revoked', 'Expired')");
                    table.CheckConstraint("ck_invitations_token_hash_valid", "(status <> 'Pending' OR invited_user_id IS NOT NULL OR token_hash IS NOT NULL) AND (token_hash IS NULL OR length(btrim(token_hash)) > 0)");
                    table.ForeignKey(
                        name: "fk_invitations_asp_net_users_invited_by_user_id",
                        column: x => x.invited_by_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invitations_asp_net_users_invited_user_id",
                        column: x => x.invited_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_invitations_shared_journeys_shared_journey_id",
                        column: x => x.shared_journey_id,
                        principalTable: "shared_journeys",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "shared_journey_members",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    shared_journey_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    joined_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shared_journey_members", x => x.id);
                    table.CheckConstraint("ck_shared_journey_members_role", "role IN ('Owner', 'Editor', 'Reader')");
                    table.ForeignKey(
                        name: "fk_shared_journey_members_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shared_journey_members_shared_journeys_shared_journey_id",
                        column: x => x.shared_journey_id,
                        principalTable: "shared_journeys",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_entries",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shared_journey_id = table.Column<int>(type: "integer", nullable: true),
                    goal_id = table.Column<int>(type: "integer", nullable: true),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    entry_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_journal_entries", x => x.id);
                    table.CheckConstraint("ck_journal_entries_content_not_empty", "length(btrim(content)) > 0");
                    table.CheckConstraint("ck_journal_entries_title_not_empty", "length(btrim(title)) > 0");
                    table.CheckConstraint("ck_journal_entries_updated_after_created", "updated_at >= created_at");
                    table.ForeignKey(
                        name: "fk_journal_entries_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_journal_entries_goals_goal_id",
                        column: x => x.goal_id,
                        principalTable: "goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_journal_entries_shared_journeys_shared_journey_id",
                        column: x => x.shared_journey_id,
                        principalTable: "shared_journeys",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "milestones",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    goal_id = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_milestones", x => x.id);
                    table.CheckConstraint("ck_milestones_completed_at_consistency", "(status = 'Completed' AND completed_at IS NOT NULL) OR (status <> 'Completed' AND completed_at IS NULL)");
                    table.CheckConstraint("ck_milestones_status", "status IN ('Pending', 'InProgress', 'Completed')");
                    table.CheckConstraint("ck_milestones_title_not_empty", "length(btrim(title)) > 0");
                    table.CheckConstraint("ck_milestones_updated_after_created", "updated_at >= created_at");
                    table.ForeignKey(
                        name: "fk_milestones_goals_goal_id",
                        column: x => x.goal_id,
                        principalTable: "goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "time_capsules",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shared_journey_id = table.Column<int>(type: "integer", nullable: true),
                    goal_id = table.Column<int>(type: "integer", nullable: true),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    opening_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Sealed"),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_time_capsules", x => x.id);
                    table.CheckConstraint("ck_time_capsules_content_not_empty", "length(btrim(content)) > 0");
                    table.CheckConstraint("ck_time_capsules_opened_after_opening_date", "opened_at IS NULL OR opened_at >= opening_date");
                    table.CheckConstraint("ck_time_capsules_opened_at_consistency", "(status = 'Opened' AND opened_at IS NOT NULL) OR (status <> 'Opened' AND opened_at IS NULL)");
                    table.CheckConstraint("ck_time_capsules_opening_after_created", "opening_date >= created_at");
                    table.CheckConstraint("ck_time_capsules_status", "status IN ('Sealed', 'Available', 'Opened')");
                    table.CheckConstraint("ck_time_capsules_title_not_empty", "length(btrim(title)) > 0");
                    table.ForeignKey(
                        name: "fk_time_capsules_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_time_capsules_goals_goal_id",
                        column: x => x.goal_id,
                        principalTable: "goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_time_capsules_shared_journeys_shared_journey_id",
                        column: x => x.shared_journey_id,
                        principalTable: "shared_journeys",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_entry_tags",
                columns: table => new
                {
                    journal_entry_id = table.Column<int>(type: "integer", nullable: false),
                    tag_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_journal_entry_tags", x => new { x.journal_entry_id, x.tag_id });
                    table.ForeignKey(
                        name: "fk_journal_entry_tags_journal_entries_journal_entry_id",
                        column: x => x.journal_entry_id,
                        principalTable: "journal_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_journal_entry_tags_tags_tag_id",
                        column: x => x.tag_id,
                        principalTable: "tags",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "evidences",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    journal_entry_id = table.Column<int>(type: "integer", nullable: true),
                    milestone_id = table.Column<int>(type: "integer", nullable: true),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    stored_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    storage_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    content_type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    file_size = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_evidences", x => x.id);
                    table.CheckConstraint("ck_evidences_content_type_not_empty", "length(btrim(content_type)) > 0");
                    table.CheckConstraint("ck_evidences_file_size_positive", "file_size > 0");
                    table.CheckConstraint("ck_evidences_original_file_name_not_empty", "length(btrim(original_file_name)) > 0");
                    table.CheckConstraint("ck_evidences_single_owner_xor", "(journal_entry_id IS NOT NULL AND milestone_id IS NULL) OR (journal_entry_id IS NULL AND milestone_id IS NOT NULL)");
                    table.CheckConstraint("ck_evidences_storage_path_private", "length(btrim(storage_path)) > 0 AND storage_path NOT ILIKE '%wwwroot%'");
                    table.CheckConstraint("ck_evidences_stored_file_name_not_empty", "length(btrim(stored_file_name)) > 0");
                    table.ForeignKey(
                        name: "fk_evidences_asp_net_users_uploaded_by_user_id",
                        column: x => x.uploaded_by_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_evidences_journal_entries_journal_entry_id",
                        column: x => x.journal_entry_id,
                        principalTable: "journal_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_evidences_milestones_milestone_id",
                        column: x => x.milestone_id,
                        principalTable: "milestones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "time_capsule_attachments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    time_capsule_id = table.Column<int>(type: "integer", nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    stored_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    storage_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    content_type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    file_size = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_time_capsule_attachments", x => x.id);
                    table.CheckConstraint("ck_time_capsule_attachments_content_type_not_empty", "length(btrim(content_type)) > 0");
                    table.CheckConstraint("ck_time_capsule_attachments_file_size_positive", "file_size > 0");
                    table.CheckConstraint("ck_time_capsule_attachments_original_file_name_not_empty", "length(btrim(original_file_name)) > 0");
                    table.CheckConstraint("ck_time_capsule_attachments_storage_path_private", "length(btrim(storage_path)) > 0 AND storage_path NOT ILIKE '%wwwroot%'");
                    table.CheckConstraint("ck_time_capsule_attachments_stored_file_name_not_empty", "length(btrim(stored_file_name)) > 0");
                    table.ForeignKey(
                        name: "fk_time_capsule_attachments_asp_net_users_uploaded_by_user_id",
                        column: x => x.uploaded_by_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_time_capsule_attachments_time_capsules_time_capsule_id",
                        column: x => x.time_capsule_id,
                        principalTable: "time_capsules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_asp_net_role_claims_role_id",
                table: "asp_net_role_claims",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "role_name_index",
                table: "asp_net_roles",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_asp_net_user_claims_user_id",
                table: "asp_net_user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_asp_net_user_logins_user_id",
                table: "asp_net_user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_asp_net_user_roles_role_id",
                table: "asp_net_user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "email_index",
                table: "asp_net_users",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "user_name_index",
                table: "asp_net_users",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_evidences_journal_entry_id",
                table: "evidences",
                column: "journal_entry_id",
                filter: "journal_entry_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_evidences_milestone_id",
                table: "evidences",
                column: "milestone_id",
                filter: "milestone_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_evidences_uploaded_by_user_id",
                table: "evidences",
                column: "uploaded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_evidences_stored_file_name",
                table: "evidences",
                column: "stored_file_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_goals_owner_id_status",
                table: "goals",
                columns: new[] { "owner_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_goals_shared_journey_id_status",
                table: "goals",
                columns: new[] { "shared_journey_id", "status" },
                filter: "shared_journey_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_invitations_invited_by_user_id",
                table: "invitations",
                column: "invited_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_invitations_invited_email",
                table: "invitations",
                column: "invited_email");

            migrationBuilder.CreateIndex(
                name: "ix_invitations_invited_user_id_status",
                table: "invitations",
                columns: new[] { "invited_user_id", "status" },
                filter: "invited_user_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_invitations_shared_journey_id_status",
                table: "invitations",
                columns: new[] { "shared_journey_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_invitations_pending_journey_email",
                table: "invitations",
                columns: new[] { "shared_journey_id", "invited_email" },
                unique: true,
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ux_invitations_token_hash",
                table: "invitations",
                column: "token_hash",
                unique: true,
                filter: "token_hash IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_journal_entries_goal_id",
                table: "journal_entries",
                column: "goal_id",
                filter: "goal_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_journal_entries_shared_journey_id_entry_date",
                table: "journal_entries",
                columns: new[] { "shared_journey_id", "entry_date" },
                descending: new[] { false, true },
                filter: "shared_journey_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_journal_entries_user_id_entry_date",
                table: "journal_entries",
                columns: new[] { "user_id", "entry_date" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ix_journal_entry_tags_tag_id",
                table: "journal_entry_tags",
                column: "tag_id");

            migrationBuilder.CreateIndex(
                name: "ix_milestones_goal_id_due_date",
                table: "milestones",
                columns: new[] { "goal_id", "due_date" });

            migrationBuilder.CreateIndex(
                name: "ix_milestones_goal_id_status",
                table: "milestones",
                columns: new[] { "goal_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_shared_journey_members_user_id",
                table: "shared_journey_members",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_shared_journey_members_journey_user",
                table: "shared_journey_members",
                columns: new[] { "shared_journey_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_shared_journey_members_single_owner",
                table: "shared_journey_members",
                column: "shared_journey_id",
                unique: true,
                filter: "role = 'Owner'");

            migrationBuilder.CreateIndex(
                name: "ix_shared_journeys_owner_id_is_archived",
                table: "shared_journeys",
                columns: new[] { "owner_id", "is_archived" });

            migrationBuilder.CreateIndex(
                name: "ux_tags_user_id_normalized_name",
                table: "tags",
                columns: new[] { "user_id", "normalized_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_time_capsule_attachments_time_capsule_id",
                table: "time_capsule_attachments",
                column: "time_capsule_id");

            migrationBuilder.CreateIndex(
                name: "ix_time_capsule_attachments_uploaded_by_user_id",
                table: "time_capsule_attachments",
                column: "uploaded_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_time_capsule_attachments_stored_file_name",
                table: "time_capsule_attachments",
                column: "stored_file_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_time_capsules_goal_id",
                table: "time_capsules",
                column: "goal_id",
                filter: "goal_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_time_capsules_sealed_opening_date",
                table: "time_capsules",
                column: "opening_date",
                filter: "status = 'Sealed'");

            migrationBuilder.CreateIndex(
                name: "ix_time_capsules_shared_journey_id_status",
                table: "time_capsules",
                columns: new[] { "shared_journey_id", "status" },
                filter: "shared_journey_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_time_capsules_user_id_status_opening_date",
                table: "time_capsules",
                columns: new[] { "user_id", "status", "opening_date" });

            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION fn_validate_goal_association()
                RETURNS trigger AS $$
                DECLARE
                    v_goal_owner_id uuid;
                    v_goal_journey_id integer;
                BEGIN
                    IF NEW.goal_id IS NULL THEN
                        RETURN NEW;
                    END IF;

                    SELECT owner_id, shared_journey_id
                      INTO v_goal_owner_id, v_goal_journey_id
                      FROM goals
                     WHERE id = NEW.goal_id;

                    IF NOT FOUND THEN
                        RAISE EXCEPTION 'Goal % does not exist.', NEW.goal_id;
                    END IF;

                    IF NEW.shared_journey_id IS DISTINCT FROM v_goal_journey_id THEN
                        RAISE EXCEPTION 'shared_journey_id (%) must match goal shared_journey_id (%) when goal_id (%) is set.',
                            NEW.shared_journey_id, v_goal_journey_id, NEW.goal_id;
                    END IF;

                    IF v_goal_journey_id IS NULL AND NEW.user_id <> v_goal_owner_id THEN
                        RAISE EXCEPTION 'Personal goal % belongs to owner %, not user %.',
                            NEW.goal_id, v_goal_owner_id, NEW.user_id;
                    END IF;

                    RETURN NEW;
                END;
                $$ LANGUAGE plpgsql;

                CREATE TRIGGER tr_journal_entries_validate_goal
                    BEFORE INSERT OR UPDATE OF goal_id, shared_journey_id, user_id
                    ON journal_entries
                    FOR EACH ROW
                    EXECUTE FUNCTION fn_validate_goal_association();

                CREATE TRIGGER tr_time_capsules_validate_goal
                    BEFORE INSERT OR UPDATE OF goal_id, shared_journey_id, user_id
                    ON time_capsules
                    FOR EACH ROW
                    EXECUTE FUNCTION fn_validate_goal_association();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS tr_time_capsules_validate_goal ON time_capsules;
                DROP TRIGGER IF EXISTS tr_journal_entries_validate_goal ON journal_entries;
                DROP FUNCTION IF EXISTS fn_validate_goal_association();
                """);
            migrationBuilder.DropTable(
                name: "asp_net_role_claims");

            migrationBuilder.DropTable(
                name: "asp_net_user_claims");

            migrationBuilder.DropTable(
                name: "asp_net_user_logins");

            migrationBuilder.DropTable(
                name: "asp_net_user_roles");

            migrationBuilder.DropTable(
                name: "asp_net_user_tokens");

            migrationBuilder.DropTable(
                name: "evidences");

            migrationBuilder.DropTable(
                name: "invitations");

            migrationBuilder.DropTable(
                name: "journal_entry_tags");

            migrationBuilder.DropTable(
                name: "shared_journey_members");

            migrationBuilder.DropTable(
                name: "time_capsule_attachments");

            migrationBuilder.DropTable(
                name: "asp_net_roles");

            migrationBuilder.DropTable(
                name: "milestones");

            migrationBuilder.DropTable(
                name: "journal_entries");

            migrationBuilder.DropTable(
                name: "tags");

            migrationBuilder.DropTable(
                name: "time_capsules");

            migrationBuilder.DropTable(
                name: "goals");

            migrationBuilder.DropTable(
                name: "shared_journeys");

            migrationBuilder.DropTable(
                name: "asp_net_users");
        }
    }
}
