using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261201045252_AddPlayDateTrackIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_TrackPlays_PlayedAt_TrackId",
            table: "TrackPlays",
            columns: new[] { "PlayedAt", "TrackId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_TrackPlays_PlayedAt_TrackId",
            table: "TrackPlays");
    }
}
