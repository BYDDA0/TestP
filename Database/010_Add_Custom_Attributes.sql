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
