using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TimeCapsule.Migrations
{
    /// <inheritdoc />
    public partial class AddMemoryBooksAndImageAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "memory_book_id",
                table: "journal_entries",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "profile_cover_image_id",
                table: "asp_net_users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "profile_photo_image_id",
                table: "asp_net_users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "public_bio",
                table: "asp_net_users",
                type: "character varying(280)",
                maxLength: 280,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "public_profile_enabled",
                table: "asp_net_users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "public_slug",
                table: "asp_net_users",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "image_assets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    content = table.Column<byte[]>(type: "bytea", nullable: false),
                    mime_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    extension = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    width = table.Column<int>(type: "integer", nullable: false),
                    height = table.Column<int>(type: "integer", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_image_assets", x => x.id);
                    table.CheckConstraint("ck_image_assets_dimensions", "width > 0 AND height > 0");
                    table.CheckConstraint("ck_image_assets_extension", "extension = 'webp'");
                    table.CheckConstraint("ck_image_assets_max_dimensions", "width <= 4096 AND height <= 4096");
                    table.CheckConstraint("ck_image_assets_mime_type", "mime_type = 'image/webp'");
                    table.CheckConstraint("ck_image_assets_size", "size_bytes > 0 AND size_bytes <= 5242880");
                    table.ForeignKey(
                        name: "fk_image_assets_asp_net_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "memory_books",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    cover_image_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_memory_books", x => x.id);
                    table.CheckConstraint("ck_memory_books_status", "status IN ('Active', 'Archived')");
                    table.CheckConstraint("ck_memory_books_title", "length(btrim(title)) BETWEEN 2 AND 150");
                    table.CheckConstraint("ck_memory_books_updated", "updated_at >= created_at");
                    table.ForeignKey(
                        name: "fk_memory_books_asp_net_users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_memory_books_image_assets_cover_image_id",
                        column: x => x.cover_image_id,
                        principalTable: "image_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_journal_entries_memory_book_id",
                table: "journal_entries",
                column: "memory_book_id");

            migrationBuilder.CreateIndex(
                name: "ix_asp_net_users_profile_cover_image_id",
                table: "asp_net_users",
                column: "profile_cover_image_id");

            migrationBuilder.CreateIndex(
                name: "ix_asp_net_users_profile_photo_image_id",
                table: "asp_net_users",
                column: "profile_photo_image_id");

            migrationBuilder.CreateIndex(
                name: "ux_asp_net_users_public_slug",
                table: "asp_net_users",
                column: "public_slug",
                unique: true,
                filter: "public_slug IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_image_assets_owner_kind_uploaded",
                table: "image_assets",
                columns: new[] { "owner_user_id", "kind", "uploaded_at" });

            migrationBuilder.CreateIndex(
                name: "ix_memory_books_cover_image_id",
                table: "memory_books",
                column: "cover_image_id");

            migrationBuilder.CreateIndex(
                name: "ix_memory_books_owner_status",
                table: "memory_books",
                columns: new[] { "owner_id", "status" });

            migrationBuilder.AddForeignKey(
                name: "fk_asp_net_users_image_assets_profile_cover_image_id",
                table: "asp_net_users",
                column: "profile_cover_image_id",
                principalTable: "image_assets",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_asp_net_users_image_assets_profile_photo_image_id",
                table: "asp_net_users",
                column: "profile_photo_image_id",
                principalTable: "image_assets",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_journal_entries_memory_books_memory_book_id",
                table: "journal_entries",
                column: "memory_book_id",
                principalTable: "memory_books",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_asp_net_users_image_assets_profile_cover_image_id",
                table: "asp_net_users");

            migrationBuilder.DropForeignKey(
                name: "fk_asp_net_users_image_assets_profile_photo_image_id",
                table: "asp_net_users");

            migrationBuilder.DropForeignKey(
                name: "fk_journal_entries_memory_books_memory_book_id",
                table: "journal_entries");

            migrationBuilder.DropTable(
                name: "memory_books");

            migrationBuilder.DropTable(
                name: "image_assets");

            migrationBuilder.DropIndex(
                name: "ix_journal_entries_memory_book_id",
                table: "journal_entries");

            migrationBuilder.DropIndex(
                name: "ix_asp_net_users_profile_cover_image_id",
                table: "asp_net_users");

            migrationBuilder.DropIndex(
                name: "ix_asp_net_users_profile_photo_image_id",
                table: "asp_net_users");

            migrationBuilder.DropIndex(
                name: "ux_asp_net_users_public_slug",
                table: "asp_net_users");

            migrationBuilder.DropColumn(
                name: "memory_book_id",
                table: "journal_entries");

            migrationBuilder.DropColumn(
                name: "profile_cover_image_id",
                table: "asp_net_users");

            migrationBuilder.DropColumn(
                name: "profile_photo_image_id",
                table: "asp_net_users");

            migrationBuilder.DropColumn(
                name: "public_bio",
                table: "asp_net_users");

            migrationBuilder.DropColumn(
                name: "public_profile_enabled",
                table: "asp_net_users");

            migrationBuilder.DropColumn(
                name: "public_slug",
                table: "asp_net_users");
        }
    }
}
