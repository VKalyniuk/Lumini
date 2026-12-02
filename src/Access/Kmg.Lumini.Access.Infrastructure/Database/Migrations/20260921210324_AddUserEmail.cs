using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <summary>
    /// Adds the sign-in handle: <c>users.email</c>, required and unique across the platform.
    /// </summary>
    /// <remarks>
    /// Hand-written in three steps rather than left as scaffolded. The scaffolded version
    /// adds a non-nullable column with an empty default and then creates the unique index,
    /// which succeeds only where at most one user row exists: on any database with two, both
    /// get <c>''</c> and the index fails. So: add it nullable, give every row a value it
    /// alone holds, then tighten the column and index it.
    ///
    /// Rows other than the seeded administrator get <c>{id}@invalid.local</c> - unique by
    /// construction, and deliberately not an address anybody can sign in with, because
    /// nobody can know what a pre-existing user's address should have been. Those accounts
    /// are reached the way this spec's administrative path works: somebody with
    /// <c>User</c> / <c>Write</c> reads the address off the user list and sets a password.
    /// </remarks>
    public partial class AddUserEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "email",
                schema: "access",
                table: "users",
                type: "character varying(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "access",
                table: "users",
                keyColumn: "id",
                keyValue: new Guid("c1000000-0000-0000-0000-000000000001"),
                column: "email",
                value: "admin@lumini.local");

            migrationBuilder.Sql(
                """
                UPDATE access.users
                SET email = id::text || '@invalid.local'
                WHERE email IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "email",
                schema: "access",
                table: "users",
                type: "character varying(320)",
                maxLength: 320,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(320)",
                oldMaxLength: 320,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_email",
                schema: "access",
                table: "users",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_users_email",
                schema: "access",
                table: "users");

            migrationBuilder.DropColumn(
                name: "email",
                schema: "access",
                table: "users");
        }
    }
}
