namespace AguasMirador.PWA.Modules.DashboardInteligencia.Utiles;

/// <summary>
/// Textos de ayuda (i) para KPIs y bloques del dashboard, en lenguaje de negocio.
/// </summary>
public static class DashboardMetricHelp
{
    /// <summary>Ayuda por clave de KPI del SP Estado General (<c>vchClave</c>).</summary>
    public static string ForKpi(string clave) => clave switch
    {
        "VENTA_NETA" => "Venta de pedidos de preventa y venta en ruta, menos devoluciones y merma tipada del periodo. La cifra secundaria es la venta bruta.",
        "UNIDADES" => "Piezas vendidas: suma de PedidoDetalle.dcCantidad en preventa/ruta (sin multiplicar por litros). Es el volumen operativo real de Handy.",
        "LITROS" => "Legacy: si aún ves esta clave, aplica database/13 — ahora se muestra como unidades vendidas.",
        "PEDIDOS" => "Cantidad de pedidos de preventa y venta en ruta en el periodo (incluye ticket 0). El subtítulo indica cuántos tienen monto > 0.",
        "CLIENTES" => "Clientes distintos con al menos un pedido de venta con monto > 0 en el periodo filtrado.",
        "VISITAS" => "Visitas sincronizadas desde Handy en el periodo. El subtítulo indica cuántas fueron efectivas (con venta).",
        "EFECTIVIDAD" => "Porcentaje de visitas con resultado efectivo (p. ej. «Venta registrada»). El entero es el total de visitas del periodo.",
        "TICKET" => "Venta neta dividida entre pedidos con monto mayor a cero. Indica el ticket promedio por pedido efectivo.",
        "PROM_UNIDADES" => "Unidades vendidas ÷ pedidos del periodo. Mide carga promedio por pedido (solo piezas, no litros).",
        "META" => "Avance de venta neta contra metas cargadas en MetaVenta. Si no hay meta, este KPI se oculta.",
        _ => "Indicador operativo del periodo filtrado (ruta/vendedor/fechas)."
    };

    /// <summary>Ayuda por clave de KPI del Tab Clientes.</summary>
    public static string ForKpiCliente(string clave) => clave switch
    {
        "ACTIVOS" => "Clientes del catálogo con al menos un pedido de venta (preventa o ruta) en el periodo filtrado.",
        "NUEVOS" => "Clientes cuya fecha de alta Handy o primera compra cae dentro del periodo.",
        "RIESGO" => "Clientes con última compra hace 21 a 44 días. Candidatos a visita o promoción de reactivación.",
        "PERDIDOS" => "Clientes con 45 o más días sin compra. Prioridad alta para rescate comercial.",
        _ => "Indicador de cartera de clientes del periodo."
    };

    /// <summary>Ayuda de secciones fijas del Tab Estado General.</summary>
    public const string SerieProgreso =
        "Cada punto es un día (o una hora si eliges un solo día). El eje de abajo muestra fechas dd/MM. La línea naranja es venta en pesos. Devolución y merma solo se dibujan si Handy tipó motivos return/ullage.";

    public const string BarrasRuta =
        "Compara venta (barra) y merma por vendedor. Si el pedido no trae iIdRuta de Handy, se muestra el nombre del vendedor (no «Ruta 0»).";

    public const string RadarAlertas =
        "Alertas de umbrales: si TAMIA.Alerta no tiene filas, el dashboard genera avisos locales (caída de venta, baja efectividad, concentración).";

    public const string ResumenIa =
        "Lectura ejecutiva del periodo. Hoy se arma en local con los KPI reales; el worker LLM (AnalisisIACache) reemplazará el texto cuando el Proyecto Conecta lo active.";

    public const string SaboresMercado =
        "Cada fila es sabor + presentación. Unidades = SUM(dcCantidad). Merma/dev % solo si Handy tipó ullage/return. Clic abre el detalle del producto.";

    public const string DiagnosticoMercado =
        "Pronósticos, insumos, plan y diagnóstico IA. Vacío a propósito hasta activar AnalisisIACache / fuentes externas. Las unidades por sabor de la izquierda sí son reales.";

    public const string DesempenoEquipo =
        "Ranking de vendedores/rutas con visitas, pedidos, venta, efectividad y merma/devolución del periodo seleccionado.";

    public const string MotivosSinVenta =
        "Visitas cuyo resultado no fue efectivo (tienda cerrada, sin dinero, todavía tiene producto, etc.). Clic en un motivo para ver los clientes y las visitas asociadas.";

    public const string ClientesTab =
        "Cartera real desde Cliente + Pedido en TAMIA: activos del periodo, nuevos, riesgo/perdidos, pareto de venta, segmentos, zonas y retención por cohorte de alta.";

    public const string ParetoClientes =
        "Los 20 clientes con mayor venta en el periodo y su % de participación. Útil para ver concentración (regla 80/20).";

    public const string VentaSegmento =
        "Venta agrupada por giro/categoría del cliente (ClienteSegmento o CategoriaCliente). Si Handy no trae giro, aparece como «Sin segmento».";

    public const string VentaZona =
        "Venta agrupada por zona comercial o ciudad del cliente. Sirve para priorizar cobertura geográfica.";

    public const string ClientesRiesgo =
        "Lista accionable de clientes sin compra reciente (21+ días). «En riesgo» = 21–44 días; «Perdido» = 45+ días.";

    public const string Cohortes =
        "% de clientes de cada mes de alta que siguen comprando a 1, 3 y 6 meses. Mide retención de la base nueva.";

    public const string BitacoraIaMock =
        "Historial de análisis IA, costos y recomendaciones. Requiere tablas AnalisisIACache / IaRecomendacion pobladas; hoy no hay datos reales de IA.";

    public const string CoberturaDatos =
        "Los pedidos sincronizados de Handy llegan hasta cierta fecha. Si eliges «Hoy» o «Este mes» y no hay ventas recientes, usa «30 días» o un rango personalizado que cubra la última sync de salesOrder.";
}
