USE NotificacionesDB;
GO
IF OBJECT_ID(N'dbo.EnviosCorreo', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EnviosCorreo (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_EnviosCorreo PRIMARY KEY,
        ToEmail nvarchar(256) NOT NULL,
        Subject nvarchar(200) NOT NULL,
        Status nvarchar(20) NOT NULL,
        ErrorCode nvarchar(80) NULL,
        CreatedAtUtc datetime2 NOT NULL,
        SentAtUtc datetime2 NULL
    );
    CREATE INDEX IX_EnviosCorreo_CreatedAtUtc ON dbo.EnviosCorreo(CreatedAtUtc);
END;
GO
