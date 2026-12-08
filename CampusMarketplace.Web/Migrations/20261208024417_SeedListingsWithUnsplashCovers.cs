using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusMarketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class SeedListingsWithUnsplashCovers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalCoverImageUrl",
                table: "Listings",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            // Seed records have a dedicated owner with no login credentials.
            migrationBuilder.Sql("""
                INSERT INTO "AspNetUsers" (
                    "Id", "EmailConfirmed", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
                VALUES ('campusmarketplace-seeded-seller', FALSE, FALSE, FALSE, FALSE, 0);

                INSERT INTO "Listings" (
                    "OwnerId", "Name", "Description", "Price", "Category", "Condition", "Availability",
                    "CreatedAt", "UpdatedAt", "Version", "ExternalCoverImageUrl")
                SELECT 'campusmarketplace-seeded-seller', seed.name, seed.description, seed.price,
                    seed.category, 3, 1, CURRENT_TIMESTAMP - seed.age, CURRENT_TIMESTAMP - seed.age,
                    gen_random_uuid(), 'https://images.unsplash.com/photo-' || seed.photo || '?w=600'
                FROM (VALUES
                    ('Clean Code by Robert C. Martin', 'Paperback on writing and maintaining readable code. Illustrative photo.',
                        25.00, 1, INTERVAL '0 second', '1544947950-fa07a98d237f'),
                    ('Apple MacBook Air 13-inch', 'Laptop for coursework, browsing, and everyday study. Illustrative photo.',
                        350.00, 2, INTERVAL '1 second', '1496181133206-80ce9b88a853'),
                    ('Herschel Classic Backpack', 'Backpack for books and everyday campus essentials. Illustrative photo.',
                        18.00, 3, INTERVAL '2 seconds', '1553062407-98eeb64c6a62'),
                    ('Sony WH-1000XM4 Headphones', 'Wireless over-ear headphones for studying and listening. Illustrative photo.',
                        120.00, 2, INTERVAL '3 seconds', '1505740420928-5e560c06d30e'),
                    ('Casio fx-991EX ClassWiz Calculator', 'Scientific calculator for maths and engineering coursework. Illustrative photo.',
                        22.00, 2, INTERVAL '4 seconds', '1587145820266-a5951ee6f620'),
                    ('Oxford Campus A4 Notebook', 'A4 notebook for lecture notes, revision, and coursework. Illustrative photo.',
                        8.00, 3, INTERVAL '5 seconds', '1455390582262-044cdead277a'),
                    ('Logitech MK270 Wireless Keyboard and Mouse', 'Keyboard and mouse set for a laptop or desktop study setup. Illustrative photo.',
                        28.00, 2, INTERVAL '6 seconds', '1587829741301-dc798b83add3'),
                    ('Principles of Economics by N. Gregory Mankiw', 'Introductory textbook covering microeconomics and macroeconomics. Illustrative photo.',
                        20.00, 1, INTERVAL '7 seconds', '1543002588-bfa74002ed7e'),
                    ('Apple iPhone 13', 'Smartphone for messaging, campus apps, and everyday photography. Illustrative photo.',
                        250.00, 2, INTERVAL '8 seconds', '1511707171634-5f897ff02aa9'),
                    ('Canon EOS 2000D DSLR Camera', 'DSLR camera for a photography course or campus media project. Illustrative photo.',
                        230.00, 2, INTERVAL '9 seconds', '1516035069371-29a1b244cc32')
                ) AS seed(name, description, price, category, age, photo);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM "AspNetUsers" WHERE "Id" = 'campusmarketplace-seeded-seller';
                """);

            migrationBuilder.DropColumn(
                name: "ExternalCoverImageUrl",
                table: "Listings");
        }
    }
}
