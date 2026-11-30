using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261130083542_AddAdminConsole : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "Status",
            table: "DedicationReports",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "ReviewNote",
            table: "ArtistProfiles",
            type: "nvarchar(300)",
            maxLength: 300,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "TakedownReports",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ReporterUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                TrackId = table.Column<int>(type: "int", nullable: true),
                Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TakedownReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_TakedownReports_AspNetUsers_ReporterUserId",
                    column: x => x.ReporterUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_TakedownReports_Tracks_TrackId",
                    column: x => x.TrackId,
                    principalTable: "Tracks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_TakedownReports_CreatedAt",
            table: "TakedownReports",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_TakedownReports_ReporterUserId",
            table: "TakedownReports",
            column: "ReporterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_TakedownReports_TrackId",
            table: "TakedownReports",
            column: "TrackId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TakedownReports");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "DedicationReports");

        migrationBuilder.DropColumn(
            name: "ReviewNote",
            table: "ArtistProfiles");
    }
}
