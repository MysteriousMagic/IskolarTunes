using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261128183449_AddSettingsAndProfile : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Bio",
            table: "AspNetUsers",
            type: "nvarchar(300)",
            maxLength: 300,
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "Birthdate",
            table: "AspNetUsers",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Location",
            table: "AspNetUsers",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Program",
            table: "AspNetUsers",
            type: "nvarchar(80)",
            maxLength: 80,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Pronouns",
            table: "AspNetUsers",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PublicFields",
            table: "AspNetUsers",
            type: "int",
            nullable: false,
            defaultValue: 3);

        migrationBuilder.AddColumn<string>(
            name: "Website",
            table: "AspNetUsers",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "UserSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                Value = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserSettings", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserSettings_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserSocialLinks",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Platform = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Label = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                Value = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                IsPublic = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserSocialLinks", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserSocialLinks_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_UserSettings_UserId_Key",
            table: "UserSettings",
            columns: new[] { "UserId", "Key" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserSocialLinks_UserId",
            table: "UserSocialLinks",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UserSettings");

        migrationBuilder.DropTable(
            name: "UserSocialLinks");

        migrationBuilder.DropColumn(
            name: "Bio",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Birthdate",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Location",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Program",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Pronouns",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "PublicFields",
            table: "AspNetUsers");

        migrationBuilder.DropColumn(
            name: "Website",
            table: "AspNetUsers");
    }
}
