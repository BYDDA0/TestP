/*
    TestP — поля проектов для страницы «Проекты» и карточки проекта.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 003_Add_ProjectFields.sql
*/

USE [TestP];
GO

IF COL_LENGTH(N'dbo.Projects', N'IsPrivate') IS NULL
    ALTER TABLE dbo.Projects ADD IsPrivate BIT NOT NULL CONSTRAINT DF_Projects_IsPrivate DEFAULT 0;
GO

IF COL_LENGTH(N'dbo.Projects', N'IsFavorite') IS NULL
    ALTER TABLE dbo.Projects ADD IsFavorite BIT NOT NULL CONSTRAINT DF_Projects_IsFavorite DEFAULT 0;
GO

IF COL_LENGTH(N'dbo.Projects', N'IconText') IS NULL
    ALTER TABLE dbo.Projects ADD IconText NVARCHAR(16) NULL;
GO

IF COL_LENGTH(N'dbo.Projects', N'CreatedByUserId') IS NULL
    ALTER TABLE dbo.Projects ADD CreatedByUserId INT NULL
        CONSTRAINT FK_Projects_Users REFERENCES dbo.Users(Id);
GO

IF COL_LENGTH(N'dbo.Projects', N'UpdatedAt') IS NULL
    ALTER TABLE dbo.Projects ADD UpdatedAt DATETIME2 NULL;
GO

-- Демонстрационные значения: у основного проекта — избранное и иконка.
UPDATE dbo.Projects
   SET IsFavorite = 1
 WHERE Name = N'What The Рак?!' AND IsFavorite = 0;
GO

UPDATE dbo.Projects
   SET IconText = UPPER(LEFT(Name, 1))
 WHERE IconText IS NULL;
GO

PRINT N'Готово: поля проектов добавлены.';
GO
