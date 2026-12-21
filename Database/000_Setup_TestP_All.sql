/*
    TestP — единая установка базы данных.
    Объединяет скрипты 001–012 в правильном порядке: создание базы и таблиц,
    поля форм, демо-данные, авторизация, вложения, уведомления, атрибуты,
    доступ к проектам и интеграции.

    Запуск в SSMS: открыть файл и нажать «Выполнить» (F5).
    Запуск из командной строки:
        sqlcmd -S <сервер> -E -C -f 65001 -i 000_Setup_TestP_All.sql
    Скрипт безопасен при повторном выполнении.
*/

-- ============================================================================
-- 001_Create_TestP.sql
-- ============================================================================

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
        UserId            INT           NULL CONSTRAINT FK_Notifications_Users REFERENCES dbo.Users(Id),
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

-- ============================================================================
-- 002_Add_EditorFields.sql
-- ============================================================================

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

-- ============================================================================
-- 003_Add_ProjectFields.sql
-- ============================================================================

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

-- ============================================================================
-- 004_Restore_Demo_Suite.sql
-- ============================================================================

/*
    TestP — восстановление демонстрационного набора «Нефункциональное тестирование»
    и его кейсов после проверки каскадного удаления.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 004_Restore_Demo_Suite.sql
*/

USE [TestP];
GO

SET NOCOUNT ON;

DECLARE @p1 INT = (SELECT TOP 1 Id FROM dbo.Projects WHERE Name = N'What The Рак?!');
DECLARE @adminId INT = (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'admin');
DECLARE @engineerId INT = (SELECT TOP 1 Id FROM dbo.Users WHERE UserName = N'engineer');

IF NOT EXISTS (SELECT 1 FROM dbo.TestSuites
                WHERE ProjectId = @p1 AND Name = N'Нефункциональное тестирование')
BEGIN
    INSERT dbo.TestSuites (ProjectId, Name, Description, CreatedByUserId)
    VALUES (@p1, N'Нефункциональное тестирование',
            N'Производительность, безопасность, совместимость', @adminId);
END

DECLARE @s1 INT = (SELECT TOP 1 Id FROM dbo.TestSuites
                    WHERE ProjectId = @p1 AND Name = N'Нефункциональное тестирование');

IF NOT EXISTS (SELECT 1 FROM dbo.TestCases WHERE SuiteId = @s1 AND Title = N'Загрузка главной страницы за менее чем 3 секунды')
    INSERT dbo.TestCases (SuiteId, Title, Description, Preconditions, Steps, ExpectedResult, Priority, CreatedByUserId)
    VALUES (@s1, N'Загрузка главной страницы за менее чем 3 секунды', N'Проверка времени отклика',
            N'Стабильное соединение', N'Открыть главную страницу',
            N'Страница загружается не более 3 сек', N'High', @adminId);

IF NOT EXISTS (SELECT 1 FROM dbo.TestCases WHERE SuiteId = @s1 AND Title = N'Работа при 1000 параллельных пользователей')
    INSERT dbo.TestCases (SuiteId, Title, Description, Preconditions, Steps, ExpectedResult, Priority, CreatedByUserId)
    VALUES (@s1, N'Работа при 1000 параллельных пользователей', N'Нагрузочное тестирование',
            N'Выделен стенд', N'Запустить нагрузку 1000 RPS',
            N'Нет ошибок 5xx', N'High', @adminId);

IF NOT EXISTS (SELECT 1 FROM dbo.TestCases WHERE SuiteId = @s1 AND Title = N'Проверка совместимости с Windows 10')
    INSERT dbo.TestCases (SuiteId, Title, Description, Preconditions, Steps, ExpectedResult, Priority, CreatedByUserId)
    VALUES (@s1, N'Проверка совместимости с Windows 10', N'Кросс-платформенность',
            N'Установлен Windows 10', N'Запустить приложение',
            N'Приложение работает без ошибок', N'Medium', @adminId);

-- Лейблы: восстановленные кейсы + первый кейс набора «Тестирование интерфейса» (как в сиде).
INSERT dbo.TestCaseLabels (TestCaseId, LabelId)
SELECT c.Id, l.Id
  FROM dbo.TestCases c
  JOIN dbo.TestSuites s ON s.Id = c.SuiteId
 CROSS JOIN dbo.Labels l
 WHERE s.ProjectId = @p1
   AND l.Name IN (N'Функциональное', N'UI')
   AND (c.SuiteId = @s1 OR c.Title = N'Отображение меню навигации')
   AND NOT EXISTS (SELECT 1 FROM dbo.TestCaseLabels x
                    WHERE x.TestCaseId = c.Id AND x.LabelId = l.Id);

