using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIdentitiesAndRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing users are deleted, deliberately and destructively.
            //
            // A user now needs an organization and at least one identity, and existing rows
            // have neither. There is nothing to backfill from: inventing an organization
            // would put people in a branch of the tree nobody chose, and a user with no
            // identity is an account nobody can ever sign in to — clutter that looks like
            // data. Dev is the only deployed environment and its rows are test data.
            //
            // Reverting this migration restores the schema, not the rows.
            migrationBuilder.Sql("DELETE FROM access.users;");

            // No defaultValue: the table is empty by the line above, so every row that ever
            // lands here carries a real organization. A default here would be a landmine —
            // an id that satisfies "not null" while pointing at no organization at all.
            migrationBuilder.AddColumn<Guid>(
                name: "organization_id",
                schema: "access",
                table: "users",
                type: "uuid",
                nullable: false);

            migrationBuilder.CreateTable(
                name: "user_identities",
                schema: "access",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    issuer = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    subject = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_identities", x => new { x.user_id, x.issuer, x.subject });
                    table.ForeignKey(
                        name: "fk_user_identities_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "access",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                schema: "access",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "access",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "access",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "access",
                table: "users",
                columns: new[] { "id", "name", "organization_id" },
                values: new object[] { new Guid("c1000000-0000-0000-0000-000000000001"), "Platform Administrator", new Guid("00000000-0000-0000-0000-000000000001") });

            migrationBuilder.InsertData(
                schema: "access",
                table: "user_identities",
                columns: new[] { "issuer", "subject", "user_id" },
                values: new object[] { "lumini:local", "c1000000-0000-0000-0000-000000000001", new Guid("c1000000-0000-0000-0000-000000000001") });

            migrationBuilder.InsertData(
                schema: "access",
                table: "user_roles",
                columns: new[] { "role_id", "user_id" },
                values: new object[] { new Guid("b1000000-0000-0000-0000-000000000001"), new Guid("c1000000-0000-0000-0000-000000000001") });

            migrationBuilder.CreateIndex(
                name: "ix_users_organization_id",
                schema: "access",
                table: "users",
                column: "organization_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_identities_issuer_subject",
                schema: "access",
                table: "user_identities",
                columns: new[] { "issuer", "subject" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_id",
                schema: "access",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.AddForeignKey(
                name: "fk_users_organizations_organization_id",
                schema: "access",
                table: "users",
                column: "organization_id",
                principalSchema: "access",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_users_organizations_organization_id",
                schema: "access",
                table: "users");

            migrationBuilder.DropTable(
                name: "user_identities",
                schema: "access");

            migrationBuilder.DropTable(
                name: "user_roles",
                schema: "access");

            migrationBuilder.DropIndex(
                name: "ix_users_organization_id",
                schema: "access",
                table: "users");

            migrationBuilder.DeleteData(
                schema: "access",
                table: "users",
                keyColumn: "id",
                keyValue: new Guid("c1000000-0000-0000-0000-000000000001"));

            migrationBuilder.DropColumn(
                name: "organization_id",
                schema: "access",
                table: "users");
        }
    }
}
