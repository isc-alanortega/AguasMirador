using ClosedXML.Excel;

using AguasMirador.Share.Objects.Clientes;
using AguasMirador.Share.Objects.DashboardInteligencia;
using AguasMirador.Share.Objects.DistribuidoresRutas;

namespace AguasMirador.API.Services.Reportes
{
	/// <summary>
	/// Generador de libros Excel (.xlsx) multi-hoja con diseño ejecutivo e identidad de marca Aguas Frescas El Mirador®.
	/// </summary>
	public static class MiradorExcelReportGenerator
	{
		private static readonly XLColor InkColor = XLColor.FromHtml("#121212");
		private static readonly XLColor OrangeColor = XLColor.FromHtml("#F27A1A");
		private static readonly XLColor OrangeSoftColor = XLColor.FromHtml("#FFF3E6");
		private static readonly XLColor CreamBgColor = XLColor.FromHtml("#FFFDF9");
		private static readonly XLColor BorderColor = XLColor.FromHtml("#E6DFD5");
		private static readonly XLColor MutedTextColor = XLColor.FromHtml("#5C5C5C");
		private static readonly XLColor GreenBg = XLColor.FromHtml("#EAF7E4");
		private static readonly XLColor GreenFg = XLColor.FromHtml("#2F6B12");
		private static readonly XLColor RubyBg = XLColor.FromHtml("#FCEBED");
		private static readonly XLColor RubyFg = XLColor.FromHtml("#A92435");
		private static readonly XLColor AmberBg = XLColor.FromHtml("#FEF5E2");
		private static readonly XLColor AmberFg = XLColor.FromHtml("#9A5B00");
		private static readonly XLColor BlueBg = XLColor.FromHtml("#E8F4FC");
		private static readonly XLColor BlueFg = XLColor.FromHtml("#0369A1");

