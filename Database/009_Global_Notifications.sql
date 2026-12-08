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