-- Тесты в прогоне 1 (план «Регресс релиза 2.2.1»): восстановленные кейсы были PASSED.
DECLARE @runId INT = (SELECT TOP 1 Id FROM dbo.TestRuns WHERE TestPlanId = 2 AND Name = N'Прогон 1');
DECLARE @passedId INT = (SELECT Id FROM dbo.Statuses WHERE Name = N'PASSED');

IF @runId IS NOT NULL
BEGIN
    INSERT dbo.Tests (TestRunId, TestCaseId, StatusId, AssignedToUserId, UpdatedAt)
    SELECT @runId, c.Id, @passedId, @engineerId, SYSUTCDATETIME()
      FROM dbo.TestCases c
     WHERE c.SuiteId = @s1
       AND NOT EXISTS (SELECT 1 FROM dbo.Tests t
                        WHERE t.TestRunId = @runId AND t.TestCaseId = c.Id);
END

PRINT N'Готово: демонстрационный набор восстановлен.';
GO

-- ============================================================================
-- 005_Add_TestSteps.sql
-- ============================================================================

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

-- ============================================================================
-- 006_Add_Authentication.sql
-- ============================================================================

/*
    TestP — авторизация: пароли демонстрационных пользователей и владельцы проектов.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 006_Add_Authentication.sql

    Пароли (PBKDF2-SHA256, 100 000 итераций):
        admin      / admin123
        teamleader / teamleader123
        engineer   / engineer123

    Хеши задаются только если пароль ещё не установлен, поэтому повторный
    запуск миграции не сбрасывает пароли, изменённые через интерфейс.
*/

USE [TestP];
GO

IF COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NULL
    ALTER TABLE dbo.Users ADD PasswordHash NVARCHAR(255) NULL;
GO

UPDATE dbo.Users
   SET PasswordHash = N'y0+gl0Jx9XklOeizoGJI3A==:3vBvIATLVlMpHqNMn1j3iWxEb/ZQy0dfYaPjXW6gdIs='
 WHERE UserName = N'admin' AND PasswordHash IS NULL;
GO

UPDATE dbo.Users
   SET PasswordHash = N'5cd/A20b9jn1SkMS/C53gg==:cM/zgI8Mvs7l1cksGmMP8F5Aj0MlOk1mY/6z4VaPNnA='
 WHERE UserName = N'teamleader' AND PasswordHash IS NULL;
GO

UPDATE dbo.Users
   SET PasswordHash = N'R5yMYlZ7dsgzuBxNXSp9hQ==:88OAQvOUPF6jI9qiwL20Z9yKHvfHWfDzuSbC8eaPgpI='
 WHERE UserName = N'engineer' AND PasswordHash IS NULL;
GO

-- Существующие проекты без владельца закрепляем за администратором,
-- чтобы обычные пользователи не видели чужие проекты.
IF COL_LENGTH(N'dbo.Projects', N'CreatedByUserId') IS NOT NULL
    UPDATE dbo.Projects
       SET CreatedByUserId = (SELECT TOP (1) Id FROM dbo.Users WHERE Role = N'Admin' ORDER BY Id)
     WHERE CreatedByUserId IS NULL;
GO

PRINT N'Готово: авторизация настроена.';
GO

-- ============================================================================
-- 007_Add_Attachments.sql
-- ============================================================================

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

-- ============================================================================
-- 008_Add_ProjectIcon.sql
-- ============================================================================

IF COL_LENGTH('dbo.Projects', 'IconPath') IS NULL
BEGIN
    ALTER TABLE dbo.Projects ADD IconPath nvarchar(400) NULL;
END;
GO

-- ============================================================================
-- 009_Global_Notifications.sql
-- ============================================================================

-- Уведомления становятся общими для всех пользователей:
-- UserId больше не задаёт получателя, поэтому существующие привязки сбрасываются,
-- а столбец допускает NULL для новых записей.
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_Notifications_Users'
      AND parent_object_id = OBJECT_ID(N'dbo.Notifications'))
BEGIN
    ALTER TABLE dbo.Notifications DROP CONSTRAINT FK_Notifications_Users;
