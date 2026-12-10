/*
================================================================================
  AguasMirador — Sincronización Handy: SPs de upsert, configuración y control
  Archivo: database/03_handy_sync_upserts.sql
  Esquema: TAIMA
  Requiere: 01_schema_y_sps_iniciales.sql y 02_indices_tvp_y_sps.sql
            (tablas TAIMA.* y TVP TAIMA.DTPedidoDetalle ya existentes)
  Propósito / Purpose:
    Stored Procedures que usa el Worker de sincronización Handy para espejar
    maestros y operativo en TAIMA, más el estado/config de la sincronización.
    Handy mirror upserts (idempotent by iIdEmpresa + biIdHandy) used by the
    Worker, plus sync configuration and run-control procedures.

  Convenciones / Conventions:
    - Escrituras (spSave*) devuelven:  bResult BIT, vchMessage VARCHAR(500), iId<Entidad>.
      bResult = 1 -> OK (vchMessage = '' o advertencia); bResult = 0 -> vchMessage con el error.
    - Lecturas (spGet*) devuelven bResult/vchMessage + columnas de datos.
    - Upsert por (iIdEmpresa, biIdHandy): si existe UPDATE, si no INSERT.
    - Referencias (cliente, usuario, ruta, zona...) se resuelven por biIdHandy*
      o por código; si no se resuelven se conserva el valor previo (o 0 al insertar).
    - Fecha de negocio = fecha/hora local America/Mexico_City derivada de la
      marca UTC (Windows tz 'Central Standard Time (Mexico)').
    - Idempotente: se puede ejecutar varias veces (stub + ALTER PROCEDURE).

  Secciones:
    0. Ajustes de tabla y seed CfgParametro (HANDY_*)
    1. Configuración: spSaveCfgParametro, spGetCfgParametro, spGetHandySyncEstado
    2. Catálogos simples: Zona, CategoriaCliente, FamiliaProducto, CategoriaProducto,
       MotivoDevolucion, ResultadoVisita
    3. Maestros: Usuario, Producto, Cliente
    4. Operativo: Ruta, Pedido (+TVP), Cobranza, Visita
    5. Control de ejecución: spSaveSyncEjecucionStart / End
================================================================================
*/

SET NOCOUNT ON;
GO

/* ============================================================================
   0. AJUSTES DE TABLA Y SEED
============================================================================ */

/* El token Bearer de Handy (JWT) puede superar los 200 caracteres originales de
   CfgParametro.vchValor. Se amplía (solo ensanchar; no pierde datos).
   The Handy bearer token (JWT) can exceed the original 200-char vchValor, so the
   column is widened (widening only; no data loss). */
IF EXISTS
(
    SELECT 1
    FROM sys.columns C
    WHERE C.object_id = OBJECT_ID(N'TAIMA.CfgParametro')
      AND C.name = N'vchValor'
      AND C.max_length <> -1
      AND C.max_length < 2000
)
BEGIN
    ALTER TABLE TAIMA.CfgParametro ALTER COLUMN vchValor VARCHAR(2000) NOT NULL;
END
GO

/* Claves de configuración Handy (solo se insertan si faltan; no pisa valores existentes). */
MERGE TAIMA.CfgParametro AS T
USING (VALUES
    (1, 'HANDY_BEARER_TOKEN', '',                            'Token Bearer de la API Handy (secreto; se captura desde el backoffice)'),
    (1, 'HANDY_AUTO_SYNC',    '1',                           'Sincronización automática Handy habilitada (1 = sí, 0 = no)'),
    (1, 'HANDY_BACKFILL_DAYS','90',                          'Días hacia atrás para la carga histórica inicial'),
    (1, 'HANDY_BASE_URL',     'https://hub.handy.la/api/v2', 'URL base de la API Handy')
) AS S (iIdEmpresa, vchClave, vchValor, vchDescripcion)
ON T.iIdEmpresa = S.iIdEmpresa AND T.vchClave = S.vchClave
WHEN NOT MATCHED THEN
    INSERT (iIdEmpresa, vchClave, vchValor, vchDescripcion)
    VALUES (S.iIdEmpresa, S.vchClave, S.vchValor, S.vchDescripcion);
GO

PRINT 'Sección 0: ajustes y seed HANDY_* listos.';
GO

/* ============================================================================
   1. CONFIGURACIÓN Y ESTADO DE SINCRONIZACIÓN
============================================================================ */

