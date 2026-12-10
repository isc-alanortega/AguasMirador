/* ============================================================================
  Renombra constraints SOLO en schema TAMIA:
    *_AMIA_*  → *_TAMIA_*
    *_TAIMA_* → *_TAMIA_*
  Tipos: PK, UQ, FK, DF, CK. Sin cambiar datos.
============================================================================ */
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAMIA')
BEGIN
    RAISERROR(N'No existe schema TAMIA.', 16, 1);
    RETURN;
END
GO

DECLARE @renamed INT = 0, @skipped INT = 0, @failed INT = 0, @candidates INT = 0;
DECLARE @old SYSNAME, @new NVARCHAR(256), @qualified NVARCHAR(512);

DECLARE @work TABLE (OldName SYSNAME NOT NULL PRIMARY KEY);

INSERT INTO @work (OldName)
SELECT kc.name
FROM sys.key_constraints kc
INNER JOIN sys.tables t ON kc.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA'
  AND (kc.name LIKE N'%AMIA%' OR kc.name LIKE N'%TAIMA%')
UNION
SELECT fk.name
FROM sys.foreign_keys fk
INNER JOIN sys.tables t ON fk.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA'
  AND (fk.name LIKE N'%AMIA%' OR fk.name LIKE N'%TAIMA%')
UNION
SELECT dc.name
FROM sys.default_constraints dc
INNER JOIN sys.tables t ON dc.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA'
  AND (dc.name LIKE N'%AMIA%' OR dc.name LIKE N'%TAIMA%')
UNION
SELECT ck.name
FROM sys.check_constraints ck
INNER JOIN sys.tables t ON ck.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA'
  AND (ck.name LIKE N'%AMIA%' OR ck.name LIKE N'%TAIMA%');

SELECT @candidates = COUNT(*) FROM @work;
PRINT CONCAT(N'Candidatos: ', @candidates);

DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
    SELECT OldName FROM @work ORDER BY OldName;

OPEN cur;
FETCH NEXT FROM cur INTO @old;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- Token-safe: primero typo TAIMA, luego AMIA (nunca REPLACE('AMIA','TAMIA') suelto)
    SET @new = @old;
    SET @new = REPLACE(@new, N'_TAIMA_', N'_TAMIA_');
    SET @new = REPLACE(@new, N'PK_TAIMA_', N'PK_TAMIA_');
    SET @new = REPLACE(@new, N'FK_TAIMA_', N'FK_TAMIA_');
    SET @new = REPLACE(@new, N'UQ_TAIMA_', N'UQ_TAMIA_');
    SET @new = REPLACE(@new, N'DF_TAIMA_', N'DF_TAMIA_');
    SET @new = REPLACE(@new, N'CK_TAIMA_', N'CK_TAMIA_');
    SET @new = REPLACE(@new, N'_AMIA_', N'_TAMIA_');
    SET @new = REPLACE(@new, N'PK_AMIA_', N'PK_TAMIA_');
    SET @new = REPLACE(@new, N'FK_AMIA_', N'FK_TAMIA_');
    SET @new = REPLACE(@new, N'UQ_AMIA_', N'UQ_TAMIA_');
    SET @new = REPLACE(@new, N'DF_AMIA_', N'DF_TAMIA_');
    SET @new = REPLACE(@new, N'CK_AMIA_', N'CK_TAMIA_');

    IF @new = @old
    BEGIN
        -- Nombre con AMIA/TAIMA en otro patrón; forzar tokens comunes
        IF @old LIKE N'DF_TAIMA%' AND @old NOT LIKE N'DF_TAMIA%'
            SET @new = STUFF(@old, 1, 8, N'DF_TAMIA');
        ELSE IF @old LIKE N'PK_TAIMA%' AND @old NOT LIKE N'PK_TAMIA%'
            SET @new = STUFF(@old, 1, 8, N'PK_TAMIA');
    END

    IF @new = @old OR LEN(@new) = 0
    BEGIN
        PRINT CONCAT(N'SKIP (sin cambio): ', @old);
        SET @skipped += 1;
    END
    ELSE IF EXISTS (
        SELECT 1 FROM sys.objects o
        INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
        WHERE s.name = N'TAMIA' AND o.name = @new)
    BEGIN
        PRINT CONCAT(N'SKIP (destino existe): ', @old, N' → ', @new);
        SET @skipped += 1;
    END
    ELSE
    BEGIN
        BEGIN TRY
            SET @qualified = N'TAMIA.' + QUOTENAME(@old);
            EXEC sp_rename @objname = @qualified, @newname = @new, @objtype = N'OBJECT';
            PRINT CONCAT(N'OK ', @old, N' → ', @new);
            SET @renamed += 1;
        END TRY
        BEGIN CATCH
            PRINT CONCAT(N'FAIL ', @old, N': ', ERROR_MESSAGE());
            SET @failed += 1;
        END CATCH
    END

    FETCH NEXT FROM cur INTO @old;
