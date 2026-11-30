using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261130071719_AddTrackMetadata : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "College",
            table: "Tracks",
            type: "nvarchar(10)",
            maxLength: 10,
            nullable: false,
            defaultValue: "Other");

        migrationBuilder.AddColumn<int>(
            name: "DurationSeconds",
            table: "Tracks",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "FeaturedArtists",
            table: "Tracks",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FileFormat",
            table: "Tracks",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<DateTime>(
            name: "FirstPublishedAt",
            table: "Tracks",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsExplicit",
            table: "Tracks",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "OriginalFileName",
            table: "Tracks",
            type: "nvarchar(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "ReleaseId",
            table: "Tracks",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "RightsConfirmed",
            table: "Tracks",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTime>(
            name: "RightsConfirmedAt",
            table: "Tracks",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Visibility",
            table: "Tracks",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "Genres",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Genres", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Releases",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                OwnerId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                ReleaseType = table.Column<int>(type: "int", nullable: false),
                CustomTypeName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                Year = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Releases", x => x.Id);
                table.ForeignKey(
                    name: "FK_Releases_AspNetUsers_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TrackGenres",
            columns: table => new
            {
                TrackId = table.Column<int>(type: "int", nullable: false),
                GenreId = table.Column<int>(type: "int", nullable: false),
                CustomName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TrackGenres", x => new { x.TrackId, x.GenreId });
                table.ForeignKey(
                    name: "FK_TrackGenres_Genres_GenreId",
                    column: x => x.GenreId,
                    principalTable: "Genres",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_TrackGenres_Tracks_TrackId",
                    column: x => x.TrackId,
                    principalTable: "Tracks",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Tracks_College",
            table: "Tracks",
            column: "College");

        migrationBuilder.CreateIndex(
            name: "IX_Tracks_PlayCount",
            table: "Tracks",
            column: "PlayCount",
            descending: new bool[0]);

        migrationBuilder.CreateIndex(
            name: "IX_Tracks_ReleaseId",
            table: "Tracks",
            column: "ReleaseId");

        migrationBuilder.CreateIndex(
            name: "IX_Tracks_Visibility_UploadedAt",
            table: "Tracks",
            columns: new[] { "Visibility", "UploadedAt" },
            descending: new[] { false, true });

        migrationBuilder.CreateIndex(
            name: "IX_Genres_Name",
            table: "Genres",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Releases_OwnerId",
            table: "Releases",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "IX_TrackGenres_GenreId",
            table: "TrackGenres",
            column: "GenreId");

        migrationBuilder.AddForeignKey(
            name: "FK_Tracks_Releases_ReleaseId",
            table: "Tracks",
            column: "ReleaseId",
            principalTable: "Releases",
            principalColumn: "Id");

        migrationBuilder.Sql("""
            UPDATE t
            SET College = CASE
                WHEN u.College IN (N'CCIS', N'CAL', N'CE', N'COC') THEN u.College
                ELSE N'Other'
            END
            FROM Tracks AS t
            INNER JOIN AspNetUsers AS u ON u.Id = t.UploaderId;

            UPDATE Tracks
            SET FirstPublishedAt = UploadedAt,
                FileFormat = CASE
                    WHEN CHARINDEX('.', REVERSE(AudioFilePath)) > 0
                        THEN UPPER(RIGHT(AudioFilePath, CHARINDEX('.', REVERSE(AudioFilePath)) - 1))
                    ELSE N'UNKNOWN'
                END;

            INSERT INTO Genres (Name)
            SELECT DISTINCT legacy.Genre
            FROM (
                SELECT LTRIM(RTRIM(Genre)) AS Genre
                FROM Tracks
                WHERE Genre IS NOT NULL AND LTRIM(RTRIM(Genre)) <> N''
            ) AS legacy
            WHERE NOT EXISTS (
                SELECT 1 FROM Genres AS g WHERE g.Name = legacy.Genre
            );

            INSERT INTO TrackGenres (TrackId, GenreId, CustomName)
            SELECT t.Id, g.Id, NULL
            FROM Tracks AS t
            INNER JOIN Genres AS g ON g.Name = LTRIM(RTRIM(t.Genre))
            WHERE t.Genre IS NOT NULL AND LTRIM(RTRIM(t.Genre)) <> N'';
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Tracks_Releases_ReleaseId",
            table: "Tracks");

        migrationBuilder.DropTable(
            name: "Releases");

        migrationBuilder.DropTable(
            name: "TrackGenres");

        migrationBuilder.DropTable(
            name: "Genres");

        migrationBuilder.DropIndex(
            name: "IX_Tracks_College",
            table: "Tracks");

        migrationBuilder.DropIndex(
            name: "IX_Tracks_PlayCount",
            table: "Tracks");

        migrationBuilder.DropIndex(
            name: "IX_Tracks_ReleaseId",
            table: "Tracks");

        migrationBuilder.DropIndex(
            name: "IX_Tracks_Visibility_UploadedAt",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "College",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "DurationSeconds",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "FeaturedArtists",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "FileFormat",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "FirstPublishedAt",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "IsExplicit",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "OriginalFileName",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "ReleaseId",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "RightsConfirmed",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "RightsConfirmedAt",
            table: "Tracks");

        migrationBuilder.DropColumn(
            name: "Visibility",
            table: "Tracks");
    }
}
