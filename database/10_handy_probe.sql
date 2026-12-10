/* ============================================================================
   TAMIA — Probe exhaustivo Handy API v2
   Tablas: HandyProbeRun, HandyProbeResult
   SPs: spSaveHandyProbeRunStart/End, spSaveHandyProbeResult, spGetHandyProbeLastRun
============================================================================ */
SET NOCOUNT ON;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.tables t
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAMIA' AND t.name = N'HandyProbeRun')
BEGIN
    CREATE TABLE TAMIA.HandyProbeRun
    (
        iIdHandyProbeRun    BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAMIA_HPR_Empresa DEFAULT (1),
        dtInicioUtc         DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_HPR_Ini DEFAULT (SYSUTCDATETIME()),
        dtFinUtc            DATETIME2(0) NULL,
        iEndpointsOk        INT NOT NULL CONSTRAINT DF_TAMIA_HPR_Ok DEFAULT (0),
        iEndpointsConDatos  INT NOT NULL CONSTRAINT DF_TAMIA_HPR_Datos DEFAULT (0),
        iEndpointsError     INT NOT NULL CONSTRAINT DF_TAMIA_HPR_Err DEFAULT (0),
        vchEstado           VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_HPR_Est DEFAULT ('Running'),
        vchMessage          VARCHAR(500) NOT NULL CONSTRAINT DF_TAMIA_HPR_Msg DEFAULT (''),
        CONSTRAINT PK_TAMIA_HandyProbeRun PRIMARY KEY CLUSTERED (iIdHandyProbeRun)
    );
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.tables t
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'TAMIA' AND t.name = N'HandyProbeResult')
BEGIN
    CREATE TABLE TAMIA.HandyProbeResult
    (
        iIdHandyProbeResult BIGINT IDENTITY(1,1) NOT NULL,
        iIdHandyProbeRun    BIGINT NOT NULL,
        vchGrupo            VARCHAR(80) NOT NULL CONSTRAINT DF_TAMIA_HPres_Grp DEFAULT (''),
        vchEndpoint         VARCHAR(300) NOT NULL CONSTRAINT DF_TAMIA_HPres_Ep DEFAULT (''),
        vchMetodo           VARCHAR(10) NOT NULL CONSTRAINT DF_TAMIA_HPres_Met DEFAULT ('GET'),
        iHttpStatus         INT NOT NULL CONSTRAINT DF_TAMIA_HPres_Http DEFAULT (0),
        iFilas              INT NOT NULL CONSTRAINT DF_TAMIA_HPres_Filas DEFAULT (0),
        bTieneDatos         BIT NOT NULL CONSTRAINT DF_TAMIA_HPres_Datos DEFAULT (0),
        vchError            VARCHAR(1000) NOT NULL CONSTRAINT DF_TAMIA_HPres_Err DEFAULT (''),
        nvchSampleJson      NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_HPres_Json DEFAULT (N''),
        vchCamposPoblados   VARCHAR(2000) NOT NULL CONSTRAINT DF_TAMIA_HPres_Campos DEFAULT (''),
        dtUtc               DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_HPres_Dt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_HandyProbeResult PRIMARY KEY CLUSTERED (iIdHandyProbeResult)
    );

    CREATE NONCLUSTERED INDEX IX_TAMIA_HandyProbeResult_Run
        ON TAMIA.HandyProbeResult (iIdHandyProbeRun) INCLUDE (vchEndpoint, bTieneDatos, iHttpStatus, iFilas);
END
GO

IF OBJECT_ID(N'TAMIA.spSaveHandyProbeRunStart') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveHandyProbeRunStart AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveHandyProbeRunStart
(
    @iIdEmpresa INT = 1
)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @id BIGINT;
    INSERT INTO TAMIA.HandyProbeRun (iIdEmpresa, vchEstado, vchMessage)
    VALUES (ISNULL(@iIdEmpresa, 1), 'Running', 'Probe en curso');
    SET @id = SCOPE_IDENTITY();
    SELECT CAST(1 AS BIT) AS bResult, CAST('' AS VARCHAR(500)) AS vchMessage, @id AS iIdHandyProbeRun;
END
GO

IF OBJECT_ID(N'TAMIA.spSaveHandyProbeRunEnd') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveHandyProbeRunEnd AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveHandyProbeRunEnd
(
    @iIdHandyProbeRun   BIGINT,
    @iEndpointsOk       INT = 0,
    @iEndpointsConDatos INT = 0,
    @iEndpointsError    INT = 0,
    @vchEstado          VARCHAR(40) = 'Done',
    @vchMessage         VARCHAR(500) = ''
)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE TAMIA.HandyProbeRun
    SET dtFinUtc = SYSUTCDATETIME(),
        iEndpointsOk = ISNULL(@iEndpointsOk, 0),
        iEndpointsConDatos = ISNULL(@iEndpointsConDatos, 0),
        iEndpointsError = ISNULL(@iEndpointsError, 0),
        vchEstado = ISNULL(@vchEstado, 'Done'),
        vchMessage = ISNULL(@vchMessage, '')
    WHERE iIdHandyProbeRun = @iIdHandyProbeRun;

    SELECT CAST(1 AS BIT) AS bResult, CAST('' AS VARCHAR(500)) AS vchMessage, @iIdHandyProbeRun AS iIdHandyProbeRun;
END
GO

