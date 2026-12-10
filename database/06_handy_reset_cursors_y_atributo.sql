/*
================================================================================
  AguasMirador — Reset cursores Handy + SP ProductoAtributo (litros/sabor).
  Catálogo: Engrama / esquema: TAMIA
  Ejecutar una vez tras corregir el cliente Handy (format=json).
  Luego: reiniciar API y pulsar "Sincronización inicial" (días backfill >= 365).
================================================================================
*/

SET NOCOUNT ON;
GO

/* ============================================================================
   1. Limpiar cursors falsos (syncs con 0 leídos) y normalizar token/backfill
============================================================================ */
DELETE FROM TAMIA.SyncCursor WHERE iIdEmpresa = 1;
GO

UPDATE TAMIA.CfgParametro
SET vchValor = LTRIM(RTRIM(
        CASE
            WHEN LEFT(LTRIM(vchValor), 7) = 'Bearer ' THEN SUBSTRING(LTRIM(vchValor), 8, 8000)
            WHEN LEFT(LTRIM(vchValor), 7) = 'bearer ' THEN SUBSTRING(LTRIM(vchValor), 8, 8000)
            ELSE vchValor
        END))
WHERE iIdEmpresa = 1 AND vchClave = N'HANDY_BEARER_TOKEN';
GO

DELETE FROM TAMIA.CfgParametro
WHERE iIdEmpresa = 1
  AND vchClave IN (
      N'HANDY_CURSOR_SALESORDER',
      N'HANDY_CURSOR_PAYMENTLOG',
      N'HANDY_CURSOR_VISIT',
      N'HANDY_CURSOR_ROUTE');
GO

IF EXISTS (SELECT 1 FROM TAMIA.CfgParametro WHERE iIdEmpresa = 1 AND vchClave = N'HANDY_BACKFILL_DAYS')
    UPDATE TAMIA.CfgParametro
    SET vchValor = N'400', vchDescripcion = N'Días hacia atrás para carga histórica (cubre todo 2026 Handy)'
    WHERE iIdEmpresa = 1 AND vchClave = N'HANDY_BACKFILL_DAYS';
ELSE
    INSERT INTO TAMIA.CfgParametro (iIdEmpresa, vchClave, vchValor, vchDescripcion)
    VALUES (1, N'HANDY_BACKFILL_DAYS', N'400', N'Días hacia atrás para carga histórica');
GO

PRINT 'Cursores Handy reiniciados; token normalizado; backfill=400.';
GO

/* ============================================================================
   2. spSaveProductoAtributo — litros/sabor inferidos desde sync
============================================================================ */
IF OBJECT_ID(N'TAMIA.spSaveProductoAtributo') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveProductoAtributo AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spSaveProductoAtributo
    @iIdEmpresa         INT,
    @iIdProducto        INT,
    @vchSabor           VARCHAR(80) = '',
    @vchPresentacion    VARCHAR(80) = '',
    @dcLitrosPorUnidad  DECIMAL(18,4) = 0,
    @bTemporada         BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    /*
    ** Nombre:    spSaveProductoAtributo
    ** Propósito: Upsert de atributos locales del producto (sabor, presentación, litros).
    ** Return:    bResult, vchMessage, iIdProductoAtributo
    */
    DECLARE @iIdProductoAtributo INT = -1;
    DECLARE @Result TABLE (
        bResult BIT DEFAULT (1),
        vchMessage VARCHAR(500) DEFAULT (''),
        iIdProductoAtributo INT DEFAULT (-1)
    );
    DECLARE @trancount INT = @@TRANCOUNT;

    BEGIN TRY
        IF ISNULL(@iIdEmpresa, 0) <= 0 THROW 50001, 'iIdEmpresa es requerido (> 0).', 1;
        IF ISNULL(@iIdProducto, 0) <= 0 THROW 50001, 'iIdProducto es requerido (> 0).', 1;
        IF NOT EXISTS (SELECT 1 FROM TAMIA.Producto WITH (NOLOCK) WHERE iIdProducto = @iIdProducto)
            THROW 50002, 'Producto no existe.', 1;

        SET @vchSabor = ISNULL(@vchSabor, '');
        SET @vchPresentacion = ISNULL(@vchPresentacion, '');
        SET @dcLitrosPorUnidad = ISNULL(@dcLitrosPorUnidad, 0);
        SET @bTemporada = ISNULL(@bTemporada, 0);

        IF @trancount > 0 SAVE TRANSACTION spSaveProductoAtributo; ELSE BEGIN TRANSACTION;

        SELECT @iIdProductoAtributo = iIdProductoAtributo
        FROM TAMIA.ProductoAtributo WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdProducto = @iIdProducto;

        IF @iIdProductoAtributo > 0
        BEGIN
            UPDATE TAMIA.ProductoAtributo
            SET vchSabor = @vchSabor,
                vchPresentacion = @vchPresentacion,
                dcLitrosPorUnidad = @dcLitrosPorUnidad,
                bTemporada = @bTemporada
            WHERE iIdProductoAtributo = @iIdProductoAtributo;
        END
        ELSE
        BEGIN
            INSERT INTO TAMIA.ProductoAtributo (iIdProducto, vchSabor, vchPresentacion, dcLitrosPorUnidad, bTemporada)
            VALUES (@iIdProducto, @vchSabor, @vchPresentacion, @dcLitrosPorUnidad, @bTemporada);
            SET @iIdProductoAtributo = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
        INSERT INTO @Result (bResult, vchMessage, iIdProductoAtributo) VALUES (1, '', @iIdProductoAtributo);
    END TRY
    BEGIN CATCH
        IF @trancount = 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveProductoAtributo;

        INSERT INTO @Result (bResult, vchMessage, iIdProductoAtributo)
        VALUES (0, CONVERT(VARCHAR(500), CONCAT('spSaveProductoAtributo: ', ERROR_MESSAGE())), -1);
    END CATCH

    SELECT bResult, vchMessage, iIdProductoAtributo FROM @Result;
END
GO

PRINT 'spSaveProductoAtributo listo.';
GO