END;
GO

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Notifications')
      AND name = N'UserId'
      AND is_nullable = 0)
BEGIN
    ALTER TABLE dbo.Notifications ALTER COLUMN UserId INT NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_Notifications_Users'
      AND parent_object_id = OBJECT_ID(N'dbo.Notifications'))
BEGIN
    ALTER TABLE dbo.Notifications
        ADD CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id);
END;
GO

UPDATE dbo.Notifications SET UserId = NULL WHERE UserId IS NOT NULL;
GO

-- ============================================================================
-- 010_Add_Custom_Attributes.sql
-- ============================================================================

/*
    TestP — пользовательские атрибуты сущностей.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 010_Add_Custom_Attributes.sql

    EntityType задаёт вид сущности (например, TestSuite), EntityId — её идентификатор.
    Атрибут состоит из имени и многострочного значения.
*/

USE [TestP];
GO

IF OBJECT_ID(N'dbo.CustomAttributes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomAttributes
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomAttributes PRIMARY KEY,
        EntityType  NVARCHAR(30)  NOT NULL,
        EntityId    INT           NOT NULL,
        [Name]      NVARCHAR(200) NOT NULL,
        [Value]     NVARCHAR(MAX) NULL,
        SortOrder   INT           NOT NULL CONSTRAINT DF_CustomAttributes_SortOrder DEFAULT 0
    );
END
GO

-- Совместимость с ранней версией скрипта, где был столбец формата значения.
IF COL_LENGTH(N'dbo.CustomAttributes', N'ValueType') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.default_constraints
               WHERE name = N'DF_CustomAttributes_ValueType'
                 AND parent_object_id = OBJECT_ID(N'dbo.CustomAttributes'))
        ALTER TABLE dbo.CustomAttributes DROP CONSTRAINT DF_CustomAttributes_ValueType;

    ALTER TABLE dbo.CustomAttributes DROP COLUMN ValueType;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_CustomAttributes_Entity'
                 AND object_id = OBJECT_ID(N'dbo.CustomAttributes'))
    CREATE INDEX IX_CustomAttributes_Entity
        ON dbo.CustomAttributes (EntityType, EntityId, SortOrder);
GO

PRINT N'Готово: пользовательские атрибуты настроены.';
GO

-- ============================================================================
-- 011_Add_Project_Access.sql
-- ============================================================================

/*
    TestP — управление доступом к проектам.
    Запуск: sqlcmd -S GamePC -E -C -f 65001 -i 011_Add_Project_Access.sql

    Участник проекта получает доступ к проекту и всем его наборам, кейсам и планам.
    Роль участника: Admin (может управлять доступом) или User (только работа с проектом).
    Владелец проекта автоматически добавляется как Admin.
*/

USE [TestP];
GO

IF OBJECT_ID(N'dbo.ProjectMembers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectMembers
    (
        ProjectId  INT          NOT NULL
            CONSTRAINT FK_ProjectMembers_Projects REFERENCES dbo.Projects(Id) ON DELETE CASCADE,
        UserId     INT          NOT NULL
            CONSTRAINT FK_ProjectMembers_Users REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        Role       NVARCHAR(20) NOT NULL
            CONSTRAINT DF_ProjectMembers_Role DEFAULT N'User',
        CreatedAt  DATETIME2    NOT NULL
            CONSTRAINT DF_ProjectMembers_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_ProjectMembers PRIMARY KEY (ProjectId, UserId),
        CONSTRAINT CK_ProjectMembers_Role CHECK (Role IN (N'Admin', N'User'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_ProjectMembers_UserId'
                 AND object_id = OBJECT_ID(N'dbo.ProjectMembers'))
    CREATE INDEX IX_ProjectMembers_UserId ON dbo.ProjectMembers (UserId);
GO

-- Владельцы существующих проектов получают доступ администратора.
INSERT dbo.ProjectMembers (ProjectId, UserId, Role)
SELECT p.Id, p.CreatedByUserId, N'Admin'
FROM dbo.Projects p
WHERE p.CreatedByUserId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.ProjectMembers pm
                  WHERE pm.ProjectId = p.Id AND pm.UserId = p.CreatedByUserId);
GO

PRINT N'Готово: управление доступом к проектам настроено.';
GO

-- ============================================================================
-- 012_Add_Integrations.sql
-- ============================================================================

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

