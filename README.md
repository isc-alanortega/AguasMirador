# AguasMirador

Plataforma administrativa SaaS conectada a Handy API v2 con IA predictiva anti-mermas por temporada y clima, envío diario de reporte PDF matutino por correo y sistema de cobranza por módulos para Aguas Frescas El Mirador.

## Estructura del Proyecto (Ecosistema Engrama)

- `AguasMirador/AguasMirador.Share`: Contratos (`Objects` y `DtoModels`).
- `AguasMirador/AguasMirador.API`: Backend Clean Architecture Engrama (Esquema SQL `[TAMIA]`, puerto `5320`).
- `AguasMirador/AguasMirador.PWA`: Portal Administrativo Backoffice (puerto `5321`).

