using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Notifications.Infrastructure.Database.Migrations
{
    /// <summary>
    /// Email templates belong to an organization (spec 027): each row gets an id of its own and
    /// the organization it overrides for, unique by organization and kind.
    /// </summary>
    /// <remarks>
    /// Every existing row was a platform-wide override (spec 026) and becomes the Platform root's,
    /// so every email reads as it did the moment before. <c>Down</c> is reversible but lossy: the
    /// old shape holds one row per kind, so it keeps the root's rows and deletes every override
    /// below the root.
    /// </remarks>
    public partial class ScopeEmailTemplatesToOrganizations : Migration
    {
        private const string PlatformRootId = "00000000-0000-0000-0000-000000000001";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE notifications.email_templates ADD COLUMN id uuid;
                ALTER TABLE notifications.email_templates ADD COLUMN organization_id uuid;
                """);

            migrationBuilder.Sql(
                $"""
                UPDATE notifications.email_templates
                SET id = gen_random_uuid(), organization_id = '{PlatformRootId}';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE notifications.email_templates ALTER COLUMN id SET NOT NULL;
                ALTER TABLE notifications.email_templates ALTER COLUMN organization_id SET NOT NULL;
                """);

            migrationBuilder.DropPrimaryKey(
                name: "pk_email_templates",
                schema: "notifications",
                table: "email_templates");

            migrationBuilder.AddPrimaryKey(
                name: "pk_email_templates",
                schema: "notifications",
                table: "email_templates",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_email_templates_organization_id_kind",
                schema: "notifications",
                table: "email_templates",
                columns: new[] { "organization_id", "kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The old shape is one row per kind: only the root's overrides fit it.
            migrationBuilder.Sql(
                $"""
                DELETE FROM notifications.email_templates
                WHERE organization_id <> '{PlatformRootId}';
                """);

            migrationBuilder.DropIndex(
                name: "ix_email_templates_organization_id_kind",
                schema: "notifications",
                table: "email_templates");

            migrationBuilder.DropPrimaryKey(
                name: "pk_email_templates",
                schema: "notifications",
                table: "email_templates");

            migrationBuilder.DropColumn(
                name: "id",
                schema: "notifications",
                table: "email_templates");

            migrationBuilder.DropColumn(
                name: "organization_id",
                schema: "notifications",
                table: "email_templates");

            migrationBuilder.AddPrimaryKey(
                name: "pk_email_templates",
                schema: "notifications",
                table: "email_templates",
                column: "kind");
        }
    }
}
