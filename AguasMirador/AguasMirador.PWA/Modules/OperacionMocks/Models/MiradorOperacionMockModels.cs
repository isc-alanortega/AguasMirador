namespace AguasMirador.PWA.Modules.OperacionMocks.Models;

/// <summary>
/// Modo de simulación visual para validar camino feliz, estado vacío y error con reintento (Sección 8.4 y 8.7).
/// </summary>
public enum ModoEscenarioMock
{
    Datos = 0,
    Vacio = 1,
    Error = 2
}

/// <summary>
/// Modo de comparación temporal para el bloque transversal YoY (Fase 8).
/// </summary>
public enum ModoComparativaTemporal
{
    MismoMesAnioAnteriorYoY = 0,
    MesInmediatoAnteriorMoM = 1
}

/// <summary>
/// Usuario operativo (Backoffice o Repartidor Móvil) en el mock de reemplazo Handy.
/// </summary>
public sealed class UsuarioOperativoMock
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Rol { get; set; } = "REPARTIDOR"; // ADMIN | SUPERVISOR | ALMACEN_LIQUIDADOR | REPARTIDOR
    public bool OperaRutaMovil { get; set; }
    public string PinOffline { get; set; } = "1234";
    public string Dispositivo { get; set; } = string.Empty;
    public int IdUnidadAsignada { get; set; }
    public bool Activo { get; set; } = true;
    public bool SesionBloqueada { get; set; }
    public int NivelBateriaPct { get; set; } = 88;
    public decimal LatitudActual { get; set; } = 25.0442m;
    public decimal LongitudActual { get; set; } = -105.4195m;
    public decimal VelocidadKmh { get; set; } = 28m;
    public bool GpsSegundoPlanoActivo { get; set; } = true;
    public string UltimoReporteGps { get; set; } = "Hace 18 seg";
}

