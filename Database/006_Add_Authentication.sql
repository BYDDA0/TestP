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
