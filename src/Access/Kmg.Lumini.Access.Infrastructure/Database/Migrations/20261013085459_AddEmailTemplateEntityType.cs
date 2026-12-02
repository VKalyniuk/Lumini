using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailTemplateEntityType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "access",
                table: "role_access",
                columns: new[] { "entity_type_access_id", "role_id", "access_type" },
                values: new object[] { 6, new Guid("b1000000-0000-0000-0000-000000000001"), 2 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "access",
                table: "role_access",
                keyColumns: new[] { "entity_type_access_id", "role_id" },
                keyValues: new object[] { 6, new Guid("b1000000-0000-0000-0000-000000000001") });
        }
    }
}
