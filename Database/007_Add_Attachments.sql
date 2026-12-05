/*
    TestP — вложения: файлы для наборов, кейсов, шагов, планов и результатов.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 007_Add_Attachments.sql

    Сами файлы хранятся вне базы, в %LOCALAPPDATA%\TestP\Attachments,
    а в таблице dbo.Attachments — только метаданные и относительный путь.
*/

USE [TestP];
GO

IF OBJECT_ID(N'dbo.Attachments', N'U') IS NULL
    CREATE TABLE dbo.Attachments
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Attachments PRIMARY KEY,
        EntityType      NVARCHAR(30)  NOT NULL,
        EntityId        INT           NOT NULL,
        FileName        NVARCHAR(300) NOT NULL,
        StoredPath      NVARCHAR(1000) NOT NULL,
        FileSize        BIGINT        NOT NULL CONSTRAINT DF_Attachments_FileSize DEFAULT 0,
        CreatedByUserId INT           NULL CONSTRAINT FK_Attachments_Users REFERENCES dbo.Users(Id),
        CreatedAt       DATETIME2     NOT NULL CONSTRAINT DF_Attachments_CreatedAt DEFAULT SYSUTCDATETIME()
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Attachments_Entity' AND object_id = OBJECT_ID(N'dbo.Attachments'))
    CREATE INDEX IX_Attachments_Entity ON dbo.Attachments (EntityType, EntityId);
GO

-- Путь к файлу для вложения шага (имя файла уже хранится в AttachmentName).
IF COL_LENGTH(N'dbo.TestCaseSteps', N'AttachmentPath') IS NULL
    ALTER TABLE dbo.TestCaseSteps ADD AttachmentPath NVARCHAR(1000) NULL;
GO

PRINT N'Готово: вложения настроены.';
GO
