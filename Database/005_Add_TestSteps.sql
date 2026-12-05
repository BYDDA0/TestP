/*
    TestP — шаги тест-кейса и результаты по шагам.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 005_Add_TestSteps.sql
*/

USE [TestP];
GO

IF OBJECT_ID(N'dbo.TestCaseSteps', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestCaseSteps
    (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TestCaseSteps PRIMARY KEY,
        TestCaseId     INT           NOT NULL
            CONSTRAINT FK_TestCaseSteps_Cases REFERENCES dbo.TestCases(Id) ON DELETE CASCADE,
        SortOrder      INT           NOT NULL DEFAULT 0,
        Title          NVARCHAR(300) NULL,
        Scenario       NVARCHAR(MAX) NULL,
        ExpectedResult NVARCHAR(MAX) NULL,
        AttachmentName NVARCHAR(300) NULL
    );

    CREATE INDEX IX_TestCaseSteps_Case ON dbo.TestCaseSteps(TestCaseId, SortOrder);
END
GO

IF COL_LENGTH(N'dbo.TestResults', N'StepResults') IS NULL
    ALTER TABLE dbo.TestResults ADD StepResults NVARCHAR(MAX) NULL;
GO

PRINT N'Готово: шаги тест-кейсов добавлены.';
GO
