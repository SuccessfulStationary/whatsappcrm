using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignRecipientDeliveryErrors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ErrorCode",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErrorDetails",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErrorTitle",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastStatusEventAt",
                schema: "broadcasting",
                table: "CampaignRecipients",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ErrorCode",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "ErrorDetails",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "ErrorTitle",
                schema: "broadcasting",
                table: "CampaignRecipients");

            migrationBuilder.DropColumn(
                name: "LastStatusEventAt",
                schema: "broadcasting",
                table: "CampaignRecipients");
        }
    }
}
