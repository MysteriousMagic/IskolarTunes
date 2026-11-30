using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261130020634_AddDedications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Dedications",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FromUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                FromName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                IsAnonymous = table.Column<bool>(type: "bit", nullable: false),
                ToName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                TrackId = table.Column<int>(type: "int", nullable: true),
                Message = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                IsHidden = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Dedications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Dedications_AspNetUsers_FromUserId",
                    column: x => x.FromUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_Dedications_Tracks_TrackId",
                    column: x => x.TrackId,
                    principalTable: "Tracks",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "DedicationReports",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DedicationId = table.Column<int>(type: "int", nullable: false),
                ReporterUserId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DedicationReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_DedicationReports_AspNetUsers_ReporterUserId",
                    column: x => x.ReporterUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_DedicationReports_Dedications_DedicationId",
                    column: x => x.DedicationId,
                    principalTable: "Dedications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DedicationReports_DedicationId",
            table: "DedicationReports",
            column: "DedicationId");

        migrationBuilder.CreateIndex(
            name: "IX_DedicationReports_ReporterUserId",
            table: "DedicationReports",
            column: "ReporterUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Dedications_FromUserId_CreatedAt",
            table: "Dedications",
            columns: new[] { "FromUserId", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Dedications_TrackId",
            table: "Dedications",
            column: "TrackId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DedicationReports");

        migrationBuilder.DropTable(
            name: "Dedications");
    }
}
