using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class SeedQuantLanguages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "access",
                table: "applications",
                keyColumn: "id",
                keyValue: new Guid("a2000000-0000-0000-0000-000000000002"),
                column: "settings",
                value: "{\"languages\":[\"en\",\"es\",\"uk\"]}");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "access",
                table: "applications",
                keyColumn: "id",
                keyValue: new Guid("a2000000-0000-0000-0000-000000000002"),
                column: "settings",
                value: "{}");
        }
    }
}
