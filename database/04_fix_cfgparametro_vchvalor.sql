/*
================================================================================
  Fix: CfgParametro.vchValor debe soportar JWT Handy (> 200 chars).
  Ejecutar en catálogo Engrama si Guardar API Key falla por truncamiento.
  Esquema actual: TAIMA (renombre a TAIMA pendiente).
================================================================================
*/

IF EXISTS
(
    SELECT 1
    FROM sys.columns C
    INNER JOIN sys.tables T ON C.object_id = T.object_id
    INNER JOIN sys.schemas S ON T.schema_id = S.schema_id
    WHERE S.name = N'TAIMA' AND T.name = N'CfgParametro' AND C.name = N'vchValor'
      AND C.max_length > 0 AND C.max_length < 2000
)
BEGIN
    ALTER TABLE TAIMA.CfgParametro ALTER COLUMN vchValor VARCHAR(2000) NOT NULL;
    PRINT 'TAIMA.CfgParametro.vchValor ampliado a VARCHAR(2000).';
END
ELSE
    PRINT 'TAIMA.CfgParametro.vchValor ya es suficiente o no existe.';
GO
