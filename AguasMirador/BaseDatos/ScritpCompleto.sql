/*
================================================================================
  AguasMirador — ScritpCompleto (índice Engrama)
  Ubicación canónica de scripts: /database/

  Orden de ejecución (obligatorio):
    1. ../../database/01_schema_y_sps_iniciales.sql   → esquema TAIMA + tablas
    2. ../../database/02_indices_tvp_y_sps.sql        → índices, DT*, SPs dashboard/IA
    3. ../../database/03_handy_sync_upserts.sql       → SPs upsert sync Handy + Cfg API key

  Si ya existen objetos en AMIA/TAMIA:
    0. ../../database/05_migrate_to_TAIMA.sql         → transfer a TAIMA
    luego re-ejecutar 02 y 03.

  Tras primer sync fallido (0 leídos) o al habilitar format=json:
    6. ../../database/06_handy_reset_cursors_y_atributo.sql

  Documentación: ../../database/README_BD.md
================================================================================
*/

PRINT N'Ejecutar en orden: 01 → 02 → 03 (database/). Esquema: TAIMA.';
PRINT N'Si migras desde AMIA/TAMIA: 05 → 02 → 03. Reset sync: 06. Ver database/README_BD.md.';
GO
