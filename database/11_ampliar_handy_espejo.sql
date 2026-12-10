/* ============================================================================
   TAMIA — Ampliar espejo Handy (Producto/Cliente + recursos operativos)
   Dependencias: 01_schema, 03_upserts, 10_handy_probe
============================================================================ */
SET NOCOUNT ON;
GO

/* ---------- Producto: columnas tipadas extras ---------- */
IF COL_LENGTH('TAMIA.Producto', 'mPrecio') IS NULL
    ALTER TABLE TAMIA.Producto ADD mPrecio MONEY NOT NULL CONSTRAINT DF_TAMIA_Prod_mPrecio DEFAULT (0);
IF COL_LENGTH('TAMIA.Producto', 'dcCantidad') IS NULL
    ALTER TABLE TAMIA.Producto ADD dcCantidad DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAMIA_Prod_dcCant DEFAULT (0);
IF COL_LENGTH('TAMIA.Producto', 'vchBarcode') IS NULL
    ALTER TABLE TAMIA.Producto ADD vchBarcode VARCHAR(80) NOT NULL CONSTRAINT DF_TAMIA_Prod_Barcode DEFAULT ('');
IF COL_LENGTH('TAMIA.Producto', 'biIdHandyTax') IS NULL
    ALTER TABLE TAMIA.Producto ADD biIdHandyTax BIGINT NOT NULL CONSTRAINT DF_TAMIA_Prod_TaxId DEFAULT (0);
IF COL_LENGTH('TAMIA.Producto', 'vchTaxCode') IS NULL
    ALTER TABLE TAMIA.Producto ADD vchTaxCode VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_Prod_TaxCode DEFAULT ('');
IF COL_LENGTH('TAMIA.Producto', 'vchSatProductCode') IS NULL
    ALTER TABLE TAMIA.Producto ADD vchSatProductCode VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_Prod_SatP DEFAULT ('');
IF COL_LENGTH('TAMIA.Producto', 'vchSatUnitCode') IS NULL
    ALTER TABLE TAMIA.Producto ADD vchSatUnitCode VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_Prod_SatU DEFAULT ('');
IF COL_LENGTH('TAMIA.Producto', 'dcUnitsPerPackage') IS NULL
    ALTER TABLE TAMIA.Producto ADD dcUnitsPerPackage DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAMIA_Prod_UPP DEFAULT (0);
IF COL_LENGTH('TAMIA.Producto', 'nvchJsonRaw') IS NULL
    ALTER TABLE TAMIA.Producto ADD nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_Prod_Json DEFAULT (N'');
GO

/* ---------- Cliente: columnas tipadas extras ---------- */
IF COL_LENGTH('TAMIA.Cliente', 'vchTelefono') IS NULL
    ALTER TABLE TAMIA.Cliente ADD vchTelefono VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_Cli_Tel DEFAULT ('');
IF COL_LENGTH('TAMIA.Cliente', 'vchEmail') IS NULL
    ALTER TABLE TAMIA.Cliente ADD vchEmail VARCHAR(120) NOT NULL CONSTRAINT DF_TAMIA_Cli_Email DEFAULT ('');
IF COL_LENGTH('TAMIA.Cliente', 'mSaldo') IS NULL
    ALTER TABLE TAMIA.Cliente ADD mSaldo MONEY NOT NULL CONSTRAINT DF_TAMIA_Cli_Saldo DEFAULT (0);
IF COL_LENGTH('TAMIA.Cliente', 'vchPriceListCode') IS NULL
    ALTER TABLE TAMIA.Cliente ADD vchPriceListCode VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_Cli_PLC DEFAULT ('');
IF COL_LENGTH('TAMIA.Cliente', 'biIdHandyPriceList') IS NULL
    ALTER TABLE TAMIA.Cliente ADD biIdHandyPriceList BIGINT NOT NULL CONSTRAINT DF_TAMIA_Cli_PLId DEFAULT (0);
IF COL_LENGTH('TAMIA.Cliente', 'vchRfc') IS NULL
    ALTER TABLE TAMIA.Cliente ADD vchRfc VARCHAR(20) NOT NULL CONSTRAINT DF_TAMIA_Cli_Rfc DEFAULT ('');
IF COL_LENGTH('TAMIA.Cliente', 'nvchJsonRaw') IS NULL
    ALTER TABLE TAMIA.Cliente ADD nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_Cli_Json DEFAULT (N'');
GO

/* ---------- Tablas nuevas espejo ---------- */
IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'ListaPrecio')
BEGIN
    CREATE TABLE TAMIA.ListaPrecio
    (
        iIdListaPrecio INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_LP_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_LP_Handy DEFAULT (0),
        vchCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_LP_Cod DEFAULT (''),
        vchDescripcion VARCHAR(200) NOT NULL CONSTRAINT DF_TAMIA_LP_Desc DEFAULT (''),
        bEnabled BIT NOT NULL CONSTRAINT DF_TAMIA_LP_En DEFAULT (1),
        bDeleted BIT NOT NULL CONSTRAINT DF_TAMIA_LP_Del DEFAULT (0),
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_LP_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_LP_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_ListaPrecio PRIMARY KEY CLUSTERED (iIdListaPrecio),
        CONSTRAINT UQ_TAMIA_ListaPrecio_Handy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'PrecioClienteProducto')
