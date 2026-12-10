/*
================================================================================
  AguasMirador — Script inicial SQL Server (Engrama)
  Archivo: database/01_schema_y_sps_iniciales.sql
  Esquema: TAIMA
  Propósito: Espejo Handy (Fase 0) + núcleo operativo HORECA + resúmenes +
             caché/análisis IA para Dashboard Administrativo (Fase 1).
  Estándar: MetodologiaEngrama (1- Base de Datos.md, 2- Stored Procedures.md)
  Fecha: 2026-12-04
================================================================================
  Secciones en este archivo:
    1. Esquema TAIMA
    2. Tablas Sync / Maestras / Operativas / Local / Resúmenes / IA

  Continuación (database/02_indices_tvp_y_sps.sql):
    3. Índices y FKs
    4. Tipos de tabla (DT*)
    5. Stored Procedures spGet... / spSave...
    6. Seed mínimo (CfgParametro, AlertaRegla)
================================================================================
*/

SET NOCOUNT ON;
GO

/* ============================================================================
   1. ESQUEMA TAIMA
============================================================================ */
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'TAIMA')
BEGIN
    EXEC(N'CREATE SCHEMA TAIMA AUTHORIZATION dbo;');
END
GO

/* ============================================================================
   2. TABLAS
============================================================================ */