		/// <summary>Genera el libro Excel (.xlsx) completo del Expediente Individual de un Cliente.</summary>
		public static byte[] BuildClienteExpediente(ClienteExpedienteReporteData data)
		{
			using var wb = new XLWorkbook();
			var f = data.Ficha;

			// ================= HOJA 1: FICHA Y KPIS =================
			var ws1 = wb.Worksheets.Add("1. Ficha y Resumen");
			var row = RenderBrandHeader(
				ws1,
				$"EXPEDIENTE COMERCIAL: {f.vchNombre.ToUpperInvariant()}",
				$"Código: {f.vchCodigo} · Giro: {f.vchGiro} · Zona: {f.vchZona}",
				data.EtiquetaPeriodo,
				totalCols: 6);

			var kpi = data.KpiEvolucion;
			var tendenciaTxt = f.bTienePeriodoPrevio
				? $"{(f.dcVariacionPct >= 0 ? "+" : "")}{f.dcVariacionPct:N1}% ({f.vchTendenciaEtiqueta})"
				: f.vchTendenciaEtiqueta;

			row = RenderKpiCards(ws1, row, new[]
			{
				("COMPRA DEL PERIODO", f.mVentaPeriodo.ToString("$#,##0"), tendenciaTxt),
				("VOLUMEN ADQUIRIDO", $"{f.dcLitrosPeriodo:N1} L", $"{f.dcUnidadesPeriodo:N0} presentaciones"),
				("PEDIDOS Y TICKET PROM.", $"{f.iPedidosPeriodo} pedidos", $"Ticket prom.: {f.mTicketPromedio:$#,##0}"),
				("CICLO DE RECOMPRA", f.iCicloRecompraDias > 0 ? $"Cada ~{f.iCicloRecompraDias} días" : "En formación",
					f.iDiasSinComprar >= 0 ? $"Última compra hace {f.iDiasSinComprar} días" : "Sin compras"),
				("COMPRA HISTÓRICA", f.mVentaHistoricaTotal.ToString("$#,##0"), $"{f.iPedidosHistoricosTotal} pedidos · {f.dcLitrosHistoricosTotal:N1} L"),
				("EFECTIVIDAD VISITAS", $"{f.dcEfectividadVisitasHistPct:N1}%", $"{f.iVisitasConVentaHist} con venta / {f.iVisitasTotalesHist} visitas")
			});

			row++;
			RenderSectionTitle(ws1, row++, "DATOS GENERALES Y LOGÍSTICA DE ATENCIÓN", 6);

			var pares = new (string Campo, string Valor, string Campo2, string Valor2)[]
			{
				("Establecimiento", f.vchNombre, "Código Handy", f.vchCodigo),
				("Encargado / Propietario", string.IsNullOrWhiteSpace(f.vchContacto) ? "No especificado" : f.vchContacto, "Giro Comercial", f.vchGiro),
				("Teléfono", string.IsNullOrWhiteSpace(f.vchTelefono) ? "Sin teléfono" : f.vchTelefono, "Zona Operativa", f.vchZona),
				("Dirección", string.Join(", ", new[] { f.vchDireccion, f.vchColonia, f.vchCiudad }.Where(s => !string.IsNullOrWhiteSpace(s))),
					"Coordenadas GPS", f.bTieneGps ? $"{f.dcLatitud:F6}, {f.dcLongitud:F6}" : "No registradas"),
				("Repartidor Titular", f.vchVendedorTitular + (f.bClienteCompartido ? " (Cartera compartida)" : ""),
					"Días Habituales de Visita", f.vchDiasVisita),
				("Otros Repartidores", string.IsNullOrWhiteSpace(f.vchOtrosVendedores) ? "—" : f.vchOtrosVendedores,
					"Crédito / Saldo", $"Límite: {f.mLimiteCredito:$#,##0} ({f.iDiasCredito} d) · Saldo: {f.mSaldo:$#,##0}")
			};

			foreach (var p in pares)
			{
				ws1.Cell(row, 1).Value = p.Campo;
				ws1.Cell(row, 1).Style.Font.SetBold().Font.SetFontColor(MutedTextColor).Fill.SetBackgroundColor(OrangeSoftColor);
				ws1.Range(row, 2, row, 3).Merge().Value = p.Valor;
				ws1.Range(row, 2, row, 3).Style.Font.SetBold();

				ws1.Cell(row, 4).Value = p.Campo2;
				ws1.Cell(row, 4).Style.Font.SetBold().Font.SetFontColor(MutedTextColor).Fill.SetBackgroundColor(OrangeSoftColor);
				ws1.Range(row, 5, row, 6).Merge().Value = p.Valor2;

				ws1.Range(row, 1, row, 6).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(BorderColor);
				ws1.Row(row).Height = 20;
				row++;
			}

			if (data.DiasSemana.Count > 0)
			{
				row += 2;
				RenderSectionTitle(ws1, row++, "FRECUENCIA REAL POR DÍA DE LA SEMANA", 6);
				string[] colsDia = ["Día", "Abreviatura", "Visitas últimos 60d", "Visitas históricas", "% Participación", "¿Día habitual?"];
				RenderTableHeader(ws1, row++, colsDia);
				foreach (var d in data.DiasSemana)
				{
					ws1.Cell(row, 1).Value = d.vchEtiqueta;
					ws1.Cell(row, 2).Value = d.vchSecundario;
					ws1.Cell(row, 3).Value = d.iConteoReciente;
					ws1.Cell(row, 4).Value = d.iConteo;
					ws1.Cell(row, 5).Value = (double)(d.dcPorcentaje / 100m);
					ws1.Cell(row, 5).Style.NumberFormat.Format = "0.0%";
					ws1.Cell(row, 6).Value = d.bFlag ? "Habitual" : "Ocasional";
					if (d.bFlag) ApplyPill(ws1.Cell(row, 6), GreenBg, GreenFg);
					StyleDataRow(ws1, row, 6, row % 2 == 0);
					row++;
				}
			}
			FinalizeSheet(ws1, 6);

			// ================= HOJA 2: EVOLUCIÓN Y CAMBIOS DE SABORES =================
			var ws2 = wb.Worksheets.Add("2. Evolución y Cambios");
			var r2 = RenderBrandHeader(
				ws2,
				$"EVOLUCIÓN DE COMPRA Y CAMBIOS EN SABORES — {f.vchNombre}",
				kpi?.vchTendenciaEtiqueta ?? f.vchTendenciaEtiqueta,
				data.EtiquetaPeriodo,
				totalCols: 8);

			RenderSectionTitle(ws2, r2++, "SERIE DE EVOLUCIÓN TEMPORAL", 5);
			RenderTableHeader(ws2, r2++, ["Periodo / Fecha", "Pedidos", "Unidades", "Litros (L)", "Importe ($)"]);
			foreach (var s in data.SerieEvolucion)
			{
				ws2.Cell(r2, 1).Value = s.vchEtiqueta;
				ws2.Cell(r2, 2).Value = s.iPedidosActual;
				SetUnits(ws2.Cell(r2, 3), s.dcUnidadesActual);
				SetLiters(ws2.Cell(r2, 4), s.dcLitrosActual);
				SetMoney(ws2.Cell(r2, 5), s.mImporteActual);
				StyleDataRow(ws2, r2, 5, r2 % 2 == 0);
				r2++;
			}

			r2 += 2;
			RenderSectionTitle(ws2, r2++, "DETECTOR DE CAMBIOS EN SABORES Y PRESENTACIONES (ACTUAL VS. PREVIO)", 8);
			var hdrCambios = r2;
			RenderTableHeader(ws2, r2++, ["Sabor", "Presentación", "Uds. Actual", "Uds. Previo", "Diferencia Uds.", "Litros Actual", "Importe Actual", "Diagnóstico"]);
			foreach (var c in data.CambiosProductos)
			{
				ws2.Cell(r2, 1).Value = c.vchSabor;
				ws2.Cell(r2, 1).Style.Font.SetBold();
				ws2.Cell(r2, 2).Value = c.vchPresentacion;
				SetUnits(ws2.Cell(r2, 3), c.dcUnidadesActual);
				SetUnits(ws2.Cell(r2, 4), c.dcUnidadesPrevio);
				SetUnits(ws2.Cell(r2, 5), c.dcDeltaUnidades);
				SetLiters(ws2.Cell(r2, 6), c.dcLitrosActual);
				SetMoney(ws2.Cell(r2, 7), c.mImporteActual);
				var diag = TraducirEstadoCambio(c);
				ws2.Cell(r2, 8).Value = diag;
				StyleDataRow(ws2, r2, 8, r2 % 2 == 0);
				ApplyCambioStyle(ws2.Cell(r2, 8), c.vchEstadoCambio);
				r2++;
			}
			if (r2 > hdrCambios + 1)
			{
				ws2.Range(hdrCambios, 1, r2 - 1, 8).SetAutoFilter();
			}
			FinalizeSheet(ws2, 8);

			// ================= HOJA 3: HISTORIAL Y PREFERENCIA DE SABORES =================
			var ws3 = wb.Worksheets.Add("3. Sabores e Historial");
			var r3 = RenderBrandHeader(
				ws3,
				$"PREFERENCIA DE SABORES E HISTORIAL DE PEDIDOS — {f.vchNombre}",
				$"Total histórico: {f.iPedidosHistoricosTotal} pedidos · {f.mVentaHistoricaTotal:$#,##0}",
				"Histórico del establecimiento",
				totalCols: 7);

			RenderSectionTitle(ws3, r3++, "RANKING HISTÓRICO DE SABORES Y PRESENTACIONES", 6);
			RenderTableHeader(ws3, r3++, ["Sabor", "Presentación", "Pedidos", "Unidades", "Litros (L)", "Importe ($)"]);
			foreach (var s in data.RankingSabores)
			{
				ws3.Cell(r3, 1).Value = s.vchSabor;
				ws3.Cell(r3, 1).Style.Font.SetBold();
				ws3.Cell(r3, 2).Value = s.vchPresentacion;
				ws3.Cell(r3, 3).Value = s.iConteo;
				SetUnits(ws3.Cell(r3, 4), s.dcUnidades);
				SetLiters(ws3.Cell(r3, 5), s.dcLitros);
				SetMoney(ws3.Cell(r3, 6), s.mImporte);
				StyleDataRow(ws3, r3, 6, r3 % 2 == 0);
				r3++;
			}

			r3 += 2;
			RenderSectionTitle(ws3, r3++, "HISTORIAL CRONOLÓGICO DE PEDIDOS", 7);
			var hdrPed = r3;
			RenderTableHeader(ws3, r3++, ["Folio", "Fecha", "Hora", "Repartidor", "Mercancía Surtida", "Litros (L)", "Importe ($)"]);
			foreach (var p in data.HistorialPedidos)
			{
				ws3.Cell(r3, 1).Value = $"#{p.iIdPedido}";
				ws3.Cell(r3, 2).Value = p.dtFecha.ToString("dd/MM/yyyy");
				ws3.Cell(r3, 3).Value = p.vchHora;
				ws3.Cell(r3, 4).Value = p.vchVendedor;
				ws3.Cell(r3, 5).Value = p.vchResumenProductos;
				SetLiters(ws3.Cell(r3, 6), p.dcLitros);
				SetMoney(ws3.Cell(r3, 7), p.mImporte);
				StyleDataRow(ws3, r3, 7, r3 % 2 == 0);
				r3++;
			}
			if (data.HistorialPedidos.Count > 0)
			{
				ws3.Cell(r3, 1).Value = "TOTAL";
				ws3.Cell(r3, 5).Value = $"{data.HistorialPedidos.Count} pedidos listados";
				SetLiters(ws3.Cell(r3, 6), data.HistorialPedidos.Sum(x => x.dcLitros));
				SetMoney(ws3.Cell(r3, 7), data.HistorialPedidos.Sum(x => x.mImporte));
				StyleTotalsRow(ws3, r3, 7);
				ws3.Range(hdrPed, 1, r3 - 1, 7).SetAutoFilter();
			}
			FinalizeSheet(ws3, 7, maxColWidth: 58);

			return ToBytes(wb);
		}

