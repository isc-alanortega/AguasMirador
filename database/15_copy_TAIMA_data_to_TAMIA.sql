/* ============================================================================
  Copia TODA la data de schema TAIMA → TAMIA (tablas compartidas).
  Conserva IDs (IDENTITY_INSERT). No toca tablas solo-TAMIA
  (HandyProbe*, InventarioHandy, SatCatalogoHandy, ListaPrecio, etc.).

  Precondición: ambos schemas existen; columnas alineadas.
  Ejecutar en Engrama.
============================================================================ */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAIMA')
BEGIN
    RAISERROR(N'No existe schema TAIMA (origen). Abortado.', 16, 1);
    RETURN;
END
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAMIA')
BEGIN
    RAISERROR(N'No existe schema TAMIA (destino). Abortado.', 16, 1);
    RETURN;
END
GO

BEGIN TRY
    BEGIN TRAN;

    /* 1) Desactivar FKs en TAMIA (tablas compartidas) */
    DECLARE @sqlFkOff NVARCHAR(MAX) = N'';
    SELECT @sqlFkOff = @sqlFkOff +
        N'ALTER TABLE TAMIA.' + QUOTENAME(t.name) + N' NOCHECK CONSTRAINT ALL;'
    FROM sys.tables t
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAMIA'
      AND EXISTS (
          SELECT 1 FROM sys.tables t2
          INNER JOIN sys.schemas s2 ON t2.schema_id = s2.schema_id
          WHERE s2.name = N'TAIMA' AND t2.name = t.name);
    IF LEN(@sqlFkOff) > 0 EXEC sp_executesql @sqlFkOff;
    PRINT 'FKs TAMIA desactivadas (nocheck).';

    /* 2) Copiar cada tabla compartida */
    DECLARE @tbl SYSNAME;
    DECLARE @sql NVARCHAR(MAX);
    DECLARE @srcCnt BIGINT, @dstCnt BIGINT;
    DECLARE @hasIdentity BIT;
    DECLARE @cols NVARCHAR(MAX);

    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
        SELECT t.name
        FROM sys.tables t
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        WHERE s.name = N'TAIMA'
          AND EXISTS (
              SELECT 1 FROM sys.tables t2
              INNER JOIN sys.schemas s2 ON t2.schema_id = s2.schema_id
              WHERE s2.name = N'TAMIA' AND t2.name = t.name)
        ORDER BY t.name;

    OPEN cur;
    FETCH NEXT FROM cur INTO @tbl;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        -- Contar origen
        SET @sql = N'SELECT @c = COUNT_BIG(*) FROM TAIMA.' + QUOTENAME(@tbl) + N';';
        EXEC sp_executesql @sql, N'@c BIGINT OUTPUT', @c = @srcCnt OUTPUT;

        -- Vaciar destino
        SET @sql = N'DELETE FROM TAMIA.' + QUOTENAME(@tbl) + N';';
        EXEC sp_executesql @sql;

        IF @srcCnt > 0
        BEGIN
            -- Columnas comunes (todas deberían coincidir)
            SELECT @cols = STUFF((
                SELECT N',' + QUOTENAME(c1.name)
                FROM sys.columns c1
                INNER JOIN sys.tables t1 ON c1.object_id = t1.object_id
                INNER JOIN sys.schemas s1 ON t1.schema_id = s1.schema_id
                WHERE s1.name = N'TAIMA' AND t1.name = @tbl
                  AND c1.is_computed = 0
                  AND EXISTS (
                      SELECT 1
                      FROM sys.columns c2
                      INNER JOIN sys.tables t2 ON c2.object_id = t2.object_id
                      INNER JOIN sys.schemas s2 ON t2.schema_id = s2.schema_id
                      WHERE s2.name = N'TAMIA' AND t2.name = @tbl AND c2.name = c1.name
                        AND c2.is_computed = 0)
                ORDER BY c1.column_id
                FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 1, N'');

            SET @hasIdentity = CASE WHEN EXISTS (
                SELECT 1 FROM sys.columns c
                INNER JOIN sys.tables t ON c.object_id = t.object_id
                INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
                WHERE s.name = N'TAIMA' AND t.name = @tbl AND c.is_identity = 1) THEN 1 ELSE 0 END;

            IF @hasIdentity = 1
                SET @sql = N'SET IDENTITY_INSERT TAMIA.' + QUOTENAME(@tbl) + N' ON;
INSERT INTO TAMIA.' + QUOTENAME(@tbl) + N' (' + @cols + N')
SELECT ' + @cols + N' FROM TAIMA.' + QUOTENAME(@tbl) + N';
SET IDENTITY_INSERT TAMIA.' + QUOTENAME(@tbl) + N' OFF;';
            ELSE
                SET @sql = N'INSERT INTO TAMIA.' + QUOTENAME(@tbl) + N' (' + @cols + N')
SELECT ' + @cols + N' FROM TAIMA.' + QUOTENAME(@tbl) + N';';

            EXEC sp_executesql @sql;
        END

        SET @sql = N'SELECT @c = COUNT_BIG(*) FROM TAMIA.' + QUOTENAME(@tbl) + N';';
        EXEC sp_executesql @sql, N'@c BIGINT OUTPUT', @c = @dstCnt OUTPUT;

        PRINT CONCAT(N'OK ', @tbl, N': src=', @srcCnt, N' → dst=', @dstCnt);
        IF @srcCnt <> @dstCnt
            RAISERROR(N'Conteo distinto en %s', 16, 1, @tbl);

        FETCH NEXT FROM cur INTO @tbl;
    END
    CLOSE cur;
    DEALLOCATE cur;

    /* 3) Reactivar FKs */
    DECLARE @sqlFkOn NVARCHAR(MAX) = N'';
    SELECT @sqlFkOn = @sqlFkOn +
        N'ALTER TABLE TAMIA.' + QUOTENAME(t.name) + N' WITH CHECK CHECK CONSTRAINT ALL;'
    FROM sys.tables t
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAMIA'
      AND EXISTS (
          SELECT 1 FROM sys.tables t2
          INNER JOIN sys.schemas s2 ON t2.schema_id = s2.schema_id
          WHERE s2.name = N'TAIMA' AND t2.name = t.name);
    IF LEN(@sqlFkOn) > 0 EXEC sp_executesql @sqlFkOn;
    PRINT 'FKs TAMIA reactivadas.';

    COMMIT TRAN;
    PRINT '=== Copia TAIMA → TAMIA completada ===';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    DECLARE @msg NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @line INT = ERROR_LINE();
    RAISERROR(N'Error copia schema: %s (línea %d)', 16, 1, @msg, @line);
END CATCH
GO
