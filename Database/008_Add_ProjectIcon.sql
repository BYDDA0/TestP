IF COL_LENGTH('dbo.Projects', 'IconPath') IS NULL
BEGIN
    ALTER TABLE dbo.Projects ADD IconPath nvarchar(400) NULL;
END;
GO