		/// <summary>Genera el libro Excel (.xlsx) del Directorio / Cartera General de Clientes con hoja de rescate comercial.</summary>
		public static byte[] BuildClientesGaleria(ClientesGaleriaReporteData data)
		{
			using var wb = new XLWorkbook();
			var res = data.Resumen;

			// ================= HOJA 1: DIRECTORIO DE CARTERA =================
			var ws1 = wb.Worksheets.Add("1. Cartera de Clientes");
			var r1 = RenderBrandHeader(
				ws1,
				"REPORTE EJECUTIVO DE CARTERA DE CLIENTES",
				data.ResumenFiltros,
				data.EtiquetaPeriodo,
				totalCols: 12);

			r1 = RenderKpiCards(ws1, r1, new[]
			{
				("CLIENTES EN REPORTE", $"{data.Clientes.Count}", $"De {res.iTotalCatalogo} en universo"),
				("VENTA DEL PERIODO", data.Clientes.Sum(x => x.mVentaPeriodo).ToString("$#,##0"), $"{data.Clientes.Sum(x => x.iPedidosPeriodo)} pedidos"),
				("VOLUMEN VENDIDO", $"{data.Clientes.Sum(x => x.dcLitrosPeriodo):N1} L", $"{data.Clientes.Sum(x => x.dcUnidadesPeriodo):N0} unidades"),
				("EN CRECIMIENTO", $"{res.iConteoCrecimiento}", "Subiendo compra >= +10%"),
				("BAJANDO CONSUMO", $"{res.iConteoBajando}", "Disminución <= -10%"),
				("EN RIESGO / INACTIVOS", $"{res.iConteoRiesgo}", $"Sin giro: {res.iConteoSinGiro}")
			}, colsPerCard: 2, totalCols: 12);

			r1++;
			var hdrRow = r1;
			RenderTableHeader(ws1, r1++, [
				"Código", "Establecimiento", "Encargado", "Giro Comercial", "Zona",
				"Teléfono", "Repartidor Titular", "Días Visita",
				"Compra Periodo ($)", "Litros (L)", "Tendencia", "Última Compra"
			]);

			foreach (var c in data.Clientes)
			{
				ws1.Cell(r1, 1).Value = c.vchCodigo;
				ws1.Cell(r1, 2).Value = c.vchNombre;
				ws1.Cell(r1, 2).Style.Font.SetBold();
				ws1.Cell(r1, 3).Value = c.vchContacto;
				ws1.Cell(r1, 4).Value = c.vchGiro;
				ws1.Cell(r1, 5).Value = c.vchZona;
				ws1.Cell(r1, 6).Value = c.vchTelefono;
				ws1.Cell(r1, 7).Value = c.vchVendedorTitular + (c.bClienteCompartido ? " *" : "");
				ws1.Cell(r1, 8).Value = c.vchDiasVisita;
				SetMoney(ws1.Cell(r1, 9), c.mVentaPeriodo);
				SetLiters(ws1.Cell(r1, 10), c.dcLitrosPeriodo);

				var tendTxt = c.bTienePeriodoPrevio
					? $"{(c.dcVariacionPct >= 0 ? "+" : "")}{c.dcVariacionPct:N1}% ({c.vchTendenciaEtiqueta})"
					: c.vchTendenciaEtiqueta;
				ws1.Cell(r1, 11).Value = tendTxt;

				ws1.Cell(r1, 12).Value = c.dtUltimaCompra.Year > 1901
					? $"{c.dtUltimaCompra:dd/MM/yyyy} ({c.mUltimaCompra:$#,##0} · {c.iDiasSinComprar}d)"
					: "Sin compras";

				StyleDataRow(ws1, r1, 12, r1 % 2 == 0);
				ApplyTendenciaCell(ws1.Cell(r1, 11), c.vchTendenciaClave);
				r1++;
			}

			if (data.Clientes.Count > 0)
			{
				ws1.Cell(r1, 1).Value = "TOTAL";
				ws1.Cell(r1, 2).Value = $"{data.Clientes.Count} establecimientos";
				SetMoney(ws1.Cell(r1, 9), data.Clientes.Sum(x => x.mVentaPeriodo));
				SetLiters(ws1.Cell(r1, 10), data.Clientes.Sum(x => x.dcLitrosPeriodo));
				StyleTotalsRow(ws1, r1, 12);
				ws1.Range(hdrRow, 1, r1 - 1, 12).SetAutoFilter();
			}
			ws1.SheetView.FreezeRows(hdrRow);
			FinalizeSheet(ws1, 12, maxColWidth: 38);

			// ================= HOJA 2: ATENCIÓN PRIORITARIA (RIESGO Y CAÍDA) =================
			var alertas = data.Clientes
				.Where(c => c.vchTendenciaClave is "RIESGO" or "BAJANDO")
				.OrderByDescending(c => c.mVentaAnterior)
				.ThenByDescending(c => c.iDiasSinComprar)
				.ToList();

			var ws2 = wb.Worksheets.Add("2. Atención y Rescate");
			var r2 = RenderBrandHeader(
				ws2,
				"CLIENTES PARA SEGUIMIENTO PRIORITARIO (EN RIESGO O BAJANDO CONSUMO)",
				$"{alertas.Count} establecimientos detectados para acción comercial en ruta",
				data.EtiquetaPeriodo,
				totalCols: 10);

			var hdr2 = r2;
			RenderTableHeader(ws2, r2++, [
				"Prioridad", "Establecimiento", "Teléfono", "Zona y Dirección",
				"Repartidor", "Días Visita", "Compra Previa ($)", "Compra Actual ($)",
				"Días sin Comprar", "Diagnóstico"
			]);

			var idx = 1;
			foreach (var c in alertas)
			{
				ws2.Cell(r2, 1).Value = $"#{idx++}";
				ws2.Cell(r2, 2).Value = c.vchNombre;
				ws2.Cell(r2, 2).Style.Font.SetBold();
				ws2.Cell(r2, 3).Value = c.vchTelefono;
				ws2.Cell(r2, 4).Value = $"{c.vchZona} · {c.vchDireccion}";
				ws2.Cell(r2, 5).Value = c.vchVendedorTitular;
				ws2.Cell(r2, 6).Value = c.vchDiasVisita;
				SetMoney(ws2.Cell(r2, 7), c.mVentaAnterior);
				SetMoney(ws2.Cell(r2, 8), c.mVentaPeriodo);
				ws2.Cell(r2, 9).Value = c.iDiasSinComprar >= 0 ? c.iDiasSinComprar : 0;
				ws2.Cell(r2, 10).Value = c.vchTendenciaEtiqueta;
				StyleDataRow(ws2, r2, 10, r2 % 2 == 0);
				ApplyTendenciaCell(ws2.Cell(r2, 10), c.vchTendenciaClave);
				r2++;
			}
			if (alertas.Count > 0) ws2.Range(hdr2, 1, r2 - 1, 10).SetAutoFilter();
			FinalizeSheet(ws2, 10, maxColWidth: 42);

			return ToBytes(wb);
		}

		/// <summary>Genera el libro Excel (.xlsx) de Detalle de Distribuidor, Hoja de Ruta #1..#N y Cartera.</summary>
		public static byte[] BuildDistribuidorDetalle(DistribuidorDetalleReporteData data)
		{
			using var wb = new XLWorkbook();
			var p = data.Perfil;

			// Hoja 1: Resumen y Sabores
			var ws1 = wb.Worksheets.Add("1. Desempeño y Sabores");
			var r1 = RenderBrandHeader(
				ws1,
				$"REPORTE DE DISTRIBUIDOR: {p.vchNombre.ToUpperInvariant()}",
				$"Rol: {p.vchRol} · Zonas activas: {p.vchZona}",
				data.EtiquetaPeriodo,
				totalCols: 6);

			r1 = RenderKpiCards(ws1, r1, new[]
			{
				("VENTA NETA", p.mVentaNeta.ToString("$#,##0"), $"{(p.dcVariacionPct >= 0 ? "+" : "")}{p.dcVariacionPct:N1}% vs. previo ({p.mVentaAnterior:$#,##0})"),
				("VOLUMEN VENDIDO", $"{p.dcLitros:N1} L", $"{p.dcUnidades:N0} unidades"),
				("PEDIDOS Y TICKET", $"{p.iPedidos} pedidos", $"Ticket prom.: {p.mTicketPromedio:$#,##0}"),
				("COBERTURA CARTERA", $"{p.dcCoberturaPct:N1}% cobertura", $"{p.iClientesAtendidos} de {p.iClientesAsignados} clientes"),
				("CLIENTES EN RIESGO", $"{p.iClientesEnRiesgo}", "Más de 21 días sin compra"),
				("META SEMANAL", p.mMetaSemanal > 0 ? p.mMetaSemanal.ToString("$#,##0") : "No configurada", $"{data.Sabores.Count} presentaciones vendidas")
			});

			r1++;
			RenderSectionTitle(ws1, r1++, "SABORES Y PRESENTACIONES VENDIDAS", 6);
			RenderTableHeader(ws1, r1++, ["Sabor", "Presentación", "Pedidos", "Unidades", "Litros (L)", "Importe ($)"]);
			foreach (var s in data.Sabores)
			{
				ws1.Cell(r1, 1).Value = s.vchSabor;
				ws1.Cell(r1, 1).Style.Font.SetBold();
				ws1.Cell(r1, 2).Value = s.vchPresentacion;
				ws1.Cell(r1, 3).Value = s.iPedidos;
				SetUnits(ws1.Cell(r1, 4), s.dcUnidades);
				SetLiters(ws1.Cell(r1, 5), s.dcLitros);
				SetMoney(ws1.Cell(r1, 6), s.mVentaNeta);
				StyleDataRow(ws1, r1, 6, r1 % 2 == 0);
				r1++;
			}
			if (data.Sabores.Count > 0)
			{
				ws1.Cell(r1, 1).Value = "TOTAL";
				SetUnits(ws1.Cell(r1, 4), data.Sabores.Sum(x => x.dcUnidades));
				SetLiters(ws1.Cell(r1, 5), data.Sabores.Sum(x => x.dcLitros));
				SetMoney(ws1.Cell(r1, 6), data.Sabores.Sum(x => x.mVentaNeta));
				StyleTotalsRow(ws1, r1, 6);
			}
			FinalizeSheet(ws1, 6);

			// Hoja 2: Hoja de Ruta Secuencial #1..#N
			var ws2 = wb.Worksheets.Add("2. Hoja de Ruta 1..N");
			var r2 = RenderBrandHeader(
				ws2,
				$"HOJA DE RUTA SECUENCIAL — {p.vchNombre.ToUpperInvariant()}",
				string.IsNullOrWhiteSpace(data.EtiquetaRutaActiva) ? "Itinerario operativo" : data.EtiquetaRutaActiva,
				data.EtiquetaPeriodo,
				totalCols: 9);

			var hdr2 = r2;
			RenderTableHeader(ws2, r2++, [
				"# Orden", "Código", "Establecimiento", "Encargado", "Teléfono",
				"Zona y Dirección", "Horario Habitual", "Último Pedido", "Estado"
			]);
			foreach (var stop in data.Itinerario)
			{
				ws2.Cell(r2, 1).Value = stop.iOrden;
				ws2.Cell(r2, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center).Font.SetBold();
				ws2.Cell(r2, 2).Value = stop.vchCodigoCliente;
				ws2.Cell(r2, 3).Value = stop.vchCliente;
				ws2.Cell(r2, 3).Style.Font.SetBold();
				ws2.Cell(r2, 4).Value = stop.vchEncargado;
				ws2.Cell(r2, 5).Value = stop.vchTelefono;
				ws2.Cell(r2, 6).Value = $"{stop.vchZona} · {stop.vchDireccion}";
				ws2.Cell(r2, 7).Value = stop.vchHorarioHabitual;
				ws2.Cell(r2, 8).Value = stop.dtUltimoPedido.Year > 1901
					? $"{stop.dtUltimoPedido:dd/MM/yyyy} ({stop.mUltimoPedido:$#,##0})"
					: "Sin compras";
				ws2.Cell(r2, 9).Value = stop.vchEstadoCliente;
				StyleDataRow(ws2, r2, 9, r2 % 2 == 0);
				r2++;
			}
			if (data.Itinerario.Count > 0) ws2.Range(hdr2, 1, r2 - 1, 9).SetAutoFilter();
			FinalizeSheet(ws2, 9, maxColWidth: 42);

			// Hoja 3: Cartera Completa del Distribuidor
			var ws3 = wb.Worksheets.Add("3. Cartera Asignada");
			var r3 = RenderBrandHeader(
				ws3,
				$"CARTERA COMPLETA DE CLIENTES — {p.vchNombre.ToUpperInvariant()}",
				$"{data.Cartera.Count} clientes asignados",
				data.EtiquetaPeriodo,
				totalCols: 9);

			var hdr3 = r3;
			RenderTableHeader(ws3, r3++, [
				"Código", "Cliente", "Giro", "Zona", "Días Ruta",
				"Pedidos", "Litros (L)", "Compra Periodo ($)", "Estado"
			]);
			foreach (var c in data.Cartera)
			{
				ws3.Cell(r3, 1).Value = c.vchCodigo;
				ws3.Cell(r3, 2).Value = c.vchCliente;
				ws3.Cell(r3, 2).Style.Font.SetBold();
				ws3.Cell(r3, 3).Value = c.vchGiro;
				ws3.Cell(r3, 4).Value = c.vchZona;
				ws3.Cell(r3, 5).Value = c.vchDiasHabituales;
				ws3.Cell(r3, 6).Value = c.iPedidosPeriodo;
				SetLiters(ws3.Cell(r3, 7), c.dcLitrosPeriodo);
				SetMoney(ws3.Cell(r3, 8), c.mTotalCompradoPeriodo);
				ws3.Cell(r3, 9).Value = c.vchEstadoCliente;
				StyleDataRow(ws3, r3, 9, r3 % 2 == 0);
				r3++;
			}
			if (data.Cartera.Count > 0)
			{
				ws3.Cell(r3, 1).Value = "TOTAL";
				ws3.Cell(r3, 6).Value = data.Cartera.Sum(x => x.iPedidosPeriodo);
				SetLiters(ws3.Cell(r3, 7), data.Cartera.Sum(x => x.dcLitrosPeriodo));
				SetMoney(ws3.Cell(r3, 8), data.Cartera.Sum(x => x.mTotalCompradoPeriodo));
				StyleTotalsRow(ws3, r3, 9);
				ws3.Range(hdr3, 1, r3 - 1, 9).SetAutoFilter();
			}
			FinalizeSheet(ws3, 9, maxColWidth: 38);

			return ToBytes(wb);
		}

