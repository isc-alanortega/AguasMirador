/* ============================================================================
  Corrección de esquema: TAIMA (typo) → TAMIA (nombre oficial).

  SQL Server no renombra schemas in-place. Este script:
    1) Crea TAMIA si no existe
    2) Transfiere tablas / SPs / views / functions de TAIMA → TAMIA
    3) Recrea UDTTs (los table types NO se pueden TRANSFER)
    4) Deja TAIMA vacío (no lo DROP automático por seguridad)

  DESPUÉS de ejecutar esto:
    - Reaplica 02 → 13 (ya con texto TAMIA.*) para que el cuerpo de los SPs
      deje de referenciar TAIMA.*
    - Redeploy API/PWA (shema: "TAMIA")

  Si la BD ya está solo en TAMIA: este script es no-op (skip).
============================================================================ */
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAMIA')
BEGIN
    EXEC(N'CREATE SCHEMA TAMIA AUTHORIZATION dbo;');
    PRINT 'Schema TAMIA creado.';
END
ELSE
    PRINT 'Schema TAMIA ya existe.';
GO

/* --- UDTTs: crear en TAMIA si faltan (no se transfieren) --- */
IF NOT EXISTS (
    SELECT 1 FROM sys.types t
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAMIA' AND t.name = N'DTPedidoDetalle' AND t.is_table_type = 1)
BEGIN
    EXEC(N'CREATE TYPE TAMIA.DTPedidoDetalle AS TABLE (
        biIdHandyItem BIGINT NOT NULL,
        iIdProducto INT NOT NULL,
        vchProductoCodigo VARCHAR(50) NOT NULL,
        dcCantidad DECIMAL(18,4) NOT NULL,
        dcCantidadEntregada DECIMAL(18,4) NOT NULL,
        mPrecio MONEY NOT NULL,
        mDescuento MONEY NOT NULL,
        mTotal MONEY NOT NULL,
        bDevolucion BIT NOT NULL,
        iIdMotivoDevolucion INT NOT NULL);');
    PRINT 'UDTT TAMIA.DTPedidoDetalle creado.';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.types t
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAMIA' AND t.name = N'DTIaHallazgo' AND t.is_table_type = 1)
BEGIN
    EXEC(N'CREATE TYPE TAMIA.DTIaHallazgo AS TABLE (
        iOrden INT NOT NULL,
        vchSeccion VARCHAR(80) NOT NULL,
        vchSeveridad VARCHAR(20) NOT NULL,
        vchCategoria VARCHAR(40) NOT NULL,
        vchTexto VARCHAR(1000) NOT NULL,
        vchEntidadTipo VARCHAR(40) NOT NULL,
        iIdEntidad INT NOT NULL);');
    PRINT 'UDTT TAMIA.DTIaHallazgo creado.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAIMA')
BEGIN
    PRINT 'No existe schema TAIMA: nada que transferir (¿ya estás en TAMIA?).';
END
ELSE
BEGIN
    DECLARE @sql NVARCHAR(MAX) = N'';

    -- Tablas
    SELECT @sql = @sql + N'ALTER SCHEMA TAMIA TRANSFER TAIMA.' + QUOTENAME(t.name) + N';'
    FROM sys.tables t
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAIMA'
      AND NOT EXISTS (
          SELECT 1 FROM sys.tables t2
          INNER JOIN sys.schemas s2 ON t2.schema_id = s2.schema_id
          WHERE s2.name = N'TAMIA' AND t2.name = t.name);

    -- Vistas
    SELECT @sql = @sql + N'ALTER SCHEMA TAMIA TRANSFER TAIMA.' + QUOTENAME(v.name) + N';'
    FROM sys.views v
    INNER JOIN sys.schemas s ON v.schema_id = s.schema_id
    WHERE s.name = N'TAIMA'
      AND NOT EXISTS (
          SELECT 1 FROM sys.views v2
          INNER JOIN sys.schemas s2 ON v2.schema_id = s2.schema_id
          WHERE s2.name = N'TAMIA' AND v2.name = v.name);

    -- Procedimientos
    SELECT @sql = @sql + N'ALTER SCHEMA TAMIA TRANSFER TAIMA.' + QUOTENAME(p.name) + N';'
    FROM sys.procedures p
    INNER JOIN sys.schemas s ON p.schema_id = s.schema_id
    WHERE s.name = N'TAIMA'
      AND NOT EXISTS (
          SELECT 1 FROM sys.procedures p2
          INNER JOIN sys.schemas s2 ON p2.schema_id = s2.schema_id
          WHERE s2.name = N'TAMIA' AND p2.name = p.name);

    -- Functions
    SELECT @sql = @sql + N'ALTER SCHEMA TAMIA TRANSFER TAIMA.' + QUOTENAME(o.name) + N';'
    FROM sys.objects o
    INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
    WHERE s.name = N'TAIMA'
      AND o.type IN ('FN', 'IF', 'TF', 'FS', 'FT')
      AND NOT EXISTS (
          SELECT 1 FROM sys.objects o2
          INNER JOIN sys.schemas s2 ON o2.schema_id = s2.schema_id
          WHERE s2.name = N'TAMIA' AND o2.name = o.name AND o2.type = o.type);

    IF LEN(@sql) > 0
    BEGIN
        EXEC sp_executesql @sql;
        PRINT 'Objetos transferidos de TAIMA → TAMIA.';
    END
    ELSE
        PRINT 'Nada pendiente por transferir (tablas/SPs ya en TAMIA o TAIMA vacío).';
END
GO

PRINT '---';
PRINT 'SIGUIENTE: re-ejecuta 02→13 (scripts ya corregidos a TAMIA.*) para reescribir cuerpos de SP.';
PRINT 'Luego redeploy API (shema TAMIA). Datos de tablas se conservan al TRANSFER.';
PRINT 'Opcional: cuando TAIMA esté vacío, DROP SCHEMA TAIMA;';
GO
