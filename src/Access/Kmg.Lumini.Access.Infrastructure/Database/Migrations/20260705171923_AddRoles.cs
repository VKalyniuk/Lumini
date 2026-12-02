using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "roles",
                schema: "access",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_roles_organizations_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_access",
                schema: "access",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_type_access_id = table.Column<int>(type: "integer", nullable: false),
                    access_type = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_access", x => new { x.role_id, x.entity_type_access_id });
                    table.ForeignKey(
                        name: "fk_role_access_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "access",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "access",
                table: "roles",
                columns: new[] { "id", "name", "organization_id" },
                values: new object[] { new Guid("b1000000-0000-0000-0000-000000000001"), "Platform Admin", new Guid("00000000-0000-0000-0000-000000000001") });

            migrationBuilder.InsertData(
                schema: "access",
                table: "role_access",
                columns: new[] { "entity_type_access_id", "role_id", "access_type" },
                values: new object[,]
                {
                    { 1, new Guid("b1000000-0000-0000-0000-000000000001"), 2 },
                    { 2, new Guid("b1000000-0000-0000-0000-000000000001"), 2 },
                    { 3, new Guid("b1000000-0000-0000-0000-000000000001"), 2 },
                    { 4, new Guid("b1000000-0000-0000-0000-000000000001"), 2 }
                });

            migrationBuilder.CreateIndex(
                name: "ix_roles_organization_id",
                schema: "access",
                table: "roles",
                column: "organization_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "role_access",
                schema: "access");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "access");
        }
    }
}