		/// <summary>Genera el libro Excel (.xlsx) del Directorio Comparativo de Distribuidores y Rutas.</summary>
		public static byte[] BuildDistribuidoresResumen(DistribuidoresResumenReporteData data)
		{
			using var wb = new XLWorkbook();
			var ws = wb.Worksheets.Add("Distribuidores y Rutas");
			var r = RenderBrandHeader(
				ws,
				"CONSOLIDADO OPERATIVO DE DISTRIBUIDORES Y RUTAS",
				$"{data.Distribuidores.Count} distribuidores activos en campo",
				data.EtiquetaPeriodo,
				totalCols: 10);

			r = RenderKpiCards(ws, r, new[]
			{
				("VENTA TOTAL EQUIPO", data.Distribuidores.Sum(x => x.mVentaNeta).ToString("$#,##0"), $"{data.Distribuidores.Sum(x => x.iTotalPedidos)} pedidos"),
				("LITROS VENDIDOS", $"{data.Distribuidores.Sum(x => x.dcLitrosVendidos):N1} L", $"{data.Distribuidores.Sum(x => x.dcUnidadesVendidas):N0} unidades"),
				("DISTRIBUIDORES", $"{data.Distribuidores.Count}", $"{data.Distribuidores.Sum(x => x.iRutasAsignadas)} rutas habituales")
			}, colsPerCard: 3, totalCols: 9);

			r++;
			var hdr = r;
			RenderTableHeader(ws, r++, [
				"Distribuidor", "Rol", "Zonas Atendidas", "Rutas (Zona×Día)",
				"Cartera Titular", "Cobertura %", "Pedidos", "Ticket Prom.", "Litros (L)", "Venta Neta ($)"
			]);

			foreach (var d in data.Distribuidores)
			{
				ws.Cell(r, 1).Value = d.vchNombre;
				ws.Cell(r, 1).Style.Font.SetBold();
				ws.Cell(r, 2).Value = d.vchRol;
				ws.Cell(r, 3).Value = d.vchZonas;
				ws.Cell(r, 4).Value = d.iRutasAsignadas;
				ws.Cell(r, 5).Value = $"{d.iClientesVisitadosPeriodo} / {d.iClientesAsignados}";
				ws.Cell(r, 6).Value = (double)(d.dcCoberturaCarteraPct / 100m);
				ws.Cell(r, 6).Style.NumberFormat.Format = "0.0%";
				ws.Cell(r, 7).Value = d.iTotalPedidos;
				SetMoney(ws.Cell(r, 8), d.mTicketPromedio);
				SetLiters(ws.Cell(r, 9), d.dcLitrosVendidos);
				SetMoney(ws.Cell(r, 10), d.mVentaNeta);
				StyleDataRow(ws, r, 10, r % 2 == 0);
				r++;
			}

			if (data.Distribuidores.Count > 0)
			{
				ws.Cell(r, 1).Value = "TOTAL EQUIPO";
				ws.Cell(r, 4).Value = data.Distribuidores.Sum(x => x.iRutasAsignadas);
				ws.Cell(r, 7).Value = data.Distribuidores.Sum(x => x.iTotalPedidos);
				SetLiters(ws.Cell(r, 9), data.Distribuidores.Sum(x => x.dcLitrosVendidos));
				SetMoney(ws.Cell(r, 10), data.Distribuidores.Sum(x => x.mVentaNeta));
				StyleTotalsRow(ws, r, 10);
				ws.Range(hdr, 1, r - 1, 10).SetAutoFilter();
			}
			FinalizeSheet(ws, 10, maxColWidth: 40);

			return ToBytes(wb);
		}

