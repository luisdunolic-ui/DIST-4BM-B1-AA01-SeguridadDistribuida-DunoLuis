USE UsuariosDB;
GO
IF OBJECT_ID(N'dbo.Perfiles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Perfiles (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_Perfiles PRIMARY KEY,
        UserId uniqueidentifier NOT NULL,
        FullName nvarchar(150) NOT NULL,
        Phone nvarchar(30) NULL,
        Address nvarchar(250) NULL,
        CreatedAtUtc datetime2 NOT NULL,
        UpdatedAtUtc datetime2 NOT NULL
    );
    CREATE UNIQUE INDEX IX_Perfiles_UserId ON dbo.Perfiles(UserId);
END;
GO