IF OBJECT_ID(N'TAMIA.spSaveHandyProbeResult') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveHandyProbeResult AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveHandyProbeResult
(
    @iIdHandyProbeRun   BIGINT,
    @vchGrupo           VARCHAR(80) = '',
    @vchEndpoint        VARCHAR(300) = '',
    @vchMetodo          VARCHAR(10) = 'GET',
    @iHttpStatus        INT = 0,
    @iFilas             INT = 0,
    @bTieneDatos        BIT = 0,
    @vchError           VARCHAR(1000) = '',
    @nvchSampleJson     NVARCHAR(MAX) = N'',
    @vchCamposPoblados  VARCHAR(2000) = ''
)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO TAMIA.HandyProbeResult
    (iIdHandyProbeRun, vchGrupo, vchEndpoint, vchMetodo, iHttpStatus, iFilas, bTieneDatos, vchError, nvchSampleJson, vchCamposPoblados)
    VALUES
    (@iIdHandyProbeRun, ISNULL(@vchGrupo,''), ISNULL(@vchEndpoint,''), ISNULL(@vchMetodo,'GET'),
     ISNULL(@iHttpStatus,0), ISNULL(@iFilas,0), ISNULL(@bTieneDatos,0),
     ISNULL(@vchError,''), ISNULL(@nvchSampleJson,N''), ISNULL(@vchCamposPoblados,''));

    SELECT CAST(1 AS BIT) AS bResult, CAST('' AS VARCHAR(500)) AS vchMessage,
           CAST(SCOPE_IDENTITY() AS BIGINT) AS iIdHandyProbeResult;
END
GO

IF OBJECT_ID(N'TAMIA.spGetHandyProbeLastRun') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetHandyProbeLastRun AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spGetHandyProbeLastRun
(
    @iIdEmpresa INT = 1
)
AS
/*
** Devuelve: 1 fila RUN + N filas RESULT (vchTipoRegistro).
*/
BEGIN
    SET NOCOUNT ON;

    DECLARE @id BIGINT =
    (
        SELECT TOP (1) iIdHandyProbeRun
        FROM TAMIA.HandyProbeRun WITH (NOLOCK)
        WHERE iIdEmpresa = ISNULL(@iIdEmpresa, 1)
        ORDER BY iIdHandyProbeRun DESC
    );

    IF @id IS NULL
    BEGIN
        SELECT CAST(0 AS BIT) AS bResult, CAST('Sin probes aún.' AS VARCHAR(500)) AS vchMessage,
               CAST('RUN' AS VARCHAR(20)) AS vchTipoRegistro,
               CAST(0 AS BIGINT) AS iIdHandyProbeRun, CAST(NULL AS DATETIME2(0)) AS dtInicioUtc,
               CAST(NULL AS DATETIME2(0)) AS dtFinUtc, CAST(0 AS INT) AS iEndpointsOk,
               CAST(0 AS INT) AS iEndpointsConDatos, CAST(0 AS INT) AS iEndpointsError,
               CAST('' AS VARCHAR(40)) AS vchEstado, CAST('' AS VARCHAR(500)) AS vchMessageRun,
               CAST('' AS VARCHAR(80)) AS vchGrupo, CAST('' AS VARCHAR(300)) AS vchEndpoint,
               CAST(0 AS INT) AS iHttpStatus, CAST(0 AS INT) AS iFilas, CAST(0 AS BIT) AS bTieneDatos,
               CAST('' AS VARCHAR(1000)) AS vchError, CAST('' AS VARCHAR(2000)) AS vchCamposPoblados,
               CAST(N'' AS NVARCHAR(MAX)) AS nvchSampleJson;
        RETURN;
    END

    SELECT CAST(1 AS BIT) AS bResult, CAST('' AS VARCHAR(500)) AS vchMessage,
           CAST('RUN' AS VARCHAR(20)) AS vchTipoRegistro,
           R.iIdHandyProbeRun, R.dtInicioUtc, R.dtFinUtc, R.iEndpointsOk, R.iEndpointsConDatos, R.iEndpointsError,
           R.vchEstado, R.vchMessage AS vchMessageRun,
           CAST('' AS VARCHAR(80)) AS vchGrupo, CAST('' AS VARCHAR(300)) AS vchEndpoint,
           CAST(0 AS INT) AS iHttpStatus, CAST(0 AS INT) AS iFilas, CAST(0 AS BIT) AS bTieneDatos,
           CAST('' AS VARCHAR(1000)) AS vchError, CAST('' AS VARCHAR(2000)) AS vchCamposPoblados,
           CAST(N'' AS NVARCHAR(MAX)) AS nvchSampleJson
    FROM TAMIA.HandyProbeRun R WITH (NOLOCK)
    WHERE R.iIdHandyProbeRun = @id

    UNION ALL

    SELECT CAST(1 AS BIT), CAST('' AS VARCHAR(500)),
           CAST('RESULT' AS VARCHAR(20)),
           P.iIdHandyProbeRun, CAST(NULL AS DATETIME2(0)), P.dtUtc, 0, 0, 0,
           CAST('' AS VARCHAR(40)), CAST('' AS VARCHAR(500)),
           P.vchGrupo, P.vchEndpoint, P.iHttpStatus, P.iFilas, P.bTieneDatos,
           P.vchError, P.vchCamposPoblados, P.nvchSampleJson
    FROM TAMIA.HandyProbeResult P WITH (NOLOCK)
    WHERE P.iIdHandyProbeRun = @id
    ORDER BY vchTipoRegistro, vchEndpoint;
END
GO
