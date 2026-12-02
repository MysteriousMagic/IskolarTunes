USE IskolarTunesDb;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    ALTER TABLE [Tracks] ADD [AdminDeletedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    ALTER TABLE [Releases] ADD [AdminDeletedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    ALTER TABLE [Playlists] ADD [AdminDeletedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    ALTER TABLE [Folders] ADD [AdminDeletedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    ALTER TABLE [Dedications] ADD [AdminDeletedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [AdminArchivedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [AdminSuspendedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    CREATE TABLE [AdminAccountTransfers] (
        [Id] int NOT NULL IDENTITY,
        [SourceUserId] nvarchar(450) NOT NULL,
        [DestinationUserId] nvarchar(450) NOT NULL,
        [InitiatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [DetailsJson] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_AdminAccountTransfers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    CREATE INDEX [IX_AdminAccountTransfers_DestinationUserId_CreatedAt] ON [AdminAccountTransfers] ([DestinationUserId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    CREATE INDEX [IX_AdminAccountTransfers_SourceUserId_CreatedAt] ON [AdminAccountTransfers] ([SourceUserId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201183208_AddAdminPageManagement'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201183208_AddAdminPageManagement', N'11.0.0');
END;

COMMIT;
GO

