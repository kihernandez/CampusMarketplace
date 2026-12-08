using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMarketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class ImportLegacyProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LegacyProductId",
                table: "Listings",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Listings_LegacyProductId",
                table: "Listings",
                column: "LegacyProductId",
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO "AspNetUsers" (
                    "Id", "EmailConfirmed", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
                VALUES ('campusmarketplace-seeded-seller', FALSE, FALSE, FALSE, FALSE, 0)
                ON CONFLICT ("Id") DO NOTHING;

                WITH normalized AS (
                    SELECT p."Id" AS product_id, btrim(p."Name") AS name,
                        btrim(p."Description") AS description, round(p."Price", 2) AS price,
                        p."CreatedAt" AS created_at,
                        COALESCE(seller."Id", 'campusmarketplace-seeded-seller') AS owner_id,
                        CASE lower(btrim(p."Category"))
                            WHEN 'books' THEN 1
                            WHEN 'textbooks' THEN 1
                            WHEN 'electronics' THEN 2
                            WHEN 'accessories' THEN 3
                            WHEN 'furniture' THEN 4
                            ELSE 5
                        END AS category,
                        CASE
                            WHEN length(btrim(p."ImageUrl")) <= 2048 AND (
                                btrim(p."ImageUrl") ~* '^https://[^[:space:]/?#@]+([/?#][^[:space:]]*)?$'
                                OR btrim(p."ImageUrl") ~ '^/uploads/[A-Za-z0-9_-]+[.](jpg|jpeg|png|webp)$')
                            THEN btrim(p."ImageUrl")
                        END AS image_url
                    FROM "Products" p
                    LEFT JOIN "AspNetUsers" seller ON seller."Id" = p."SellerId"
                ),
                products AS (
                    SELECT DISTINCT ON (owner_id, lower(name), lower(description), price, category) *
                    FROM normalized
                    ORDER BY owner_id, lower(name), lower(description), price, category,
                        (image_url IS NOT NULL) DESC, created_at, product_id
                ),
                imported AS (
                    INSERT INTO "Listings" (
                        "LegacyProductId", "OwnerId", "Name", "Description", "Price", "Category",
                        "Condition", "Availability", "CreatedAt", "UpdatedAt", "Version")
                    SELECT p.product_id, p.owner_id, p.name, p.description, p.price, p.category,
                        6, 1, p.created_at, p.created_at, gen_random_uuid()
                    FROM products p
                    WHERE NOT EXISTS (
                        SELECT 1 FROM "Listings" l
                        WHERE l."OwnerId" = p.owner_id
                          AND lower(btrim(l."Name")) = lower(p.name)
                          AND lower(btrim(l."Description")) = lower(p.description)
                          AND l."Price" = p.price
                          AND l."Category" = p.category)
                    ON CONFLICT ("LegacyProductId") DO NOTHING
                    RETURNING "Id", "LegacyProductId"
                )
                INSERT INTO "ListingImages" ("ListingId", "Position", "ExternalUrl")
                SELECT i."Id", 0, p.image_url
                FROM imported i
                JOIN products p ON p.product_id = i."LegacyProductId"
                WHERE p.image_url IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Imported listings may have since been edited or sold, so keep them on rollback.
            migrationBuilder.DropIndex(
                name: "IX_Listings_LegacyProductId",
                table: "Listings");

            migrationBuilder.DropColumn(
                name: "LegacyProductId",
                table: "Listings");
        }
    }
}