BEGIN
    CREATE TABLE TAMIA.PrecioClienteProducto
    (
        iIdPrecioClienteProducto INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_PCP_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_PCP_Handy DEFAULT (0),
        vchClienteCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_PCP_Cli DEFAULT (''),
        vchProductoCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_PCP_Prod DEFAULT (''),
        mPrecio MONEY NOT NULL CONSTRAINT DF_TAMIA_PCP_Precio DEFAULT (0),
        bEnabled BIT NOT NULL CONSTRAINT DF_TAMIA_PCP_En DEFAULT (1),
        bDeleted BIT NOT NULL CONSTRAINT DF_TAMIA_PCP_Del DEFAULT (0),
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_PCP_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_PCP_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_PrecioClienteProducto PRIMARY KEY CLUSTERED (iIdPrecioClienteProducto),
        CONSTRAINT UQ_TAMIA_PCP UNIQUE (iIdEmpresa, vchClienteCodigo, vchProductoCodigo)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'InventarioHandy')
BEGIN
    CREATE TABLE TAMIA.InventarioHandy
    (
        iIdInventarioHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_Inv_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_Inv_Handy DEFAULT (0),
        biIdHandyUsuario BIGINT NOT NULL CONSTRAINT DF_TAMIA_Inv_User DEFAULT (0),
        vchProductoCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_Inv_Prod DEFAULT (''),
        dcCantidad DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAMIA_Inv_Cant DEFAULT (0),
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_Inv_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_Inv_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_InventarioHandy PRIMARY KEY CLUSTERED (iIdInventarioHandy)
    );
    CREATE INDEX IX_TAMIA_InvHandy_User ON TAMIA.InventarioHandy (iIdEmpresa, biIdHandyUsuario);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'ImpuestoHandy')
BEGIN
    CREATE TABLE TAMIA.ImpuestoHandy
    (
        iIdImpuestoHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_Tax_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_Tax_Handy DEFAULT (0),
        vchCodigo VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_Tax_Cod DEFAULT (''),
        vchDescripcion VARCHAR(200) NOT NULL CONSTRAINT DF_TAMIA_Tax_Desc DEFAULT (''),
        dcTasa DECIMAL(18,6) NOT NULL CONSTRAINT DF_TAMIA_Tax_Tasa DEFAULT (0),
        bEnabled BIT NOT NULL CONSTRAINT DF_TAMIA_Tax_En DEFAULT (1),
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_Tax_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_Tax_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_ImpuestoHandy PRIMARY KEY CLUSTERED (iIdImpuestoHandy),
        CONSTRAINT UQ_TAMIA_ImpuestoHandy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'SatCatalogoHandy')
BEGIN
    CREATE TABLE TAMIA.SatCatalogoHandy
    (
        iIdSatCatalogoHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_Sat_Emp DEFAULT (1),
        vchTipo VARCHAR(20) NOT NULL CONSTRAINT DF_TAMIA_Sat_Tipo DEFAULT (''), -- PRODUCT|UNIT
        vchCodigo VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_Sat_Cod DEFAULT (''),
        vchDescripcion VARCHAR(300) NOT NULL CONSTRAINT DF_TAMIA_Sat_Desc DEFAULT (''),
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_Sat_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_Sat_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_SatCatalogoHandy PRIMARY KEY CLUSTERED (iIdSatCatalogoHandy),
        CONSTRAINT UQ_TAMIA_SatCatalogoHandy UNIQUE (iIdEmpresa, vchTipo, vchCodigo)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'PedidoConciliacion')
BEGIN
    CREATE TABLE TAMIA.PedidoConciliacion
    (
        iIdPedidoConciliacion INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_PC_Emp DEFAULT (1),
        biIdHandyPedido BIGINT NOT NULL CONSTRAINT DF_TAMIA_PC_Ped DEFAULT (0),
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_PC_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_PC_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_PedidoConciliacion PRIMARY KEY CLUSTERED (iIdPedidoConciliacion),
        CONSTRAINT UQ_TAMIA_PedidoConciliacion UNIQUE (iIdEmpresa, biIdHandyPedido)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'NotaCreditoHandy')
BEGIN
    CREATE TABLE TAMIA.NotaCreditoHandy
    (
        iIdNotaCreditoHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_NC_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_NC_Handy DEFAULT (0),
        vchClienteCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_NC_Cli DEFAULT (''),
        mMonto MONEY NOT NULL CONSTRAINT DF_TAMIA_NC_Monto DEFAULT (0),
        dtRegistroUtc DATETIME2(0) NULL,
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_NC_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_NC_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_NotaCreditoHandy PRIMARY KEY CLUSTERED (iIdNotaCreditoHandy),
        CONSTRAINT UQ_TAMIA_NotaCreditoHandy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'PromocionHandy')
BEGIN
    CREATE TABLE TAMIA.PromocionHandy
    (
        iIdPromocionHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_Promo_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_Promo_Handy DEFAULT (0),
        vchCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_Promo_Cod DEFAULT (''),
        vchDescripcion VARCHAR(200) NOT NULL CONSTRAINT DF_TAMIA_Promo_Desc DEFAULT (''),
        bEnabled BIT NOT NULL CONSTRAINT DF_TAMIA_Promo_En DEFAULT (1),
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_Promo_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_Promo_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_PromocionHandy PRIMARY KEY CLUSTERED (iIdPromocionHandy),
        CONSTRAINT UQ_TAMIA_PromocionHandy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'EntregaHandy')
