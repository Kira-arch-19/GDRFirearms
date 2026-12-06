using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GDRFireArms.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCentralAdministrativeAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "CustomerDocumentAttachments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AdministrativeAuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UndoKind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    BeforeProtected = table.Column<string>(type: "text", nullable: true),
                    AfterProtected = table.Column<string>(type: "text", nullable: true),
                    RevertsId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdministrativeAuditEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdministrativeAuditEvents_AdministrativeAuditEvents_Reverts~",
                        column: x => x.RevertsId,
                        principalTable: "AdministrativeAuditEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeAuditEvents_CreatedAt",
                table: "AdministrativeAuditEvents",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeAuditEvents_EntityName_TargetId_CreatedAt",
                table: "AdministrativeAuditEvents",
                columns: new[] { "EntityName", "TargetId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeAuditEvents_RevertsId",
                table: "AdministrativeAuditEvents",
                column: "RevertsId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdministrativeAuditEvents");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "CustomerDocumentAttachments");
        }
    }
}
