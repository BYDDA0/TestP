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
