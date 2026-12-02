using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddSearchEntityType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "access",
                table: "role_access",
                columns: new[] { "entity_type_access_id", "role_id", "access_type" },
                values: new object[,]
                {
                    { 7, new Guid("b1000000-0000-0000-0000-000000000001"), 2 },
                    { 7, new Guid("b1000000-0000-0000-0000-000000000003"), 2 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "access",
                table: "role_access",
                keyColumns: new[] { "entity_type_access_id", "role_id" },
                keyValues: new object[] { 7, new Guid("b1000000-0000-0000-0000-000000000001") });

            migrationBuilder.DeleteData(
                schema: "access",
                table: "role_access",
                keyColumns: new[] { "entity_type_access_id", "role_id" },
                keyValues: new object[] { 7, new Guid("b1000000-0000-0000-0000-000000000003") });
        }
    }
}