		/// <summary>Genera el libro Excel (.xlsx) del Reporte Ejecutivo General del Dashboard de Inteligencia Comercial.</summary>
		public static byte[] BuildDashboardEjecutivo(DashboardEjecutivoReporteData data)
		{
			using var wb = new XLWorkbook();

			// Hoja 1: Estado General y Serie
			var ws1 = wb.Worksheets.Add("1. Estado General");
			var r1 = RenderBrandHeader(
				ws1,
				"REPORTE EJECUTIVO — INTELIGENCIA COMERCIAL",
				"Resumen integral de ventas, evolución diaria, mezcla de sabores, rutas y cartera",
				data.EtiquetaPeriodo,
				totalCols: 6);

			var kpis = data.EstadoGeneral.Where(x => x.vchTipoRegistro == "KPI").ToList();
			if (kpis.Count > 0)
			{
				RenderSectionTitle(ws1, r1++, "INDICADORES CLAVE DEL PERIODO", 4);
				RenderTableHeader(ws1, r1++, ["Indicador", "Valor Principal", "Variación %", "Detalle"]);
				foreach (var k in kpis)
				{
					ws1.Cell(r1, 1).Value = k.vchEtiqueta;
					ws1.Cell(r1, 1).Style.Font.SetBold();
					ws1.Cell(r1, 2).Value = k.mValor != 0 ? k.mValor.ToString("$#,##0") : (k.dcValor != 0 ? k.dcValor.ToString("N1") : k.iEntero.ToString("N0"));
					ws1.Cell(r1, 3).Value = (double)(k.dcVariacionPct / 100m);
					ws1.Cell(r1, 3).Style.NumberFormat.Format = "+0.0%;-0.0%;0.0%";
					ws1.Cell(r1, 4).Value = k.vchSubtitulo;
					StyleDataRow(ws1, r1, 4, r1 % 2 == 0);
					r1++;
				}
			}

			var serie = data.EstadoGeneral.Where(x => x.vchTipoRegistro == "SERIE").ToList();
			if (serie.Count > 0)
			{
				r1 += 2;
				RenderSectionTitle(ws1, r1++, "EVOLUCIÓN DE VENTAS DÍA POR DÍA", 3);
				RenderTableHeader(ws1, r1++, ["Fecha", "Pedidos / Unidades", "Venta ($)"]);
				foreach (var s in serie)
				{
					ws1.Cell(r1, 1).Value = s.vchEtiqueta;
					ws1.Cell(r1, 2).Value = s.iEntero > 0 ? s.iEntero : (double)s.dcValor;
					SetMoney(ws1.Cell(r1, 3), s.mValor);
					StyleDataRow(ws1, r1, 3, r1 % 2 == 0);
					r1++;
				}
			}
			FinalizeSheet(ws1, 6);

			// Hoja 2: Sabores y Presentaciones
			var ws2 = wb.Worksheets.Add("2. Sabores y Mercado");
			var r2 = RenderBrandHeader(ws2, "ANÁLISIS DE SABORES Y PRESENTACIONES", "Mezcla comercial del periodo", data.EtiquetaPeriodo, 4);
			var sabores = data.Mercado.Where(x => x.vchTipoRegistro == "SABOR").OrderByDescending(x => x.mVenta).ToList();
			RenderTableHeader(ws2, r2++, ["Sabor", "Presentación", "Unidades Vendidas", "Importe ($)"]);
			foreach (var s in sabores)
			{
				ws2.Cell(r2, 1).Value = s.vchSabor;
				ws2.Cell(r2, 1).Style.Font.SetBold();
				ws2.Cell(r2, 2).Value = s.vchPresentacion;
				SetUnits(ws2.Cell(r2, 3), s.dcLitros);
				SetMoney(ws2.Cell(r2, 4), s.mVenta);
				StyleDataRow(ws2, r2, 4, r2 % 2 == 0);
				r2++;
			}
			if (sabores.Count > 0)
			{
				ws2.Cell(r2, 1).Value = "TOTAL";
				SetUnits(ws2.Cell(r2, 3), sabores.Sum(x => x.dcLitros));
				SetMoney(ws2.Cell(r2, 4), sabores.Sum(x => x.mVenta));
				StyleTotalsRow(ws2, r2, 4);
			}
			FinalizeSheet(ws2, 4);

			// Hoja 3: Desempeño Vendedores y Clientes Pareto
			var ws3 = wb.Worksheets.Add("3. Rutas y Top Clientes");
			var r3 = RenderBrandHeader(ws3, "DESEMPEÑO POR DISTRIBUIDOR Y TOP CLIENTES PARETO", "Productividad comercial en campo", data.EtiquetaPeriodo, 6);
			var vendedores = data.Desempeno.Where(x => x.vchTipoRegistro == "VENDEDOR").OrderByDescending(x => x.mVenta).ToList();
			RenderSectionTitle(ws3, r3++, "RANKING DE DISTRIBUIDORES", 6);
			RenderTableHeader(ws3, r3++, ["Distribuidor", "Pedidos", "Clientes Visitados", "Efectividad %", "Ticket Prom.", "Venta ($)"]);
			foreach (var v in vendedores)
			{
				ws3.Cell(r3, 1).Value = v.vchVendedor;
				ws3.Cell(r3, 1).Style.Font.SetBold();
				ws3.Cell(r3, 2).Value = v.iPedidos;
				ws3.Cell(r3, 3).Value = v.iClientesVisitados;
				ws3.Cell(r3, 4).Value = (double)(v.dcEfectividadPct / 100m);
				ws3.Cell(r3, 4).Style.NumberFormat.Format = "0.0%";
				SetMoney(ws3.Cell(r3, 5), v.mTicketPromedio);
				SetMoney(ws3.Cell(r3, 6), v.mVenta);
				StyleDataRow(ws3, r3, 6, r3 % 2 == 0);
				r3++;
			}

			var pareto = data.Clientes.Where(x => x.vchTipoRegistro == "PARETO").ToList();
			if (pareto.Count > 0)
			{
				r3 += 2;
				RenderSectionTitle(ws3, r3++, "TOP 20 CLIENTES PARETO DEL PERIODO", 6);
				RenderTableHeader(ws3, r3++, ["Cliente", "Giro", "Zona", "Repartidor", "% Participación", "Compra ($)"]);
				foreach (var c in pareto)
				{
					ws3.Cell(r3, 1).Value = c.vchEtiqueta;
					ws3.Cell(r3, 1).Style.Font.SetBold();
					ws3.Cell(r3, 2).Value = c.vchSegmento;
					ws3.Cell(r3, 3).Value = c.vchZona;
					ws3.Cell(r3, 4).Value = c.vchVendedor;
					ws3.Cell(r3, 5).Value = (double)(c.dcValor / 100m);
					ws3.Cell(r3, 5).Style.NumberFormat.Format = "0.0%";
					SetMoney(ws3.Cell(r3, 6), c.mValor);
					StyleDataRow(ws3, r3, 6, r3 % 2 == 0);
					r3++;
				}
			}
			FinalizeSheet(ws3, 6);

			return ToBytes(wb);
		}

