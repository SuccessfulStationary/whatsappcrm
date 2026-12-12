using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignTemplateAndAutoReply : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                schema: "broadcasting",
                table: "MessageTemplates",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ComponentsJson",
                schema: "broadcasting",
                table: "MessageTemplates",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "MetaTemplateId",
                schema: "broadcasting",
                table: "MessageTemplates",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MetaTemplateIdSnapshot",
                schema: "broadcasting",
                table: "Campaigns",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TemplateComponentsJson",
                schema: "broadcasting",
                table: "Campaigns",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "TemplateDefinitionSnapshotJson",
                schema: "broadcasting",
                table: "Campaigns",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "TemplateLanguageSnapshot",
                schema: "broadcasting",
                table: "Campaigns",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TemplateNameSnapshot",
                schema: "broadcasting",
                table: "Campaigns",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE c SET c.TemplateNameSnapshot = t.MetaTemplateName, c.TemplateLanguageSnapshot = t.LanguageCode, c.TemplateDefinitionSnapshotJson = t.ComponentsJson FROM broadcasting.Campaigns c INNER JOIN broadcasting.MessageTemplates t ON t.TenantId = c.TenantId AND t.Id = c.MessageTemplateId");

            migrationBuilder.CreateTable(
                name: "TenantAutoReplySettings",
                schema: "broadcasting",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    WelcomeReplyText = table.Column<string>(type: "nvarchar(max)", maxLength: 4096, nullable: false),
                    QuoteKeyword = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    QuoteReplyText = table.Column<string>(type: "nvarchar(max)", maxLength: 4096, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantAutoReplySettings", x => x.TenantId);
                    table.ForeignKey(
                        name: "FK_TenantAutoReplySettings_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalSchema: "tenancy",
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantAutoReplySettings",
                schema: "broadcasting");

            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                schema: "broadcasting",
                table: "MessageTemplates");

            migrationBuilder.DropColumn(
                name: "ComponentsJson",
                schema: "broadcasting",
                table: "MessageTemplates");

            migrationBuilder.DropColumn(
                name: "MetaTemplateId",
                schema: "broadcasting",
                table: "MessageTemplates");

            migrationBuilder.DropColumn(
                name: "MetaTemplateIdSnapshot",
                schema: "broadcasting",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "TemplateComponentsJson",
                schema: "broadcasting",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "TemplateDefinitionSnapshotJson",
                schema: "broadcasting",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "TemplateLanguageSnapshot",
                schema: "broadcasting",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "TemplateNameSnapshot",
                schema: "broadcasting",
                table: "Campaigns");
        }
    }
}
