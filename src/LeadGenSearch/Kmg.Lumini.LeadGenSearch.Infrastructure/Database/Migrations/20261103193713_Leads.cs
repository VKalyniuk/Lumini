using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class Leads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "business_identities",
                schema: "leadgensearch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    source_place_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_business_identities", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "leads",
                schema: "leadgensearch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    business_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_search_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_leads", x => x.id);
                    table.ForeignKey(
                        name: "fk_leads_business_identities_business_id",
                        column: x => x.business_id,
                        principalSchema: "leadgensearch",
                        principalTable: "business_identities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_leads_searches_source_search_id",
                        column: x => x.source_search_id,
                        principalSchema: "leadgensearch",
                        principalTable: "searches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_business_identities_source_source_place_id",
                schema: "leadgensearch",
                table: "business_identities",
                columns: new[] { "source", "source_place_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_leads_business_id",
                schema: "leadgensearch",
                table: "leads",
                column: "business_id");

            migrationBuilder.CreateIndex(
                name: "ix_leads_organization_id_business_id",
                schema: "leadgensearch",
                table: "leads",
                columns: new[] { "organization_id", "business_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_leads_organization_id_created_at_id",
                schema: "leadgensearch",
                table: "leads",
                columns: new[] { "organization_id", "created_at", "id" },
                descending: new[] { false, true, false });

            migrationBuilder.CreateIndex(
                name: "ix_leads_source_search_id",
                schema: "leadgensearch",
                table: "leads",
                column: "source_search_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "leads",
                schema: "leadgensearch");

            migrationBuilder.DropTable(
                name: "business_identities",
                schema: "leadgensearch");
        }
    }
}
