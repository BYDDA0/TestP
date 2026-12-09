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
