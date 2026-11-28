USE SistemaInventarioVentas;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @sql NVARCHAR(MAX);

    -- Quitar la restricción única del código anterior de Clientes, si existe.
    SET @sql = NULL;
    SELECT @sql = COALESCE(@sql + N';', N'')
        + N'ALTER TABLE dbo.Clientes DROP CONSTRAINT ' + QUOTENAME(kc.name)
    FROM sys.key_constraints AS kc
    INNER JOIN sys.index_columns AS ic
        ON ic.object_id = kc.parent_object_id
       AND ic.index_id = kc.unique_index_id
    INNER JOIN sys.columns AS c
        ON c.object_id = ic.object_id
       AND c.column_id = ic.column_id
    WHERE kc.parent_object_id = OBJECT_ID(N'dbo.Clientes')
      AND kc.type = N'UQ'
      AND c.name = N'Codigo';

    IF @sql IS NOT NULL
        EXEC sys.sp_executesql @sql;

    -- Quitar índices independientes del código anterior de Clientes, si existen.
    SET @sql = NULL;
    SELECT @sql = COALESCE(@sql + N';', N'')
        + N'DROP INDEX ' + QUOTENAME(i.name) + N' ON dbo.Clientes'
    FROM sys.indexes AS i
    INNER JOIN sys.index_columns AS ic
        ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    INNER JOIN sys.columns AS c
        ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'dbo.Clientes')
      AND i.is_primary_key = 0
      AND i.is_unique_constraint = 0
      AND c.name = N'Codigo';

    IF @sql IS NOT NULL
        EXEC sys.sp_executesql @sql;

    IF COL_LENGTH(N'dbo.Clientes', N'Codigo') IS NOT NULL
        ALTER TABLE dbo.Clientes DROP COLUMN Codigo;

    -- Quitar la restricción única del código anterior de Proveedores, si existe.
    SET @sql = NULL;
    SELECT @sql = COALESCE(@sql + N';', N'')
        + N'ALTER TABLE dbo.Proveedores DROP CONSTRAINT ' + QUOTENAME(kc.name)
    FROM sys.key_constraints AS kc
    INNER JOIN sys.index_columns AS ic
        ON ic.object_id = kc.parent_object_id
       AND ic.index_id = kc.unique_index_id
    INNER JOIN sys.columns AS c
        ON c.object_id = ic.object_id
       AND c.column_id = ic.column_id
    WHERE kc.parent_object_id = OBJECT_ID(N'dbo.Proveedores')
      AND kc.type = N'UQ'
      AND c.name = N'Codigo';

    IF @sql IS NOT NULL
        EXEC sys.sp_executesql @sql;

    -- Quitar índices independientes del código anterior de Proveedores, si existen.
    SET @sql = NULL;
    SELECT @sql = COALESCE(@sql + N';', N'')
        + N'DROP INDEX ' + QUOTENAME(i.name) + N' ON dbo.Proveedores'
    FROM sys.indexes AS i
    INNER JOIN sys.index_columns AS ic
        ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    INNER JOIN sys.columns AS c
        ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'dbo.Proveedores')
      AND i.is_primary_key = 0
      AND i.is_unique_constraint = 0
      AND c.name = N'Codigo';

    IF @sql IS NOT NULL
        EXEC sys.sp_executesql @sql;

    IF COL_LENGTH(N'dbo.Proveedores', N'Codigo') IS NOT NULL
        ALTER TABLE dbo.Proveedores DROP COLUMN Codigo;

    -- Agregar la cédula del proveedor si todavía no existe.
    IF COL_LENGTH(N'dbo.Proveedores', N'Cedula') IS NULL
        ALTER TABLE dbo.Proveedores ADD Cedula NVARCHAR(30) NULL;

    COMMIT TRANSACTION;
    PRINT N'Cambios aplicados: se quitaron los códigos de clientes y proveedores, y se agregó Cedula a Proveedores.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO
