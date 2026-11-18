using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WhatsappCRM.Infrastructure.Persistence;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations;

/// <inheritdoc />
[DbContext(typeof(WhatsappCrmDbContext))]
[Migration("20260904000000_InitialWhatsAppBroadcastSchema")]
public partial class InitialWhatsAppBroadcastSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "tenancy");
        migrationBuilder.EnsureSchema(name: "broadcasting");

        migrationBuilder.CreateTable(
            name: "Tenants",
            schema: "tenancy",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                WabaId = table.Column<string>(maxLength: 64, nullable: false),
                PhoneNumberId = table.Column<string>(maxLength: 64, nullable: false),
                AccessTokenReference = table.Column<string>(maxLength: 256, nullable: false),
                MessagingTier = table.Column<string>(maxLength: 64, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Tenants", tenant => tenant.Id);
            });

        migrationBuilder.CreateTable(
            name: "Contacts",
            schema: "broadcasting",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                TenantId = table.Column<Guid>(nullable: false),
                Phone = table.Column<string>(maxLength: 32, nullable: false),
                OptInStatus = table.Column<string>(maxLength: 32, nullable: false),
                OptInTimestamp = table.Column<DateTimeOffset>(nullable: true),
                Source = table.Column<string>(maxLength: 128, nullable: true),
                TagsJson = table.Column<string>(nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Contacts", contact => contact.Id);
                table.UniqueConstraint("AK_Contacts_TenantId_Id", contact => new { contact.TenantId, contact.Id });
                table.ForeignKey(
                    name: "FK_Contacts_Tenants_TenantId",
                    column: contact => contact.TenantId,
                    principalSchema: "tenancy",
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MessageTemplates",
            schema: "broadcasting",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                TenantId = table.Column<Guid>(nullable: false),
                MetaTemplateName = table.Column<string>(maxLength: 128, nullable: false),
                LanguageCode = table.Column<string>(maxLength: 16, nullable: false),
                Category = table.Column<string>(maxLength: 64, nullable: false),
                VariableSchemaJson = table.Column<string>(nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MessageTemplates", template => template.Id);
                table.UniqueConstraint(
                    "AK_MessageTemplates_TenantId_Id",
                    template => new { template.TenantId, template.Id });
                table.ForeignKey(
                    name: "FK_MessageTemplates_Tenants_TenantId",
                    column: template => template.TenantId,
                    principalSchema: "tenancy",
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Campaigns",
            schema: "broadcasting",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                TenantId = table.Column<Guid>(nullable: false),
                MessageTemplateId = table.Column<Guid>(nullable: false),
                ScheduledTime = table.Column<DateTimeOffset>(nullable: true),
                Status = table.Column<string>(maxLength: 32, nullable: false),
                SegmentFilterJson = table.Column<string>(nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Campaigns", campaign => campaign.Id);
                table.UniqueConstraint("AK_Campaigns_TenantId_Id", campaign => new { campaign.TenantId, campaign.Id });
                table.ForeignKey(
                    name: "FK_Campaigns_MessageTemplates_TenantId_MessageTemplateId",
                    columns: campaign => new { campaign.TenantId, campaign.MessageTemplateId },
                    principalSchema: "broadcasting",
                    principalTable: "MessageTemplates",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Campaigns_Tenants_TenantId",
                    column: campaign => campaign.TenantId,
                    principalSchema: "tenancy",
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CampaignRecipients",
            schema: "broadcasting",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                TenantId = table.Column<Guid>(nullable: false),
                CampaignId = table.Column<Guid>(nullable: false),
                ContactId = table.Column<Guid>(nullable: false),
                MetaMessageId = table.Column<string>(maxLength: 128, nullable: true),
                Status = table.Column<string>(maxLength: 32, nullable: false),
                SentAt = table.Column<DateTimeOffset>(nullable: true),
                DeliveredAt = table.Column<DateTimeOffset>(nullable: true),
                ReadAt = table.Column<DateTimeOffset>(nullable: true),
                FailedAt = table.Column<DateTimeOffset>(nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CampaignRecipients", recipient => recipient.Id);
                table.ForeignKey(
                    name: "FK_CampaignRecipients_Campaigns_TenantId_CampaignId",
                    columns: recipient => new { recipient.TenantId, recipient.CampaignId },
                    principalSchema: "broadcasting",
                    principalTable: "Campaigns",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CampaignRecipients_Contacts_TenantId_ContactId",
                    columns: recipient => new { recipient.TenantId, recipient.ContactId },
                    principalSchema: "broadcasting",
                    principalTable: "Contacts",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CampaignRecipients_Tenants_TenantId",
                    column: recipient => recipient.TenantId,
                    principalSchema: "tenancy",
                    principalTable: "Tenants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Tenants_PhoneNumberId",
            schema: "tenancy",
            table: "Tenants",
            column: "PhoneNumberId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Tenants_WabaId",
            schema: "tenancy",
            table: "Tenants",
            column: "WabaId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Contacts_TenantId_Phone",
            schema: "broadcasting",
            table: "Contacts",
            columns: new[] { "TenantId", "Phone" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_MessageTemplates_TenantId_MetaTemplateName_LanguageCode",
            schema: "broadcasting",
            table: "MessageTemplates",
            columns: new[] { "TenantId", "MetaTemplateName", "LanguageCode" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Campaigns_TenantId_MessageTemplateId",
            schema: "broadcasting",
            table: "Campaigns",
            columns: new[] { "TenantId", "MessageTemplateId" });

        migrationBuilder.CreateIndex(
            name: "IX_Campaigns_TenantId_Status_ScheduledTime",
            schema: "broadcasting",
            table: "Campaigns",
            columns: new[] { "TenantId", "Status", "ScheduledTime" });

        migrationBuilder.CreateIndex(
            name: "IX_CampaignRecipients_TenantId_CampaignId_ContactId",
            schema: "broadcasting",
            table: "CampaignRecipients",
            columns: new[] { "TenantId", "CampaignId", "ContactId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CampaignRecipients_TenantId_CampaignId_Status",
            schema: "broadcasting",
            table: "CampaignRecipients",
            columns: new[] { "TenantId", "CampaignId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_CampaignRecipients_TenantId_ContactId",
            schema: "broadcasting",
            table: "CampaignRecipients",
            columns: new[] { "TenantId", "ContactId" });

        migrationBuilder.CreateIndex(
            name: "IX_CampaignRecipients_TenantId_MetaMessageId",
            schema: "broadcasting",
            table: "CampaignRecipients",
            columns: new[] { "TenantId", "MetaMessageId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CampaignRecipients",
            schema: "broadcasting");

        migrationBuilder.DropTable(
            name: "Campaigns",
            schema: "broadcasting");

        migrationBuilder.DropTable(
            name: "Contacts",
            schema: "broadcasting");

        migrationBuilder.DropTable(
            name: "MessageTemplates",
            schema: "broadcasting");

        migrationBuilder.DropTable(
            name: "Tenants",
            schema: "tenancy");
    }
}
