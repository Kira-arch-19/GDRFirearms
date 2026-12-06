using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GDRFireArms.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddArchivePdfLayoutCopies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "LayoutPdfContent",
                table: "CustomerArchiveBatches",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LayoutPdfGeneratedAt",
                table: "CustomerArchiveBatches",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LayoutPdfContent",
                table: "CustomerArchiveBatches");

            migrationBuilder.DropColumn(
                name: "LayoutPdfGeneratedAt",
                table: "CustomerArchiveBatches");
        }
    }
}