		// =====================================================================
		// Helpers de Diseño Visual Ejecutivo para Excel
		// =====================================================================
		private static int RenderBrandHeader(IXLWorksheet ws, string titulo, string subtitulo, string periodo, int totalCols)
		{
			ws.Style.Font.FontName = "Segoe UI";
			ws.Style.Font.FontSize = 10;
			ws.ShowGridLines = false;

			var r1 = ws.Range(1, 1, 1, totalCols);
			r1.Merge().Value = "AGUAS FRESCAS EL MIRADOR®  ·  SANTIAGO PAPASQUIARO  ·  BACKOFFICE COMERCIAL";
			r1.Style.Fill.SetBackgroundColor(InkColor)
				.Font.SetFontColor(OrangeColor)
				.Font.SetBold()
				.Font.SetFontSize(9.5)
				.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
			ws.Row(1).Height = 22;

			var r2 = ws.Range(2, 1, 2, totalCols);
			r2.Merge().Value = titulo;
			r2.Style.Fill.SetBackgroundColor(InkColor)
				.Font.SetFontColor(XLColor.White)
				.Font.SetBold()
				.Font.SetFontSize(15)
				.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
			ws.Row(2).Height = 28;

			var r3 = ws.Range(3, 1, 3, totalCols);
			r3.Merge().Value = $"{subtitulo}   |   Periodo: {periodo}   |   Generado: {DateTime.Now:dd/MM/yyyy HH:mm}";
			r3.Style.Fill.SetBackgroundColor(OrangeColor)
				.Font.SetFontColor(XLColor.White)
				.Font.SetBold()
				.Font.SetFontSize(9.5)
				.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
			ws.Row(3).Height = 20;

			return 5;
		}

