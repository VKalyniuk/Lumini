using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddUserLastActiveOrganizations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "user_last_active_organizations",
                schema: "access",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_last_active_organizations", x => new { x.user_id, x.application_id });
                    table.ForeignKey(
                        name: "fk_user_last_active_organizations_applications_application_id",
                        column: x => x.application_id,
                        principalSchema: "access",
                        principalTable: "applications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_last_active_organizations_organizations_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "access",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_last_active_organizations_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "access",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_user_last_active_organizations_application_id",
                schema: "access",
                table: "user_last_active_organizations",
                column: "application_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_last_active_organizations_organization_id",
                schema: "access",
                table: "user_last_active_organizations",
                column: "organization_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_last_active_organizations",
                schema: "access");
        }
    }
}