/// <summary>
/// Unidad o camión de reparto refrigerado/térmico.
/// </summary>
public sealed class CamionUnidadMock
{
    public int IdUnidad { get; set; }
    public string NumeroEconomico { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Placas { get; set; } = string.Empty;
    public int CapacidadBotellasEq1L { get; set; } = 600;
    public int IdUsuarioHabitual { get; set; }
    public bool CajaRefrigerada { get; set; } = true;
    public bool Activo { get; set; } = true;
}

/// <summary>
/// Zona geográfica de distribución en Santiago Papasquiaro y municipios de Durango.
/// </summary>
public sealed class ZonaOperativaMock
{
    public int IdZona { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string MunicipioCabecera { get; set; } = string.Empty;
    public int RadioGeocercaMetros { get; set; } = 20;
    public int ClientesActivos { get; set; }
    public string DiasVisita { get; set; } = "Lun, Mié, Vie";
    public bool EsRutaSierraSinRed { get; set; }
    public bool Activa { get; set; } = true;
}

/// <summary>
/// SKU real de Aguas Frescas El Mirador con precios saneados de LP003 y atributos de cadena de frío.
/// </summary>
public sealed class ProductoOperativoMock
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Sabor { get; set; } = string.Empty;
    public string Presentacion { get; set; } = string.Empty; // 1 L | 500 ml | Caja 1/4 L
    public decimal LitrosPorUnidad { get; set; } = 1.0m;
    public bool BaseLactea { get; set; }
    public int DiasVidaAnaquel { get; set; } = 15;
    public decimal CostoProduccion { get; set; }
    public decimal PrecioListaGeneral { get; set; }
    public decimal PrecioMayorista { get; set; }
    public int StockCamaraFria { get; set; }
    public int StockCuarentenaDevolucion { get; set; }
    public int StockCuartoMerma { get; set; }
    public int StockMinimo { get; set; } = 60;
    public string LoteFefoActivo { get; set; } = string.Empty;
    public int DiasParaCaducarLote { get; set; } = 8;
    public bool Activo { get; set; } = true;
}

/// <summary>
/// Catálogo de motivos de visita sin venta o devolución/merma.
/// </summary>
public sealed class MotivoOperativoMock
{
    public int IdMotivo { get; set; }
    public string Categoria { get; set; } = "NO_VENTA"; // NO_VENTA | DEVOLUCION_SANA | MERMA_ULLAGE
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public bool ExigeFotoEvidencia { get; set; }
    public bool Activo { get; set; } = true;
}

/// <summary>
/// Configuración global y modular que gobierna a la aplicación móvil desde el Backoffice.
/// </summary>
public sealed class ReglasGobiernoMovilMock
{
    public int RadioGeocercaUrbanoM { get; set; } = 20;
    public int RadioGeocercaSierraM { get; set; } = 65;
    public string PoliticaFueraGeocerca { get; set; } = "BLOQUEO_ESTRICTO"; // BLOQUEO_ESTRICTO | FOTO_FACHADA_AUDITADA
    public bool BloquearFakeGpsMockLocation { get; set; } = true;
    public string HoraInicioGps { get; set; } = "07:00";
    public string HoraFinGps { get; set; } = "19:00";
    public int IntervaloGpsSegundos { get; set; } = 25;
    public bool FotoObligatoriaEnMerma { get; set; } = true;
    public bool FotoObligatoriaAltaProspecto { get; set; } = true;
    public bool BloquearVentaSiExcedeCredito { get; set; } = true;
    public bool PermitirDesbloqueoPinOffline { get; set; } = true;
    public int DiasFrecuenciaFotoRefri { get; set; } = 7;
    public int DiasAlertaComodatoSinCompra { get; set; } = 14;
}

/// <summary>
/// Movimiento del Kardex de Cámara Fría / Almacén.
/// </summary>
public sealed class KardexMovimientoMock
{
    public int IdMovimiento { get; set; }
    public DateTime FechaHora { get; set; }
    public int IdProducto { get; set; }
    public string ProductoNombre { get; set; } = string.Empty;
    public string Ubicacion { get; set; } = "CAMARA_FRIA";
    public string Tipo { get; set; } = string.Empty; // ENTRADA_PRODUCCION | SALIDA_CARGA_RUTA | REINGRESO_RUTA | BAJA_MERMA | AJUSTE
    public int Cantidad { get; set; }
    public int SaldoResultante { get; set; }
    public string Responsable { get; set; } = string.Empty;
    public string Observacion { get; set; } = string.Empty;
}

/// <summary>
/// Renglón de producto dentro de una carga asignada a un camión.
/// </summary>
public sealed class RutaCargaLineaMock
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Producto { get; set; } = string.Empty;
    public string Presentacion { get; set; } = string.Empty;
    public decimal LitrosUnidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public int CantidadAsignada { get; set; }
    public int CantidadAceptada { get; set; }
    public int CantidadVendidaRuta { get; set; }
    public int CantidadCambioManoAMano { get; set; }
    public int CantidadDevueltaSana { get; set; }
    public int CantidadMermaReportada { get; set; }

    public int DisponibleEnCamion =>
        Math.Max(0, (CantidadAceptada > 0 ? CantidadAceptada : CantidadAsignada) - CantidadVendidaRuta - CantidadCambioManoAMano);
}

/// <summary>
/// Carga asignada desde almacén hacia un distribuidor/unidad y su estado de liquidación.
/// </summary>
public sealed class RutaCargaCamionMock
{
    public int IdRutaCarga { get; set; }
    public string Folio { get; set; } = string.Empty;
    public DateTime FechaOperacion { get; set; }
    public int IdUsuarioChofer { get; set; }
    public string NombreChofer { get; set; } = string.Empty;
    public int IdUnidad { get; set; }
    public string NombreUnidad { get; set; } = string.Empty;
    public string ZonaPrincipal { get; set; } = string.Empty;
    public string TipoCarga { get; set; } = "INICIAL"; // INICIAL | RECARGA
    public string Estatus { get; set; } = "NOTIFICADA"; // NOTIFICADA | ACEPTADA | OBSERVADA | LIQUIDADA
    public string ObservacionChofer { get; set; } = string.Empty;
    public DateTime HoraAsignacion { get; set; }
    public DateTime? HoraRespuestaChofer { get; set; }
    public List<RutaCargaLineaMock> Lineas { get; set; } = new();

