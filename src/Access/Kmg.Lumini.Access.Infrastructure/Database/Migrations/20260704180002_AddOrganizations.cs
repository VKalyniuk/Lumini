using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organizations",
                schema: "access",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    level = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organizations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "organization_closure",
                schema: "access",
                columns: table => new
                {
                    ancestor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    descendant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    depth = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_closure", x => new { x.ancestor_id, x.descendant_id });
                    table.ForeignKey(
                        name: "fk_organization_closure_organizations_ancestor_id",
                        column: x => x.ancestor_id,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_organization_closure_organizations_descendant_id",
                        column: x => x.descendant_id,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "access",
                table: "organizations",
                columns: new[] { "id", "level", "name" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000001"), 1, "Platform" });

            migrationBuilder.InsertData(
                schema: "access",
                table: "organization_closure",
                columns: new[] { "ancestor_id", "descendant_id", "depth" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000001"), 0 });

            migrationBuilder.CreateIndex(
                name: "ix_organization_closure_ancestor_id",
                schema: "access",
                table: "organization_closure",
                column: "ancestor_id");

            migrationBuilder.CreateIndex(
                name: "ix_organization_closure_descendant_id",
                schema: "access",
                table: "organization_closure",
                column: "descendant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_closure",
                schema: "access");

            migrationBuilder.DropTable(
                name: "organizations",
                schema: "access");
        }
    }
}