BEGIN
    CREATE TABLE TAMIA.EntregaHandy
    (
        iIdEntregaHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_Ent_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_Ent_Handy DEFAULT (0),
        biIdHandyUsuario BIGINT NOT NULL CONSTRAINT DF_TAMIA_Ent_User DEFAULT (0),
        biIdHandyPedido BIGINT NOT NULL CONSTRAINT DF_TAMIA_Ent_Ped DEFAULT (0),
        dtRegistroUtc DATETIME2(0) NULL,
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_Ent_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_Ent_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_EntregaHandy PRIMARY KEY CLUSTERED (iIdEntregaHandy)
    );
    CREATE INDEX IX_TAMIA_EntregaHandy_User ON TAMIA.EntregaHandy (iIdEmpresa, biIdHandyUsuario, dtRegistroUtc);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'VisitaProgramadaHandy')
BEGIN
    CREATE TABLE TAMIA.VisitaProgramadaHandy
    (
        iIdVisitaProgramadaHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_VP_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_VP_Handy DEFAULT (0),
        vchClienteCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_VP_Cli DEFAULT (''),
        biIdHandyUsuario BIGINT NOT NULL CONSTRAINT DF_TAMIA_VP_User DEFAULT (0),
        dtProgramadaUtc DATETIME2(0) NULL,
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_VP_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_VP_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_VisitaProgramadaHandy PRIMARY KEY CLUSTERED (iIdVisitaProgramadaHandy),
        CONSTRAINT UQ_TAMIA_VisitaProgramadaHandy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t INNER JOIN sys.schemas s ON t.schema_id=s.schema_id WHERE s.name=N'TAMIA' AND t.name=N'MovimientoInventarioHandy')
BEGIN
    CREATE TABLE TAMIA.MovimientoInventarioHandy
    (
        iIdMovimientoInventarioHandy INT IDENTITY(1,1) NOT NULL,
        iIdEmpresa INT NOT NULL CONSTRAINT DF_TAMIA_MI_Emp DEFAULT (1),
        biIdHandy BIGINT NOT NULL CONSTRAINT DF_TAMIA_MI_Handy DEFAULT (0),
        vchProductoCodigo VARCHAR(50) NOT NULL CONSTRAINT DF_TAMIA_MI_Prod DEFAULT (''),
        dcCantidad DECIMAL(18,4) NOT NULL CONSTRAINT DF_TAMIA_MI_Cant DEFAULT (0),
        vchTipo VARCHAR(40) NOT NULL CONSTRAINT DF_TAMIA_MI_Tipo DEFAULT (''),
        dtRegistroUtc DATETIME2(0) NULL,
        nvchJsonRaw NVARCHAR(MAX) NOT NULL CONSTRAINT DF_TAMIA_MI_Json DEFAULT (N''),
        dtSyncUtc DATETIME2(0) NOT NULL CONSTRAINT DF_TAMIA_MI_Sync DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_TAMIA_MovimientoInventarioHandy PRIMARY KEY CLUSTERED (iIdMovimientoInventarioHandy),
        CONSTRAINT UQ_TAMIA_MovimientoInventarioHandy UNIQUE (iIdEmpresa, biIdHandy)
    );
END
GO

