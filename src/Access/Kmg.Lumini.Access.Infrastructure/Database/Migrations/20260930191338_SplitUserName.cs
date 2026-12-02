using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class SplitUserName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. The old name becomes the first name in place, so no row is ever without one.
            migrationBuilder.RenameColumn(
                name: "name",
                schema: "access",
                table: "users",
                newName: "first_name");

            migrationBuilder.AddColumn<string>(
                name: "last_name",
                schema: "access",
                table: "users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            // 2. Split what was one name: the last word becomes the last name, everything before
            //    it the first name. A name of one word stays whole in the first name, with no
            //    last name. Both right-hand sides read the row as it was before this statement.
            migrationBuilder.Sql("""
                UPDATE access.users
                SET last_name = regexp_replace(first_name, '^.*\s', ''),
                    first_name = regexp_replace(first_name, '\s+\S+$', '')
                WHERE first_name ~ '\s';
                """);

            migrationBuilder.UpdateData(
                schema: "access",
                table: "users",
                keyColumn: "id",
                keyValue: new Guid("c1000000-0000-0000-0000-000000000001"),
                columns: new[] { "first_name", "last_name" },
                values: new object[] { "Platform", "Administrator" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Join the two names back into one before the last name goes.
            migrationBuilder.Sql("""
                UPDATE access.users
                SET first_name = first_name || ' ' || last_name
                WHERE last_name IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "last_name",
                schema: "access",
                table: "users");

            migrationBuilder.RenameColumn(
                name: "first_name",
                schema: "access",
                table: "users",
                newName: "name");

            migrationBuilder.UpdateData(
                schema: "access",
                table: "users",
                keyColumn: "id",
                keyValue: new Guid("c1000000-0000-0000-0000-000000000001"),
                column: "name",
                value: "Platform Administrator");
        }
    }
}
