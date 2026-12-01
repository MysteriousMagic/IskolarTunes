using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261201072943_AddLibraryFolders : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "FolderId",
            table: "Playlists",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Folders",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                OwnerId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Folders", x => x.Id);
                table.ForeignKey(
                    name: "FK_Folders_AspNetUsers_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Playlists_FolderId",
            table: "Playlists",
            column: "FolderId");

        migrationBuilder.CreateIndex(
            name: "IX_Folders_OwnerId",
            table: "Folders",
            column: "OwnerId");

        migrationBuilder.AddForeignKey(
            name: "FK_Playlists_Folders_FolderId",
            table: "Playlists",
            column: "FolderId",
            principalTable: "Folders",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Playlists_Folders_FolderId",
            table: "Playlists");

        migrationBuilder.DropTable(
            name: "Folders");

        migrationBuilder.DropIndex(
            name: "IX_Playlists_FolderId",
            table: "Playlists");

        migrationBuilder.DropColumn(
            name: "FolderId",
            table: "Playlists");
    }
}