/* ---------- spSaveProducto ampliado ---------- */
IF OBJECT_ID(N'TAMIA.spSaveProducto') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveProducto AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveProducto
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
    @bDeleted               BIT = 0,
    @mPrecio                MONEY = 0,
    @dcCantidad             DECIMAL(18,4) = 0,
    @vchBarcode             VARCHAR(80) = '',
    @biIdHandyTax           BIGINT = 0,
    @vchTaxCode             VARCHAR(40) = '',
    @vchSatProductCode      VARCHAR(40) = '',
    @vchSatUnitCode         VARCHAR(40) = '',
    @dcUnitsPerPackage      DECIMAL(18,4) = 0,
    @nvchJsonRaw            NVARCHAR(MAX) = N''
)
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdProducto INT = -1;
    DECLARE @iIdCat INT = -1, @iIdFam INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdProducto INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;
        SET @vchCodigo = LTRIM(RTRIM(ISNULL(@vchCodigo, '')));
        IF LEN(@vchCodigo) = 0 SET @vchCodigo = CONCAT('HANDY-', @biIdHandy);
        SET @vchDescripcion = ISNULL(@vchDescripcion, '');
        SET @bEnabled = ISNULL(@bEnabled, 1);
        SET @bDeleted = ISNULL(@bDeleted, 0);
        SET @mPrecio = ISNULL(@mPrecio, 0);
        SET @dcCantidad = ISNULL(@dcCantidad, 0);
        SET @vchBarcode = ISNULL(@vchBarcode, '');
        SET @biIdHandyTax = ISNULL(@biIdHandyTax, 0);
        SET @vchTaxCode = ISNULL(@vchTaxCode, '');
        SET @vchSatProductCode = ISNULL(@vchSatProductCode, '');
        SET @vchSatUnitCode = ISNULL(@vchSatUnitCode, '');
        SET @dcUnitsPerPackage = ISNULL(@dcUnitsPerPackage, 0);
        SET @nvchJsonRaw = ISNULL(@nvchJsonRaw, N'');

        IF ISNULL(@biIdHandyCat, 0) > 0
            SELECT @iIdCat = iIdCategoriaProducto FROM TAMIA.CategoriaProducto WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyCat;
        ELSE SET @iIdCat = ISNULL(@iIdCategoriaProducto, 0);

        IF ISNULL(@biIdHandyFam, 0) > 0
            SELECT @iIdFam = iIdFamiliaProducto FROM TAMIA.FamiliaProducto WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandyFam;
        ELSE SET @iIdFam = ISNULL(@iIdFamiliaProducto, 0);

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveProducto; ELSE BEGIN TRANSACTION;

        SELECT @iIdProducto = iIdProducto FROM TAMIA.Producto WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND biIdHandy = @biIdHandy;

        IF @iIdProducto > 0
            UPDATE TAMIA.Producto SET
                vchCodigo=@vchCodigo, vchDescripcion=@vchDescripcion,
                iIdCategoriaProducto=CASE WHEN @iIdCat>=0 THEN @iIdCat ELSE iIdCategoriaProducto END,
                iIdFamiliaProducto=CASE WHEN @iIdFam>=0 THEN @iIdFam ELSE iIdFamiliaProducto END,
                bEnabled=@bEnabled, bDeleted=@bDeleted,
                mPrecio=@mPrecio, dcCantidad=@dcCantidad, vchBarcode=@vchBarcode,
                biIdHandyTax=@biIdHandyTax, vchTaxCode=@vchTaxCode,
                vchSatProductCode=@vchSatProductCode, vchSatUnitCode=@vchSatUnitCode,
                dcUnitsPerPackage=@dcUnitsPerPackage, nvchJsonRaw=@nvchJsonRaw,
                dtSyncUtc=SYSUTCDATETIME()
            WHERE iIdProducto=@iIdProducto;
        ELSE
        BEGIN
            INSERT INTO TAMIA.Producto
            (iIdEmpresa,biIdHandy,vchCodigo,vchDescripcion,iIdCategoriaProducto,iIdFamiliaProducto,bEnabled,bDeleted,
             mPrecio,dcCantidad,vchBarcode,biIdHandyTax,vchTaxCode,vchSatProductCode,vchSatUnitCode,dcUnitsPerPackage,nvchJsonRaw,dtSyncUtc)
            VALUES
            (@iIdEmpresa,@biIdHandy,@vchCodigo,@vchDescripcion,
             CASE WHEN @iIdCat>=0 THEN @iIdCat ELSE 0 END, CASE WHEN @iIdFam>=0 THEN @iIdFam ELSE 0 END,
             @bEnabled,@bDeleted,@mPrecio,@dcCantidad,@vchBarcode,@biIdHandyTax,@vchTaxCode,
             @vchSatProductCode,@vchSatUnitCode,@dcUnitsPerPackage,@nvchJsonRaw,SYSUTCDATETIME());
            SET @iIdProducto = SCOPE_IDENTITY();
        END
        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveProducto: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveProducto;
    END CATCH;
    IF LEN(@vchError) > 0 INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE INSERT INTO @Result (bResult, vchMessage, iIdProducto) VALUES (1, '', @iIdProducto);
    SELECT * FROM @Result;
END
GO

