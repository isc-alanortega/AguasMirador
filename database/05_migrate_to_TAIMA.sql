/* ============================================================================
  DEPRECADO — este script apuntaba al typo TAIMA.

  El esquema oficial es TAMIA.
  Si tus objetos están en TAIMA (o AMIA), ejecuta en su lugar:

    database/14_migrate_TAIMA_to_TAMIA.sql

  Luego re-aplica 02 → 13 (ya corregidos a TAMIA.*) y redeploy de la API.
============================================================================ */
SET NOCOUNT ON;
PRINT 'Script 05 deprecado. Usa 14_migrate_TAIMA_to_TAMIA.sql (esquema oficial: TAMIA).';
GO
