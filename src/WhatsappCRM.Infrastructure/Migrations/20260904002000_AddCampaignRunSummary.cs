using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WhatsappCRM.Infrastructure.Persistence;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations;

/// <inheritdoc />
[DbContext(typeof(WhatsappCrmDbContext))]
[Migration("20260904002000_AddCampaignRunSummary")]
public partial class AddCampaignRunSummary : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "StartedAt",
            schema: "broadcasting",
            table: "Campaigns",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CompletedAt",
            schema: "broadcasting",
            table: "Campaigns",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "TargetRecipientCount",
            schema: "broadcasting",
            table: "Campaigns",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "SentCount",
            schema: "broadcasting",
            table: "Campaigns",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "FailedCount",
            schema: "broadcasting",
            table: "Campaigns",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "FailureReason",
            schema: "broadcasting",
            table: "Campaigns",
            maxLength: 1024,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "StartedAt",
            schema: "broadcasting",
            table: "Campaigns");

        migrationBuilder.DropColumn(
            name: "CompletedAt",
            schema: "broadcasting",
            table: "Campaigns");

        migrationBuilder.DropColumn(
            name: "TargetRecipientCount",
            schema: "broadcasting",
            table: "Campaigns");

        migrationBuilder.DropColumn(
            name: "SentCount",
            schema: "broadcasting",
            table: "Campaigns");

        migrationBuilder.DropColumn(
            name: "FailedCount",
            schema: "broadcasting",
            table: "Campaigns");

        migrationBuilder.DropColumn(
            name: "FailureReason",
            schema: "broadcasting",
            table: "Campaigns");
    }
}
