using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CampusMarketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class SeedInitialProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Category", "CreatedAt", "Description", "ImageUrl", "Name", "Price" },
                values: new object[,]
                {
                    { 1, "Textbooks", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Programming and software development study book.", "https://images.unsplash.com/photo-1544947950-fa07a98d237f?w=600", "Programming Textbook", 25.00m },
                    { 2, "Electronics", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Reliable laptop suitable for student assignments.", "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?w=600", "Laptop Computer", 350.00m },
                    { 3, "Accessories", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Spacious backpack for books and everyday essentials.", "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?w=600", "Student Backpack", 18.00m },
                    { 4, "Electronics", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Comfortable headphones for studying and listening.", "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600", "Wireless Headphones", 30.00m },
                    { 5, "Electronics", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Useful calculator for mathematics and science students.", "https://images.unsplash.com/photo-1587145820266-a5951ee6f620?w=600", "Scientific Calculator", 22.00m },
                    { 6, "Accessories", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Essential stationery supplies for everyday study.", "https://images.unsplash.com/photo-1455390582262-044cdead277a?w=600", "Study Stationery Set", 15.00m },
                    { 7, "Electronics", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Computer accessories for studying and productivity.", "https://images.unsplash.com/photo-1587829741301-dc798b83add3?w=600", "Keyboard and Mouse", 28.00m },
                    { 8, "Textbooks", new DateTime(2026, 12, 4, 0, 0, 0, 0, DateTimeKind.Utc), "Study resource for business and management students.", "https://images.unsplash.com/photo-1543002588-bfa74002ed7e?w=600", "Business Studies Book", 20.00m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 8);
        }
    }
}
