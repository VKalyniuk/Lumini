using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class FixOrganizationClosureAncestorDeleteBehavior : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_organization_closure_organizations_ancestor_id",
                schema: "access",
                table: "organization_closure");

            migrationBuilder.AddForeignKey(
                name: "fk_organization_closure_organizations_ancestor_id",
                schema: "access",
                table: "organization_closure",
                column: "ancestor_id",
                principalSchema: "access",
                principalTable: "organizations",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_organization_closure_organizations_ancestor_id",
                schema: "access",
                table: "organization_closure");

            migrationBuilder.AddForeignKey(
                name: "fk_organization_closure_organizations_ancestor_id",
                schema: "access",
                table: "organization_closure",
                column: "ancestor_id",
                principalSchema: "access",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
