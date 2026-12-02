using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SessionTokenHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Every existing session was found by a cookie the BFF no longer reads, and none has
            // a token to hash, so none is reachable after this. Deleted rather than given a
            // placeholder hash, which the unique index would refuse for the second row anyway.
            // Everybody signed in signs in once more. Down restores the shape, not these rows.
            migrationBuilder.Sql("DELETE FROM bff.sessions;");

            migrationBuilder.AddColumn<byte[]>(
                name: "token_hash",
                schema: "bff",
                table: "sessions",
                type: "bytea",
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "ix_sessions_token_hash",
                schema: "bff",
                table: "sessions",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_sessions_token_hash",
                schema: "bff",
                table: "sessions");

            migrationBuilder.DropColumn(
                name: "token_hash",
                schema: "bff",
                table: "sessions");
        }
    }
}