/* --------------------------------------------------------------------------
   spSaveCfgParametro
   Upsert de un parámetro de configuración por (iIdEmpresa, vchClave).
   Si @vchDescripcion viene vacío en un UPDATE se conserva la descripción previa.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveCfgParametro') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveCfgParametro AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveCfgParametro
(
    @iIdEmpresa     INT,
    @vchClave       VARCHAR(80),
    @vchValor       VARCHAR(2000) = '',
    @vchDescripcion VARCHAR(300) = ''
)
AS
/*
** Propósito: Insertar/actualizar CfgParametro. Return: bResult, vchMessage, iIdCfgParametro.
** Purpose:   Upsert configuration key/value per company.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdCfgParametro INT = -1;
    DECLARE @Result TABLE
    (
        bResult BIT DEFAULT (1),
        vchMessage VARCHAR(500) DEFAULT (''),
        iIdCfgParametro INT DEFAULT (-1)
    );

    BEGIN TRY
        SET @vchClave = LTRIM(RTRIM(ISNULL(@vchClave, '')));
        IF LEN(@vchClave) = 0 THROW 50001, 'vchClave es requerido.', 1;

        SET @vchValor = ISNULL(@vchValor, '');
        SET @vchDescripcion = ISNULL(@vchDescripcion, '');

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveCfgParametro; ELSE BEGIN TRANSACTION;

        -- UPDLOCK+HOLDLOCK evita doble INSERT concurrente de la misma clave
        SELECT @iIdCfgParametro = iIdCfgParametro
        FROM TAIMA.CfgParametro WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND vchClave = @vchClave;

        IF @iIdCfgParametro > 0
        BEGIN
            UPDATE TAIMA.CfgParametro
            SET vchValor = @vchValor,
                -- Descripción vacía = no sobrescribir la existente
                vchDescripcion = CASE WHEN LEN(@vchDescripcion) > 0 THEN @vchDescripcion ELSE vchDescripcion END
            WHERE iIdCfgParametro = @iIdCfgParametro;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.CfgParametro (iIdEmpresa, vchClave, vchValor, vchDescripcion)
            VALUES (@iIdEmpresa, @vchClave, @vchValor, @vchDescripcion);
            SET @iIdCfgParametro = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveCfgParametro: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveCfgParametro;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdCfgParametro) VALUES (1, '', @iIdCfgParametro);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spGetCfgParametro
   Lee el valor de una clave. Falla (bResult = 0) si la clave no existe.
   Un valor vacío ('') es válido y devuelve bResult = 1.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spGetCfgParametro') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spGetCfgParametro AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spGetCfgParametro
(
    @iIdEmpresa INT,
    @vchClave   VARCHAR(80)
)
AS
/*
** Propósito: Obtener vchValor de CfgParametro. Return: bResult, vchMessage, vchValor.
** Purpose:   Read one configuration value; fails when the key does not exist.
*/
BEGIN
    SET NOCOUNT ON;

    DECLARE @Result TABLE
    (
        bResult BIT DEFAULT (1),
        vchMessage VARCHAR(500) DEFAULT (''),
        vchValor VARCHAR(2000) DEFAULT ('')
    );

    BEGIN TRY
        INSERT INTO @Result (bResult, vchMessage, vchValor)
        SELECT 1, '', C.vchValor
        FROM TAIMA.CfgParametro C WITH (NOLOCK)
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.vchClave = @vchClave;

        IF NOT EXISTS (SELECT 1 FROM @Result)
            INSERT INTO @Result (bResult, vchMessage)
            VALUES (0, CONCAT('No existe el parámetro de configuración "', ISNULL(@vchClave, ''), '".'));
    END TRY
    BEGIN CATCH
        DELETE FROM @Result;
        INSERT INTO @Result (bResult, vchMessage)
        VALUES (0, CONVERT(VARCHAR(500), CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE())));
    END CATCH;

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spGetHandySyncEstado
   Estado resumido de la sincronización Handy para la pantalla de configuración.
   Una sola fila. No expone el token, solo si existe (bTieneToken).
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spGetHandySyncEstado') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spGetHandySyncEstado AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spGetHandySyncEstado
(
    @iIdEmpresa INT
)
AS
/*
** Propósito: Estado de configuración + última ejecución + conteos del espejo Handy.
** Purpose:   Single-row Handy sync status (token present?, auto-sync, backfill, last run, counts).
*/
BEGIN
    SET NOCOUNT ON;

    DECLARE @Result TABLE
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        bTieneToken         BIT DEFAULT (0),
        bAutoSync           BIT DEFAULT (0),
        iBackfillDias       INT DEFAULT (90),
        dtUltimaSyncUtc     DATETIME2(0) DEFAULT ('1900-01-01'),
        vchUltimoRecurso    VARCHAR(50) DEFAULT (''),
        vchUltimoMensaje    VARCHAR(500) DEFAULT (''),
        iPedidos            INT DEFAULT (0),
        iClientes           INT DEFAULT (0),
        iProductos          INT DEFAULT (0),
        iUsuarios           INT DEFAULT (0),
        iCobranzas          INT DEFAULT (0),
        iVisitas            INT DEFAULT (0)
    );

    BEGIN TRY
        DECLARE @vchToken VARCHAR(2000) = '';
        DECLARE @vchAuto VARCHAR(2000) = '';
        DECLARE @vchBackfill VARCHAR(2000) = '';
        DECLARE @dtUltimaSync DATETIME2(0) = '1900-01-01';
        DECLARE @vchUltimoRecurso VARCHAR(50) = '';
        DECLARE @vchUltimoMensaje VARCHAR(500) = '';

        SELECT @vchToken = ISNULL(C.vchValor, '')
        FROM TAIMA.CfgParametro C WITH (NOLOCK)
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.vchClave = 'HANDY_BEARER_TOKEN';

        SELECT @vchAuto = ISNULL(C.vchValor, '')
        FROM TAIMA.CfgParametro C WITH (NOLOCK)
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.vchClave = 'HANDY_AUTO_SYNC';

        SELECT @vchBackfill = ISNULL(C.vchValor, '')
        FROM TAIMA.CfgParametro C WITH (NOLOCK)
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.vchClave = 'HANDY_BACKFILL_DAYS';

        SELECT @dtUltimaSync = ISNULL(MAX(S.dtUltimaSyncUtc), '1900-01-01')
        FROM TAIMA.SyncCursor S WITH (NOLOCK)
        WHERE S.iIdEmpresa = @iIdEmpresa;

        -- Última ejecución registrada (el mensaje vive en vchError tanto en éxito como en fallo)
        SELECT TOP 1
            @vchUltimoRecurso = E.vchRecurso,
            @vchUltimoMensaje = E.vchError
        FROM TAIMA.SyncEjecucion E WITH (NOLOCK)
        WHERE E.iIdEmpresa = @iIdEmpresa
        ORDER BY E.iIdSyncEjecucion DESC;

        INSERT INTO @Result
        (
            bResult, vchMessage, bTieneToken, bAutoSync, iBackfillDias, dtUltimaSyncUtc,
            vchUltimoRecurso, vchUltimoMensaje, iPedidos, iClientes, iProductos, iUsuarios, iCobranzas, iVisitas
        )
        SELECT
            1, '',
            CASE WHEN LEN(LTRIM(RTRIM(@vchToken))) > 0 THEN 1 ELSE 0 END,
            CASE WHEN LTRIM(RTRIM(@vchAuto)) = '1' THEN 1 ELSE 0 END,
            ISNULL(TRY_CONVERT(INT, LTRIM(RTRIM(@vchBackfill))), 90),
            @dtUltimaSync,
            @vchUltimoRecurso,
            @vchUltimoMensaje,
            (SELECT COUNT(1) FROM TAIMA.Pedido   WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            (SELECT COUNT(1) FROM TAIMA.Cliente  WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            (SELECT COUNT(1) FROM TAIMA.Producto WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            (SELECT COUNT(1) FROM TAIMA.Usuario  WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            (SELECT COUNT(1) FROM TAIMA.Cobranza WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            (SELECT COUNT(1) FROM TAIMA.Visita   WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0);
    END TRY
    BEGIN CATCH
        DELETE FROM @Result;
        INSERT INTO @Result (bResult, vchMessage)
        VALUES (0, CONVERT(VARCHAR(500), CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE())));
    END CATCH;

    SELECT * FROM @Result;
END
GO

PRINT 'Sección 1: configuración Handy lista.';
GO

/* ============================================================================
   2. CATÁLOGOS SIMPLES (biIdHandy + vchDescripcion)
============================================================================ */

/* --------------------------------------------------------------------------
   spSaveZona — upsert por (iIdEmpresa, biIdHandy). Return iIdZona.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveZona') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveZona AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveZona
(
    @iIdEmpresa     INT,
    @biIdHandy      BIGINT,
    @vchDescripcion VARCHAR(150) = '',
    @bEnabled       BIT = 1,
    @bDeleted       BIT = 0
)
AS
/*
** Propósito: Upsert de Zona espejo Handy. Return: bResult, vchMessage, iIdZona.
** Purpose:   Idempotent Handy zone upsert.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdZona INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdZona INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveZona; ELSE BEGIN TRANSACTION;

        SELECT @iIdZona = iIdZona
        FROM TAIMA.Zona WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdZona > 0
        BEGIN
            UPDATE TAIMA.Zona
            SET vchDescripcion = @vchDescripcion, bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdZona = @iIdZona;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Zona (iIdEmpresa, biIdHandy, vchDescripcion, bEnabled, bDeleted, dtSyncUtc)
            VALUES (@iIdEmpresa, @biIdHandy, @vchDescripcion, @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdZona = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveZona: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveZona;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdZona) VALUES (1, '', @iIdZona);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveCategoriaCliente — upsert por (iIdEmpresa, biIdHandy). Return iIdCategoriaCliente.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveCategoriaCliente') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveCategoriaCliente AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveCategoriaCliente
(
    @iIdEmpresa     INT,
    @biIdHandy      BIGINT,
    @vchDescripcion VARCHAR(150) = '',
    @bEnabled       BIT = 1,
    @bDeleted       BIT = 0
)
AS
/*
** Propósito: Upsert de CategoriaCliente espejo Handy. Return: bResult, vchMessage, iIdCategoriaCliente.
** Purpose:   Idempotent Handy customer-category upsert.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdCategoriaCliente INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdCategoriaCliente INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveCategoriaCliente; ELSE BEGIN TRANSACTION;

        SELECT @iIdCategoriaCliente = iIdCategoriaCliente
        FROM TAIMA.CategoriaCliente WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdCategoriaCliente > 0
        BEGIN
            UPDATE TAIMA.CategoriaCliente
            SET vchDescripcion = @vchDescripcion, bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdCategoriaCliente = @iIdCategoriaCliente;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.CategoriaCliente (iIdEmpresa, biIdHandy, vchDescripcion, bEnabled, bDeleted, dtSyncUtc)
            VALUES (@iIdEmpresa, @biIdHandy, @vchDescripcion, @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdCategoriaCliente = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveCategoriaCliente: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveCategoriaCliente;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdCategoriaCliente) VALUES (1, '', @iIdCategoriaCliente);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveFamiliaProducto — upsert por (iIdEmpresa, biIdHandy). Return iIdFamiliaProducto.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveFamiliaProducto') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveFamiliaProducto AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveFamiliaProducto
(
    @iIdEmpresa     INT,
    @biIdHandy      BIGINT,
    @vchDescripcion VARCHAR(150) = '',
    @bEnabled       BIT = 1,
    @bDeleted       BIT = 0
)
AS
/*
** Propósito: Upsert de FamiliaProducto espejo Handy. Return: bResult, vchMessage, iIdFamiliaProducto.
** Purpose:   Idempotent Handy product-family upsert.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdFamiliaProducto INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdFamiliaProducto INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveFamiliaProducto; ELSE BEGIN TRANSACTION;

        SELECT @iIdFamiliaProducto = iIdFamiliaProducto
        FROM TAIMA.FamiliaProducto WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdFamiliaProducto > 0
        BEGIN
            UPDATE TAIMA.FamiliaProducto
            SET vchDescripcion = @vchDescripcion, bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdFamiliaProducto = @iIdFamiliaProducto;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.FamiliaProducto (iIdEmpresa, biIdHandy, vchDescripcion, bEnabled, bDeleted, dtSyncUtc)
            VALUES (@iIdEmpresa, @biIdHandy, @vchDescripcion, @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdFamiliaProducto = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveFamiliaProducto: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveFamiliaProducto;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdFamiliaProducto) VALUES (1, '', @iIdFamiliaProducto);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveCategoriaProducto — upsert por (iIdEmpresa, biIdHandy). Return iIdCategoriaProducto.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveCategoriaProducto') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveCategoriaProducto AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveCategoriaProducto
(
    @iIdEmpresa     INT,
    @biIdHandy      BIGINT,
    @vchDescripcion VARCHAR(150) = '',
    @bEnabled       BIT = 1,
    @bDeleted       BIT = 0
)
AS
/*
** Propósito: Upsert de CategoriaProducto espejo Handy. Return: bResult, vchMessage, iIdCategoriaProducto.
** Purpose:   Idempotent Handy product-category upsert.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdCategoriaProducto INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdCategoriaProducto INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveCategoriaProducto; ELSE BEGIN TRANSACTION;

        SELECT @iIdCategoriaProducto = iIdCategoriaProducto
        FROM TAIMA.CategoriaProducto WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdCategoriaProducto > 0
        BEGIN
            UPDATE TAIMA.CategoriaProducto
            SET vchDescripcion = @vchDescripcion, bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdCategoriaProducto = @iIdCategoriaProducto;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.CategoriaProducto (iIdEmpresa, biIdHandy, vchDescripcion, bEnabled, bDeleted, dtSyncUtc)
            VALUES (@iIdEmpresa, @biIdHandy, @vchDescripcion, @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdCategoriaProducto = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveCategoriaProducto: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveCategoriaProducto;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdCategoriaProducto) VALUES (1, '', @iIdCategoriaProducto);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveMotivoDevolucion — upsert por (iIdEmpresa, biIdHandy). Return iIdMotivoDevolucion.
   vchTipo: 'return' (devolución) | 'ullage' (merma). Otro valor => error.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveMotivoDevolucion') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveMotivoDevolucion AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveMotivoDevolucion
(
    @iIdEmpresa     INT,
    @biIdHandy      BIGINT,
    @vchDescripcion VARCHAR(200) = '',
    @vchTipo        VARCHAR(20) = 'return',
    @bEnabled       BIT = 1,
    @bDeleted       BIT = 0
)
AS
/*
** Propósito: Upsert de MotivoDevolucion espejo Handy. Return: bResult, vchMessage, iIdMotivoDevolucion.
** Purpose:   Idempotent return/ullage reason upsert (vchTipo validated against the table CHECK).
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdMotivoDevolucion INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdMotivoDevolucion INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchTipo = LOWER(LTRIM(RTRIM(ISNULL(@vchTipo, ''))));
        -- Validación previa para devolver un mensaje claro en lugar del error del CHECK
        IF @vchTipo NOT IN ('return', 'ullage') THROW 50002, 'vchTipo inválido; use ''return'' o ''ullage''.', 1;

        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveMotivoDevolucion; ELSE BEGIN TRANSACTION;

        SELECT @iIdMotivoDevolucion = iIdMotivoDevolucion
        FROM TAIMA.MotivoDevolucion WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdMotivoDevolucion > 0
        BEGIN
            UPDATE TAIMA.MotivoDevolucion
            SET vchDescripcion = @vchDescripcion, vchTipo = @vchTipo,
                bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdMotivoDevolucion = @iIdMotivoDevolucion;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.MotivoDevolucion (iIdEmpresa, biIdHandy, vchDescripcion, vchTipo, bEnabled, bDeleted, dtSyncUtc)
            VALUES (@iIdEmpresa, @biIdHandy, @vchDescripcion, @vchTipo, @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdMotivoDevolucion = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveMotivoDevolucion: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveMotivoDevolucion;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdMotivoDevolucion) VALUES (1, '', @iIdMotivoDevolucion);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveResultadoVisita — upsert por (iIdEmpresa, biIdHandy). Return iIdResultadoVisita.
   bEfectivo = 1 cuando el resultado cuenta como visita con venta.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveResultadoVisita') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveResultadoVisita AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveResultadoVisita
(
    @iIdEmpresa     INT,
    @biIdHandy      BIGINT,
    @vchCodigo      VARCHAR(50) = '',
    @vchDescripcion VARCHAR(200) = '',
    @bEfectivo      BIT = 0,
    @bEnabled       BIT = 1,
    @bDeleted       BIT = 0
)
AS
/*
** Propósito: Upsert de ResultadoVisita espejo Handy. Return: bResult, vchMessage, iIdResultadoVisita.
** Purpose:   Idempotent visit-result upsert (bEfectivo marks productive visits).
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdResultadoVisita INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdResultadoVisita INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchCodigo = LTRIM(RTRIM(ISNULL(@vchCodigo, '')));
        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEfectivo = ISNULL(@bEfectivo, 0);
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveResultadoVisita; ELSE BEGIN TRANSACTION;

        SELECT @iIdResultadoVisita = iIdResultadoVisita
        FROM TAIMA.ResultadoVisita WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdResultadoVisita > 0
        BEGIN
            UPDATE TAIMA.ResultadoVisita
            SET vchCodigo = @vchCodigo, vchDescripcion = @vchDescripcion, bEfectivo = @bEfectivo,
                bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdResultadoVisita = @iIdResultadoVisita;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.ResultadoVisita (iIdEmpresa, biIdHandy, vchCodigo, vchDescripcion, bEfectivo, bEnabled, bDeleted, dtSyncUtc)
            VALUES (@iIdEmpresa, @biIdHandy, @vchCodigo, @vchDescripcion, @bEfectivo, @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdResultadoVisita = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveResultadoVisita: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveResultadoVisita;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdResultadoVisita) VALUES (1, '', @iIdResultadoVisita);

    SELECT * FROM @Result;
END
GO

PRINT 'Sección 2: catálogos simples listos.';
GO

/* ============================================================================
   3. MAESTROS: USUARIO / PRODUCTO / CLIENTE
============================================================================ */

/* --------------------------------------------------------------------------
   spSaveUsuario — upsert por (iIdEmpresa, biIdHandy). Return iIdUsuario.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveUsuario') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveUsuario AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveUsuario
(
    @iIdEmpresa     INT,
    @biIdHandy      BIGINT,
    @vchNombre      VARCHAR(150) = '',
    @vchRol         VARCHAR(50) = '',
    @vchTelefono    VARCHAR(30) = '',
    @bEnabled       BIT = 1,
    @bDeleted       BIT = 0
)
AS
/*
** Propósito: Upsert de Usuario (vendedor/repartidor) espejo Handy. Return: bResult, vchMessage, iIdUsuario.
** Purpose:   Idempotent Handy user upsert.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdUsuario INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdUsuario INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchNombre = ISNULL(@vchNombre, '');
        SET @vchRol = ISNULL(@vchRol, '');
        SET @vchTelefono = ISNULL(@vchTelefono, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveUsuario; ELSE BEGIN TRANSACTION;

        SELECT @iIdUsuario = iIdUsuario
        FROM TAIMA.Usuario WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdUsuario > 0
        BEGIN
            UPDATE TAIMA.Usuario
            SET vchNombre = @vchNombre, vchRol = @vchRol, vchTelefono = @vchTelefono,
                bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdUsuario = @iIdUsuario;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Usuario (iIdEmpresa, biIdHandy, vchNombre, vchRol, vchTelefono, bEnabled, bDeleted, dtSyncUtc)
            VALUES (@iIdEmpresa, @biIdHandy, @vchNombre, @vchRol, @vchTelefono, @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdUsuario = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveUsuario: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveUsuario;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdUsuario) VALUES (1, '', @iIdUsuario);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveProducto — upsert por (iIdEmpresa, biIdHandy). Return iIdProducto.
   Categoría/familia: si biIdHandyCat/Fam > 0 se resuelven por id Handy; si no
   se resuelven se conserva la existente; si es <= 0 se usa iIdCategoriaProducto/
   iIdFamiliaProducto tal cual.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveProducto') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveProducto AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveProducto
(
    @iIdEmpresa             INT,
    @biIdHandy              BIGINT,
    @vchCodigo              VARCHAR(50) = '',
    @vchDescripcion         VARCHAR(200) = '',
    @iIdCategoriaProducto   INT = 0,
    @iIdFamiliaProducto     INT = 0,
    @biIdHandyCat           BIGINT = 0,
    @biIdHandyFam           BIGINT = 0,
    @bEnabled               BIT = 1,
    @bDeleted               BIT = 0
)
AS
/*
** Propósito: Upsert de Producto espejo Handy. Return: bResult, vchMessage, iIdProducto.
** Purpose:   Idempotent Handy product upsert; resolves category/family by Handy id.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdProducto INT = -1;
    DECLARE @iIdCat INT = -1, @iIdFam INT = -1;   -- -1 = no resuelto (conservar valor previo)
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdProducto INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchCodigo = LTRIM(RTRIM(ISNULL(@vchCodigo, '')));
        -- UQ (iIdEmpresa, vchCodigo): un código vacío repetido violaría la unicidad; se usa un código sustituto
        IF LEN(@vchCodigo) = 0 SET @vchCodigo = CONCAT('HANDY-', @biIdHandy);
        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        -- Resolver categoría
        IF ISNULL(@biIdHandyCat, 0) > 0
            SELECT @iIdCat = iIdCategoriaProducto FROM TAIMA.CategoriaProducto WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyCat;
        ELSE
            SET @iIdCat = ISNULL(@iIdCategoriaProducto, 0);

        -- Resolver familia
        IF ISNULL(@biIdHandyFam, 0) > 0
            SELECT @iIdFam = iIdFamiliaProducto FROM TAIMA.FamiliaProducto WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyFam;
        ELSE
            SET @iIdFam = ISNULL(@iIdFamiliaProducto, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveProducto; ELSE BEGIN TRANSACTION;

        SELECT @iIdProducto = iIdProducto
        FROM TAIMA.Producto WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdProducto > 0
        BEGIN
            UPDATE TAIMA.Producto
            SET vchCodigo = @vchCodigo,
                vchDescripcion = @vchDescripcion,
                iIdCategoriaProducto = CASE WHEN @iIdCat >= 0 THEN @iIdCat ELSE iIdCategoriaProducto END,
                iIdFamiliaProducto = CASE WHEN @iIdFam >= 0 THEN @iIdFam ELSE iIdFamiliaProducto END,
                bEnabled = @bEnabled, bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdProducto = @iIdProducto;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Producto
            (iIdEmpresa, biIdHandy, vchCodigo, vchDescripcion, iIdCategoriaProducto, iIdFamiliaProducto, bEnabled, bDeleted, dtSyncUtc)
            VALUES
            (@iIdEmpresa, @biIdHandy, @vchCodigo, @vchDescripcion,
             CASE WHEN @iIdCat >= 0 THEN @iIdCat ELSE 0 END,
             CASE WHEN @iIdFam >= 0 THEN @iIdFam ELSE 0 END,
             @bEnabled, @bDeleted, SYSUTCDATETIME());
            SET @iIdProducto = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveProducto: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveProducto;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdProducto) VALUES (1, '', @iIdProducto);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveCliente — upsert por (iIdEmpresa, biIdHandy). Return iIdCliente.
   Zona/Categoría se resuelven por id Handy (<= 0 => sin zona/categoría = 0;
   > 0 no encontrado => se conserva el valor previo).
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveCliente') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveCliente AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveCliente
(
    @iIdEmpresa             INT,
    @biIdHandy              BIGINT,
    @vchCodigo              VARCHAR(50) = '',
    @vchDescripcion         VARCHAR(200) = '',
    @vchOwner               VARCHAR(150) = '',
    @vchDireccion           VARCHAR(300) = '',
    @vchColonia             VARCHAR(100) = '',
    @vchCiudad              VARCHAR(100) = '',
    @vchCodigoPostal        VARCHAR(15) = '',
    @dcLatitud              DECIMAL(9,6) = 0,
    @dcLongitud             DECIMAL(9,6) = 0,
    @biIdHandyZona          BIGINT = 0,
    @biIdHandyCategoria     BIGINT = 0,
    @mLimiteCredito         MONEY = 0,
    @iDiasCredito           INT = 0,
    @bProspecto             BIT = 0,
    @bEnabled               BIT = 1,
    @bDeleted               BIT = 0,
    @dtAltaUtc              DATETIME2(0) = NULL
)
AS
/*
** Propósito: Upsert de Cliente espejo Handy. Return: bResult, vchMessage, iIdCliente.
** Purpose:   Idempotent Handy customer upsert; resolves zone/category by Handy id.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdCliente INT = -1;
    DECLARE @iIdZona INT = -1, @iIdCategoria INT = -1;   -- -1 = no resuelto (conservar valor previo)
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdCliente INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchCodigo = LTRIM(RTRIM(ISNULL(@vchCodigo, '')));
        -- UQ (iIdEmpresa, vchCodigo): código vacío => código sustituto estable por id Handy
        IF LEN(@vchCodigo) = 0 SET @vchCodigo = CONCAT('HANDY-', @biIdHandy);
        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @vchOwner = ISNULL(@vchOwner, '');
        SET @vchDireccion = ISNULL(@vchDireccion, '');
        SET @vchColonia = ISNULL(@vchColonia, '');
        SET @vchCiudad = ISNULL(@vchCiudad, '');
        SET @vchCodigoPostal = ISNULL(@vchCodigoPostal, '');
        SET @dcLatitud = ISNULL(@dcLatitud, 0);
        SET @dcLongitud = ISNULL(@dcLongitud, 0);
        SET @mLimiteCredito = ISNULL(@mLimiteCredito, 0);
        SET @iDiasCredito = ISNULL(@iDiasCredito, 0);
        SET @bProspecto = ISNULL(@bProspecto, 0);
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);
        SET @dtAltaUtc = ISNULL(@dtAltaUtc, '1900-01-01');

        -- Resolver zona
        IF ISNULL(@biIdHandyZona, 0) > 0
            SELECT @iIdZona = iIdZona FROM TAIMA.Zona WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyZona;
        ELSE
            SET @iIdZona = 0;

        -- Resolver categoría de cliente
        IF ISNULL(@biIdHandyCategoria, 0) > 0
            SELECT @iIdCategoria = iIdCategoriaCliente FROM TAIMA.CategoriaCliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyCategoria;
        ELSE
            SET @iIdCategoria = 0;

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveCliente; ELSE BEGIN TRANSACTION;

        SELECT @iIdCliente = iIdCliente
        FROM TAIMA.Cliente WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdCliente > 0
        BEGIN
            UPDATE TAIMA.Cliente
            SET vchCodigo = @vchCodigo, vchDescripcion = @vchDescripcion, vchOwner = @vchOwner,
                vchDireccion = @vchDireccion, vchColonia = @vchColonia, vchCiudad = @vchCiudad,
                vchCodigoPostal = @vchCodigoPostal, dcLatitud = @dcLatitud, dcLongitud = @dcLongitud,
                iIdZona = CASE WHEN @iIdZona >= 0 THEN @iIdZona ELSE iIdZona END,
                iIdCategoriaCliente = CASE WHEN @iIdCategoria >= 0 THEN @iIdCategoria ELSE iIdCategoriaCliente END,
                mLimiteCredito = @mLimiteCredito, iDiasCredito = @iDiasCredito,
                bProspecto = @bProspecto, bEnabled = @bEnabled, bDeleted = @bDeleted,
                dtAltaUtc = @dtAltaUtc, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdCliente = @iIdCliente;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Cliente
            (
                iIdEmpresa, biIdHandy, vchCodigo, vchDescripcion, vchOwner, vchDireccion, vchColonia, vchCiudad,
                vchCodigoPostal, dcLatitud, dcLongitud, iIdZona, iIdCategoriaCliente, mLimiteCredito, iDiasCredito,
                bProspecto, bEnabled, bDeleted, dtAltaUtc, dtSyncUtc
            )
            VALUES
            (
                @iIdEmpresa, @biIdHandy, @vchCodigo, @vchDescripcion, @vchOwner, @vchDireccion, @vchColonia, @vchCiudad,
                @vchCodigoPostal, @dcLatitud, @dcLongitud,
                CASE WHEN @iIdZona >= 0 THEN @iIdZona ELSE 0 END,
                CASE WHEN @iIdCategoria >= 0 THEN @iIdCategoria ELSE 0 END,
                @mLimiteCredito, @iDiasCredito, @bProspecto, @bEnabled, @bDeleted, @dtAltaUtc, SYSUTCDATETIME()
            );
            SET @iIdCliente = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveCliente: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveCliente;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdCliente) VALUES (1, '', @iIdCliente);

    SELECT * FROM @Result;
END
GO

PRINT 'Sección 3: maestros Usuario/Producto/Cliente listos.';
GO

/* ============================================================================
   4. OPERATIVO: RUTA / PEDIDO / COBRANZA / VISITA
============================================================================ */

/* --------------------------------------------------------------------------
   spSaveRuta — upsert por (iIdEmpresa, biIdHandy). Return iIdRuta.
   Usuario resuelto por biIdHandyUsuario (no resuelto => se conserva el previo).
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveRuta') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveRuta AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveRuta
(
    @iIdEmpresa                 INT,
    @biIdHandy                  BIGINT,
    @biIdHandyUsuario           BIGINT = 0,
    @dtFechaNegocio             DATE = NULL,
    @dtAperturaUtc              DATETIME2(0) = NULL,
    @dtTerminadaUsuarioUtc      DATETIME2(0) = NULL,
    @dtCierreUtc                DATETIME2(0) = NULL,
    @bCerrada                   BIT = 0,
    @bCancelada                 BIT = 0,
    @bDeleted                   BIT = 0
)
AS
/*
** Propósito: Upsert de Ruta (jornada) espejo Handy. Return: bResult, vchMessage, iIdRuta.
** Purpose:   Idempotent Handy route upsert; resolves user by Handy id.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '', @vchWarning VARCHAR(500) = '';
    DECLARE @iIdRuta INT = -1;
    DECLARE @iIdUsuario INT = 0;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdRuta INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @dtFechaNegocio = ISNULL(@dtFechaNegocio, '1900-01-01');
        SET @dtAperturaUtc = ISNULL(@dtAperturaUtc, '1900-01-01');
        SET @dtTerminadaUsuarioUtc = ISNULL(@dtTerminadaUsuarioUtc, '1900-01-01');
        SET @dtCierreUtc = ISNULL(@dtCierreUtc, '1900-01-01');
        SET @bCerrada = ISNULL(@bCerrada, 0);
        SET @bCancelada = ISNULL(@bCancelada, 0);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        -- Resolver usuario por id Handy
        IF ISNULL(@biIdHandyUsuario, 0) > 0
        BEGIN
            SELECT @iIdUsuario = iIdUsuario FROM TAIMA.Usuario WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyUsuario;

            IF @iIdUsuario = 0 SET @vchWarning = 'Usuario Handy no encontrado; ruta guardada sin vincular usuario.';
        END

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveRuta; ELSE BEGIN TRANSACTION;

        SELECT @iIdRuta = iIdRuta
        FROM TAIMA.Ruta WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdRuta > 0
        BEGIN
            UPDATE TAIMA.Ruta
            SET iIdUsuario = CASE WHEN @iIdUsuario > 0 THEN @iIdUsuario ELSE iIdUsuario END,
                dtFechaNegocio = @dtFechaNegocio, dtAperturaUtc = @dtAperturaUtc,
                dtTerminadaUsuarioUtc = @dtTerminadaUsuarioUtc, dtCierreUtc = @dtCierreUtc,
                bCerrada = @bCerrada, bCancelada = @bCancelada, bDeleted = @bDeleted,
                dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdRuta = @iIdRuta;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Ruta
            (iIdEmpresa, biIdHandy, iIdUsuario, dtFechaNegocio, dtAperturaUtc, dtTerminadaUsuarioUtc, dtCierreUtc,
             bCerrada, bCancelada, bDeleted, dtSyncUtc)
            VALUES
            (@iIdEmpresa, @biIdHandy, @iIdUsuario, @dtFechaNegocio, @dtAperturaUtc, @dtTerminadaUsuarioUtc, @dtCierreUtc,
             @bCerrada, @bCancelada, @bDeleted, SYSUTCDATETIME());
            SET @iIdRuta = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveRuta: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveRuta;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdRuta) VALUES (1, @vchWarning, @iIdRuta);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSavePedido — upsert por (iIdEmpresa, biIdHandy) + detalle por TVP.
   - Cliente: por biIdHandyCliente (> 0) o, si no, por vchClienteCodigo.
   - Usuario: por biIdHandyUsuario. Ruta: por biIdHandyRuta.
   - Referencias no resueltas: se conserva el valor previo (0 al insertar) y se
     devuelve una advertencia en vchMessage con bResult = 1.
   - Detalle: se reemplaza completo (DELETE + INSERT desde @Detalle). Producto
     resuelto por iIdProducto (si existe) o por vchProductoCodigo.
   - dtFechaNegocio / iHoraNegocio: hora local America/Mexico_City de dtCapturaUtc.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSavePedido') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSavePedido AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSavePedido
(
    @iIdEmpresa             INT,
    @biIdHandy              BIGINT,
    @vchExternalId          VARCHAR(80) = '',
    @biIdHandyCliente       BIGINT = 0,
    @vchClienteCodigo       VARCHAR(50) = '',
    @biIdHandyUsuario       BIGINT = 0,
    @biIdHandyRuta          BIGINT = 0,
    @vchTipoVenta           VARCHAR(20) = 'PRESALE',
    @vchEstatusOperativo    VARCHAR(40) = '',
    @vchTipoPagoRuta        VARCHAR(20) = '',
    @mTotal                 MONEY = 0,
    @dcLatitud              DECIMAL(9,6) = 0,
    @dcLongitud             DECIMAL(9,6) = 0,
    @bCapturadoEnSitio      BIT = 0,
    @dtCapturaUtc           DATETIME2(0) = NULL,
    @dtServidorUtc          DATETIME2(0) = NULL,
    @dtEntregaProgramada    DATE = NULL,
    @bDeleted               BIT = 0,
    @Detalle                TAIMA.DTPedidoDetalle READONLY
)
AS
/*
** Propósito: Upsert de Pedido + reemplazo de PedidoDetalle. Return: bResult, vchMessage, iIdPedido.
** Purpose:   Idempotent Handy order upsert with TVP lines (delete + insert on every save).
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '', @vchWarning VARCHAR(500) = '';
    DECLARE @iIdPedido INT = -1;
    DECLARE @iIdCliente INT = 0, @iIdUsuario INT = 0, @iIdRuta INT = 0;
    DECLARE @dtLocal DATETIME2(0) = NULL;
    DECLARE @dtFechaNegocio DATE = '1900-01-01';
    DECLARE @iHoraNegocio INT = 0;
    DECLARE @iSinProducto INT = 0;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdPedido INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchExternalId = ISNULL(@vchExternalId, '');
        SET @vchClienteCodigo = LTRIM(RTRIM(ISNULL(@vchClienteCodigo, '')));
        SET @vchTipoVenta = ISNULL(NULLIF(LTRIM(RTRIM(@vchTipoVenta)), ''), 'PRESALE');
        SET @vchEstatusOperativo = ISNULL(@vchEstatusOperativo, '');
        SET @vchTipoPagoRuta = ISNULL(@vchTipoPagoRuta, '');
        SET @mTotal = ISNULL(@mTotal, 0);
        SET @dcLatitud = ISNULL(@dcLatitud, 0);
        SET @dcLongitud = ISNULL(@dcLongitud, 0);
        SET @bCapturadoEnSitio = ISNULL(@bCapturadoEnSitio, 0);
        SET @dtCapturaUtc = ISNULL(@dtCapturaUtc, '1900-01-01');
        SET @dtServidorUtc = ISNULL(@dtServidorUtc, '1900-01-01');
        SET @dtEntregaProgramada = ISNULL(@dtEntregaProgramada, '1900-01-01');
        SET @bDeleted = ISNULL(@bDeleted, 0);

        -- Fecha/hora de negocio: UTC -> hora local de México (misma conversión que spGetResumenOperativoMedioDia)
        IF @dtCapturaUtc > '1900-01-01'
        BEGIN
            SET @dtLocal = CAST((@dtCapturaUtc AT TIME ZONE 'UTC' AT TIME ZONE 'Central Standard Time (Mexico)') AS DATETIME2(0));
            SET @dtFechaNegocio = CAST(@dtLocal AS DATE);
            SET @iHoraNegocio = DATEPART(HOUR, @dtLocal);
        END

        -- Resolver cliente: por id Handy y, si no, por código
        IF ISNULL(@biIdHandyCliente, 0) > 0
            SELECT @iIdCliente = iIdCliente FROM TAIMA.Cliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyCliente;
        IF @iIdCliente = 0 AND LEN(@vchClienteCodigo) > 0
            SELECT @iIdCliente = iIdCliente FROM TAIMA.Cliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND vchCodigo = @vchClienteCodigo;
        IF @iIdCliente = 0 SET @vchWarning = 'Cliente no resuelto';

        -- Resolver usuario
        IF ISNULL(@biIdHandyUsuario, 0) > 0
        BEGIN
            SELECT @iIdUsuario = iIdUsuario FROM TAIMA.Usuario WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyUsuario;
            IF @iIdUsuario = 0 SET @vchWarning = CONCAT(@vchWarning, CASE WHEN LEN(@vchWarning) > 0 THEN '; ' ELSE '' END, 'Usuario no resuelto');
        END

        -- Resolver ruta
        IF ISNULL(@biIdHandyRuta, 0) > 0
        BEGIN
            SELECT @iIdRuta = iIdRuta FROM TAIMA.Ruta WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyRuta;
            IF @iIdRuta = 0 SET @vchWarning = CONCAT(@vchWarning, CASE WHEN LEN(@vchWarning) > 0 THEN '; ' ELSE '' END, 'Ruta no resuelta');
        END

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSavePedido; ELSE BEGIN TRANSACTION;

        SELECT @iIdPedido = iIdPedido
        FROM TAIMA.Pedido WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdPedido > 0
        BEGIN
            UPDATE TAIMA.Pedido
            SET vchExternalId = @vchExternalId,
                iIdCliente = CASE WHEN @iIdCliente > 0 THEN @iIdCliente ELSE iIdCliente END,
                iIdUsuario = CASE WHEN @iIdUsuario > 0 THEN @iIdUsuario ELSE iIdUsuario END,
                iIdRuta = CASE WHEN @iIdRuta > 0 THEN @iIdRuta ELSE iIdRuta END,
                vchTipoVenta = @vchTipoVenta, vchEstatusOperativo = @vchEstatusOperativo,
                vchTipoPagoRuta = @vchTipoPagoRuta, mTotal = @mTotal,
                dcLatitud = @dcLatitud, dcLongitud = @dcLongitud, bCapturadoEnSitio = @bCapturadoEnSitio,
                dtCapturaUtc = @dtCapturaUtc, dtServidorUtc = @dtServidorUtc,
                dtFechaNegocio = @dtFechaNegocio, iHoraNegocio = @iHoraNegocio,
                dtEntregaProgramada = @dtEntregaProgramada, bDeleted = @bDeleted,
                dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdPedido = @iIdPedido;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Pedido
            (
                iIdEmpresa, biIdHandy, vchExternalId, iIdCliente, iIdUsuario, iIdRuta, vchTipoVenta,
                vchEstatusOperativo, vchTipoPagoRuta, mTotal, dcLatitud, dcLongitud, bCapturadoEnSitio,
                dtCapturaUtc, dtServidorUtc, dtFechaNegocio, iHoraNegocio, dtEntregaProgramada, bDeleted, dtSyncUtc
            )
            VALUES
            (
                @iIdEmpresa, @biIdHandy, @vchExternalId, @iIdCliente, @iIdUsuario, @iIdRuta, @vchTipoVenta,
                @vchEstatusOperativo, @vchTipoPagoRuta, @mTotal, @dcLatitud, @dcLongitud, @bCapturadoEnSitio,
                @dtCapturaUtc, @dtServidorUtc, @dtFechaNegocio, @iHoraNegocio, @dtEntregaProgramada, @bDeleted, SYSUTCDATETIME()
            );
            SET @iIdPedido = SCOPE_IDENTITY();
        END

        -- Detalle: el TVP es la fuente de verdad; se reemplaza completo (en alta no hay filas que borrar)
        DELETE FROM TAIMA.PedidoDetalle WHERE iIdPedido = @iIdPedido;

        INSERT INTO TAIMA.PedidoDetalle
        (
            iIdPedido, biIdHandyItem, iIdProducto, dcCantidad, dcCantidadEntregada,
            mPrecio, mDescuento, mTotal, bDevolucion, iIdMotivoDevolucion
        )
        SELECT
            @iIdPedido,
            D.biIdHandyItem,
            -- Prioridad: iIdProducto local válido -> código de producto -> 0 (no resuelto)
            ISNULL(PI.iIdProducto, ISNULL(PC.iIdProducto, 0)),
            D.dcCantidad,
            D.dcCantidadEntregada,
            D.mPrecio,
            D.mDescuento,
            D.mTotal,
            D.bDevolucion,
            D.iIdMotivoDevolucion
        FROM @Detalle D
        LEFT JOIN TAIMA.Producto PI WITH (NOLOCK)
            ON D.iIdProducto > 0 AND PI.iIdProducto = D.iIdProducto AND PI.iIdEmpresa = @iIdEmpresa
        LEFT JOIN TAIMA.Producto PC WITH (NOLOCK)
            ON LEN(LTRIM(RTRIM(D.vchProductoCodigo))) > 0
           AND PC.vchCodigo = LTRIM(RTRIM(D.vchProductoCodigo)) AND PC.iIdEmpresa = @iIdEmpresa;

        SELECT @iSinProducto = COUNT(1)
        FROM TAIMA.PedidoDetalle WITH (NOLOCK)
        WHERE iIdPedido = @iIdPedido AND iIdProducto = 0;

        IF @iSinProducto > 0
            SET @vchWarning = CONCAT(@vchWarning, CASE WHEN LEN(@vchWarning) > 0 THEN '; ' ELSE '' END,
                                     @iSinProducto, ' línea(s) con producto no resuelto');

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSavePedido: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSavePedido;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdPedido) VALUES (1, CONVERT(VARCHAR(500), @vchWarning), @iIdPedido);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveCobranza — upsert por (iIdEmpresa, biIdHandy). Return iIdCobranza.
   Cliente por biIdHandyCliente o vchClienteCodigo; usuario por biIdHandyUsuario.
   dtFechaNegocio = fecha local México de dtRegistroUtc.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveCobranza') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveCobranza AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveCobranza
(
    @iIdEmpresa             INT,
    @biIdHandy              BIGINT,
    @biIdHandyCliente       BIGINT = 0,
    @vchClienteCodigo       VARCHAR(50) = '',
    @biIdHandyUsuario       BIGINT = 0,
    @vchTipoPago            VARCHAR(30) = 'cash',
    @mMonto                 MONEY = 0,
    @vchReferencia          VARCHAR(120) = '',
    @vchComentario          VARCHAR(300) = '',
    @dtRegistroUtc          DATETIME2(0) = NULL,
    @bEnabled               BIT = 1,
    @biIdHandyEditadoDe     BIGINT = 0,
    @bDeleted               BIT = 0
)
AS
/*
** Propósito: Upsert de Cobranza espejo Handy. Return: bResult, vchMessage, iIdCobranza.
** Purpose:   Idempotent Handy payment upsert; resolves customer/user.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '', @vchWarning VARCHAR(500) = '';
    DECLARE @iIdCobranza INT = -1;
    DECLARE @iIdCliente INT = 0, @iIdUsuario INT = 0;
    DECLARE @dtLocal DATETIME2(0) = NULL;
    DECLARE @dtFechaNegocio DATE = '1900-01-01';
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdCobranza INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchClienteCodigo = LTRIM(RTRIM(ISNULL(@vchClienteCodigo, '')));
        SET @vchTipoPago = ISNULL(NULLIF(LTRIM(RTRIM(@vchTipoPago)), ''), 'cash');
        SET @mMonto = ISNULL(@mMonto, 0);
        SET @vchReferencia = ISNULL(@vchReferencia, '');
        SET @vchComentario = ISNULL(@vchComentario, '');
        SET @dtRegistroUtc = ISNULL(@dtRegistroUtc, '1900-01-01');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @biIdHandyEditadoDe = ISNULL(@biIdHandyEditadoDe, 0);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        -- Fecha de negocio local (México) derivada del registro UTC
        IF @dtRegistroUtc > '1900-01-01'
        BEGIN
            SET @dtLocal = CAST((@dtRegistroUtc AT TIME ZONE 'UTC' AT TIME ZONE 'Central Standard Time (Mexico)') AS DATETIME2(0));
            SET @dtFechaNegocio = CAST(@dtLocal AS DATE);
        END

        -- Resolver cliente: por id Handy y, si no, por código
        IF ISNULL(@biIdHandyCliente, 0) > 0
            SELECT @iIdCliente = iIdCliente FROM TAIMA.Cliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyCliente;
        IF @iIdCliente = 0 AND LEN(@vchClienteCodigo) > 0
            SELECT @iIdCliente = iIdCliente FROM TAIMA.Cliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND vchCodigo = @vchClienteCodigo;
        IF @iIdCliente = 0 SET @vchWarning = 'Cliente no resuelto';

        -- Resolver usuario
        IF ISNULL(@biIdHandyUsuario, 0) > 0
        BEGIN
            SELECT @iIdUsuario = iIdUsuario FROM TAIMA.Usuario WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyUsuario;
            IF @iIdUsuario = 0 SET @vchWarning = CONCAT(@vchWarning, CASE WHEN LEN(@vchWarning) > 0 THEN '; ' ELSE '' END, 'Usuario no resuelto');
        END

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveCobranza; ELSE BEGIN TRANSACTION;

        SELECT @iIdCobranza = iIdCobranza
        FROM TAIMA.Cobranza WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdCobranza > 0
        BEGIN
            UPDATE TAIMA.Cobranza
            SET iIdCliente = CASE WHEN @iIdCliente > 0 THEN @iIdCliente ELSE iIdCliente END,
                iIdUsuario = CASE WHEN @iIdUsuario > 0 THEN @iIdUsuario ELSE iIdUsuario END,
                vchTipoPago = @vchTipoPago, mMonto = @mMonto, vchReferencia = @vchReferencia,
                vchComentario = @vchComentario, dtRegistroUtc = @dtRegistroUtc, dtFechaNegocio = @dtFechaNegocio,
                bEnabled = @bEnabled, biIdHandyEditadoDe = @biIdHandyEditadoDe, bDeleted = @bDeleted,
                dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdCobranza = @iIdCobranza;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Cobranza
            (
                iIdEmpresa, biIdHandy, iIdCliente, iIdUsuario, vchTipoPago, mMonto, vchReferencia, vchComentario,
                dtRegistroUtc, dtFechaNegocio, bEnabled, biIdHandyEditadoDe, bDeleted, dtSyncUtc
            )
            VALUES
            (
                @iIdEmpresa, @biIdHandy, @iIdCliente, @iIdUsuario, @vchTipoPago, @mMonto, @vchReferencia, @vchComentario,
                @dtRegistroUtc, @dtFechaNegocio, @bEnabled, @biIdHandyEditadoDe, @bDeleted, SYSUTCDATETIME()
            );
            SET @iIdCobranza = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveCobranza: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveCobranza;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdCobranza) VALUES (1, @vchWarning, @iIdCobranza);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveVisita — upsert por (iIdEmpresa, biIdHandy). Return iIdVisita.
   Cliente por id Handy o código; usuario, ruta y resultado por id Handy
   (resultado también por vchCodigoResultado). dtFechaNegocio = fecha local
   México de dtInicioUtc.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveVisita') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveVisita AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveVisita
(
    @iIdEmpresa             INT,
    @biIdHandy              BIGINT,
    @biIdHandyCliente       BIGINT = 0,
    @vchClienteCodigo       VARCHAR(50) = '',
    @biIdHandyUsuario       BIGINT = 0,
    @biIdHandyRuta          BIGINT = 0,
    @biIdHandyResultado     BIGINT = 0,
    @vchCodigoResultado     VARCHAR(50) = '',
    @dtInicioUtc            DATETIME2(0) = NULL,
    @dtFinUtc               DATETIME2(0) = NULL,
    @dcLatitud              DECIMAL(9,6) = 0,
    @dcLongitud             DECIMAL(9,6) = 0,
    @bDentroGeocerca        BIT = 0,
    @dcDistanciaClienteM    DECIMAL(18,2) = 0,
    @iMinutosDuracion       INT = 0,
    @bDeleted               BIT = 0
)
AS
/*
** Propósito: Upsert de Visita (check-in) espejo Handy. Return: bResult, vchMessage, iIdVisita.
** Purpose:   Idempotent Handy visit upsert; resolves customer/user/route/result.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '', @vchWarning VARCHAR(500) = '';
    DECLARE @iIdVisita INT = -1;
    DECLARE @iIdCliente INT = 0, @iIdUsuario INT = 0, @iIdRuta INT = 0, @iIdResultado INT = 0;
    DECLARE @dtLocal DATETIME2(0) = NULL;
    DECLARE @dtFechaNegocio DATE = '1900-01-01';
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdVisita INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;

        SET @vchClienteCodigo = LTRIM(RTRIM(ISNULL(@vchClienteCodigo, '')));
        SET @vchCodigoResultado = LTRIM(RTRIM(ISNULL(@vchCodigoResultado, '')));
        SET @dtInicioUtc = ISNULL(@dtInicioUtc, '1900-01-01');
        SET @dtFinUtc = ISNULL(@dtFinUtc, '1900-01-01');
        SET @dcLatitud = ISNULL(@dcLatitud, 0);
        SET @dcLongitud = ISNULL(@dcLongitud, 0);
        SET @bDentroGeocerca = ISNULL(@bDentroGeocerca, 0);
        SET @dcDistanciaClienteM = ISNULL(@dcDistanciaClienteM, 0);
        SET @iMinutosDuracion = ISNULL(@iMinutosDuracion, 0);
        SET @bDeleted = ISNULL(@bDeleted, 0);

        -- Fecha de negocio local (México) derivada del inicio UTC de la visita
        IF @dtInicioUtc > '1900-01-01'
        BEGIN
            SET @dtLocal = CAST((@dtInicioUtc AT TIME ZONE 'UTC' AT TIME ZONE 'Central Standard Time (Mexico)') AS DATETIME2(0));
            SET @dtFechaNegocio = CAST(@dtLocal AS DATE);
        END

        -- Resolver cliente: por id Handy y, si no, por código
        IF ISNULL(@biIdHandyCliente, 0) > 0
            SELECT @iIdCliente = iIdCliente FROM TAIMA.Cliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyCliente;
        IF @iIdCliente = 0 AND LEN(@vchClienteCodigo) > 0
            SELECT @iIdCliente = iIdCliente FROM TAIMA.Cliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND vchCodigo = @vchClienteCodigo;
        IF @iIdCliente = 0 SET @vchWarning = 'Cliente no resuelto';

        -- Resolver usuario
        IF ISNULL(@biIdHandyUsuario, 0) > 0
        BEGIN
            SELECT @iIdUsuario = iIdUsuario FROM TAIMA.Usuario WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyUsuario;
            IF @iIdUsuario = 0 SET @vchWarning = CONCAT(@vchWarning, CASE WHEN LEN(@vchWarning) > 0 THEN '; ' ELSE '' END, 'Usuario no resuelto');
        END

        -- Resolver ruta
        IF ISNULL(@biIdHandyRuta, 0) > 0
        BEGIN
            SELECT @iIdRuta = iIdRuta FROM TAIMA.Ruta WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyRuta;
            IF @iIdRuta = 0 SET @vchWarning = CONCAT(@vchWarning, CASE WHEN LEN(@vchWarning) > 0 THEN '; ' ELSE '' END, 'Ruta no resuelta');
        END

        -- Resolver resultado: por id Handy y, si no, por código
        IF ISNULL(@biIdHandyResultado, 0) > 0
            SELECT @iIdResultado = iIdResultadoVisita FROM TAIMA.ResultadoVisita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyResultado;
        IF @iIdResultado = 0 AND LEN(@vchCodigoResultado) > 0
            SELECT TOP 1 @iIdResultado = iIdResultadoVisita FROM TAIMA.ResultadoVisita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND vchCodigo = @vchCodigoResultado AND bDeleted = 0
            ORDER BY iIdResultadoVisita;
        IF @iIdResultado = 0 AND (ISNULL(@biIdHandyResultado, 0) > 0 OR LEN(@vchCodigoResultado) > 0)
            SET @vchWarning = CONCAT(@vchWarning, CASE WHEN LEN(@vchWarning) > 0 THEN '; ' ELSE '' END, 'Resultado no resuelto');

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveVisita; ELSE BEGIN TRANSACTION;

        SELECT @iIdVisita = iIdVisita
        FROM TAIMA.Visita WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdVisita > 0
        BEGIN
            UPDATE TAIMA.Visita
            SET iIdCliente = CASE WHEN @iIdCliente > 0 THEN @iIdCliente ELSE iIdCliente END,
                iIdUsuario = CASE WHEN @iIdUsuario > 0 THEN @iIdUsuario ELSE iIdUsuario END,
                iIdRuta = CASE WHEN @iIdRuta > 0 THEN @iIdRuta ELSE iIdRuta END,
                iIdResultadoVisita = CASE WHEN @iIdResultado > 0 THEN @iIdResultado ELSE iIdResultadoVisita END,
                dtInicioUtc = @dtInicioUtc, dtFinUtc = @dtFinUtc, dtFechaNegocio = @dtFechaNegocio,
                iMinutosDuracion = @iMinutosDuracion, dcLatitud = @dcLatitud, dcLongitud = @dcLongitud,
                dcDistanciaClienteM = @dcDistanciaClienteM, bDentroGeocerca = @bDentroGeocerca,
                bDeleted = @bDeleted, dtSyncUtc = SYSUTCDATETIME()
            WHERE iIdVisita = @iIdVisita;
        END
        ELSE
        BEGIN
            INSERT INTO TAIMA.Visita
            (
                iIdEmpresa, biIdHandy, iIdCliente, iIdUsuario, iIdRuta, iIdResultadoVisita, dtInicioUtc, dtFinUtc,
                dtFechaNegocio, iMinutosDuracion, dcLatitud, dcLongitud, dcDistanciaClienteM, bDentroGeocerca,
                bDeleted, dtSyncUtc
            )
            VALUES
            (
                @iIdEmpresa, @biIdHandy, @iIdCliente, @iIdUsuario, @iIdRuta, @iIdResultado, @dtInicioUtc, @dtFinUtc,
                @dtFechaNegocio, @iMinutosDuracion, @dcLatitud, @dcLongitud, @dcDistanciaClienteM, @bDentroGeocerca,
                @bDeleted, SYSUTCDATETIME()
            );
            SET @iIdVisita = SCOPE_IDENTITY();
        END

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveVisita: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveVisita;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdVisita) VALUES (1, @vchWarning, @iIdVisita);

    SELECT * FROM @Result;
END
GO

PRINT 'Sección 4: operativo Ruta/Pedido/Cobranza/Visita listo.';
GO

/* ============================================================================
   5. CONTROL DE EJECUCIÓN DE SINCRONIZACIÓN
============================================================================ */

/* --------------------------------------------------------------------------
   spSaveSyncEjecucionStart — abre un registro de ejecución. Return iIdSyncEjecucion.
   bExito queda en 0 hasta que spSaveSyncEjecucionEnd lo cierre.
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveSyncEjecucionStart') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveSyncEjecucionStart AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveSyncEjecucionStart
(
    @iIdEmpresa INT,
    @vchRecurso VARCHAR(50)
)
AS
/*
** Propósito: Registrar inicio de una ejecución de sync por recurso. Return: bResult, vchMessage, iIdSyncEjecucion.
** Purpose:   Open a sync run row (dtFinUtc stays at the 1900-01-01 sentinel until End is called).
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdSyncEjecucion BIGINT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdSyncEjecucion BIGINT DEFAULT (-1));

    BEGIN TRY
        SET @vchRecurso = LTRIM(RTRIM(ISNULL(@vchRecurso, '')));
        IF LEN(@vchRecurso) = 0 THROW 50001, 'vchRecurso es requerido.', 1;

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveSyncEjecucionStart; ELSE BEGIN TRANSACTION;

        INSERT INTO TAIMA.SyncEjecucion (iIdEmpresa, vchRecurso, dtInicioUtc, bExito, vchError)
        VALUES (@iIdEmpresa, @vchRecurso, SYSUTCDATETIME(), 0, '');

        SET @iIdSyncEjecucion = SCOPE_IDENTITY();

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveSyncEjecucionStart: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveSyncEjecucionStart;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdSyncEjecucion) VALUES (1, '', @iIdSyncEjecucion);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveSyncEjecucionEnd — cierra la ejecución abierta con Start.
   Mapeo a SyncEjecucion: iRegistrosLeidos -> iLeidos; iRegistrosUpsert -> iInsertados
   (la tabla no separa insert/update, iActualizados queda en 0); @vchMensaje -> vchError
   (en éxito y en fallo; con iRegistrosError > 0 se anexa el conteo).
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAIMA.spSaveSyncEjecucionEnd') IS NULL
    EXEC(N'CREATE PROCEDURE TAIMA.spSaveSyncEjecucionEnd AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAIMA.spSaveSyncEjecucionEnd
(
    @iIdSyncEjecucion   BIGINT,
    @iRegistrosLeidos   INT = 0,
    @iRegistrosUpsert   INT = 0,
    @iRegistrosError    INT = 0,
    @vchMensaje         VARCHAR(500) = '',
    @bOk                BIT = 0
)
AS
/*
** Propósito: Cerrar una ejecución de sync con totales y resultado. Return: bResult, vchMessage, iIdSyncEjecucion.
** Purpose:   Close a sync run row (counts, message, success flag); fails if the run id does not exist.
*/
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @vchMensajeFinal VARCHAR(500) = '';
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdSyncEjecucion BIGINT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@iIdSyncEjecucion, 0) <= 0 THROW 50001, 'iIdSyncEjecucion es requerido (> 0).', 1;

        SET @iRegistrosLeidos = ISNULL(@iRegistrosLeidos, 0);
        SET @iRegistrosUpsert = ISNULL(@iRegistrosUpsert, 0);
        SET @iRegistrosError = ISNULL(@iRegistrosError, 0);
        SET @bOk = ISNULL(@bOk, 0);

        -- El conteo de errores se anexa al mensaje (no hay columna dedicada); se trunca a 500
        SET @vchMensajeFinal = CONVERT(VARCHAR(500),
            CONCAT(ISNULL(@vchMensaje, ''),
                   CASE WHEN @iRegistrosError > 0
                        THEN CONCAT(CASE WHEN LEN(ISNULL(@vchMensaje, '')) > 0 THEN ' ' ELSE '' END, '[errores=', @iRegistrosError, ']')
                        ELSE '' END));

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveSyncEjecucionEnd; ELSE BEGIN TRANSACTION;

        UPDATE TAIMA.SyncEjecucion
        SET dtFinUtc = SYSUTCDATETIME(),
            iLeidos = @iRegistrosLeidos,
            iInsertados = @iRegistrosUpsert,
            iActualizados = 0,
            bExito = @bOk,
            vchError = @vchMensajeFinal
        WHERE iIdSyncEjecucion = @iIdSyncEjecucion;

        IF @@ROWCOUNT = 0
            THROW 50002, 'No existe la ejecución de sincronización indicada.', 1;

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveSyncEjecucionEnd: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveSyncEjecucionEnd;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdSyncEjecucion) VALUES (1, '', @iIdSyncEjecucion);

    SELECT * FROM @Result;
END
GO

PRINT 'Sección 5: control de ejecución de sync listo.';
GO

PRINT '=== 03_handy_sync_upserts.sql aplicado correctamente (SPs Handy sync TAIMA) ===';
GO