/* ---------- spSaveCliente ampliado ---------- */
IF OBJECT_ID(N'TAMIA.spSaveCliente') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveCliente AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveCliente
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
    @dtAltaUtc              DATETIME2(0) = NULL,
    @vchTelefono            VARCHAR(40) = '',
    @vchEmail               VARCHAR(120) = '',
    @mSaldo                 MONEY = 0,
    @vchPriceListCode       VARCHAR(50) = '',
    @biIdHandyPriceList     BIGINT = 0,
    @vchRfc                 VARCHAR(20) = '',
    @nvchJsonRaw            NVARCHAR(MAX) = N''
)
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @iIdCliente INT = -1, @iIdZona INT = -1, @iIdCat INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT (1), vchMessage VARCHAR(500) DEFAULT (''), iIdCliente INT DEFAULT (-1));

    BEGIN TRY
        IF ISNULL(@biIdHandy, 0) <= 0 THROW 50001, 'biIdHandy es requerido (> 0).', 1;
        SET @vchCodigo = LTRIM(RTRIM(ISNULL(@vchCodigo, '')));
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
        SET @vchTelefono = ISNULL(@vchTelefono, '');
        SET @vchEmail = ISNULL(@vchEmail, '');
        SET @mSaldo = ISNULL(@mSaldo, 0);
        SET @vchPriceListCode = ISNULL(@vchPriceListCode, '');
        SET @biIdHandyPriceList = ISNULL(@biIdHandyPriceList, 0);
        SET @vchRfc = ISNULL(@vchRfc, '');
        SET @nvchJsonRaw = ISNULL(@nvchJsonRaw, N'');

        IF ISNULL(@biIdHandyZona, 0) > 0
            SELECT @iIdZona = iIdZona FROM TAMIA.Zona WITH (NOLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandyZona;
        ELSE SET @iIdZona = 0;

        IF ISNULL(@biIdHandyCategoria, 0) > 0
            SELECT @iIdCat = iIdCategoriaCliente FROM TAMIA.CategoriaCliente WITH (NOLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandyCategoria;
        ELSE SET @iIdCat = 0;

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveCliente; ELSE BEGIN TRANSACTION;

        SELECT @iIdCliente = iIdCliente FROM TAMIA.Cliente WITH (UPDLOCK, HOLDLOCK)
        WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;

        IF @iIdCliente > 0
            UPDATE TAMIA.Cliente SET
                vchCodigo=@vchCodigo, vchDescripcion=@vchDescripcion, vchOwner=@vchOwner,
                vchDireccion=@vchDireccion, vchColonia=@vchColonia, vchCiudad=@vchCiudad, vchCodigoPostal=@vchCodigoPostal,
                dcLatitud=@dcLatitud, dcLongitud=@dcLongitud,
                iIdZona=CASE WHEN @iIdZona>=0 THEN @iIdZona ELSE iIdZona END,
                iIdCategoriaCliente=CASE WHEN @iIdCat>=0 THEN @iIdCat ELSE iIdCategoriaCliente END,
                mLimiteCredito=@mLimiteCredito, iDiasCredito=@iDiasCredito, bProspecto=@bProspecto,
                bEnabled=@bEnabled, bDeleted=@bDeleted, dtAltaUtc=@dtAltaUtc,
                vchTelefono=@vchTelefono, vchEmail=@vchEmail, mSaldo=@mSaldo,
                vchPriceListCode=@vchPriceListCode, biIdHandyPriceList=@biIdHandyPriceList,
                vchRfc=@vchRfc, nvchJsonRaw=@nvchJsonRaw, dtSyncUtc=SYSUTCDATETIME()
            WHERE iIdCliente=@iIdCliente;
        ELSE
        BEGIN
            INSERT INTO TAMIA.Cliente
            (iIdEmpresa,biIdHandy,vchCodigo,vchDescripcion,vchOwner,vchDireccion,vchColonia,vchCiudad,vchCodigoPostal,
             dcLatitud,dcLongitud,iIdZona,iIdCategoriaCliente,mLimiteCredito,iDiasCredito,bProspecto,bEnabled,bDeleted,dtAltaUtc,
             vchTelefono,vchEmail,mSaldo,vchPriceListCode,biIdHandyPriceList,vchRfc,nvchJsonRaw,dtSyncUtc)
            VALUES
            (@iIdEmpresa,@biIdHandy,@vchCodigo,@vchDescripcion,@vchOwner,@vchDireccion,@vchColonia,@vchCiudad,@vchCodigoPostal,
             @dcLatitud,@dcLongitud,CASE WHEN @iIdZona>=0 THEN @iIdZona ELSE 0 END,CASE WHEN @iIdCat>=0 THEN @iIdCat ELSE 0 END,
             @mLimiteCredito,@iDiasCredito,@bProspecto,@bEnabled,@bDeleted,@dtAltaUtc,
             @vchTelefono,@vchEmail,@mSaldo,@vchPriceListCode,@biIdHandyPriceList,@vchRfc,@nvchJsonRaw,SYSUTCDATETIME());
            SET @iIdCliente = SCOPE_IDENTITY();
        END
        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveCliente: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveCliente;
    END CATCH;
    IF LEN(@vchError) > 0 INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE INSERT INTO @Result (bResult, vchMessage, iIdCliente) VALUES (1, '', @iIdCliente);
    SELECT * FROM @Result;
END
GO

/* ---------- Upserts de recursos nuevos (patrón simple) ---------- */
IF OBJECT_ID(N'TAMIA.spSaveListaPrecio') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveListaPrecio AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveListaPrecio
(@iIdEmpresa INT, @biIdHandy BIGINT, @vchCodigo VARCHAR(50)='', @vchDescripcion VARCHAR(200)='', @bEnabled BIT=1, @bDeleted BIT=0, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @id INT=0, @err VARCHAR(500)='';
    BEGIN TRY
        IF ISNULL(@biIdHandy,0)<=0 THROW 50001,'biIdHandy requerido',1;
        SET @vchCodigo=ISNULL(@vchCodigo,''); IF LEN(@vchCodigo)=0 SET @vchCodigo=CONCAT('PL-',@biIdHandy);
        SELECT @id=iIdListaPrecio FROM TAMIA.ListaPrecio WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;
        IF @id>0 UPDATE TAMIA.ListaPrecio SET vchCodigo=@vchCodigo,vchDescripcion=ISNULL(@vchDescripcion,''),bEnabled=ISNULL(@bEnabled,1),bDeleted=ISNULL(@bDeleted,0),nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdListaPrecio=@id;
        ELSE BEGIN INSERT INTO TAMIA.ListaPrecio(iIdEmpresa,biIdHandy,vchCodigo,vchDescripcion,bEnabled,bDeleted,nvchJsonRaw) VALUES(@iIdEmpresa,@biIdHandy,@vchCodigo,ISNULL(@vchDescripcion,''),ISNULL(@bEnabled,1),ISNULL(@bDeleted,0),ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdListaPrecio;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdListaPrecio; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSavePrecioClienteProducto') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSavePrecioClienteProducto AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSavePrecioClienteProducto
(@iIdEmpresa INT, @biIdHandy BIGINT=0, @vchClienteCodigo VARCHAR(50)='', @vchProductoCodigo VARCHAR(50)='', @mPrecio MONEY=0, @bEnabled BIT=1, @bDeleted BIT=0, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @id INT=0;
    BEGIN TRY
        SET @vchClienteCodigo=ISNULL(@vchClienteCodigo,''); SET @vchProductoCodigo=ISNULL(@vchProductoCodigo,'');
        IF LEN(@vchClienteCodigo)=0 OR LEN(@vchProductoCodigo)=0 THROW 50001,'cliente/producto requeridos',1;
        SELECT @id=iIdPrecioClienteProducto FROM TAMIA.PrecioClienteProducto WITH (UPDLOCK,HOLDLOCK)
        WHERE iIdEmpresa=@iIdEmpresa AND vchClienteCodigo=@vchClienteCodigo AND vchProductoCodigo=@vchProductoCodigo;
        IF @id>0 UPDATE TAMIA.PrecioClienteProducto SET biIdHandy=ISNULL(@biIdHandy,0),mPrecio=ISNULL(@mPrecio,0),bEnabled=ISNULL(@bEnabled,1),bDeleted=ISNULL(@bDeleted,0),nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdPrecioClienteProducto=@id;
        ELSE BEGIN INSERT INTO TAMIA.PrecioClienteProducto(iIdEmpresa,biIdHandy,vchClienteCodigo,vchProductoCodigo,mPrecio,bEnabled,bDeleted,nvchJsonRaw)
            VALUES(@iIdEmpresa,ISNULL(@biIdHandy,0),@vchClienteCodigo,@vchProductoCodigo,ISNULL(@mPrecio,0),ISNULL(@bEnabled,1),ISNULL(@bDeleted,0),ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdPrecioClienteProducto;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdPrecioClienteProducto; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveMetaVenta') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveMetaVenta AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveMetaVenta
(@iIdEmpresa INT, @biIdHandy BIGINT, @biIdHandyUsuario BIGINT=0, @mMeta MONEY=0, @vchPeriodicidad VARCHAR(40)='', @dtInicio DATE='1900-01-01', @bDeleted BIT=0)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @id INT=0, @iIdUsuario INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandy,0)<=0 THROW 50001,'biIdHandy requerido',1;
        IF ISNULL(@biIdHandyUsuario,0)>0
            SELECT @iIdUsuario=iIdUsuario FROM TAMIA.Usuario WITH (NOLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandyUsuario;
        SELECT @id=iIdMetaVenta FROM TAMIA.MetaVenta WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;
        IF @id>0 UPDATE TAMIA.MetaVenta SET iIdUsuario=ISNULL(@iIdUsuario,0),mMeta=ISNULL(@mMeta,0),vchPeriodicidad=ISNULL(@vchPeriodicidad,''),dtInicio=ISNULL(@dtInicio,'1900-01-01'),bDeleted=ISNULL(@bDeleted,0),dtSyncUtc=SYSUTCDATETIME() WHERE iIdMetaVenta=@id;
        ELSE BEGIN INSERT INTO TAMIA.MetaVenta(iIdEmpresa,biIdHandy,iIdUsuario,mMeta,vchPeriodicidad,dtInicio,bDeleted)
            VALUES(@iIdEmpresa,@biIdHandy,ISNULL(@iIdUsuario,0),ISNULL(@mMeta,0),ISNULL(@vchPeriodicidad,''),ISNULL(@dtInicio,'1900-01-01'),ISNULL(@bDeleted,0)); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdMetaVenta;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdMetaVenta; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveUsuarioDistanciaDiaria') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveUsuarioDistanciaDiaria AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveUsuarioDistanciaDiaria
(@iIdEmpresa INT, @biIdHandyUsuario BIGINT, @dtFecha DATE, @dcKmRecorridos DECIMAL(18,4)=0)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @id INT=0, @iIdUsuario INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandyUsuario,0)<=0 THROW 50001,'usuario requerido',1;
        SELECT @iIdUsuario=iIdUsuario FROM TAMIA.Usuario WITH (NOLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandyUsuario;
        IF ISNULL(@iIdUsuario,0)<=0 THROW 50002,'usuario no encontrado en espejo',1;
        SET @dtFecha=ISNULL(@dtFecha,'1900-01-01');
        SELECT @id=iIdUsuarioDistanciaDiaria FROM TAMIA.UsuarioDistanciaDiaria WITH (UPDLOCK,HOLDLOCK)
        WHERE iIdEmpresa=@iIdEmpresa AND iIdUsuario=@iIdUsuario AND dtFecha=@dtFecha;
        IF @id>0 UPDATE TAMIA.UsuarioDistanciaDiaria SET dcKmRecorridos=ISNULL(@dcKmRecorridos,0),dtSyncUtc=SYSUTCDATETIME() WHERE iIdUsuarioDistanciaDiaria=@id;
        ELSE BEGIN INSERT INTO TAMIA.UsuarioDistanciaDiaria(iIdEmpresa,iIdUsuario,dtFecha,dcKmRecorridos)
            VALUES(@iIdEmpresa,@iIdUsuario,@dtFecha,ISNULL(@dcKmRecorridos,0)); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdUsuarioDistanciaDiaria;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdUsuarioDistanciaDiaria; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveInventarioHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveInventarioHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveInventarioHandy
(@iIdEmpresa INT, @biIdHandy BIGINT=0, @biIdHandyUsuario BIGINT=0, @vchProductoCodigo VARCHAR(50)='', @dcCantidad DECIMAL(18,4)=0, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        INSERT INTO TAMIA.InventarioHandy(iIdEmpresa,biIdHandy,biIdHandyUsuario,vchProductoCodigo,dcCantidad,nvchJsonRaw)
        VALUES(@iIdEmpresa,ISNULL(@biIdHandy,0),ISNULL(@biIdHandyUsuario,0),ISNULL(@vchProductoCodigo,''),ISNULL(@dcCantidad,0),ISNULL(@nvchJsonRaw,N''));
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, CAST(SCOPE_IDENTITY() AS INT) iIdInventarioHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdInventarioHandy; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveImpuestoHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveImpuestoHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveImpuestoHandy
(@iIdEmpresa INT, @biIdHandy BIGINT, @vchCodigo VARCHAR(40)='', @vchDescripcion VARCHAR(200)='', @dcTasa DECIMAL(18,6)=0, @bEnabled BIT=1, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON; DECLARE @id INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandy,0)<=0 THROW 50001,'biIdHandy requerido',1;
        SELECT @id=iIdImpuestoHandy FROM TAMIA.ImpuestoHandy WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;
        IF @id>0 UPDATE TAMIA.ImpuestoHandy SET vchCodigo=ISNULL(@vchCodigo,''),vchDescripcion=ISNULL(@vchDescripcion,''),dcTasa=ISNULL(@dcTasa,0),bEnabled=ISNULL(@bEnabled,1),nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdImpuestoHandy=@id;
        ELSE BEGIN INSERT INTO TAMIA.ImpuestoHandy(iIdEmpresa,biIdHandy,vchCodigo,vchDescripcion,dcTasa,bEnabled,nvchJsonRaw)
            VALUES(@iIdEmpresa,@biIdHandy,ISNULL(@vchCodigo,''),ISNULL(@vchDescripcion,''),ISNULL(@dcTasa,0),ISNULL(@bEnabled,1),ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdImpuestoHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdImpuestoHandy; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveSatCatalogoHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveSatCatalogoHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveSatCatalogoHandy
(@iIdEmpresa INT, @vchTipo VARCHAR(20), @vchCodigo VARCHAR(40), @vchDescripcion VARCHAR(300)='', @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON; DECLARE @id INT=0;
    BEGIN TRY
        SET @vchTipo=UPPER(ISNULL(@vchTipo,'')); SET @vchCodigo=ISNULL(@vchCodigo,'');
        IF LEN(@vchTipo)=0 OR LEN(@vchCodigo)=0 THROW 50001,'tipo/codigo requeridos',1;
        SELECT @id=iIdSatCatalogoHandy FROM TAMIA.SatCatalogoHandy WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND vchTipo=@vchTipo AND vchCodigo=@vchCodigo;
        IF @id>0 UPDATE TAMIA.SatCatalogoHandy SET vchDescripcion=ISNULL(@vchDescripcion,''),nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdSatCatalogoHandy=@id;
        ELSE BEGIN INSERT INTO TAMIA.SatCatalogoHandy(iIdEmpresa,vchTipo,vchCodigo,vchDescripcion,nvchJsonRaw)
            VALUES(@iIdEmpresa,@vchTipo,@vchCodigo,ISNULL(@vchDescripcion,''),ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdSatCatalogoHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdSatCatalogoHandy; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSavePedidoConciliacion') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSavePedidoConciliacion AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSavePedidoConciliacion
(@iIdEmpresa INT, @biIdHandyPedido BIGINT, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON; DECLARE @id INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandyPedido,0)<=0 THROW 50001,'pedido requerido',1;
        SELECT @id=iIdPedidoConciliacion FROM TAMIA.PedidoConciliacion WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandyPedido=@biIdHandyPedido;
        IF @id>0 UPDATE TAMIA.PedidoConciliacion SET nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdPedidoConciliacion=@id;
        ELSE BEGIN INSERT INTO TAMIA.PedidoConciliacion(iIdEmpresa,biIdHandyPedido,nvchJsonRaw) VALUES(@iIdEmpresa,@biIdHandyPedido,ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdPedidoConciliacion;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdPedidoConciliacion; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveNotaCreditoHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveNotaCreditoHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveNotaCreditoHandy
(@iIdEmpresa INT, @biIdHandy BIGINT, @vchClienteCodigo VARCHAR(50)='', @mMonto MONEY=0, @dtRegistroUtc DATETIME2(0)=NULL, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON; DECLARE @id INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandy,0)<=0 THROW 50001,'biIdHandy requerido',1;
        SELECT @id=iIdNotaCreditoHandy FROM TAMIA.NotaCreditoHandy WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;
        IF @id>0 UPDATE TAMIA.NotaCreditoHandy SET vchClienteCodigo=ISNULL(@vchClienteCodigo,''),mMonto=ISNULL(@mMonto,0),dtRegistroUtc=@dtRegistroUtc,nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdNotaCreditoHandy=@id;
        ELSE BEGIN INSERT INTO TAMIA.NotaCreditoHandy(iIdEmpresa,biIdHandy,vchClienteCodigo,mMonto,dtRegistroUtc,nvchJsonRaw)
            VALUES(@iIdEmpresa,@biIdHandy,ISNULL(@vchClienteCodigo,''),ISNULL(@mMonto,0),@dtRegistroUtc,ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdNotaCreditoHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdNotaCreditoHandy; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSavePromocionHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSavePromocionHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSavePromocionHandy
(@iIdEmpresa INT, @biIdHandy BIGINT, @vchCodigo VARCHAR(50)='', @vchDescripcion VARCHAR(200)='', @bEnabled BIT=1, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON; DECLARE @id INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandy,0)<=0 THROW 50001,'biIdHandy requerido',1;
        SELECT @id=iIdPromocionHandy FROM TAMIA.PromocionHandy WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;
        IF @id>0 UPDATE TAMIA.PromocionHandy SET vchCodigo=ISNULL(@vchCodigo,''),vchDescripcion=ISNULL(@vchDescripcion,''),bEnabled=ISNULL(@bEnabled,1),nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdPromocionHandy=@id;
        ELSE BEGIN INSERT INTO TAMIA.PromocionHandy(iIdEmpresa,biIdHandy,vchCodigo,vchDescripcion,bEnabled,nvchJsonRaw)
            VALUES(@iIdEmpresa,@biIdHandy,ISNULL(@vchCodigo,''),ISNULL(@vchDescripcion,''),ISNULL(@bEnabled,1),ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdPromocionHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdPromocionHandy; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveEntregaHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveEntregaHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveEntregaHandy
(@iIdEmpresa INT, @biIdHandy BIGINT=0, @biIdHandyUsuario BIGINT=0, @biIdHandyPedido BIGINT=0, @dtRegistroUtc DATETIME2(0)=NULL, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        INSERT INTO TAMIA.EntregaHandy(iIdEmpresa,biIdHandy,biIdHandyUsuario,biIdHandyPedido,dtRegistroUtc,nvchJsonRaw)
        VALUES(@iIdEmpresa,ISNULL(@biIdHandy,0),ISNULL(@biIdHandyUsuario,0),ISNULL(@biIdHandyPedido,0),@dtRegistroUtc,ISNULL(@nvchJsonRaw,N''));
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, CAST(SCOPE_IDENTITY() AS INT) iIdEntregaHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdEntregaHandy; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveVisitaProgramadaHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveVisitaProgramadaHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveVisitaProgramadaHandy
(@iIdEmpresa INT, @biIdHandy BIGINT, @vchClienteCodigo VARCHAR(50)='', @biIdHandyUsuario BIGINT=0, @dtProgramadaUtc DATETIME2(0)=NULL, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON; DECLARE @id INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandy,0)<=0 THROW 50001,'biIdHandy requerido',1;
        SELECT @id=iIdVisitaProgramadaHandy FROM TAMIA.VisitaProgramadaHandy WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;
        IF @id>0 UPDATE TAMIA.VisitaProgramadaHandy SET vchClienteCodigo=ISNULL(@vchClienteCodigo,''),biIdHandyUsuario=ISNULL(@biIdHandyUsuario,0),dtProgramadaUtc=@dtProgramadaUtc,nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdVisitaProgramadaHandy=@id;
        ELSE BEGIN INSERT INTO TAMIA.VisitaProgramadaHandy(iIdEmpresa,biIdHandy,vchClienteCodigo,biIdHandyUsuario,dtProgramadaUtc,nvchJsonRaw)
            VALUES(@iIdEmpresa,@biIdHandy,ISNULL(@vchClienteCodigo,''),ISNULL(@biIdHandyUsuario,0),@dtProgramadaUtc,ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdVisitaProgramadaHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdVisitaProgramadaHandy; END CATCH
END
GO

IF OBJECT_ID(N'TAMIA.spSaveMovimientoInventarioHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spSaveMovimientoInventarioHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spSaveMovimientoInventarioHandy
(@iIdEmpresa INT, @biIdHandy BIGINT, @vchProductoCodigo VARCHAR(50)='', @dcCantidad DECIMAL(18,4)=0, @vchTipo VARCHAR(40)='', @dtRegistroUtc DATETIME2(0)=NULL, @nvchJsonRaw NVARCHAR(MAX)=N'')
AS
BEGIN
    SET NOCOUNT ON; DECLARE @id INT=0;
    BEGIN TRY
        IF ISNULL(@biIdHandy,0)<=0 THROW 50001,'biIdHandy requerido',1;
        SELECT @id=iIdMovimientoInventarioHandy FROM TAMIA.MovimientoInventarioHandy WITH (UPDLOCK,HOLDLOCK) WHERE iIdEmpresa=@iIdEmpresa AND biIdHandy=@biIdHandy;
        IF @id>0 UPDATE TAMIA.MovimientoInventarioHandy SET vchProductoCodigo=ISNULL(@vchProductoCodigo,''),dcCantidad=ISNULL(@dcCantidad,0),vchTipo=ISNULL(@vchTipo,''),dtRegistroUtc=@dtRegistroUtc,nvchJsonRaw=ISNULL(@nvchJsonRaw,N''),dtSyncUtc=SYSUTCDATETIME() WHERE iIdMovimientoInventarioHandy=@id;
        ELSE BEGIN INSERT INTO TAMIA.MovimientoInventarioHandy(iIdEmpresa,biIdHandy,vchProductoCodigo,dcCantidad,vchTipo,dtRegistroUtc,nvchJsonRaw)
            VALUES(@iIdEmpresa,@biIdHandy,ISNULL(@vchProductoCodigo,''),ISNULL(@dcCantidad,0),ISNULL(@vchTipo,''),@dtRegistroUtc,ISNULL(@nvchJsonRaw,N'')); SET @id=SCOPE_IDENTITY(); END
        SELECT CAST(1 AS BIT) bResult, '' vchMessage, @id iIdMovimientoInventarioHandy;
    END TRY BEGIN CATCH SELECT CAST(0 AS BIT) bResult, CONVERT(VARCHAR(500),ERROR_MESSAGE()) vchMessage, 0 iIdMovimientoInventarioHandy; END CATCH
END
GO

/* Limpia inventarios snapshot antes de resync completo */
IF OBJECT_ID(N'TAMIA.spClearInventarioHandy') IS NULL EXEC(N'CREATE PROCEDURE TAMIA.spClearInventarioHandy AS SET NOCOUNT ON;');
GO
ALTER PROCEDURE TAMIA.spClearInventarioHandy (@iIdEmpresa INT)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM TAMIA.InventarioHandy WHERE iIdEmpresa=@iIdEmpresa;
    SELECT CAST(1 AS BIT) bResult, '' vchMessage;
END
GO