    // Acumulados financieros de la jornada para liquidación ciega
    public decimal VentaEfectivoAcumulada { get; set; }
    public decimal VentaTransferenciaAcumulada { get; set; }
    public decimal VentaCreditoAcumulada { get; set; }
    public decimal CobranzaEfectivoRutasPrevias { get; set; }

    // Resultado de liquidación cuando Estatus == LIQUIDADA
    public decimal EfectivoContadoLiquidador { get; set; }
    public decimal TransferenciasVerificadasLiquidador { get; set; }
    public decimal DiferenciaEfectivo { get; set; }
    public int BotellasFaltantesCargoChofer { get; set; }
    public decimal MontoCargoFaltanteProducto { get; set; }
    public string FolioLiquidacion { get; set; } = string.Empty;
}

/// <summary>
/// Cliente o Prospecto operativo para visitas móviles, ruteo óptimo, crédito y comodatos.
/// </summary>
public sealed class ClienteOperativoMock
{
    public int IdCliente { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string NombreNegocio { get; set; } = string.Empty;
    public string Encargado { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Giro { get; set; } = "Miscelánea / Abarrotes";
    public int IdZona { get; set; }
    public string Zona { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public decimal Latitud { get; set; }
    public decimal Longitud { get; set; }
    public int IdRepartidorTitular { get; set; }
    public string DiaVisita { get; set; } = "Miércoles";
    public int OrdenRutaActual { get; set; }
    public bool OrdenFijoPrioritario { get; set; }
    public string VentanaHoraria { get; set; } = "08:30 - 17:00";

    // Prospecto -> Cliente Directo
    public bool EsProspecto { get; set; }
    public DateTime? FechaConversionCliente { get; set; }

    // Crédito y Cobranza
    public bool CreditoHabilitado { get; set; }
    public decimal LimiteCredito { get; set; }
    public int DiasCredito { get; set; } = 15;
    public decimal SaldoActual { get; set; }
    public int DiasSaldoMasAntiguo { get; set; }
    public bool BloqueadoCredito { get; set; }

    // Comodato (Refrigeradores / Hieleras)
    public string EstatusCensoFrio { get; set; } = "PENDIENTE_CENSO"; // PENDIENTE_CENSO | SIN_EQUIPO | EQUIPO_PROPIO | COMODATO_MIRADOR
    public string CodigoQrActivoAsignado { get; set; } = string.Empty;
    public int DiasSinCompra { get; set; } = 3;
    public decimal LitrosPromedioSemana { get; set; } = 42m;

    // Estado visita de hoy en App Móvil
    public string EstatusVisitaHoy { get; set; } = "PENDIENTE"; // PENDIENTE | VENTA_REGISTRADA | SIN_VENTA
    public string ResumenUltimaAccionHoy { get; set; } = string.Empty;
    public decimal VentaHoyMonto { get; set; }

    public decimal CreditoDisponible => Math.Max(0m, LimiteCredito - SaldoActual);
}

/// <summary>
/// Movimiento de cuenta corriente de crédito o cobranza de un cliente.
/// </summary>
public sealed class CreditoMovimientoMock
{
    public int IdMovimiento { get; set; }
    public DateTime Fecha { get; set; }
    public int IdCliente { get; set; }
    public string NombreCliente { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty; // SALDO_INICIAL | CARGO_VENTA | ABONO_RUTA | ABONO_OFICINA
    public string MetodoPago { get; set; } = string.Empty; // CREDITO | EFECTIVO | TRANSFERENCIA
    public decimal Cargo { get; set; }
    public decimal Abono { get; set; }
    public decimal SaldoResultante { get; set; }
    public string FolioReferencia { get; set; } = string.Empty;
    public string RegistradoPor { get; set; } = string.Empty;
}

/// <summary>
/// Código PIN de 6 dígitos para autorizar exceso de crédito cuando el repartidor no tiene señal.
/// </summary>
public sealed class PinAutorizacionCreditoMock
{
    public int IdAutorizacion { get; set; }
    public string CodigoPin6Digitos { get; set; } = string.Empty;
    public int IdCliente { get; set; }
    public string NombreCliente { get; set; } = string.Empty;
    public string Repartidor { get; set; } = string.Empty;
    public decimal MontoExtraAutorizado { get; set; }
    public DateTime FechaGeneracion { get; set; }
    public string AutorizadoPor { get; set; } = "Jonathan Mora";
    public bool ConsumidoEnRuta { get; set; }
}

/// <summary>
/// Operación guardada en la cola local SQLite simulada cuando el repartidor está en modo Sierra (sin señal).
/// </summary>
public sealed class OperacionColaOfflineMock
{
    public Guid ClientGuid { get; set; } = Guid.NewGuid();
    public DateTime HoraCaptura { get; set; }
    public string TipoOperacion { get; set; } = string.Empty; // VENTA | NO_VENTA | PROSPECTO | COBRANZA | SOLICITUD_REFRI | BITACORA_REFRI
    public string ClienteNombre { get; set; } = string.Empty;
    public string Resumen { get; set; } = string.Empty;
    public bool Sincronizado { get; set; }
}

/// <summary>
/// Alerta GPS o antifraude detectada en campo para el Monitor en Tiempo Real.
/// </summary>
public sealed class AlertaGpsCampoMock
{
    public int IdAlerta { get; set; }
    public DateTime Hora { get; set; }
    public string Repartidor { get; set; } = string.Empty;
    public string Cliente { get; set; } = string.Empty;
    public string Severidad { get; set; } = "ALTA"; // ALTA | MEDIA | INFO
    public string Titulo { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
    public bool Atendida { get; set; }
}

/// <summary>
/// Renglón de pronóstico y orden de producción diaria con IA para el día siguiente.
/// </summary>
public sealed class ProduccionSkuPlanMock
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Sabor { get; set; } = string.Empty;
    public string Presentacion { get; set; } = string.Empty;
    public bool BaseLactea { get; set; }
    public int DemandaBaseDiaSemana { get; set; }
    public decimal FactorClimaEstacional { get; set; }
    public int PreventasComprometidas { get; set; }
    public int StockSeguridad { get; set; }
    public int StockSanoCamaraFria { get; set; }
    public int SugeridoProducirIA { get; set; }
    public int AprobadoJefePlanta { get; set; }
    public string ExplicacionIA { get; set; } = string.Empty;
}

/// <summary>
/// Equipo de refrigeración o hielera perteneciente a Aguas Frescas El Mirador en comodato.
/// </summary>
public sealed class ActivoComodatoMock
{
    public int IdActivo { get; set; }
    public string CodigoQr { get; set; } = string.Empty; // MIR-REF-001
    public string TipoActivo { get; set; } = "REFRI_1_PUERTA"; // REFRI_1_PUERTA | REFRI_2_PUERTAS | HIELERA_GRANDE
    public string MarcaModelo { get; set; } = string.Empty;
    public string NumeroSerie { get; set; } = string.Empty;
    public decimal CostoAdquisicion { get; set; }
    public decimal MetaMinimaLitrosSemana { get; set; } = 40m;
    public string Estatus { get; set; } = "ASIGNADO_CLIENTE"; // DISPONIBLE_PLANTA | ASIGNADO_CLIENTE | EN_MANTENIMIENTO
    public int IdClienteAsignado { get; set; }
    public string NombreClienteAsignado { get; set; } = string.Empty;
    public string ZonaCliente { get; set; } = string.Empty;
    public decimal LitrosPromedioActualSemana { get; set; }
    public int DiasSinCompraCliente { get; set; }
    public DateTime UltimaFotoAuditoria { get; set; }
    public string EstadoUltimaAuditoria { get; set; } = "OPTIMO";

    public bool EnRiesgoInactividad => Estatus == "ASIGNADO_CLIENTE"
        && (DiasSinCompraCliente >= 14 || LitrosPromedioActualSemana < (MetaMinimaLitrosSemana * 0.5m));
}

/// <summary>
/// Solicitud de refrigerador o hielera levantada por el repartidor en campo (para cliente o prospecto).
/// </summary>
public sealed class SolicitudComodatoMock
{
    public int IdSolicitud { get; set; }
    public string Folio { get; set; } = string.Empty;
    public DateTime FechaSolicitud { get; set; }
    public int IdCliente { get; set; }
    public string NombreCliente { get; set; } = string.Empty;
    public bool ClienteEsProspecto { get; set; }
    public string TelefonoCliente { get; set; } = string.Empty;
    public string Zona { get; set; } = string.Empty;
    public string SolicitadoPorRepartidor { get; set; } = string.Empty;
    public string TipoEquipoSolicitado { get; set; } = "REFRI_1_PUERTA";
    public decimal LitrosCompromisoSemanal { get; set; }
    public string ComentarioCampo { get; set; } = string.Empty;
    public string EtiquetaFotoEspacio { get; set; } = string.Empty;
    public string Estatus { get; set; } = "NUEVA"; // NUEVA | EN_COTIZACION | APROBADA_INSTALADA | RECHAZADA
    public decimal MontoCotizacion { get; set; }
    public string NotasAdmin { get; set; } = string.Empty;
    public string CodigoQrAsignado { get; set; } = string.Empty;
}

/// <summary>
/// Registro fotográfico periódico del estado de un refrigerador o hielera en punto de venta.
/// </summary>
public sealed class BitacoraFotoComodatoMock
{
    public int IdBitacora { get; set; }
    public DateTime FechaHora { get; set; }
    public string CodigoQr { get; set; } = string.Empty;
    public int IdCliente { get; set; }
    public string NombreCliente { get; set; } = string.Empty;
    public string Repartidor { get; set; } = string.Empty;
    public string EstadoFisico { get; set; } = "OPTIMO"; // OPTIMO | LIMPIO_EXHIBIDO | FALLA_ENFRIAMIENTO | INVADIDO_OTRA_MARCA
    public bool QrEscaneadoEnSitio { get; set; } = true;
    public string DescripcionFoto { get; set; } = string.Empty;
    public string Observacion { get; set; } = string.Empty;
}

/// <summary>
/// Resumen comparativo interanual (Mes Actual vs. Mismo Mes del Año Anterior — YoY) por módulo.
/// </summary>
public sealed class ResumenComparativaYoYMock
{
    public string ClaveModulo { get; set; } = string.Empty;
    public string TituloComparativa { get; set; } = string.Empty;
    public string MesActualEtiqueta { get; set; } = "Diciembre 2026";
    public string MesAnteriorYoYEtiqueta { get; set; } = "Diciembre 2025";
    public string MesInmediatoEtiqueta { get; set; } = "Noviembre 2026";
    public string UnidadMetricaPrincipal { get; set; } = "MXN";
    public decimal ValorActual { get; set; }
    public decimal ValorAnioAnteriorYoY { get; set; }
    public decimal ValorMesInmediatoAnterior { get; set; }
    public string MetricaSecundariaEtiqueta { get; set; } = string.Empty;
    public string MetricaSecundariaActual { get; set; } = string.Empty;
    public string MetricaSecundariaYoY { get; set; } = string.Empty;
    public string ModoCalculoYoY { get; set; } = "YoY Exacto (Histórico 2025 + TAMIA)";
    public bool Historico2025Importado { get; set; } = true;
}
