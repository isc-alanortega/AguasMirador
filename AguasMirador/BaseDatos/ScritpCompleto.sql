/*
================================================================================
  AguasMirador — ScritpCompleto (índice Engrama)
  Ubicación canónica de scripts: /database/

  Orden de ejecución (obligatorio):
    1. ../../database/01_schema_y_sps_iniciales.sql   → esquema TAMIA + tablas
    2. ../../database/02_indices_tvp_y_sps.sql        → índices, DT*, SPs dashboard/IA
    3. ../../database/03_handy_sync_upserts.sql       → SPs upsert sync Handy + Cfg API key

  Si los objetos están en el typo TAIMA (o AMIA):
    0. ../../database/14_migrate_TAIMA_to_TAMIA.sql  → transfer a TAMIA (conserva datos)
    luego re-ejecutar 02 → 13.

  Tras primer sync fallido (0 leídos) o al habilitar format=json:
    6. ../../database/06_handy_reset_cursors_y_atributo.sql

  Tras sync con tipos en español (Venta en ruta / Preventa):
    7. ../../database/07_fix_tipoventa_dashboard.sql

  KPIs unidades / sin ceros estructurales:
    13. ../../database/13_dashboard_unidades_y_kpis.sql

  Módulo Distribuidores y Rutas (saneamiento litros 1/2L + 4 SPs operativos):
    21. ../../database/21_distribuidores_y_rutas.sql

  Documentación: ../../database/README_BD.md
================================================================================
*/

PRINT N'Ejecutar en orden: 01 → 02 → 03 (database/). Esquema oficial: TAMIA.';
PRINT N'Si venís de TAIMA (typo): 14_migrate_TAIMA_to_TAMIA.sql luego 02→13.';
PRINT N'Reset sync: 06. Fix tipoventa: 07. Unidades/KPIs: 13. Ver database/README_BD.md.';
GO