		private static int RenderKpiCards(
			IXLWorksheet ws,
			int startRow,
			IReadOnlyList<(string Label, string Value, string Sub)> kpis,
			int colsPerCard = 2,
			int totalCols = 6)
		{
			var cardsPerRow = Math.Max(1, totalCols / colsPerCard);
			var row = startRow;

			for (var i = 0; i < kpis.Count; i += cardsPerRow)
			{
				var slice = kpis.Skip(i).Take(cardsPerRow).ToList();
				for (var j = 0; j < slice.Count; j++)
				{
					var c1 = (j * colsPerCard) + 1;
					var c2 = Math.Min(totalCols, c1 + colsPerCard - 1);

					var lblRange = ws.Range(row, c1, row, c2);
					lblRange.Merge().Value = slice[j].Label;
					lblRange.Style.Font.SetFontSize(8.5).Font.SetBold().Font.SetFontColor(MutedTextColor)
						.Fill.SetBackgroundColor(OrangeSoftColor);

					var valRange = ws.Range(row + 1, c1, row + 1, c2);
					valRange.Merge().Value = slice[j].Value;
					valRange.Style.Font.SetFontSize(14).Font.SetBold().Font.SetFontColor(InkColor)
						.Fill.SetBackgroundColor(XLColor.White);

					var subRange = ws.Range(row + 2, c1, row + 2, c2);
					subRange.Merge().Value = slice[j].Sub;
					subRange.Style.Font.SetFontSize(8.5).Font.SetFontColor(MutedTextColor)
						.Fill.SetBackgroundColor(XLColor.White);

					var box = ws.Range(row, c1, row + 2, c2);
					box.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(OrangeColor);
				}

				ws.Row(row).Height = 16;
				ws.Row(row + 1).Height = 23;
				ws.Row(row + 2).Height = 17;
				row += 4;
			}

			return row;
		}

		private static void RenderSectionTitle(IXLWorksheet ws, int row, string title, int totalCols)
		{
			var rng = ws.Range(row, 1, row, totalCols);
			rng.Merge().Value = title;
			rng.Style.Font.SetBold().Font.SetFontSize(10.5).Font.SetFontColor(InkColor)
				.Fill.SetBackgroundColor(OrangeSoftColor)
				.Border.SetBottomBorder(XLBorderStyleValues.Medium)
				.Border.SetBottomBorderColor(OrangeColor)
				.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
			ws.Row(row).Height = 22;
		}

		private static void RenderTableHeader(IXLWorksheet ws, int row, IReadOnlyList<string> headers)
		{
			for (var i = 0; i < headers.Count; i++)
			{
				var cell = ws.Cell(row, i + 1);
				cell.Value = headers[i];
				cell.Style.Fill.SetBackgroundColor(InkColor)
					.Font.SetFontColor(XLColor.White)
					.Font.SetBold()
					.Font.SetFontSize(9.5)
					.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
			}
			ws.Row(row).Height = 22;
		}

		private static void StyleDataRow(IXLWorksheet ws, int row, int cols, bool alt)
		{
			var rng = ws.Range(row, 1, row, cols);
			rng.Style.Fill.SetBackgroundColor(alt ? CreamBgColor : XLColor.White)
				.Border.SetBottomBorder(XLBorderStyleValues.Thin)
				.Border.SetBottomBorderColor(BorderColor)
				.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
			ws.Row(row).Height = 19;
		}

		private static void StyleTotalsRow(IXLWorksheet ws, int row, int cols)
		{
			var rng = ws.Range(row, 1, row, cols);
			rng.Style.Fill.SetBackgroundColor(OrangeSoftColor)
				.Font.SetBold()
				.Font.SetFontColor(InkColor)
				.Border.SetTopBorder(XLBorderStyleValues.Medium)
				.Border.SetTopBorderColor(OrangeColor)
				.Border.SetBottomBorder(XLBorderStyleValues.Double)
				.Border.SetBottomBorderColor(InkColor);
			ws.Row(row).Height = 22;
		}

		private static void SetMoney(IXLCell cell, decimal val)
		{
			cell.Value = val;
			cell.Style.NumberFormat.Format = "$#,##0.00";
		}

		private static void SetLiters(IXLCell cell, decimal val)
		{
			cell.Value = val;
			cell.Style.NumberFormat.Format = "#,##0.0 \"L\"";
		}

		private static void SetUnits(IXLCell cell, decimal val)
		{
			cell.Value = val;
			cell.Style.NumberFormat.Format = "#,##0";
		}

		private static void ApplyPill(IXLCell cell, XLColor bg, XLColor fg)
		{
			cell.Style.Fill.SetBackgroundColor(bg).Font.SetFontColor(fg).Font.SetBold();
		}

		private static void ApplyTendenciaCell(IXLCell cell, string clave)
		{
			switch (clave)
			{
				case "CRECIMIENTO":
					ApplyPill(cell, GreenBg, GreenFg);
					break;
				case "BAJANDO":
					ApplyPill(cell, AmberBg, AmberFg);
					break;
				case "RIESGO":
					ApplyPill(cell, RubyBg, RubyFg);
					break;
				case "ESTABLE":
				case "NUEVO":
					ApplyPill(cell, BlueBg, BlueFg);
					break;
			}
		}

		private static void ApplyCambioStyle(IXLCell cell, string estado)
		{
			switch (estado)
			{
				case "DEJO_DE_PEDIR":
					ApplyPill(cell, RubyBg, RubyFg);
					break;
				case "BAJO":
					ApplyPill(cell, AmberBg, AmberFg);
					break;
				case "SUBIO":
					ApplyPill(cell, GreenBg, GreenFg);
					break;
				case "NUEVO_SABOR":
					ApplyPill(cell, BlueBg, BlueFg);
					break;
			}
		}

		private static string TraducirEstadoCambio(ClienteEvolucionRow c) => c.vchEstadoCambio switch
		{
			"DEJO_DE_PEDIR" => "Dejó de pedir",
			"BAJO" => c.bTienePeriodoPrevio ? $"Bajó ({c.dcVariacionPct:N1}%)" : "Bajó",
			"SUBIO" => c.bTienePeriodoPrevio ? $"Subió (+{c.dcVariacionPct:N1}%)" : "Subió",
			"NUEVO_SABOR" => "Nuevo sabor",
			"IGUAL" => "Consumo igual",
			_ => "Activo"
		};

		private static void FinalizeSheet(IXLWorksheet ws, int totalCols, double maxColWidth = 34)
		{
			ws.Columns(1, totalCols).AdjustToContents();
			for (var c = 1; c <= totalCols; c++)
			{
				var col = ws.Column(c);
				if (col.Width < 11) col.Width = 11;
				if (col.Width > maxColWidth) col.Width = maxColWidth;
			}
		}

		private static byte[] ToBytes(XLWorkbook wb)
		{
			using var ms = new MemoryStream();
			wb.SaveAs(ms);
			return ms.ToArray();
		}
	}
}
