using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantPhoneNumberHealth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MessagingLimitTierRaw",
                schema: "tenancy",
                table: "Tenants",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumberQualityRating",
                schema: "tenancy",
                table: "Tenants",
                maxLength: 32,
                nullable: false,
                defaultValue: "Unknown");

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumberQualityRatingRaw",
                schema: "tenancy",
                table: "Tenants",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhoneNumberStatusLastSyncError",
                schema: "tenancy",
                table: "Tenants",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PhoneNumberStatusLastSyncedAt",
                schema: "tenancy",
                table: "Tenants",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MessagingLimitTierRaw",
                schema: "tenancy",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PhoneNumberQualityRating",
                schema: "tenancy",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PhoneNumberQualityRatingRaw",
                schema: "tenancy",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PhoneNumberStatusLastSyncError",
                schema: "tenancy",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PhoneNumberStatusLastSyncedAt",
                schema: "tenancy",
                table: "Tenants");
        }
    }
}
