using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddUserMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "version",
                schema: "access",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "user_memberships",
                schema: "access",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    joined_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_memberships", x => new { x.user_id, x.application_id, x.organization_id });
                    table.ForeignKey(
                        name: "fk_user_memberships_applications_application_id",
                        column: x => x.application_id,
                        principalSchema: "access",
                        principalTable: "applications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_memberships_organizations_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_memberships_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "access",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "access",
                table: "user_memberships",
                columns: new[] { "application_id", "organization_id", "user_id", "is_default", "joined_at" },
                values: new object[] { new Guid("a2000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000001"), new Guid("c1000000-0000-0000-0000-000000000001"), true, new DateTimeOffset(new DateTime(2026, 9, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            // Every existing user could sign in to the Platform before memberships existed, and
            // sign-in now requires one. Without this backfill every one of them is locked out on
            // deploy. The seeded administrator already has theirs from the seed row above.
            migrationBuilder.Sql("""
                INSERT INTO access.user_memberships (user_id, application_id, organization_id, is_default, joined_at)
                SELECT u.id, 'a2000000-0000-0000-0000-000000000001'::uuid, u.organization_id, TRUE, now()
                FROM access.users AS u
                WHERE u.id <> 'c1000000-0000-0000-0000-000000000001'::uuid;
                """);

            migrationBuilder.UpdateData(
                schema: "access",
                table: "users",
                keyColumn: "id",
                keyValue: new Guid("c1000000-0000-0000-0000-000000000001"),
                column: "version",
                value: 0);

            migrationBuilder.CreateIndex(
                name: "ix_user_memberships_application_id",
                schema: "access",
                table: "user_memberships",
                column: "application_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_memberships_organization_id",
                schema: "access",
                table: "user_memberships",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_memberships_user_id_application_id_default",
                schema: "access",
                table: "user_memberships",
                columns: new[] { "user_id", "application_id" },
                unique: true,
                filter: "is_default");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_memberships",
                schema: "access");

            migrationBuilder.DropColumn(
                name: "version",
                schema: "access",
                table: "users");
        }
    }
}
