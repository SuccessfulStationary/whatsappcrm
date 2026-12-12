using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOutboundInboxMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OutboundInboxMessages",
                schema: "broadcasting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MetaMessageId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    TextBody = table.Column<string>(type: "nvarchar(max)", maxLength: 4096, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboundInboxMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OutboundInboxMessages_Contacts_TenantId_ContactId",
                        columns: x => new { x.TenantId, x.ContactId },
                        principalSchema: "broadcasting",
                        principalTable: "Contacts",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OutboundInboxMessages_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OutboundInboxMessages_TenantId_ContactId_SentAt",
                schema: "broadcasting",
                table: "OutboundInboxMessages",
                columns: new[] { "TenantId", "ContactId", "SentAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OutboundInboxMessages",
                schema: "broadcasting");
        }
    }
}
