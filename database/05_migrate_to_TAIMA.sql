/*
================================================================================
  Migración Engrama → esquema TAIMA (catálogo Engrama, schema de pruebas).
  Cubre objetos creados por error en AMIA o TAMIA.
  Si la base no tiene esos schemas, ignora este script y ejecuta 01→02→03 (TAIMA).
  Tras transferir: re-ejecuta 02 y 03 para que el cuerpo de los SPs use TAIMA.*.
================================================================================
*/

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAIMA')
BEGIN
    EXEC(N'CREATE SCHEMA TAIMA AUTHORIZATION dbo;');
    PRINT 'Schema TAIMA creado.';
END
GO

/* ============================================================================
   AMIA → TAIMA
============================================================================ */
IF EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'AMIA')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
               WHERE s.name = N'AMIA' AND t.name = N'DTPedidoDetalle' AND t.is_table_type = 1)
       AND NOT EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
                       WHERE s.name = N'TAIMA' AND t.name = N'DTPedidoDetalle' AND t.is_table_type = 1)
        EXEC(N'CREATE TYPE TAIMA.DTPedidoDetalle AS TABLE (
            biIdHandyItem BIGINT NOT NULL, iIdProducto INT NOT NULL, vchProductoCodigo VARCHAR(50) NOT NULL,
            dcCantidad DECIMAL(18,4) NOT NULL, dcCantidadEntregada DECIMAL(18,4) NOT NULL,
            mPrecio MONEY NOT NULL, mDescuento MONEY NOT NULL, mTotal MONEY NOT NULL,
            bDevolucion BIT NOT NULL, iIdMotivoDevolucion INT NOT NULL);');

    IF EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
               WHERE s.name = N'AMIA' AND t.name = N'DTIaHallazgo' AND t.is_table_type = 1)
       AND NOT EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
                       WHERE s.name = N'TAIMA' AND t.name = N'DTIaHallazgo' AND t.is_table_type = 1)
        EXEC(N'CREATE TYPE TAIMA.DTIaHallazgo AS TABLE (
            iOrden INT NOT NULL, vchSeccion VARCHAR(80) NOT NULL, vchSeveridad VARCHAR(20) NOT NULL,
            vchCategoria VARCHAR(40) NOT NULL, vchTexto VARCHAR(1000) NOT NULL,
            vchEntidadTipo VARCHAR(40) NOT NULL, iIdEntidad INT NOT NULL);');

    DECLARE @sqlAmia NVARCHAR(MAX) = N'';
    SELECT @sqlAmia = @sqlAmia + N'ALTER SCHEMA TAIMA TRANSFER AMIA.' + QUOTENAME(t.name) + N';'
    FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'AMIA'
      AND NOT EXISTS (SELECT 1 FROM sys.tables t2 INNER JOIN sys.schemas s2 ON t2.schema_id = s2.schema_id
                      WHERE s2.name = N'TAIMA' AND t2.name = t.name);

    SELECT @sqlAmia = @sqlAmia + N'ALTER SCHEMA TAIMA TRANSFER AMIA.' + QUOTENAME(p.name) + N';'
    FROM sys.procedures p INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
    WHERE s.name = N'AMIA'
      AND NOT EXISTS (SELECT 1 FROM sys.procedures p2 INNER JOIN sys.schemas s2 ON p2.schema_id = s2.schema_id
                      WHERE s2.name = N'TAIMA' AND p2.name = p.name);

    IF LEN(@sqlAmia) > 0
    BEGIN
        EXEC sp_executesql @sqlAmia;
        PRINT 'Objetos transferidos de AMIA a TAIMA.';
    END
    ELSE
        PRINT 'Nada pendiente desde AMIA (o ya existe en TAIMA).';
END
ELSE
    PRINT 'No existe schema AMIA: skip.';
GO

/* ============================================================================
   TAMIA → TAIMA (nombre incorrecto previo)
============================================================================ */
IF EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAMIA')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
               WHERE s.name = N'TAMIA' AND t.name = N'DTPedidoDetalle' AND t.is_table_type = 1)
       AND NOT EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
                       WHERE s.name = N'TAIMA' AND t.name = N'DTPedidoDetalle' AND t.is_table_type = 1)
        EXEC(N'CREATE TYPE TAIMA.DTPedidoDetalle AS TABLE (
            biIdHandyItem BIGINT NOT NULL, iIdProducto INT NOT NULL, vchProductoCodigo VARCHAR(50) NOT NULL,
            dcCantidad DECIMAL(18,4) NOT NULL, dcCantidadEntregada DECIMAL(18,4) NOT NULL,
            mPrecio MONEY NOT NULL, mDescuento MONEY NOT NULL, mTotal MONEY NOT NULL,
            bDevolucion BIT NOT NULL, iIdMotivoDevolucion INT NOT NULL);');

    IF EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
               WHERE s.name = N'TAMIA' AND t.name = N'DTIaHallazgo' AND t.is_table_type = 1)
       AND NOT EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
                       WHERE s.name = N'TAIMA' AND t.name = N'DTIaHallazgo' AND t.is_table_type = 1)
        EXEC(N'CREATE TYPE TAIMA.DTIaHallazgo AS TABLE (
            iOrden INT NOT NULL, vchSeccion VARCHAR(80) NOT NULL, vchSeveridad VARCHAR(20) NOT NULL,
            vchCategoria VARCHAR(40) NOT NULL, vchTexto VARCHAR(1000) NOT NULL,
            vchEntidadTipo VARCHAR(40) NOT NULL, iIdEntidad INT NOT NULL);');

    DECLARE @sqlTamia NVARCHAR(MAX) = N'';
    SELECT @sqlTamia = @sqlTamia + N'ALTER SCHEMA TAIMA TRANSFER TAMIA.' + QUOTENAME(t.name) + N';'
    FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAMIA'
      AND NOT EXISTS (SELECT 1 FROM sys.tables t2 INNER JOIN sys.schemas s2 ON t2.schema_id = s2.schema_id
                      WHERE s2.name = N'TAIMA' AND t2.name = t.name);

    SELECT @sqlTamia = @sqlTamia + N'ALTER SCHEMA TAIMA TRANSFER TAMIA.' + QUOTENAME(p.name) + N';'
    FROM sys.procedures p INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
    WHERE s.name = N'TAMIA'
      AND NOT EXISTS (SELECT 1 FROM sys.procedures p2 INNER JOIN sys.schemas s2 ON p2.schema_id = s2.schema_id
                      WHERE s2.name = N'TAIMA' AND p2.name = p.name);

    IF LEN(@sqlTamia) > 0
    BEGIN
        EXEC sp_executesql @sqlTamia;
        PRINT 'Objetos transferidos de TAMIA a TAIMA.';
    END
    ELSE
        PRINT 'Nada pendiente desde TAMIA (o ya existe en TAIMA).';
END
ELSE
    PRINT 'No existe schema TAMIA: skip.';
GO

PRINT 'IMPORTANTE: re-ejecuta 02 y 03 para que el cuerpo de los SPs referencie TAIMA.*.';
PRINT 'Si partiste de cero: ejecuta 01 → 02 → 03 (ya crean todo en TAIMA).';
GO
