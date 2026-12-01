using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261201124440_AddLibraryContents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Playlists_Folders_FolderId",
            table: "Playlists");

        migrationBuilder.AddForeignKey(
            name: "FK_Playlists_Folders_FolderId",
            table: "Playlists",
            column: "FolderId",
            principalTable: "Folders",
            principalColumn: "Id");

        migrationBuilder.CreateTable(
            name: "FolderItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FolderId = table.Column<int>(type: "int", nullable: false),
                TrackId = table.Column<int>(type: "int", nullable: true),
                PlaylistId = table.Column<int>(type: "int", nullable: true),
                ReleaseId = table.Column<int>(type: "int", nullable: true),
                AddedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FolderItems", x => x.Id);
                table.CheckConstraint("CK_FolderItems_OneTarget", "([TrackId] IS NOT NULL AND [PlaylistId] IS NULL AND [ReleaseId] IS NULL) OR ([TrackId] IS NULL AND [PlaylistId] IS NOT NULL AND [ReleaseId] IS NULL) OR ([TrackId] IS NULL AND [PlaylistId] IS NULL AND [ReleaseId] IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_FolderItems_Folders_FolderId",
                    column: x => x.FolderId,
                    principalTable: "Folders",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_FolderItems_Playlists_PlaylistId",
                    column: x => x.PlaylistId,
                    principalTable: "Playlists",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_FolderItems_Releases_ReleaseId",
                    column: x => x.ReleaseId,
                    principalTable: "Releases",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_FolderItems_Tracks_TrackId",
                    column: x => x.TrackId,
                    principalTable: "Tracks",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "LibrarySavedArtists",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ArtistProfileId = table.Column<int>(type: "int", nullable: false),
                SavedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LibrarySavedArtists", x => new { x.UserId, x.ArtistProfileId });
                table.ForeignKey(
                    name: "FK_LibrarySavedArtists_ArtistProfiles_ArtistProfileId",
                    column: x => x.ArtistProfileId,
                    principalTable: "ArtistProfiles",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_LibrarySavedArtists_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "LibrarySavedReleases",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ReleaseId = table.Column<int>(type: "int", nullable: false),
                SavedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LibrarySavedReleases", x => new { x.UserId, x.ReleaseId });
                table.ForeignKey(
                    name: "FK_LibrarySavedReleases_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_LibrarySavedReleases_Releases_ReleaseId",
                    column: x => x.ReleaseId,
                    principalTable: "Releases",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_FolderItems_FolderId_PlaylistId",
            table: "FolderItems",
            columns: new[] { "FolderId", "PlaylistId" },
            unique: true,
            filter: "[PlaylistId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_FolderItems_FolderId_ReleaseId",
            table: "FolderItems",
            columns: new[] { "FolderId", "ReleaseId" },
            unique: true,
            filter: "[ReleaseId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_FolderItems_FolderId_TrackId",
            table: "FolderItems",
            columns: new[] { "FolderId", "TrackId" },
            unique: true,
            filter: "[TrackId] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_FolderItems_PlaylistId",
            table: "FolderItems",
            column: "PlaylistId");

        migrationBuilder.CreateIndex(
            name: "IX_FolderItems_ReleaseId",
            table: "FolderItems",
            column: "ReleaseId");

        migrationBuilder.CreateIndex(
            name: "IX_FolderItems_TrackId",
            table: "FolderItems",
            column: "TrackId");

        migrationBuilder.CreateIndex(
            name: "IX_LibrarySavedArtists_ArtistProfileId",
            table: "LibrarySavedArtists",
            column: "ArtistProfileId");

        migrationBuilder.CreateIndex(
            name: "IX_LibrarySavedArtists_SavedAt",
            table: "LibrarySavedArtists",
            column: "SavedAt");

        migrationBuilder.CreateIndex(
            name: "IX_LibrarySavedReleases_ReleaseId",
            table: "LibrarySavedReleases",
            column: "ReleaseId");

        migrationBuilder.CreateIndex(
            name: "IX_LibrarySavedReleases_SavedAt",
            table: "LibrarySavedReleases",
            column: "SavedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "FolderItems");

        migrationBuilder.DropTable(
            name: "LibrarySavedArtists");

        migrationBuilder.DropTable(
            name: "LibrarySavedReleases");

        migrationBuilder.DropForeignKey(
            name: "FK_Playlists_Folders_FolderId",
            table: "Playlists");

        migrationBuilder.AddForeignKey(
            name: "FK_Playlists_Folders_FolderId",
            table: "Playlists",
            column: "FolderId",
            principalTable: "Folders",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }
}