/* ---------- 2.1 Empresa (multi-tenant) ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Empresa')
BEGIN
    CREATE TABLE TAIMA.Empresa
    (
        iIdEmpresa          INT IDENTITY(1,1) NOT NULL,
        vchNombre           VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_Empresa_vchNombre DEFAULT (''),
        vchRfc              VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_Empresa_vchRfc DEFAULT (''),
        bActivo             BIT NOT NULL CONSTRAINT DF_TAIMA_Empresa_bActivo DEFAULT (1),
        dtAlta              DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Empresa_dtAlta DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Empresa PRIMARY KEY CLUSTERED (iIdEmpresa)
    );
END
GO

/* ---------- 2.2 Sync control ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'SyncCursor')
BEGIN
    CREATE TABLE TAIMA.SyncCursor
    (
        iIdSyncCursor       INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_iIdEmpresa DEFAULT (1),
        vchRecurso          VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_vchRecurso DEFAULT (''),
        vchFiltroFecha      VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_vchFiltroFecha DEFAULT ('dateCreated'),
        dtCursorUtc         DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_dtCursorUtc DEFAULT ('1900-01-01'),
        iPagina             INT NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_iPagina DEFAULT (1),
        bBackfillCompleto   BIT NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_bBackfillCompleto DEFAULT (0),
        dtUltimaSyncUtc     DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_dtUltimaSyncUtc DEFAULT ('1900-01-01'),
        vchHashEstado       VARCHAR(64) NOT NULL CONSTRAINT DF_TAIMA_SyncCursor_vchHashEstado DEFAULT (''),
        CONSTRAINT PK_TAIMA_SyncCursor PRIMARY KEY CLUSTERED (iIdSyncCursor),
        CONSTRAINT UQ_TAIMA_SyncCursor_EmpresaRecurso UNIQUE (iIdEmpresa, vchRecurso)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'SyncEjecucion')
BEGIN
    CREATE TABLE TAIMA.SyncEjecucion
    (
        iIdSyncEjecucion    BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_iIdEmpresa DEFAULT (1),
        vchRecurso          VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_vchRecurso DEFAULT (''),
        dtInicioUtc         DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_dtInicioUtc DEFAULT (SYSUTCDATETIME()),
        dtFinUtc            DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_dtFinUtc DEFAULT ('1900-01-01'),
        iLeidos             INT NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_iLeidos DEFAULT (0),
        iInsertados         INT NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_iInsertados DEFAULT (0),
        iActualizados       INT NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_iActualizados DEFAULT (0),
        bExito              BIT NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_bExito DEFAULT (0),
        vchError            VARCHAR(500) NOT NULL CONSTRAINT DF_TAIMA_SyncEjecucion_vchError DEFAULT (''),
        CONSTRAINT PK_TAIMA_SyncEjecucion PRIMARY KEY CLUSTERED (iIdSyncEjecucion)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'SyncPayload')
BEGIN
    CREATE TABLE TAIMA.SyncPayload
    (
        iIdSyncPayload      BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_SyncPayload_iIdEmpresa DEFAULT (1),
        vchRecurso          VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_SyncPayload_vchRecurso DEFAULT (''),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_SyncPayload_biIdHandy DEFAULT (0),
        vchHandyCode        VARCHAR(100) NOT NULL CONSTRAINT DF_TAIMA_SyncPayload_vchHandyCode DEFAULT (''),
        vchHashJson         VARCHAR(64) NOT NULL CONSTRAINT DF_TAIMA_SyncPayload_vchHashJson DEFAULT (''),
        nvchJson            NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAIMA_SyncPayload_nvchJson DEFAULT (N''),
        dtRecibidoUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_SyncPayload_dtRecibidoUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_SyncPayload PRIMARY KEY CLUSTERED (iIdSyncPayload)
    );
END
GO

/* ---------- 2.3 Catálogos / maestros espejo Handy ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Usuario')
BEGIN
    CREATE TABLE TAIMA.Usuario
    (
        iIdUsuario          INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Usuario_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Usuario_biIdHandy DEFAULT (0),
        vchNombre           VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_Usuario_vchNombre DEFAULT (''),
        vchRol              VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_Usuario_vchRol DEFAULT (''),
        vchTelefono         VARCHAR(30) NOT NULL CONSTRAINT DF_TAIMA_Usuario_vchTelefono DEFAULT (''),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_Usuario_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Usuario_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Usuario_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Usuario PRIMARY KEY CLUSTERED (iIdUsuario),
        CONSTRAINT UQ_TAIMA_Usuario_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Zona')
BEGIN
    CREATE TABLE TAIMA.Zona
    (
        iIdZona             INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Zona_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Zona_biIdHandy DEFAULT (0),
        vchDescripcion      VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_Zona_vchDescripcion DEFAULT (''),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_Zona_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Zona_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Zona_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Zona PRIMARY KEY CLUSTERED (iIdZona),
        CONSTRAINT UQ_TAIMA_Zona_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'CategoriaCliente')
BEGIN
    CREATE TABLE TAIMA.CategoriaCliente
    (
        iIdCategoriaCliente INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_CatCli_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_CatCli_biIdHandy DEFAULT (0),
        vchDescripcion      VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_CatCli_vchDescripcion DEFAULT (''),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_CatCli_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_CatCli_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_CatCli_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_CategoriaCliente PRIMARY KEY CLUSTERED (iIdCategoriaCliente),
        CONSTRAINT UQ_TAIMA_CatCli_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'FamiliaProducto')
BEGIN
    CREATE TABLE TAIMA.FamiliaProducto
    (
        iIdFamiliaProducto  INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_FamProd_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_FamProd_biIdHandy DEFAULT (0),
        vchDescripcion      VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_FamProd_vchDescripcion DEFAULT (''),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_FamProd_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_FamProd_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_FamProd_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_FamiliaProducto PRIMARY KEY CLUSTERED (iIdFamiliaProducto),
        CONSTRAINT UQ_TAIMA_FamProd_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'CategoriaProducto')
BEGIN
    CREATE TABLE TAIMA.CategoriaProducto
    (
        iIdCategoriaProducto INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_CatProd_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_CatProd_biIdHandy DEFAULT (0),
        vchDescripcion      VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_CatProd_vchDescripcion DEFAULT (''),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_CatProd_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_CatProd_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_CatProd_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_CategoriaProducto PRIMARY KEY CLUSTERED (iIdCategoriaProducto),
        CONSTRAINT UQ_TAIMA_CatProd_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ResultadoVisita')
BEGIN
    CREATE TABLE TAIMA.ResultadoVisita
    (
        iIdResultadoVisita  INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_ResVis_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_ResVis_biIdHandy DEFAULT (0),
        vchCodigo           VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_ResVis_vchCodigo DEFAULT (''),
        vchDescripcion      VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_ResVis_vchDescripcion DEFAULT (''),
        bEfectivo           BIT NOT NULL CONSTRAINT DF_TAIMA_ResVis_bEfectivo DEFAULT (0),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_ResVis_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_ResVis_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_ResVis_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_ResultadoVisita PRIMARY KEY CLUSTERED (iIdResultadoVisita),
        CONSTRAINT UQ_TAIMA_ResVis_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'MotivoDevolucion')
BEGIN
    CREATE TABLE TAIMA.MotivoDevolucion
    (
        iIdMotivoDevolucion INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_MotDev_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_MotDev_biIdHandy DEFAULT (0),
        vchDescripcion      VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_MotDev_vchDescripcion DEFAULT (''),
        /* return = devolución, ullage = merma */
        vchTipo             VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_MotDev_vchTipo DEFAULT ('return'),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_MotDev_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_MotDev_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_MotDev_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_MotivoDevolucion PRIMARY KEY CLUSTERED (iIdMotivoDevolucion),
        CONSTRAINT UQ_TAIMA_MotDev_Handy UNIQUE (iIdEmpresa, biIdHandy),
        CONSTRAINT CK_TAIMA_MotDev_vchTipo CHECK (vchTipo IN ('return', 'ullage'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Cliente')
BEGIN
    CREATE TABLE TAIMA.Cliente
    (
        iIdCliente          INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Cliente_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Cliente_biIdHandy DEFAULT (0),
        vchCodigo           VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_Cliente_vchCodigo DEFAULT (''),
        vchDescripcion      VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_Cliente_vchDescripcion DEFAULT (''),
        vchOwner            VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_Cliente_vchOwner DEFAULT (''),
        vchDireccion        VARCHAR(300) NOT NULL CONSTRAINT DF_TAIMA_Cliente_vchDireccion DEFAULT (''),
        vchColonia          VARCHAR(100) NOT NULL CONSTRAINT DF_TAIMA_Cliente_vchColonia DEFAULT (''),
        vchCiudad           VARCHAR(100) NOT NULL CONSTRAINT DF_TAIMA_Cliente_vchCiudad DEFAULT (''),
        vchCodigoPostal     VARCHAR(15) NOT NULL CONSTRAINT DF_TAIMA_Cliente_vchCP DEFAULT (''),
        dcLatitud           DECIMAL(9,6) NOT NULL CONSTRAINT DF_TAIMA_Cliente_dcLat DEFAULT (0),
        dcLongitud          DECIMAL(9,6) NOT NULL CONSTRAINT DF_TAIMA_Cliente_dcLon DEFAULT (0),
        iIdZona             INT NOT NULL CONSTRAINT DF_TAIMA_Cliente_iIdZona DEFAULT (0),
        iIdCategoriaCliente INT NOT NULL CONSTRAINT DF_TAIMA_Cliente_iIdCat DEFAULT (0),
        mLimiteCredito      MONEY NOT NULL CONSTRAINT DF_TAIMA_Cliente_mCredito DEFAULT (0),
        iDiasCredito        INT NOT NULL CONSTRAINT DF_TAIMA_Cliente_iDiasCredito DEFAULT (0),
        mUmbralVentaEfectiva MONEY NOT NULL CONSTRAINT DF_TAIMA_Cliente_mUmbral DEFAULT (0),
        bProspecto          BIT NOT NULL CONSTRAINT DF_TAIMA_Cliente_bProspecto DEFAULT (0),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_Cliente_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Cliente_bDeleted DEFAULT (0),
        dtAltaUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Cliente_dtAltaUtc DEFAULT ('1900-01-01'),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Cliente_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Cliente PRIMARY KEY CLUSTERED (iIdCliente),
        CONSTRAINT UQ_TAIMA_Cliente_Handy UNIQUE (iIdEmpresa, biIdHandy),
        CONSTRAINT UQ_TAIMA_Cliente_Codigo UNIQUE (iIdEmpresa, vchCodigo)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Producto')
BEGIN
    CREATE TABLE TAIMA.Producto
    (
        iIdProducto         INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Producto_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Producto_biIdHandy DEFAULT (0),
        vchCodigo           VARCHAR(50) NOT NULL CONSTRAINT DF_TAIMA_Producto_vchCodigo DEFAULT (''),
        vchDescripcion      VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_Producto_vchDescripcion DEFAULT (''),
        iIdCategoriaProducto INT NOT NULL CONSTRAINT DF_TAIMA_Producto_iIdCat DEFAULT (0),
        iIdFamiliaProducto  INT NOT NULL CONSTRAINT DF_TAIMA_Producto_iIdFam DEFAULT (0),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_Producto_bEnabled DEFAULT (1),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Producto_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Producto_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Producto PRIMARY KEY CLUSTERED (iIdProducto),
        CONSTRAINT UQ_TAIMA_Producto_Handy UNIQUE (iIdEmpresa, biIdHandy),
        CONSTRAINT UQ_TAIMA_Producto_Codigo UNIQUE (iIdEmpresa, vchCodigo)
    );
END
GO

/* ---------- 2.4 Enriquecimiento local (Handy no lo tiene) ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ProductoAtributo')
BEGIN
    CREATE TABLE TAIMA.ProductoAtributo
    (
        iIdProductoAtributo INT IDENTITY(1,1) NOT NULL,
        iIdProducto         INT NOT NULL,
        vchSabor            VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_ProdAtr_vchSabor DEFAULT (''),
        vchPresentacion     VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_ProdAtr_vchPres DEFAULT (''),
        dcLitrosPorUnidad   DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_ProdAtr_dcLitros DEFAULT (0),
        bTemporada          BIT NOT NULL CONSTRAINT DF_TAIMA_ProdAtr_bTemporada DEFAULT (0),
        CONSTRAINT PK_TAIMA_ProductoAtributo PRIMARY KEY CLUSTERED (iIdProductoAtributo),
        CONSTRAINT UQ_TAIMA_ProductoAtributo_Producto UNIQUE (iIdProducto)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ProductoCosto')
BEGIN
    CREATE TABLE TAIMA.ProductoCosto
    (
        iIdProductoCosto    INT IDENTITY(1,1) NOT NULL,
        iIdProducto         INT NOT NULL,
        mCostoUnitario      MONEY NOT NULL CONSTRAINT DF_TAIMA_ProdCosto_mCosto DEFAULT (0),
        dtDesde             DATE NOT NULL CONSTRAINT DF_TAIMA_ProdCosto_dtDesde DEFAULT ('1900-01-01'),
        dtHasta             DATE NOT NULL CONSTRAINT DF_TAIMA_ProdCosto_dtHasta DEFAULT ('9999-12-31'),
        CONSTRAINT PK_TAIMA_ProductoCosto PRIMARY KEY CLUSTERED (iIdProductoCosto)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ClienteSegmento')
BEGIN
    CREATE TABLE TAIMA.ClienteSegmento
    (
        iIdClienteSegmento  INT IDENTITY(1,1) NOT NULL,
        iIdCliente          INT NOT NULL,
        vchCanal            VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_CliSeg_vchCanal DEFAULT ('HORECA'),
        vchGiro             VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_CliSeg_vchGiro DEFAULT (''),
        CONSTRAINT PK_TAIMA_ClienteSegmento PRIMARY KEY CLUSTERED (iIdClienteSegmento),
        CONSTRAINT UQ_TAIMA_ClienteSegmento_Cliente UNIQUE (iIdCliente)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'CfgParametro')
BEGIN
    CREATE TABLE TAIMA.CfgParametro
    (
        iIdCfgParametro     INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Cfg_iIdEmpresa DEFAULT (1),
        vchClave            VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Cfg_vchClave DEFAULT (''),
        vchValor            VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_Cfg_vchValor DEFAULT (''),
        vchDescripcion      VARCHAR(300) NOT NULL CONSTRAINT DF_TAIMA_Cfg_vchDesc DEFAULT (''),
        CONSTRAINT PK_TAIMA_CfgParametro PRIMARY KEY CLUSTERED (iIdCfgParametro),
        CONSTRAINT UQ_TAIMA_CfgParametro_Clave UNIQUE (iIdEmpresa, vchClave)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'CalendarioComercial')
BEGIN
    CREATE TABLE TAIMA.CalendarioComercial
    (
        iIdCalendarioComercial INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Cal_iIdEmpresa DEFAULT (1),
        vchNombre           VARCHAR(120) NOT NULL CONSTRAINT DF_TAIMA_Cal_vchNombre DEFAULT (''),
        dtInicio            DATE NOT NULL CONSTRAINT DF_TAIMA_Cal_dtInicio DEFAULT ('1900-01-01'),
        dtFin               DATE NOT NULL CONSTRAINT DF_TAIMA_Cal_dtFin DEFAULT ('1900-01-01'),
        vchImpactoSabor     VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_Cal_vchImpacto DEFAULT (''),
        CONSTRAINT PK_TAIMA_CalendarioComercial PRIMARY KEY CLUSTERED (iIdCalendarioComercial)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ClimaDiario')
BEGIN
    CREATE TABLE TAIMA.ClimaDiario
    (
        iIdClimaDiario      INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Clima_iIdEmpresa DEFAULT (1),
        dtFecha             DATE NOT NULL CONSTRAINT DF_TAIMA_Clima_dtFecha DEFAULT ('1900-01-01'),
        vchZona             VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Clima_vchZona DEFAULT (''),
        dcTempMax           DECIMAL(9,2) NOT NULL CONSTRAINT DF_TAIMA_Clima_dcTempMax DEFAULT (0),
        dcTempMin           DECIMAL(9,2) NOT NULL CONSTRAINT DF_TAIMA_Clima_dcTempMin DEFAULT (0),
        dcProbLluviaPct     DECIMAL(9,2) NOT NULL CONSTRAINT DF_TAIMA_Clima_dcLluvia DEFAULT (0),
        bEsPronostico       BIT NOT NULL CONSTRAINT DF_TAIMA_Clima_bPronostico DEFAULT (0),
        CONSTRAINT PK_TAIMA_ClimaDiario PRIMARY KEY CLUSTERED (iIdClimaDiario),
        CONSTRAINT UQ_TAIMA_ClimaDiario UNIQUE (iIdEmpresa, dtFecha, vchZona)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'PrecioInsumo')
BEGIN
    CREATE TABLE TAIMA.PrecioInsumo
    (
        iIdPrecioInsumo     INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Ins_iIdEmpresa DEFAULT (1),
        vchInsumo           VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Ins_vchInsumo DEFAULT (''),
        dtFecha             DATE NOT NULL CONSTRAINT DF_TAIMA_Ins_dtFecha DEFAULT ('1900-01-01'),
        mPrecio             MONEY NOT NULL CONSTRAINT DF_TAIMA_Ins_mPrecio DEFAULT (0),
        vchFuente           VARCHAR(120) NOT NULL CONSTRAINT DF_TAIMA_Ins_vchFuente DEFAULT (''),
        vchRegion           VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Ins_vchRegion DEFAULT (''),
        CONSTRAINT PK_TAIMA_PrecioInsumo PRIMARY KEY CLUSTERED (iIdPrecioInsumo)
    );
END
GO

/* ---------- 2.5 Operativo: Ruta / Pedido / Cobranza / Visita ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Ruta')
BEGIN
    CREATE TABLE TAIMA.Ruta
    (
        iIdRuta             INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Ruta_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Ruta_biIdHandy DEFAULT (0),
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_Ruta_iIdUsuario DEFAULT (0),
        dtFechaNegocio      DATE NOT NULL CONSTRAINT DF_TAIMA_Ruta_dtFechaNegocio DEFAULT ('1900-01-01'),
        dtAperturaUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Ruta_dtAperturaUtc DEFAULT ('1900-01-01'),
        dtTerminadaUsuarioUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Ruta_dtTerminada DEFAULT ('1900-01-01'),
        dtCierreUtc         DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Ruta_dtCierreUtc DEFAULT ('1900-01-01'),
        bCerrada            BIT NOT NULL CONSTRAINT DF_TAIMA_Ruta_bCerrada DEFAULT (0),
        bCancelada          BIT NOT NULL CONSTRAINT DF_TAIMA_Ruta_bCancelada DEFAULT (0),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Ruta_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Ruta_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Ruta PRIMARY KEY CLUSTERED (iIdRuta),
        CONSTRAINT UQ_TAIMA_Ruta_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Pedido')
BEGIN
    CREATE TABLE TAIMA.Pedido
    (
        iIdPedido           INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Pedido_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Pedido_biIdHandy DEFAULT (0),
        vchExternalId       VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Pedido_vchExt DEFAULT (''),
        iIdCliente          INT NOT NULL CONSTRAINT DF_TAIMA_Pedido_iIdCliente DEFAULT (0),
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_Pedido_iIdUsuario DEFAULT (0),
        iIdRuta             INT NOT NULL CONSTRAINT DF_TAIMA_Pedido_iIdRuta DEFAULT (0),
        /* PRESALE | ROUTESALE | RETURNSALE */
        vchTipoVenta        VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_Pedido_vchTipo DEFAULT ('PRESALE'),
        vchEstatusOperativo VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_Pedido_vchEst DEFAULT (''),
        vchTipoPagoRuta     VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_Pedido_vchPago DEFAULT (''),
        mTotal              MONEY NOT NULL CONSTRAINT DF_TAIMA_Pedido_mTotal DEFAULT (0),
        dcLatitud           DECIMAL(9,6) NOT NULL CONSTRAINT DF_TAIMA_Pedido_dcLat DEFAULT (0),
        dcLongitud          DECIMAL(9,6) NOT NULL CONSTRAINT DF_TAIMA_Pedido_dcLon DEFAULT (0),
        bCapturadoEnSitio   BIT NOT NULL CONSTRAINT DF_TAIMA_Pedido_bSitio DEFAULT (0),
        dtCapturaUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Pedido_dtCaptura DEFAULT ('1900-01-01'),
        dtServidorUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Pedido_dtServidor DEFAULT ('1900-01-01'),
        dtFechaNegocio      DATE NOT NULL CONSTRAINT DF_TAIMA_Pedido_dtNegocio DEFAULT ('1900-01-01'),
        iHoraNegocio        INT NOT NULL CONSTRAINT DF_TAIMA_Pedido_iHora DEFAULT (0),
        dtEntregaProgramada DATE NOT NULL CONSTRAINT DF_TAIMA_Pedido_dtEntregaProg DEFAULT ('1900-01-01'),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Pedido_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Pedido_dtSyncUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Pedido PRIMARY KEY CLUSTERED (iIdPedido),
        CONSTRAINT UQ_TAIMA_Pedido_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'PedidoDetalle')
BEGIN
    CREATE TABLE TAIMA.PedidoDetalle
    (
        iIdPedidoDetalle    INT IDENTITY(1,1) NOT NULL,
        iIdPedido           INT NOT NULL,
        biIdHandyItem       BIGINT NOT NULL CONSTRAINT DF_TAIMA_PedDet_biHandy DEFAULT (0),
        iIdProducto         INT NOT NULL CONSTRAINT DF_TAIMA_PedDet_iIdProducto DEFAULT (0),
        dcCantidad          DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_PedDet_dcCant DEFAULT (0),
        dcCantidadEntregada DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_PedDet_dcEnt DEFAULT (0),
        mPrecio             MONEY NOT NULL CONSTRAINT DF_TAIMA_PedDet_mPrecio DEFAULT (0),
        mDescuento          MONEY NOT NULL CONSTRAINT DF_TAIMA_PedDet_mDesc DEFAULT (0),
        mTotal              MONEY NOT NULL CONSTRAINT DF_TAIMA_PedDet_mTotal DEFAULT (0),
        bDevolucion         BIT NOT NULL CONSTRAINT DF_TAIMA_PedDet_bDev DEFAULT (0),
        iIdMotivoDevolucion INT NOT NULL CONSTRAINT DF_TAIMA_PedDet_iIdMotivo DEFAULT (0),
        CONSTRAINT PK_TAIMA_PedidoDetalle PRIMARY KEY CLUSTERED (iIdPedidoDetalle)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'RutaPedido')
BEGIN
    CREATE TABLE TAIMA.RutaPedido
    (
        iIdRutaPedido       INT IDENTITY(1,1) NOT NULL,
        iIdRuta             INT NOT NULL,
        iIdPedido           INT NOT NULL,
        CONSTRAINT PK_TAIMA_RutaPedido PRIMARY KEY CLUSTERED (iIdRutaPedido),
        CONSTRAINT UQ_TAIMA_RutaPedido UNIQUE (iIdRuta, iIdPedido)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Entrega')
BEGIN
    CREATE TABLE TAIMA.Entrega
    (
        iIdEntrega          INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Entrega_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Entrega_biIdHandy DEFAULT (0),
        iIdRuta             INT NOT NULL CONSTRAINT DF_TAIMA_Entrega_iIdRuta DEFAULT (0),
        iIdCliente          INT NOT NULL CONSTRAINT DF_TAIMA_Entrega_iIdCliente DEFAULT (0),
        mTotal              MONEY NOT NULL CONSTRAINT DF_TAIMA_Entrega_mTotal DEFAULT (0),
        mSaldo              MONEY NOT NULL CONSTRAINT DF_TAIMA_Entrega_mSaldo DEFAULT (0),
        vchEstatusPago      VARCHAR(30) NOT NULL CONSTRAINT DF_TAIMA_Entrega_vchEst DEFAULT (''),
        bConsolidada        BIT NOT NULL CONSTRAINT DF_TAIMA_Entrega_bCons DEFAULT (0),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Entrega_bDeleted DEFAULT (0),
        dtEntregadaUtc      DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Entrega_dtEnt DEFAULT ('1900-01-01'),
        dtFechaNegocio      DATE NOT NULL CONSTRAINT DF_TAIMA_Entrega_dtNeg DEFAULT ('1900-01-01'),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Entrega_dtSync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Entrega PRIMARY KEY CLUSTERED (iIdEntrega),
        CONSTRAINT UQ_TAIMA_Entrega_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Cobranza')
BEGIN
    CREATE TABLE TAIMA.Cobranza
    (
        iIdCobranza         INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Cob_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Cob_biIdHandy DEFAULT (0),
        iIdCliente          INT NOT NULL CONSTRAINT DF_TAIMA_Cob_iIdCliente DEFAULT (0),
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_Cob_iIdUsuario DEFAULT (0),
        /* cash | check | wire_transfer | debit_card | credit_card */
        vchTipoPago         VARCHAR(30) NOT NULL CONSTRAINT DF_TAIMA_Cob_vchTipo DEFAULT ('cash'),
        mMonto              MONEY NOT NULL CONSTRAINT DF_TAIMA_Cob_mMonto DEFAULT (0),
        vchReferencia       VARCHAR(120) NOT NULL CONSTRAINT DF_TAIMA_Cob_vchRef DEFAULT (''),
        vchComentario       VARCHAR(300) NOT NULL CONSTRAINT DF_TAIMA_Cob_vchCom DEFAULT (''),
        dtRegistroUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Cob_dtReg DEFAULT ('1900-01-01'),
        dtFechaNegocio      DATE NOT NULL CONSTRAINT DF_TAIMA_Cob_dtNeg DEFAULT ('1900-01-01'),
        bEnabled            BIT NOT NULL CONSTRAINT DF_TAIMA_Cob_bEnabled DEFAULT (1),
        biIdHandyEditadoDe  BIGINT NOT NULL CONSTRAINT DF_TAIMA_Cob_biEditadoDe DEFAULT (0),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Cob_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Cob_dtSync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Cobranza PRIMARY KEY CLUSTERED (iIdCobranza),
        CONSTRAINT UQ_TAIMA_Cobranza_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'CobranzaAplicacion')
BEGIN
    CREATE TABLE TAIMA.CobranzaAplicacion
    (
        iIdCobranzaAplicacion INT IDENTITY(1,1) NOT NULL,
        iIdCobranza         INT NOT NULL,
        iIdEntrega          INT NOT NULL CONSTRAINT DF_TAIMA_CobApp_iIdEntrega DEFAULT (0),
        iIdPedido           INT NOT NULL CONSTRAINT DF_TAIMA_CobApp_iIdPedido DEFAULT (0),
        mMontoAplicado      MONEY NOT NULL CONSTRAINT DF_TAIMA_CobApp_mMonto DEFAULT (0),
        CONSTRAINT PK_TAIMA_CobranzaAplicacion PRIMARY KEY CLUSTERED (iIdCobranzaAplicacion)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Visita')
BEGIN
    CREATE TABLE TAIMA.Visita
    (
        iIdVisita           INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Visita_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Visita_biIdHandy DEFAULT (0),
        iIdCliente          INT NOT NULL CONSTRAINT DF_TAIMA_Visita_iIdCliente DEFAULT (0),
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_Visita_iIdUsuario DEFAULT (0),
        iIdRuta             INT NOT NULL CONSTRAINT DF_TAIMA_Visita_iIdRuta DEFAULT (0),
        iIdResultadoVisita  INT NOT NULL CONSTRAINT DF_TAIMA_Visita_iIdRes DEFAULT (0),
        dtInicioUtc         DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Visita_dtInicio DEFAULT ('1900-01-01'),
        dtFinUtc            DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Visita_dtFin DEFAULT ('1900-01-01'),
        dtFechaNegocio      DATE NOT NULL CONSTRAINT DF_TAIMA_Visita_dtNeg DEFAULT ('1900-01-01'),
        iMinutosDuracion    INT NOT NULL CONSTRAINT DF_TAIMA_Visita_iMin DEFAULT (0),
        dcLatitud           DECIMAL(9,6) NOT NULL CONSTRAINT DF_TAIMA_Visita_dcLat DEFAULT (0),
        dcLongitud          DECIMAL(9,6) NOT NULL CONSTRAINT DF_TAIMA_Visita_dcLon DEFAULT (0),
        dcDistanciaClienteM DECIMAL(18,2) NOT NULL CONSTRAINT DF_TAIMA_Visita_dcDist DEFAULT (0),
        bDentroGeocerca     BIT NOT NULL CONSTRAINT DF_TAIMA_Visita_bGeo DEFAULT (0),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Visita_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Visita_dtSync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_Visita PRIMARY KEY CLUSTERED (iIdVisita),
        CONSTRAINT UQ_TAIMA_Visita_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'VisitaProgramada')
BEGIN
    CREATE TABLE TAIMA.VisitaProgramada
    (
        iIdVisitaProgramada INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_VisProg_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_VisProg_biIdHandy DEFAULT (0),
        iIdCliente          INT NOT NULL CONSTRAINT DF_TAIMA_VisProg_iIdCliente DEFAULT (0),
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_VisProg_iIdUsuario DEFAULT (0),
        dtInicioUtc         DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_VisProg_dtInicio DEFAULT ('1900-01-01'),
        dtFinUtc            DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_VisProg_dtFin DEFAULT ('1900-01-01'),
        dtFechaNegocio      DATE NOT NULL CONSTRAINT DF_TAIMA_VisProg_dtNeg DEFAULT ('1900-01-01'),
        vchRecurrencia      VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_VisProg_vchRec DEFAULT (''),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_VisProg_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_VisProg_dtSync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_VisitaProgramada PRIMARY KEY CLUSTERED (iIdVisitaProgramada),
        CONSTRAINT UQ_TAIMA_VisProg_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'MetaVenta')
BEGIN
    CREATE TABLE TAIMA.MetaVenta
    (
        iIdMetaVenta        INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Meta_iIdEmpresa DEFAULT (1),
        biIdHandy           BIGINT NOT NULL CONSTRAINT DF_TAIMA_Meta_biIdHandy DEFAULT (0),
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_Meta_iIdUsuario DEFAULT (0),
        mMeta               MONEY NOT NULL CONSTRAINT DF_TAIMA_Meta_mMeta DEFAULT (0),
        vchPeriodicidad     VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_Meta_vchPer DEFAULT (''),
        dtInicio            DATE NOT NULL CONSTRAINT DF_TAIMA_Meta_dtInicio DEFAULT ('1900-01-01'),
        bDeleted            BIT NOT NULL CONSTRAINT DF_TAIMA_Meta_bDeleted DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Meta_dtSync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_MetaVenta PRIMARY KEY CLUSTERED (iIdMetaVenta),
        CONSTRAINT UQ_TAIMA_Meta_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'UsuarioDistanciaDiaria')
BEGIN
    CREATE TABLE TAIMA.UsuarioDistanciaDiaria
    (
        iIdUsuarioDistanciaDiaria INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Dist_iIdEmpresa DEFAULT (1),
        iIdUsuario          INT NOT NULL,
        dtFecha             DATE NOT NULL CONSTRAINT DF_TAIMA_Dist_dtFecha DEFAULT ('1900-01-01'),
        dcKmRecorridos      DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_Dist_dcKm DEFAULT (0),
        dtSyncUtc           DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Dist_dtSync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_UsuarioDistanciaDiaria PRIMARY KEY CLUSTERED (iIdUsuarioDistanciaDiaria),
        CONSTRAINT UQ_TAIMA_UsuarioDistanciaDiaria UNIQUE (iIdEmpresa, iIdUsuario, dtFecha)
    );
END
GO

/* ---------- 2.6 Resúmenes precalculados ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ResVentaDiaria')
BEGIN
    CREATE TABLE TAIMA.ResVentaDiaria
    (
        iIdResVentaDiaria   BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iIdEmpresa DEFAULT (1),
        dtFecha             DATE NOT NULL,
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iIdUsuario DEFAULT (0),
        iIdRuta             INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iIdRuta DEFAULT (0),
        mVentaBruta         MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mBruta DEFAULT (0),
        mDevolucion         MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mDev DEFAULT (0),
        mMerma              MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mMerma DEFAULT (0),
        mVentaNeta          MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mNeta DEFAULT (0),
        iPedidos            INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iPed DEFAULT (0),
        iPedidosEfectivos   INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iPedEf DEFAULT (0),
        dcLitros            DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_ResVD_dcLitros DEFAULT (0),
        mCobranza           MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mCob DEFAULT (0),
        mCobranzaEfectivo   MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mCobEf DEFAULT (0),
        mCobranzaTransfer   MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mCobTr DEFAULT (0),
        iVisitas            INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iVis DEFAULT (0),
        iVisitasEfectivas   INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iVisEf DEFAULT (0),
        iClientesAtendidos  INT NOT NULL CONSTRAINT DF_TAIMA_ResVD_iCli DEFAULT (0),
        mVentaEntregada     MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVD_mEnt DEFAULT (0),
        dtCalculadoUtc      DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_ResVD_dtCalc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_ResVentaDiaria PRIMARY KEY CLUSTERED (iIdResVentaDiaria),
        CONSTRAINT UQ_TAIMA_ResVentaDiaria UNIQUE (iIdEmpresa, dtFecha, iIdUsuario, iIdRuta)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ResVentaHora')
BEGIN
    CREATE TABLE TAIMA.ResVentaHora
    (
        iIdResVentaHora     BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_ResVH_iIdEmpresa DEFAULT (1),
        dtFecha             DATE NOT NULL,
        iHora               INT NOT NULL,
        iIdRuta             INT NOT NULL CONSTRAINT DF_TAIMA_ResVH_iIdRuta DEFAULT (0),
        mVenta              MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVH_mVenta DEFAULT (0),
        mDevolucion         MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVH_mDev DEFAULT (0),
        mMerma              MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVH_mMerma DEFAULT (0),
        iPedidos            INT NOT NULL CONSTRAINT DF_TAIMA_ResVH_iPed DEFAULT (0),
        dtCalculadoUtc      DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_ResVH_dtCalc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_ResVentaHora PRIMARY KEY CLUSTERED (iIdResVentaHora),
        CONSTRAINT UQ_TAIMA_ResVentaHora UNIQUE (iIdEmpresa, dtFecha, iHora, iIdRuta)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ResProductoDiario')
BEGIN
    CREATE TABLE TAIMA.ResProductoDiario
    (
        iIdResProductoDiario BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_ResPD_iIdEmpresa DEFAULT (1),
        dtFecha             DATE NOT NULL,
        iIdProducto         INT NOT NULL,
        iIdRuta             INT NOT NULL CONSTRAINT DF_TAIMA_ResPD_iIdRuta DEFAULT (0),
        dcCantidad          DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_ResPD_dcCant DEFAULT (0),
        dcLitros            DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_ResPD_dcLitros DEFAULT (0),
        mVenta              MONEY NOT NULL CONSTRAINT DF_TAIMA_ResPD_mVenta DEFAULT (0),
        mDevolucion         MONEY NOT NULL CONSTRAINT DF_TAIMA_ResPD_mDev DEFAULT (0),
        mMerma              MONEY NOT NULL CONSTRAINT DF_TAIMA_ResPD_mMerma DEFAULT (0),
        mMargen             MONEY NOT NULL CONSTRAINT DF_TAIMA_ResPD_mMargen DEFAULT (0),
        dtCalculadoUtc      DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_ResPD_dtCalc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_ResProductoDiario PRIMARY KEY CLUSTERED (iIdResProductoDiario),
        CONSTRAINT UQ_TAIMA_ResProductoDiario UNIQUE (iIdEmpresa, dtFecha, iIdProducto, iIdRuta)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ResVendedorDiario')
BEGIN
    CREATE TABLE TAIMA.ResVendedorDiario
    (
        iIdResVendedorDiario BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_ResVen_iIdEmpresa DEFAULT (1),
        dtFecha             DATE NOT NULL,
        iIdUsuario          INT NOT NULL,
        dcPctGeocercaOk     DECIMAL(9,4) NOT NULL CONSTRAINT DF_TAIMA_ResVen_dcGeo DEFAULT (0),
        iMinutosVisitaProm  INT NOT NULL CONSTRAINT DF_TAIMA_ResVen_iMin DEFAULT (0),
        dcKmRecorridos      DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_ResVen_dcKm DEFAULT (0),
        iProgramadas        INT NOT NULL CONSTRAINT DF_TAIMA_ResVen_iProg DEFAULT (0),
        iVisitadas          INT NOT NULL CONSTRAINT DF_TAIMA_ResVen_iVis DEFAULT (0),
        mMeta               MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVen_mMeta DEFAULT (0),
        mVentaNeta          MONEY NOT NULL CONSTRAINT DF_TAIMA_ResVen_mVenta DEFAULT (0),
        dtCalculadoUtc      DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_ResVen_dtCalc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_ResVendedorDiario PRIMARY KEY CLUSTERED (iIdResVendedorDiario),
        CONSTRAINT UQ_TAIMA_ResVendedorDiario UNIQUE (iIdEmpresa, dtFecha, iIdUsuario)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ResClienteMensual')
BEGIN
    CREATE TABLE TAIMA.ResClienteMensual
    (
        iIdResClienteMensual BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_ResCM_iIdEmpresa DEFAULT (1),
        iAnio               INT NOT NULL,
        iMes                INT NOT NULL,
        iIdCliente          INT NOT NULL,
        mVenta              MONEY NOT NULL CONSTRAINT DF_TAIMA_ResCM_mVenta DEFAULT (0),
        iPedidos            INT NOT NULL CONSTRAINT DF_TAIMA_ResCM_iPed DEFAULT (0),
        dcLitros            DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_ResCM_dcLitros DEFAULT (0),
        dtUltimaCompra      DATE NOT NULL CONSTRAINT DF_TAIMA_ResCM_dtUlt DEFAULT ('1900-01-01'),
        dcFrecuenciaDias    DECIMAL(9,2) NOT NULL CONSTRAINT DF_TAIMA_ResCM_dcFreq DEFAULT (0),
        /* Nuevo | Activo | EnRiesgo | Perdido | Recuperado */
        vchEstado           VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_ResCM_vchEst DEFAULT ('Activo'),
        dtCalculadoUtc      DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_ResCM_dtCalc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_ResClienteMensual PRIMARY KEY CLUSTERED (iIdResClienteMensual),
        CONSTRAINT UQ_TAIMA_ResClienteMensual UNIQUE (iIdEmpresa, iAnio, iMes, iIdCliente)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'ResRecord')
BEGIN
    CREATE TABLE TAIMA.ResRecord
    (
        iIdResRecord        INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Rec_iIdEmpresa DEFAULT (1),
        vchClave            VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Rec_vchClave DEFAULT (''),
        vchTitulo           VARCHAR(150) NOT NULL CONSTRAINT DF_TAIMA_Rec_vchTitulo DEFAULT (''),
        vchValor            VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Rec_vchValor DEFAULT (''),
        vchDetalle          VARCHAR(300) NOT NULL CONSTRAINT DF_TAIMA_Rec_vchDetalle DEFAULT (''),
        dtFecha             DATE NOT NULL CONSTRAINT DF_TAIMA_Rec_dtFecha DEFAULT ('1900-01-01'),
        iIdUsuario          INT NOT NULL CONSTRAINT DF_TAIMA_Rec_iIdUsuario DEFAULT (0),
        dtActualizadoUtc    DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Rec_dtAct DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_ResRecord PRIMARY KEY CLUSTERED (iIdResRecord),
        CONSTRAINT UQ_TAIMA_ResRecord UNIQUE (iIdEmpresa, vchClave)
    );
END
GO

/* ---------- 2.7 IA + Alertas ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'AnalisisIACache')
BEGIN
    CREATE TABLE TAIMA.AnalisisIACache
    (
        iIdAnalisisIACache  BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_IA_iIdEmpresa DEFAULT (1),
        /* ResumenEjecutivo | Coaching | Mercado | Pronostico | Alertas | MedioDia */
        vchTipo             VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_IA_vchTipo DEFAULT (''),
        vchClaveCache       VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_IA_vchClave DEFAULT (''),
        vchHashEntrada      VARCHAR(64) NOT NULL CONSTRAINT DF_TAIMA_IA_vchHash DEFAULT (''),
        dtFechaInicio       DATE NOT NULL CONSTRAINT DF_TAIMA_IA_dtIni DEFAULT ('1900-01-01'),
        dtFechaFin          DATE NOT NULL CONSTRAINT DF_TAIMA_IA_dtFin DEFAULT ('1900-01-01'),
        iIdRuta             INT NOT NULL CONSTRAINT DF_TAIMA_IA_iIdRuta DEFAULT (0),
        iIdVendedor         INT NOT NULL CONSTRAINT DF_TAIMA_IA_iIdVend DEFAULT (0),
        vchProveedor        VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_IA_vchProv DEFAULT (''),
        vchModelo           VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_IA_vchModelo DEFAULT (''),
        iTokensEntrada      INT NOT NULL CONSTRAINT DF_TAIMA_IA_iTokIn DEFAULT (0),
        iTokensSalida       INT NOT NULL CONSTRAINT DF_TAIMA_IA_iTokOut DEFAULT (0),
        mCostoEstimado      MONEY NOT NULL CONSTRAINT DF_TAIMA_IA_mCosto DEFAULT (0),
        nvchJsonEntrada     NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAIMA_IA_nvchIn DEFAULT (N''),
        nvchJsonSalida      NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAIMA_IA_nvchOut DEFAULT (N''),
        vchResumenCorto     VARCHAR(500) NOT NULL CONSTRAINT DF_TAIMA_IA_vchRes DEFAULT (''),
        dtGeneradoUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_IA_dtGen DEFAULT (SYSUTCDATETIME()),
        dtExpiracionUtc     DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_IA_dtExp DEFAULT ('9999-12-31'),
        bVigente            BIT NOT NULL CONSTRAINT DF_TAIMA_IA_bVigente DEFAULT (1),
        CONSTRAINT PK_TAIMA_AnalisisIACache PRIMARY KEY CLUSTERED (iIdAnalisisIACache)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'IaHallazgo')
BEGIN
    CREATE TABLE TAIMA.IaHallazgo
    (
        iIdIaHallazgo       BIGINT IDENTITY(1,1) NOT NULL,
        iIdAnalisisIACache  BIGINT NOT NULL,
        iOrden              INT NOT NULL CONSTRAINT DF_TAIMA_Hall_iOrden DEFAULT (0),
        vchSeccion          VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_Hall_vchSec DEFAULT (''),
        vchSeveridad        VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_Hall_vchSev DEFAULT ('Info'),
        vchCategoria        VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_Hall_vchCat DEFAULT (''),
        vchTexto            VARCHAR(1000) NOT NULL CONSTRAINT DF_TAIMA_Hall_vchTexto DEFAULT (''),
        vchEntidadTipo      VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_Hall_vchEntTipo DEFAULT (''),
        iIdEntidad          INT NOT NULL CONSTRAINT DF_TAIMA_Hall_iIdEnt DEFAULT (0),
        CONSTRAINT PK_TAIMA_IaHallazgo PRIMARY KEY CLUSTERED (iIdIaHallazgo)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'IaRecomendacion')
BEGIN
    CREATE TABLE TAIMA.IaRecomendacion
    (
        iIdIaRecomendacion  BIGINT IDENTITY(1,1) NOT NULL,
        iIdAnalisisIACache  BIGINT NOT NULL CONSTRAINT DF_TAIMA_Rec_iIdAna DEFAULT (0),
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_RecIA_iIdEmpresa DEFAULT (1),
        vchMeta             VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_RecIA_vchMeta DEFAULT (''),
        vchProducto         VARCHAR(120) NOT NULL CONSTRAINT DF_TAIMA_RecIA_vchProd DEFAULT (''),
        vchSegmento         VARCHAR(120) NOT NULL CONSTRAINT DF_TAIMA_RecIA_vchSeg DEFAULT (''),
        vchMensajePromo     VARCHAR(500) NOT NULL CONSTRAINT DF_TAIMA_RecIA_vchMsg DEFAULT (''),
        /* Pendiente | Aprobada | Descartada | Ejecutada */
        vchEstado           VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_RecIA_vchEst DEFAULT ('Pendiente'),
        vchMetricaObjetivo  VARCHAR(80) NOT NULL CONSTRAINT DF_TAIMA_RecIA_vchMet DEFAULT (''),
        dcValorBase         DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_RecIA_dcBase DEFAULT (0),
        dcValor14Dias       DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_RecIA_dc14 DEFAULT (0),
        dcImpactoPct        DECIMAL(9,4) NOT NULL CONSTRAINT DF_TAIMA_RecIA_dcImp DEFAULT (0),
        dtEstadoUtc         DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_RecIA_dtEst DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_IaRecomendacion PRIMARY KEY CLUSTERED (iIdIaRecomendacion)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'IaFuente')
BEGIN
    CREATE TABLE TAIMA.IaFuente
    (
        iIdIaFuente         BIGINT IDENTITY(1,1) NOT NULL,
        iIdAnalisisIACache  BIGINT NOT NULL,
        vchUrl              VARCHAR(500) NOT NULL CONSTRAINT DF_TAIMA_Fue_vchUrl DEFAULT (''),
        vchTitulo           VARCHAR(200) NOT NULL CONSTRAINT DF_TAIMA_Fue_vchTit DEFAULT (''),
        dtConsultadoUtc     DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Fue_dtCon DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_IaFuente PRIMARY KEY CLUSTERED (iIdIaFuente)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'IaRetroalimentacion')
BEGIN
    CREATE TABLE TAIMA.IaRetroalimentacion
    (
        iIdIaRetroalimentacion BIGINT IDENTITY(1,1) NOT NULL,
        iIdAnalisisIACache  BIGINT NOT NULL,
        bUtil               BIT NOT NULL CONSTRAINT DF_TAIMA_Ret_bUtil DEFAULT (0),
        vchComentario       VARCHAR(500) NOT NULL CONSTRAINT DF_TAIMA_Ret_vchCom DEFAULT (''),
        dtRegistroUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Ret_dtReg DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAIMA_IaRetroalimentacion PRIMARY KEY CLUSTERED (iIdIaRetroalimentacion)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'AlertaRegla')
BEGIN
    CREATE TABLE TAIMA.AlertaRegla
    (
        iIdAlertaRegla      INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_AReg_iIdEmpresa DEFAULT (1),
        vchCodigo           VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_AReg_vchCod DEFAULT (''),
        vchDescripcion      VARCHAR(300) NOT NULL CONSTRAINT DF_TAIMA_AReg_vchDesc DEFAULT (''),
        vchCategoria        VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_AReg_vchCat DEFAULT (''),
        vchSeveridad        VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_AReg_vchSev DEFAULT ('Media'),
        dcUmbral            DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_AReg_dcUmb DEFAULT (0),
        bActiva             BIT NOT NULL CONSTRAINT DF_TAIMA_AReg_bActiva DEFAULT (1),
        CONSTRAINT PK_TAIMA_AlertaRegla PRIMARY KEY CLUSTERED (iIdAlertaRegla),
        CONSTRAINT UQ_TAIMA_AlertaRegla UNIQUE (iIdEmpresa, vchCodigo)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAIMA' AND t.name = N'Alerta')
BEGIN
    CREATE TABLE TAIMA.Alerta
    (
        iIdAlerta           BIGINT IDENTITY(1,1) NOT NULL,
        iIdEmpresa          INT NOT NULL CONSTRAINT DF_TAIMA_Ale_iIdEmpresa DEFAULT (1),
        iIdAlertaRegla      INT NOT NULL CONSTRAINT DF_TAIMA_Ale_iIdRegla DEFAULT (0),
        dtFechaNegocio      DATE NOT NULL CONSTRAINT DF_TAIMA_Ale_dtNeg DEFAULT ('1900-01-01'),
        vchSeveridad        VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_Ale_vchSev DEFAULT ('Info'),
        vchCategoria        VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_Ale_vchCat DEFAULT (''),
        vchDescripcion      VARCHAR(500) NOT NULL CONSTRAINT DF_TAIMA_Ale_vchDesc DEFAULT (''),
        vchEntidadTipo      VARCHAR(40) NOT NULL CONSTRAINT DF_TAIMA_Ale_vchEntTipo DEFAULT (''),
        iIdEntidad          INT NOT NULL CONSTRAINT DF_TAIMA_Ale_iIdEnt DEFAULT (0),
        dcValorObservado    DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_Ale_dcVal DEFAULT (0),
        dcUmbral            DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAIMA_Ale_dcUmb DEFAULT (0),
        /* Abierta | Atendida | Descartada */
        vchEstado           VARCHAR(20) NOT NULL CONSTRAINT DF_TAIMA_Ale_vchEst DEFAULT ('Abierta'),
        dtGeneradaUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Ale_dtGen DEFAULT (SYSUTCDATETIME()),
        dtAtendidaUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_TAIMA_Ale_dtAte DEFAULT ('1900-01-01'),
        vchNota             VARCHAR(300) NOT NULL CONSTRAINT DF_TAIMA_Ale_vchNota DEFAULT (''),
        CONSTRAINT PK_TAIMA_Alerta PRIMARY KEY CLUSTERED (iIdAlerta)
    );
END
GO

PRINT 'Sección 2: tablas TAIMA creadas/verificadas.';
GO
