using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CampusMarketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddListingGallery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_ListingImages",
                table: "ListingImages");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "ListingImages",
                type: "integer",
                nullable: false)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddColumn<int>(
                name: "Position",
                table: "ListingImages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_ListingImages",
                table: "ListingImages",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_ListingImages_ListingId_Position",
                table: "ListingImages",
                columns: new[] { "ListingId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "ListingImages" WHERE "Position" > 0;
                """);

            migrationBuilder.DropPrimaryKey(
                name: "PK_ListingImages",
                table: "ListingImages");

            migrationBuilder.DropIndex(
                name: "IX_ListingImages_ListingId_Position",
                table: "ListingImages");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "ListingImages");

            migrationBuilder.DropColumn(
                name: "Position",
                table: "ListingImages");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ListingImages",
                table: "ListingImages",
                column: "ListingId");
        }
    }
}
