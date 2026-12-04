/*
================================================================================
  AguasMirador — ScritpCompleto (índice Engrama)
  Ubicación canónica de scripts: /database/

  Orden de ejecución (obligatorio):
    1. ../../database/01_schema_y_sps_iniciales.sql   → esquema AMIA + tablas
    2. ../../database/02_indices_tvp_y_sps.sql        → índices, DT*, SPs dashboard/IA
    3. ../../database/03_handy_sync_upserts.sql       → SPs upsert sync Handy + Cfg API key

  Documentación: ../../database/README_BD.md
================================================================================
*/

PRINT N'Ejecutar en orden: 01 → 02 → 03 (database/).';
PRINT N'Ver database/README_BD.md para sync Handy, API y Fase 2.';
GO
