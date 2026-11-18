using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WhatsappCRM.Infrastructure.Persistence;

#nullable disable

namespace WhatsappCRM.Infrastructure.Migrations;

/// <inheritdoc />
[DbContext(typeof(WhatsappCrmDbContext))]
[Migration("20260904003000_AddContactOptOutAudit")]
public partial class AddContactOptOutAudit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "OptOutTimestamp",
            schema: "broadcasting",
            table: "Contacts",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OptOutSource",
            schema: "broadcasting",
            table: "Contacts",
            maxLength: 128,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "OptOutTimestamp",
            schema: "broadcasting",
            table: "Contacts");

        migrationBuilder.DropColumn(
            name: "OptOutSource",
            schema: "broadcasting",
            table: "Contacts");
    }
}
