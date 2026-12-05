/*
    TestP — "Тестовые планы"
    Скрипт создания и первичного заполнения базы данных.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 001_Create_TestP.sql
*/

IF DB_ID(N'TestP') IS NULL
BEGIN
    CREATE DATABASE [TestP];
END
GO

USE [TestP];
GO

SET NOCOUNT ON;
GO

--------------------------------------------------------------------------------
-- Справочники
--------------------------------------------------------------------------------

IF OBJECT_ID(N'dbo.Statuses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Statuses
    (
        Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Statuses PRIMARY KEY,
        Name       NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Statuses_Name UNIQUE,
        Color      NVARCHAR(20)  NOT NULL DEFAULT N'#9AA5B1',
        SortOrder  INT           NOT NULL DEFAULT 0
    );
END
GO

IF OBJECT_ID(N'dbo.Labels', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Labels
    (
        Id      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Labels PRIMARY KEY,
        Name    NVARCHAR(100) NOT NULL CONSTRAINT UQ_Labels_Name UNIQUE,
        Color   NVARCHAR(20)  NOT NULL DEFAULT N'#2F80ED'
    );
END
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        UserName   NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_UserName UNIQUE,
        Email      NVARCHAR(255) NOT NULL,
        FirstName  NVARCHAR(100) NULL,
        LastName   NVARCHAR(100) NULL,
        Role       NVARCHAR(50)  NOT NULL DEFAULT N'Engineer',
        IsActive   BIT           NOT NULL DEFAULT 1,
        CreatedAt  DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
GO

--------------------------------------------------------------------------------
-- Основные сущности
--------------------------------------------------------------------------------

IF OBJECT_ID(N'dbo.Projects', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Projects
    (
        Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Projects PRIMARY KEY,
        Name         NVARCHAR(200) NOT NULL,
        Description  NVARCHAR(MAX) NULL,
        IsArchived   BIT           NOT NULL DEFAULT 0,
        CreatedAt    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
GO

IF OBJECT_ID(N'dbo.TestSuites', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestSuites
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TestSuites PRIMARY KEY,
        ProjectId       INT           NOT NULL CONSTRAINT FK_TestSuites_Projects REFERENCES dbo.Projects(Id),
        ParentSuiteId   INT           NULL CONSTRAINT FK_TestSuites_Parent REFERENCES dbo.TestSuites(Id),
        Name            NVARCHAR(200) NOT NULL,
        Description     NVARCHAR(MAX) NULL,
        IsArchived      BIT           NOT NULL DEFAULT 0,
        CreatedAt       DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedByUserId INT           NULL CONSTRAINT FK_TestSuites_Users REFERENCES dbo.Users(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.TestCases', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestCases
    (
        Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TestCases PRIMARY KEY,
        SuiteId          INT           NOT NULL CONSTRAINT FK_TestCases_Suites REFERENCES dbo.TestSuites(Id),
        Title            NVARCHAR(300) NOT NULL,
        Description      NVARCHAR(MAX) NULL,
        Preconditions    NVARCHAR(MAX) NULL,
        Steps            NVARCHAR(MAX) NULL,
        ExpectedResult   NVARCHAR(MAX) NULL,
        Priority         NVARCHAR(20)  NOT NULL DEFAULT N'Medium',
        IsArchived       BIT           NOT NULL DEFAULT 0,
        CreatedAt        DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedByUserId  INT           NULL CONSTRAINT FK_TestCases_Users REFERENCES dbo.Users(Id),
        UpdatedAt        DATETIME2     NULL
    );
END
GO

IF OBJECT_ID(N'dbo.TestCaseLabels', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestCaseLabels
    (
        TestCaseId INT NOT NULL CONSTRAINT FK_TCL_Cases REFERENCES dbo.TestCases(Id) ON DELETE CASCADE,
        LabelId    INT NOT NULL CONSTRAINT FK_TCL_Labels REFERENCES dbo.Labels(Id) ON DELETE CASCADE,
        CONSTRAINT PK_TestCaseLabels PRIMARY KEY (TestCaseId, LabelId)
    );
END
GO

IF OBJECT_ID(N'dbo.TestPlans', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestPlans
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TestPlans PRIMARY KEY,
        ProjectId       INT           NOT NULL CONSTRAINT FK_TestPlans_Projects REFERENCES dbo.Projects(Id),
        Name            NVARCHAR(200) NOT NULL,
        Description     NVARCHAR(MAX) NULL,
        IsActive        BIT           NOT NULL DEFAULT 1,
        IsPublic        BIT           NOT NULL DEFAULT 0,
        StartDate       DATE          NULL,
        EndDate         DATE          NULL,
        CreatedAt       DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedByUserId INT           NULL CONSTRAINT FK_TestPlans_Users REFERENCES dbo.Users(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.TestRuns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestRuns
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TestRuns PRIMARY KEY,
        TestPlanId  INT           NOT NULL CONSTRAINT FK_TestRuns_Plans REFERENCES dbo.TestPlans(Id),
        Name        NVARCHAR(200) NOT NULL,
        Version     NVARCHAR(50)  NULL,
        StartedAt   DATETIME2     NULL,
        FinishedAt  DATETIME2     NULL,
        CreatedByUserId INT       NULL CONSTRAINT FK_TestRuns_Users REFERENCES dbo.Users(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.Tests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tests
    (
        Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tests PRIMARY KEY,
        TestRunId        INT NOT NULL CONSTRAINT FK_Tests_Runs REFERENCES dbo.TestRuns(Id) ON DELETE CASCADE,
        TestCaseId       INT NOT NULL CONSTRAINT FK_Tests_Cases REFERENCES dbo.TestCases(Id),
        StatusId         INT NOT NULL CONSTRAINT FK_Tests_Statuses REFERENCES dbo.Statuses(Id),
        AssignedToUserId INT NULL CONSTRAINT FK_Tests_Users REFERENCES dbo.Users(Id),
        Comment          NVARCHAR(MAX) NULL,
        UpdatedAt        DATETIME2 NULL
    );
END
GO

IF OBJECT_ID(N'dbo.TestResults', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TestResults
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TestResults PRIMARY KEY,
        TestId      INT       NOT NULL CONSTRAINT FK_TestResults_Tests REFERENCES dbo.Tests(Id) ON DELETE CASCADE,
        StatusId    INT       NOT NULL CONSTRAINT FK_TestResults_Statuses REFERENCES dbo.Statuses(Id),
        Comment     NVARCHAR(MAX) NULL,
        CreatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CreatedByUserId INT NULL CONSTRAINT FK_TestResults_Users REFERENCES dbo.Users(Id)
    );
END
GO

IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notifications
    (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
        UserId            INT           NOT NULL CONSTRAINT FK_Notifications_Users REFERENCES dbo.Users(Id),
        InitiatorUserId   INT           NULL CONSTRAINT FK_Notifications_Initiator REFERENCES dbo.Users(Id),
        Message           NVARCHAR(500) NOT NULL,
        IsRead            BIT           NOT NULL DEFAULT 0,
        CreatedAt         DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
GO

--------------------------------------------------------------------------------
-- Первичные данные
--------------------------------------------------------------------------------

IF NOT EXISTS (SELECT 1 FROM dbo.Statuses)
BEGIN
    INSERT dbo.Statuses (Name, Color, SortOrder) VALUES
        (N'PASSED',   N'#2E9E5B', 1),
        (N'UNTESTED', N'#9AA5B1', 2),
        (N'SKIPPED',  N'#8C8C8C', 3),
        (N'FAILED',   N'#E05252', 4),
        (N'BROKEN',   N'#E28A2E', 5),
        (N'BLOCKED',  N'#7A5AF8', 6),
        (N'RETEST',   N'#2F80ED', 7);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Labels)
BEGIN
    INSERT dbo.Labels (Name, Color) VALUES
        (N'Функциональное',     N'#2F80ED'),
        (N'Нефункциональное',   N'#9B51E0'),
        (N'UI',                 N'#EB5757'),
        (N'API',                N'#00A3A3'),
        (N'Регресс',            N'#F2994A');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Users)
BEGIN
    INSERT dbo.Users (UserName, Email, FirstName, LastName, Role, IsActive) VALUES
        (N'admin',      N'admin@example.com',      N'Boris',     N'Belozerski', N'Admin',       1),
        (N'teamleader', N'teamleader@example.com', N'Anna',      N'Smirnova',   N'TeamLeader',  1),
        (N'engineer',   N'engineer@example.com',   N'Alexey',    N'Ivanov',     N'Engineer',    1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Projects)
BEGIN
    INSERT dbo.Projects (Name, Description, IsArchived) VALUES
        (N'What The Рак?!',  N'Игровой проект, основной поток тестирования', 0),
        (N'Soul Land',       N'Мобильное приложение',                        0),
        (N'Castle Crashers', N'Архивный проект',                             1),
        (N'Тестовые планы',  N'Демонстрационный проект TestP',                0);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TestSuites)
BEGIN
    DECLARE @p1 INT = (SELECT TOP 1 Id FROM dbo.Projects WHERE Name = N'What The Рак?!');
    DECLARE @p4 INT = (SELECT TOP 1 Id FROM dbo.Projects WHERE Name = N'Тестовые планы');
    DECLARE @u1 INT = (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'admin');

    INSERT dbo.TestSuites (ProjectId, Name, Description, CreatedByUserId) VALUES
        (@p1, N'Нефункциональное тестирование', N'Производительность, безопасность, совместимость', @u1),
        (@p1, N'Тестирование интерфейса',      N'Проверка UI и пользовательских сценариев',      @u1),
        (@p1, N'Функциональное тестирование',   N'Проверка бизнес-логики',                        @u1),
        (@p4, N'Регрессионное тестирование',    N'Набор кейсов для проверки релизов',             @u1);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TestCases)
BEGIN
    DECLARE @s1 INT = (SELECT TOP 1 Id FROM dbo.TestSuites WHERE Name = N'Нефункциональное тестирование');
    DECLARE @s2 INT = (SELECT TOP 1 Id FROM dbo.TestSuites WHERE Name = N'Тестирование интерфейса');
    DECLARE @s3 INT = (SELECT TOP 1 Id FROM dbo.TestSuites WHERE Name = N'Функциональное тестирование');
    DECLARE @s4 INT = (SELECT TOP 1 Id FROM dbo.TestSuites WHERE Name = N'Регрессионное тестирование');
    DECLARE @adminId INT = (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'admin');

    INSERT dbo.TestCases (SuiteId, Title, Description, Preconditions, Steps, ExpectedResult, Priority, CreatedByUserId) VALUES
        (@s1, N'Загрузка главной страницы за менее чем 3 секунды', N'Проверка времени отклика', N'Стабильное соединение', N'Открыть главную страницу', N'Страница загружается не более 3 сек', N'High', @adminId),
        (@s1, N'Работа при 1000 параллельных пользователей',       N'Нагрузочное тестирование', N'Выделен стенд',         N'Запустить нагрузку 1000 RPS', N'Нет ошибок 5xx', N'High', @adminId),
        (@s1, N'Проверка совместимости с Windows 10',              N'Кросс-платформенность',    N'Установлен Windows 10', N'Запустить приложение', N'Приложение работает без ошибок', N'Medium', @adminId),
        (@s2, N'Отображение меню навигации',                       N'Проверка бокового меню',   N'Пользователь авторизован', N'Открыть главное окно', N'Все пункты меню видны', N'Medium', @adminId),
        (@s2, N'Поиск по тестовым наборам',                        N'Проверка строки поиска',   N'Есть тестовые наборы',  N'Ввести запрос в поиск', N'Отображаются найденные наборы', N'Medium', @adminId),
        (@s2, N'Переключение светлой и тёмной темы',               N'Проверка настроек интерфейса', N'Открыт профиль',   N'Сменить тему', N'Тема применяется сразу', N'Low', @adminId),
        (@s3, N'Создание нового тест-кейса',                       N'Основной сценарий',        N'Есть доступ к набору',  N'Нажать + Тест Кейс и заполнить форму', N'Кейс сохранён в БД', N'High', @adminId),
        (@s3, N'Изменение статуса теста',                          N'Работа со статусами',      N'Тест назначен пользователю', N'Изменить статус на PASSED', N'Статус обновлён', N'High', @adminId),
        (@s4, N'Прогон регрессионного набора перед релизом',       N'Регресс',                  N'Собрана релизная версия', N'Запустить прогон', N'Все критичные кейсы PASSED', N'High', @adminId),
        (@s4, N'Проверка/logs ошибок при падении теста',           N'Диагностика',              N'Воспроизведён баг',     N'Открыть результат теста', N'Лог доступен', N'Low', @adminId);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TestPlans)
BEGIN
    DECLARE @proj INT = (SELECT TOP 1 Id FROM dbo.Projects WHERE Name = N'What The Рак?!');
    DECLARE @creator INT = (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'admin');

    INSERT dbo.TestPlans (ProjectId, Name, Description, IsActive, IsPublic, StartDate, EndDate, CreatedByUserId) VALUES
        (@proj, N'Тест для отборочного этапа', N'Планы на отборочный этап', 1, 1, '2026-09-30', '2026-10-15', @creator),
        (@proj, N'Регресс релиза 2.2.1',       N'Проверка планируемого релиза', 1, 0, '2026-11-03', '2026-11-10', @creator),
        (@proj, N'Смоук-тестирование',         N'Быстрая проверка сборки', 0, 0, '2026-10-01', '2026-10-02', @creator);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TestRuns)
BEGIN
    INSERT dbo.TestRuns (TestPlanId, Name, Version, StartedAt, CreatedByUserId)
    SELECT Id, N'Прогон 1', N'2.2.1', '2026-11-03T09:00:00', (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'admin')
    FROM dbo.TestPlans WHERE Name = N'Регресс релиза 2.2.1';

    INSERT dbo.TestRuns (TestPlanId, Name, Version, StartedAt, CreatedByUserId)
    SELECT Id, N'Прогон 1', N'1.0', '2026-09-30T10:00:00', (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'teamleader')
    FROM dbo.TestPlans WHERE Name = N'Тест для отборочного этапа';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Tests)
BEGIN
    DECLARE @run INT = (SELECT TOP 1 Id FROM dbo.TestRuns WHERE Name = N'Прогон 1');
    DECLARE @stPassed INT = (SELECT Id FROM dbo.Statuses WHERE Name = N'PASSED');
    DECLARE @stUntested INT = (SELECT Id FROM dbo.Statuses WHERE Name = N'UNTESTED');
    DECLARE @stFailed INT = (SELECT Id FROM dbo.Statuses WHERE Name = N'FAILED');
    DECLARE @stBlocked INT = (SELECT Id FROM dbo.Statuses WHERE Name = N'BLOCKED');
    DECLARE @i INT = 1;

    WHILE @i <= 10
    BEGIN
        INSERT dbo.Tests (TestRunId, TestCaseId, StatusId, AssignedToUserId, UpdatedAt)
        SELECT @run, c.Id,
               CASE WHEN @i <= 5 THEN @stPassed
                    WHEN @i = 6 THEN @stFailed
                    WHEN @i = 7 THEN @stBlocked
                    ELSE @stUntested END,
               (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'engineer'),
               SYSUTCDATETIME()
        FROM (SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn FROM dbo.TestCases) c
        WHERE c.rn = @i;

        SET @i = @i + 1;
    END
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.TestCaseLabels)
BEGIN
    INSERT dbo.TestCaseLabels (TestCaseId, LabelId)
    SELECT c.Id, l.Id FROM dbo.TestCases c CROSS JOIN dbo.Labels l
    WHERE c.Id <= 4 AND l.Name IN (N'Функциональное', N'UI');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Notifications)
BEGIN
    DECLARE @uid INT = (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'admin');
    DECLARE @init INT = (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'teamleader');

    INSERT dbo.Notifications (UserId, InitiatorUserId, Message, IsRead, CreatedAt) VALUES
        (@uid, @init, N'Назначен тест в плане «Регресс релиза 2.2.1»', 0, '2026-11-20T12:15:00'),
        (@uid, @init, N'Обновлён статус тест-кейса "Создание нового тест-кейса"', 0, '2026-11-21T09:40:00'),
        (@uid, NULL,  N'Тестовый план «Смоук-тестирование» завершён', 1, '2026-11-22T18:05:00');
END
GO

PRINT N'Готово: база TestP создана и заполнена.';
GO