END
CLOSE cur;
DEALLOCATE cur;

PRINT CONCAT(N'Renombrados=', @renamed, N' omitidos=', @skipped, N' fallidos=', @failed);

/* Duplicados: si quedó FK_AMIA_* y ya existe FK_TAMIA_* equivalente, dropear el AMIA */
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AMIA_IaHallazgo_Analisis' AND parent_object_id = OBJECT_ID(N'TAMIA.IaHallazgo'))
   AND EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TAMIA_IaHallazgo_Analisis' AND parent_object_id = OBJECT_ID(N'TAMIA.IaHallazgo'))
    ALTER TABLE TAMIA.IaHallazgo DROP CONSTRAINT FK_AMIA_IaHallazgo_Analisis;

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AMIA_PedidoDetalle_Pedido' AND parent_object_id = OBJECT_ID(N'TAMIA.PedidoDetalle'))
   AND EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TAMIA_PedidoDetalle_Pedido' AND parent_object_id = OBJECT_ID(N'TAMIA.PedidoDetalle'))
    ALTER TABLE TAMIA.PedidoDetalle DROP CONSTRAINT FK_AMIA_PedidoDetalle_Pedido;

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AMIA_ProductoAtributo_Producto' AND parent_object_id = OBJECT_ID(N'TAMIA.ProductoAtributo'))
   AND EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TAMIA_ProductoAtributo_Producto' AND parent_object_id = OBJECT_ID(N'TAMIA.ProductoAtributo'))
    ALTER TABLE TAMIA.ProductoAtributo DROP CONSTRAINT FK_AMIA_ProductoAtributo_Producto;

PRINT N'Duplicados FK_AMIA_* (si existían) eliminados.';

SELECT N'residuo PK/UQ AMIA' AS tipo, COUNT(*) AS cnt
FROM sys.key_constraints kc
INNER JOIN sys.tables t ON kc.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA' AND kc.name LIKE N'%AMIA%' AND kc.name NOT LIKE N'%TAMIA%'
UNION ALL
SELECT N'residuo PK/UQ TAIMA', COUNT(*)
FROM sys.key_constraints kc
INNER JOIN sys.tables t ON kc.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA' AND kc.name LIKE N'%TAIMA%'
UNION ALL
SELECT N'residuo FK AMIA/TAIMA', COUNT(*)
FROM sys.foreign_keys fk
INNER JOIN sys.tables t ON fk.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA' AND (fk.name LIKE N'%AMIA%' OR fk.name LIKE N'%TAIMA%') AND fk.name NOT LIKE N'%TAMIA%'
UNION ALL
SELECT N'residuo DF AMIA', COUNT(*)
FROM sys.default_constraints dc
INNER JOIN sys.tables t ON dc.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA' AND dc.name LIKE N'%AMIA%' AND dc.name NOT LIKE N'%TAMIA%'
UNION ALL
SELECT N'residuo DF TAIMA', COUNT(*)
FROM sys.default_constraints dc
INNER JOIN sys.tables t ON dc.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA' AND dc.name LIKE N'%TAIMA%'
UNION ALL
SELECT N'PK/UQ con prefijo TAMIA', COUNT(*)
FROM sys.key_constraints kc
INNER JOIN sys.tables t ON kc.parent_object_id = t.object_id
INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
WHERE s.name = N'TAMIA' AND kc.name LIKE N'%TAMIA%';
GO
