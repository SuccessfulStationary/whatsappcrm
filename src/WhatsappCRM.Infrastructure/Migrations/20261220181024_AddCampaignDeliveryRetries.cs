using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignDeliveryRetries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AutoRetryEnabled",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextRetryAt",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RetryClaimedAt",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RetryCount",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RetryState",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RetryStopReason",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CampaignDeliveryAttempts",
                schema: "broadcasting",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignRecipientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    MetaMessageId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ErrorCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ErrorTitle = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    ErrorDetails = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignDeliveryAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignDeliveryAttempts_CampaignRecipients_CampaignRecipientId",
                        column: x => x.CampaignRecipientId,
                        principalSchema: "broadcasting",
                        principalTable: "CampaignRecipients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignRecipients_RetryState_NextRetryAt",
                schema: "broadcasting",
                table: "CampaignRecipients",
                columns: new[] { "RetryState", "NextRetryAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignDeliveryAttempts_CampaignRecipientId",
                schema: "broadcasting",
                table: "CampaignDeliveryAttempts",
                column: "CampaignRecipientId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignDeliveryAttempts_TenantId_CampaignRecipientId_AttemptNumber",
                schema: "broadcasting",
                table: "CampaignDeliveryAttempts",
                columns: new[] { "TenantId", "CampaignRecipientId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampaignDeliveryAttempts_TenantId_MetaMessageId",
                schema: "broadcasting",
                table: "CampaignDeliveryAttempts",
                columns: new[] { "TenantId", "MetaMessageId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampaignDeliveryAttempts",
                schema: "broadcasting");

            migrationBuilder.DropIndex(
                name: "IX_CampaignRecipients_RetryState_NextRetryAt",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "AutoRetryEnabled",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "NextRetryAt",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "RetryClaimedAt",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "RetryCount",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "RetryState",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "RetryStopReason",
                schema: "broadcasting",
                table: "CampaignRecipients");
        }
    }
}
