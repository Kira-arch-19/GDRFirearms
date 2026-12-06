using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GDRFireArms.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerOperationDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomerOperationDocuments",
                columns: table => new
                {
                    CustomerOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerDocumentId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerOperationDocuments", x => new { x.CustomerOperationId, x.CustomerDocumentId });
                    table.ForeignKey(
                        name: "FK_CustomerOperationDocuments_CustomerDocuments_CustomerDocume~",
                        column: x => x.CustomerDocumentId,
                        principalTable: "CustomerDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CustomerOperationDocuments_CustomerOperations_CustomerOpera~",
                        column: x => x.CustomerOperationId,
                        principalTable: "CustomerOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerOperationDocuments_CustomerDocumentId",
                table: "CustomerOperationDocuments",
                column: "CustomerDocumentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomerOperationDocuments");
        }
    }
}
