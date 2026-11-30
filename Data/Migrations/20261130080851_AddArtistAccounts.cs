using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskolarTunes.Data.Migrations;

/// <inheritdoc />
public partial class _20261130080851_AddArtistAccounts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ArtistProfiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                StageName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false, collation: "Latin1_General_100_CI_AS"),
                Status = table.Column<int>(type: "int", nullable: false),
                IsVerified = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ArtistProfiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_ArtistProfiles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ArtistProfiles_StageName",
            table: "ArtistProfiles",
            column: "StageName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ArtistProfiles_UserId",
            table: "ArtistProfiles",
            column: "UserId",
            unique: true);

        migrationBuilder.Sql("""
            INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
            SELECT CONVERT(nvarchar(450), NEWID()), role.Name, role.NormalizedName, CONVERT(nvarchar(36), NEWID())
            FROM (VALUES
                (N'Listener', N'LISTENER'),
                (N'Artist', N'ARTIST'),
                (N'Admin', N'ADMIN')
            ) AS role(Name, NormalizedName)
            WHERE NOT EXISTS (
                SELECT 1 FROM AspNetRoles AS existing WHERE existing.NormalizedName = role.NormalizedName
            );

            INSERT INTO AspNetUserRoles (UserId, RoleId)
            SELECT u.Id, listener.Id
            FROM AspNetUsers AS u
            CROSS JOIN AspNetRoles AS listener
            WHERE listener.NormalizedName = N'LISTENER'
              AND NOT EXISTS (
                  SELECT 1 FROM AspNetUserRoles AS existing
                  WHERE existing.UserId = u.Id AND existing.RoleId = listener.Id
              );

            DECLARE @ArtistUserId nvarchar(450);
            DECLARE @FullName nvarchar(max);
            DECLARE @UserName nvarchar(256);
            DECLARE @CreatedAt datetime2;
            DECLARE @BaseStageName nvarchar(60);
            DECLARE @CandidateStageName nvarchar(60);
            DECLARE @Suffix nvarchar(20);
            DECLARE @SuffixNumber int;

            DECLARE ArtistUsers CURSOR LOCAL FAST_FORWARD FOR
                SELECT DISTINCT t.UploaderId, u.FullName, u.UserName, u.CreatedAt
                FROM Tracks AS t
                INNER JOIN AspNetUsers AS u ON u.Id = t.UploaderId
                ORDER BY t.UploaderId;

            OPEN ArtistUsers;
            FETCH NEXT FROM ArtistUsers INTO @ArtistUserId, @FullName, @UserName, @CreatedAt;

            WHILE @@FETCH_STATUS = 0
            BEGIN
                SET @BaseStageName = LEFT(COALESCE(NULLIF(LTRIM(RTRIM(@FullName)), N''),
                    NULLIF(LTRIM(RTRIM(@UserName)), N''), N'Artist'), 60);
                SET @CandidateStageName = @BaseStageName;
                SET @SuffixNumber = 2;

                WHILE EXISTS (SELECT 1 FROM ArtistProfiles WHERE StageName = @CandidateStageName)
                BEGIN
                    SET @Suffix = N' (' + CONVERT(nvarchar(10), @SuffixNumber) + N')';
                    SET @CandidateStageName = LEFT(@BaseStageName, 60 - LEN(@Suffix)) + @Suffix;
                    SET @SuffixNumber += 1;
                END;

                INSERT INTO ArtistProfiles (UserId, StageName, Status, IsVerified, CreatedAt)
                VALUES (@ArtistUserId, @CandidateStageName, 1, 0, @CreatedAt);

                FETCH NEXT FROM ArtistUsers INTO @ArtistUserId, @FullName, @UserName, @CreatedAt;
            END;

            CLOSE ArtistUsers;
            DEALLOCATE ArtistUsers;

            INSERT INTO AspNetUserRoles (UserId, RoleId)
            SELECT DISTINCT t.UploaderId, artist.Id
            FROM Tracks AS t
            CROSS JOIN AspNetRoles AS artist
            WHERE artist.NormalizedName = N'ARTIST'
              AND NOT EXISTS (
                  SELECT 1 FROM AspNetUserRoles AS existing
                  WHERE existing.UserId = t.UploaderId AND existing.RoleId = artist.Id
              );
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ArtistProfiles");
    }
}
