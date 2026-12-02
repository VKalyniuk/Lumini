using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Kmg.Lumini.Access.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddLeadGenApplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "access",
                table: "organizations",
                columns: new[] { "id", "level", "name" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000003"), 2, "LeadGen Platform" });

            migrationBuilder.InsertData(
                schema: "access",
                table: "applications",
                columns: new[] { "id", "name", "organization_id", "settings", "type_id" },
                values: new object[] { new Guid("a2000000-0000-0000-0000-000000000003"), "LeadGen", new Guid("00000000-0000-0000-0000-000000000003"), "{}", new Guid("a1000000-0000-0000-0000-000000000003") });

            migrationBuilder.InsertData(
                schema: "access",
                table: "organization_closure",
                columns: new[] { "ancestor_id", "descendant_id", "depth" },
                values: new object[,]
                {
                    { new Guid("00000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000003"), 1 },
                    { new Guid("00000000-0000-0000-0000-000000000003"), new Guid("00000000-0000-0000-0000-000000000003"), 0 }
                });

            migrationBuilder.InsertData(
                schema: "access",
                table: "roles",
                columns: new[] { "id", "name", "organization_id" },
                values: new object[] { new Guid("b1000000-0000-0000-0000-000000000003"), "LeadGen Admin", new Guid("00000000-0000-0000-0000-000000000003") });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "access",
                table: "applications",
                keyColumn: "id",
                keyValue: new Guid("a2000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                schema: "access",
                table: "organization_closure",
                keyColumns: new[] { "ancestor_id", "descendant_id" },
                keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000003") });

            migrationBuilder.DeleteData(
                schema: "access",
                table: "organization_closure",
                keyColumns: new[] { "ancestor_id", "descendant_id" },
                keyValues: new object[] { new Guid("00000000-0000-0000-0000-000000000003"), new Guid("00000000-0000-0000-0000-000000000003") });

            migrationBuilder.DeleteData(
                schema: "access",
                table: "roles",
                keyColumn: "id",
                keyValue: new Guid("b1000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                schema: "access",
                table: "organizations",
                keyColumn: "id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000003"));
        }
    }
}
