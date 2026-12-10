/*
    TestP — интеграции проектов.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 012_Add_Integrations.sql

    Интеграция — ссылка на внешний сервис (трекер дефектов, CI и т. п.).
    В ссылке можно использовать плейсхолдеры {{TESTY_PROJECT_ID}} и {{TESTY_PLAN_ID}}.
*/

USE [TestP];
GO

IF OBJECT_ID(N'dbo.Integrations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Integrations
    (
        Id          INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_Integrations PRIMARY KEY,
        ProjectId   INT            NOT NULL
            CONSTRAINT FK_Integrations_Projects REFERENCES dbo.Projects(Id) ON DELETE CASCADE,
        Name        NVARCHAR(200)  NOT NULL,
        Description NVARCHAR(1000) NULL,
        ServiceUrl  NVARCHAR(2000) NOT NULL,
        CreatedAt   DATETIME2      NOT NULL
            CONSTRAINT DF_Integrations_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Integrations_ProjectId'
                 AND object_id = OBJECT_ID(N'dbo.Integrations'))
    CREATE INDEX IX_Integrations_ProjectId ON dbo.Integrations (ProjectId);
GO

-- Демонстрационная интеграция для первого проекта.
IF EXISTS (SELECT 1 FROM dbo.Projects)
   AND NOT EXISTS (SELECT 1 FROM dbo.Integrations)
BEGIN
    DECLARE @projectId INT = (SELECT TOP 1 Id FROM dbo.Projects ORDER BY Id);

    INSERT dbo.Integrations (ProjectId, Name, Description, ServiceUrl)
    VALUES (@projectId, N'Yandex Tracker', N'Сайт для записи дефектов и багов продукта',
            N'https://tracker.yandex.ru/?project={{TESTY_PROJECT_ID}}');
END
GO

PRINT N'Готово: интеграции проектов настроены.';
GO
