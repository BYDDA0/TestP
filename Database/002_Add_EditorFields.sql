/*
    TestP — поля для форм создания/редактирования.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 002_Add_EditorFields.sql
*/

USE [TestP];
GO

IF COL_LENGTH(N'dbo.TestCases', N'Postconditions') IS NULL
    ALTER TABLE dbo.TestCases ADD Postconditions NVARCHAR(MAX) NULL;
GO

IF COL_LENGTH(N'dbo.TestCases', N'Estimate') IS NULL
    ALTER TABLE dbo.TestCases ADD Estimate NVARCHAR(50) NULL;
GO

IF COL_LENGTH(N'dbo.TestPlans', N'ParentPlanId') IS NULL
    ALTER TABLE dbo.TestPlans ADD ParentPlanId INT NULL
        CONSTRAINT FK_TestPlans_Parent REFERENCES dbo.TestPlans(Id);
GO

IF COL_LENGTH(N'dbo.TestPlans', N'Parameters') IS NULL
    ALTER TABLE dbo.TestPlans ADD Parameters NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL
    ALTER TABLE dbo.Users ADD PasswordHash NVARCHAR(300) NULL;
GO

PRINT N'Готово: поля для редакторов добавлены.';
GO
