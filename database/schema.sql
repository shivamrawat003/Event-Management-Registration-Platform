IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [AdminUsers] (
        [Id] int NOT NULL IDENTITY,
        [Email] nvarchar(200) NOT NULL,
        [PasswordHash] nvarchar(300) NOT NULL,
        CONSTRAINT [PK_AdminUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [Organizations] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(120) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [Phone] nvarchar(20) NOT NULL,
        [PasswordHash] nvarchar(300) NOT NULL,
        [LogoPath] nvarchar(200) NULL,
        [Description] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Organizations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [Events] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Slug] nvarchar(100) NOT NULL,
        [Description] nvarchar(4000) NOT NULL,
        [Category] nvarchar(50) NOT NULL,
        [Date] date NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [Mode] nvarchar(20) NOT NULL,
        [Venue] nvarchar(300) NOT NULL,
        [OrganizerName] nvarchar(120) NOT NULL,
        [ContactEmail] nvarchar(200) NOT NULL,
        [ContactPhone] nvarchar(20) NOT NULL,
        [BannerPath] nvarchar(200) NULL,
        [LogoPath] nvarchar(200) NULL,
        [VideoUrl] nvarchar(300) NULL,
        [Status] nvarchar(20) NOT NULL,
        [RegistrationsClosed] bit NOT NULL,
        [IsTakenDown] bit NOT NULL,
        [MaxRegistrations] int NULL,
        [RegistrationOpensAt] datetime2 NULL,
        [RegistrationClosesAt] datetime2 NULL,
        [RegisteredCount] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Events_Capacity] CHECK ([MaxRegistrations] IS NULL OR [RegisteredCount] <= [MaxRegistrations]),
        CONSTRAINT [FK_Events_Organizations_OrganizationId] FOREIGN KEY ([OrganizationId]) REFERENCES [Organizations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [FormFields] (
        [Id] int NOT NULL IDENTITY,
        [EventId] int NOT NULL,
        [Label] nvarchar(120) NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [SystemField] nvarchar(20) NOT NULL,
        [IsRequired] bit NOT NULL,
        [Placeholder] nvarchar(120) NULL,
        [MinLength] int NULL,
        [MaxLength] int NULL,
        [MinValue] decimal(18,2) NULL,
        [MaxValue] decimal(18,2) NULL,
        [SortOrder] int NOT NULL,
        [IsArchived] bit NOT NULL,
        CONSTRAINT [PK_FormFields] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FormFields_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [LandingPages] (
        [EventId] int NOT NULL,
        [Template] nvarchar(20) NOT NULL,
        [Headline] nvarchar(150) NOT NULL,
        [Tagline] nvarchar(250) NULL,
        [Highlights] nvarchar(1000) NULL,
        [BannerPath] nvarchar(200) NULL,
        [PrimaryColor] nvarchar(7) NOT NULL,
        [BackgroundColor] nvarchar(7) NOT NULL,
        [TextColor] nvarchar(7) NOT NULL,
        [Font] nvarchar(30) NOT NULL,
        [ButtonStyle] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_LandingPages] PRIMARY KEY ([EventId]),
        CONSTRAINT [FK_LandingPages_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [LandingSections] (
        [Id] int NOT NULL IDENTITY,
        [EventId] int NOT NULL,
        [Type] nvarchar(20) NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [Body] nvarchar(4000) NULL,
        [ImagePath] nvarchar(200) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_LandingSections] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LandingSections_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [TicketCategories] (
        [Id] int NOT NULL IDENTITY,
        [EventId] int NOT NULL,
        [Name] nvarchar(60) NOT NULL,
        [Description] nvarchar(200) NULL,
        [Quantity] int NOT NULL,
        [RegisteredCount] int NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_TicketCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TicketCategories_Capacity] CHECK ([RegisteredCount] >= 0 AND [RegisteredCount] <= [Quantity]),
        CONSTRAINT [FK_TicketCategories_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [FormFieldOption] (
        [Id] int NOT NULL IDENTITY,
        [FormFieldId] int NOT NULL,
        [Text] nvarchar(100) NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_FormFieldOption] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FormFieldOption_FormFields_FormFieldId] FOREIGN KEY ([FormFieldId]) REFERENCES [FormFields] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [SectionItems] (
        [Id] int NOT NULL IDENTITY,
        [LandingSectionId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Subtitle] nvarchar(200) NULL,
        [Body] nvarchar(2000) NULL,
        [ImagePath] nvarchar(200) NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_SectionItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SectionItems_LandingSections_LandingSectionId] FOREIGN KEY ([LandingSectionId]) REFERENCES [LandingSections] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [Registrations] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(20) NOT NULL,
        [EventId] int NOT NULL,
        [TicketCategoryId] int NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [Phone] nvarchar(30) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ConfirmationEmailSent] bit NOT NULL,
        CONSTRAINT [PK_Registrations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Registrations_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Registrations_TicketCategories_TicketCategoryId] FOREIGN KEY ([TicketCategoryId]) REFERENCES [TicketCategories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE TABLE [RegistrationAnswers] (
        [Id] int NOT NULL IDENTITY,
        [RegistrationId] int NOT NULL,
        [FormFieldId] int NOT NULL,
        [FieldLabel] nvarchar(120) NOT NULL,
        [Value] nvarchar(4000) NOT NULL,
        [StoredFileName] nvarchar(100) NULL,
        CONSTRAINT [PK_RegistrationAnswers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RegistrationAnswers_FormFields_FormFieldId] FOREIGN KEY ([FormFieldId]) REFERENCES [FormFields] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RegistrationAnswers_Registrations_RegistrationId] FOREIGN KEY ([RegistrationId]) REFERENCES [Registrations] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AdminUsers_Email] ON [AdminUsers] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_OrganizationId] ON [Events] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Events_Slug] ON [Events] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FormFieldOption_FormFieldId] ON [FormFieldOption] ([FormFieldId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FormFields_EventId] ON [FormFields] ([EventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LandingSections_EventId] ON [LandingSections] ([EventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Organizations_Email] ON [Organizations] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RegistrationAnswers_FormFieldId] ON [RegistrationAnswers] ([FormFieldId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RegistrationAnswers_RegistrationId] ON [RegistrationAnswers] ([RegistrationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Registrations_Code] ON [Registrations] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Registrations_EventId_CreatedAtUtc] ON [Registrations] ([EventId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Registrations_EventId_Email] ON [Registrations] ([EventId], [Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Registrations_TicketCategoryId] ON [Registrations] ([TicketCategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SectionItems_LandingSectionId] ON [SectionItems] ([LandingSectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TicketCategories_EventId_Name] ON [TicketCategories] ([EventId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211074537_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211074537_InitialCreate', N'10.0.11');
END;

COMMIT;
GO

