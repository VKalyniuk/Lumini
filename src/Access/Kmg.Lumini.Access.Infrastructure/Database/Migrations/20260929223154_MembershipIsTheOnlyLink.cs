using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <summary>
    /// Membership becomes the only link between a user and the tree (spec 008): one membership
    /// per user and application, no Default, no home organization, and role assignments on the
    /// membership.
    /// </summary>
    /// <remarks>
    /// Generated in two parts - EF cannot diff seed data across a changed key - and ordered by
    /// hand, because the data has to be folded and copied between the schema steps. Every seed
    /// operation is placed explicitly. <see cref="Down"/> restores the schema, not the data:
    /// folded memberships and dropped assignments do not come back.
    /// </remarks>
    public partial class MembershipIsTheOnlyLink : Migration
    {
        private const string Administrator = "c1000000-0000-0000-0000-000000000001";
        private const string PlatformApplication = "a2000000-0000-0000-0000-000000000001";
        private const string Root = "00000000-0000-0000-0000-000000000001";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Fold memberships: one per user and application. The Default stays, else the
            //    earliest joined, ties by organization id; the seeded administrator always
            //    keeps their Platform membership at the root.
            migrationBuilder.Sql($"""
                DELETE FROM access.user_memberships AS membership
                USING (
                    SELECT user_id, application_id, organization_id,
                           ROW_NUMBER() OVER (
                               PARTITION BY user_id, application_id
                               ORDER BY
                                   CASE WHEN user_id = '{Administrator}'
                                         AND application_id = '{PlatformApplication}'
                                         AND organization_id = '{Root}' THEN 0 ELSE 1 END,
                                   CASE WHEN is_default THEN 0 ELSE 1 END,
                                   joined_at,
                                   organization_id) AS rank
                    FROM access.user_memberships) AS ranked
                WHERE membership.user_id = ranked.user_id
                  AND membership.application_id = ranked.application_id
                  AND membership.organization_id = ranked.organization_id
                  AND ranked.rank > 1;
                """);

            // 2. Guard: a user with no membership at all is one nobody can see or administer.
            //    Refuse, naming them, rather than invent an organization for them.
            migrationBuilder.Sql("""
                DO $$
                DECLARE orphans text;
                BEGIN
                    SELECT string_agg(u.id::text, ', ') INTO orphans
                    FROM access.users AS u
                    WHERE NOT EXISTS (SELECT 1 FROM access.user_memberships AS m WHERE m.user_id = u.id);

                    IF orphans IS NOT NULL THEN
                        RAISE EXCEPTION 'Users with no membership must be removed or given one before this migration: %', orphans;
                    END IF;
                END $$;
                """);

            // 3. Drop the Default.
            migrationBuilder.DropIndex(
                name: "ix_user_memberships_user_id_application_id_default",
                schema: "access",
                table: "user_memberships");

            migrationBuilder.DropColumn(
                name: "is_default",
                schema: "access",
                table: "user_memberships");

            // 4. Re-key user_memberships to (user_id, application_id), then re-seed the
            //    administrator's membership under its new key - before the assignments are
            //    copied onto it, so the delete cannot take them along.
            migrationBuilder.DropPrimaryKey(
                name: "pk_user_memberships",
                schema: "access",
                table: "user_memberships");

            migrationBuilder.AddPrimaryKey(
                name: "pk_user_memberships",
                schema: "access",
                table: "user_memberships",
                columns: new[] { "user_id", "application_id" });

            migrationBuilder.DeleteData(
                schema: "access",
                table: "user_memberships",
                keyColumns: new[] { "application_id", "organization_id", "user_id" },
                keyValues: new object[] { new Guid(PlatformApplication), new Guid(Root), new Guid(Administrator) });

            migrationBuilder.InsertData(
                schema: "access",
                table: "user_memberships",
                columns: new[] { "application_id", "user_id", "joined_at", "organization_id" },
                values: new object[] { new Guid(PlatformApplication), new Guid(Administrator), new DateTimeOffset(new DateTime(2026, 9, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid(Root) });

            // 5. Prepare user_roles. The old seeded assignment goes first, keyed on the old
            //    columns: placed later, it would match the new row on those two and delete it.
            migrationBuilder.DeleteData(
                schema: "access",
                table: "user_roles",
                keyColumns: new[] { "role_id", "user_id" },
                keyValues: new object[] { new Guid("b1000000-0000-0000-0000-000000000001"), new Guid(Administrator) });

            migrationBuilder.DropPrimaryKey(
                name: "pk_user_roles",
                schema: "access",
                table: "user_roles");

            migrationBuilder.AddColumn<Guid>(
                name: "application_id",
                schema: "access",
                table: "user_roles",
                type: "uuid",
                nullable: true);

            // 6. Copy each assignment onto every membership of its user whose organization is
            //    on the role's line - the role's own, one above it, or one below it - then drop
            //    the originals, and with them any assignment that fits no membership.
            migrationBuilder.Sql("""
                INSERT INTO access.user_roles (user_id, application_id, role_id)
                SELECT DISTINCT assignment.user_id, membership.application_id, assignment.role_id
                FROM access.user_roles AS assignment
                JOIN access.roles AS role ON role.id = assignment.role_id
                JOIN access.user_memberships AS membership ON membership.user_id = assignment.user_id
                WHERE assignment.application_id IS NULL
                  AND EXISTS (
                      SELECT 1 FROM access.organization_closure AS closure
                      WHERE (closure.ancestor_id = role.organization_id AND closure.descendant_id = membership.organization_id)
                         OR (closure.ancestor_id = membership.organization_id AND closure.descendant_id = role.organization_id));

                DELETE FROM access.user_roles WHERE application_id IS NULL;
                """);

            // 7. Finish user_roles: the column required, the new key, the cascade from the
            //    membership, and the administrator's assignment on their Platform membership.
            migrationBuilder.AlterColumn<Guid>(
                name: "application_id",
                schema: "access",
                table: "user_roles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "pk_user_roles",
                schema: "access",
                table: "user_roles",
                columns: new[] { "user_id", "application_id", "role_id" });

            migrationBuilder.AddForeignKey(
                name: "fk_user_roles_user_memberships_user_id_application_id",
                schema: "access",
                table: "user_roles",
                columns: new[] { "user_id", "application_id" },
                principalSchema: "access",
                principalTable: "user_memberships",
                principalColumns: new[] { "user_id", "application_id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.InsertData(
                schema: "access",
                table: "user_roles",
                columns: new[] { "application_id", "role_id", "user_id" },
                values: new object[] { new Guid(PlatformApplication), new Guid("b1000000-0000-0000-0000-000000000001"), new Guid(Administrator) });

            // 8. Drop the home organization. EF generates no seed operation for the
            //    administrator's users row: dropping the column is all there is.
            migrationBuilder.DropForeignKey(
                name: "fk_users_organizations_organization_id",
                schema: "access",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_users_organization_id",
                schema: "access",
                table: "users");

            migrationBuilder.DropColumn(
                name: "organization_id",
                schema: "access",
                table: "users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. The new seeded assignment. Its key column is gone from the model this reverts
            //    to, so the column types are given.
            migrationBuilder.DeleteData(
                schema: "access",
                table: "user_roles",
                keyColumns: new[] { "application_id", "role_id", "user_id" },
                keyColumnTypes: new[] { "uuid", "uuid", "uuid" },
                keyValues: new object[] { new Guid(PlatformApplication), new Guid("b1000000-0000-0000-0000-000000000001"), new Guid(Administrator) });

            // 2. The cascade from memberships, which would block re-keying them back.
            migrationBuilder.DropForeignKey(
                name: "fk_user_roles_user_memberships_user_id_application_id",
                schema: "access",
                table: "user_roles");

            // 3. One assignment per user and role again: de-duplicate, then the old key.
            migrationBuilder.Sql("""
                DELETE FROM access.user_roles AS assignment
                USING (
                    SELECT user_id, application_id, role_id,
                           ROW_NUMBER() OVER (PARTITION BY user_id, role_id ORDER BY application_id) AS rank
                    FROM access.user_roles) AS ranked
                WHERE assignment.user_id = ranked.user_id
                  AND assignment.application_id = ranked.application_id
                  AND assignment.role_id = ranked.role_id
                  AND ranked.rank > 1;
                """);

            migrationBuilder.DropPrimaryKey(
                name: "pk_user_roles",
                schema: "access",
                table: "user_roles");

            migrationBuilder.DropColumn(
                name: "application_id",
                schema: "access",
                table: "user_roles");

            migrationBuilder.AddPrimaryKey(
                name: "pk_user_roles",
                schema: "access",
                table: "user_roles",
                columns: new[] { "user_id", "role_id" });

            // 4. The old seeded assignment - which de-duplication may already have kept.
            migrationBuilder.Sql($"""
                INSERT INTO access.user_roles (user_id, role_id)
                VALUES ('{Administrator}', 'b1000000-0000-0000-0000-000000000001')
                ON CONFLICT DO NOTHING;
                """);

            // 5. The home organization: the Platform membership's, else the earliest.
            migrationBuilder.AddColumn<Guid>(
                name: "organization_id",
                schema: "access",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql($"""
                UPDATE access.users AS u
                SET organization_id = (
                    SELECT membership.organization_id
                    FROM access.user_memberships AS membership
                    WHERE membership.user_id = u.id
                    ORDER BY CASE WHEN membership.application_id = '{PlatformApplication}' THEN 0 ELSE 1 END,
                             membership.joined_at,
                             membership.organization_id
                    LIMIT 1);
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "organization_id",
                schema: "access",
                table: "users",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.UpdateData(
                schema: "access",
                table: "users",
                keyColumn: "id",
                keyValue: new Guid(Administrator),
                column: "organization_id",
                value: new Guid(Root));

            migrationBuilder.CreateIndex(
                name: "ix_users_organization_id",
                schema: "access",
                table: "users",
                column: "organization_id");

            migrationBuilder.AddForeignKey(
                name: "fk_users_organizations_organization_id",
                schema: "access",
                table: "users",
                column: "organization_id",
                principalSchema: "access",
                principalTable: "organizations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // 6. The Default and the old membership key: every remaining membership is the only
            //    one in its application, so each is its application's Default.
            migrationBuilder.AddColumn<bool>(
                name: "is_default",
                schema: "access",
                table: "user_memberships",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE access.user_memberships SET is_default = true;");

            migrationBuilder.DropPrimaryKey(
                name: "pk_user_memberships",
                schema: "access",
                table: "user_memberships");

            migrationBuilder.AddPrimaryKey(
                name: "pk_user_memberships",
                schema: "access",
                table: "user_memberships",
                columns: new[] { "user_id", "application_id", "organization_id" });

            migrationBuilder.CreateIndex(
                name: "ix_user_memberships_user_id_application_id_default",
                schema: "access",
                table: "user_memberships",
                columns: new[] { "user_id", "application_id" },
                unique: true,
                filter: "is_default");

            migrationBuilder.DeleteData(
                schema: "access",
                table: "user_memberships",
                keyColumns: new[] { "application_id", "user_id" },
                keyValues: new object[] { new Guid(PlatformApplication), new Guid(Administrator) });

            migrationBuilder.InsertData(
                schema: "access",
                table: "user_memberships",
                columns: new[] { "application_id", "organization_id", "user_id", "is_default", "joined_at" },
                values: new object[] { new Guid(PlatformApplication), new Guid(Root), new Guid(Administrator), true, new DateTimeOffset(new DateTime(2026, 9, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });

            // 7. Folded memberships and dropped assignments are not restored.
        }
    }
}
