using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261201183208_AddAdminPageManagement : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "AdminDeletedAt",
            table: "Tracks",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AdminDeletedAt",
            table: "Releases",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AdminDeletedAt",
            table: "Playlists",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AdminDeletedAt",
            table: "Folders",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AdminDeletedAt",
            table: "Dedications",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AdminArchivedAt",
            table: "AspNetUsers",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "AdminSuspendedAt",
            table: "AspNetUsers",
            type: "datetime2",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AdminAccountTransfers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SourceUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                DestinationUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                InitiatedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                DetailsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AdminAccountTransfers", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AdminAccountTransfers_DestinationUserId_CreatedAt",
            table: "AdminAccountTransfers",
            columns: new[] { "DestinationUserId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_AdminAccountTransfers_SourceUserId_CreatedAt",
            table: "AdminAccountTransfers",
            columns: new[] { "SourceUserId", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AdminAccountTransfers");

        migrationBuilder.DropColumn(
            name: "AdminDeletedAt",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "AdminDeletedAt",
            table: "Releases");

        migrationBuilder.DropColumn(
            name: "AdminDeletedAt",
            table: "Playlists");

        migrationBuilder.DropColumn(
            name: "AdminDeletedAt",
            table: "Folders");

        migrationBuilder.DropColumn(
            name: "AdminDeletedAt",
            table: "Dedications");

        migrationBuilder.DropColumn(
            name: "AdminArchivedAt",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "AdminSuspendedAt",
            table: "AspNetUsers");
    }
}
