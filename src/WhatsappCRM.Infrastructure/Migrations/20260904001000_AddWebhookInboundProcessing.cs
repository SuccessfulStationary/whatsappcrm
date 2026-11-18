using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WhatsappCRM.Infrastructure.Persistence;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations;

/// <inheritdoc />
[DbContext(typeof(WhatsappCrmDbContext))]
[Migration("20260904001000_AddWebhookInboundProcessing")]
public partial class AddWebhookInboundProcessing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastInboundAt",
            schema: "broadcasting",
            table: "Contacts",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "InboundMessages",
            schema: "broadcasting",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                TenantId = table.Column<Guid>(nullable: false),
                ContactId = table.Column<Guid>(nullable: false),
                MetaMessageId = table.Column<string>(maxLength: 128, nullable: false),
                FromPhone = table.Column<string>(maxLength: 32, nullable: false),
                Type = table.Column<string>(maxLength: 32, nullable: false),
                TextBody = table.Column<string>(maxLength: 4096, nullable: true),
                PayloadJson = table.Column<string>(nullable: false),
                ReceivedAt = table.Column<DateTimeOffset>(nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InboundMessages", message => message.Id);
                table.ForeignKey(
                    name: "FK_InboundMessages_Contacts_TenantId_ContactId",
                    columns: message => new { message.TenantId, message.ContactId },
                    principalSchema: "broadcasting",
                    principalTable: "Contacts",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_InboundMessages_Tenants_TenantId",
                    column: message => message.TenantId,
                    principalSchema: "tenancy",
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Contacts_TenantId_LastInboundAt",
            schema: "broadcasting",
            table: "Contacts",
            columns: new[] { "TenantId", "LastInboundAt" });

        migrationBuilder.CreateIndex(
            name: "IX_InboundMessages_TenantId_ContactId_ReceivedAt",
            schema: "broadcasting",
            table: "InboundMessages",
            columns: new[] { "TenantId", "ContactId", "ReceivedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_InboundMessages_TenantId_MetaMessageId",
            schema: "broadcasting",
            table: "InboundMessages",
            columns: new[] { "TenantId", "MetaMessageId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "InboundMessages",
            schema: "broadcasting");

        migrationBuilder.DropIndex(
            name: "IX_Contacts_TenantId_LastInboundAt",
            schema: "broadcasting",
            table: "Contacts");

        migrationBuilder.DropColumn(
            name: "LastInboundAt",
            schema: "broadcasting",
            table: "Contacts");
    }
}
