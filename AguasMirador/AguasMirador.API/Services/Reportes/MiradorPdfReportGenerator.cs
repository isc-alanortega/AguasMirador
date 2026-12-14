using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.API.Services.Reportes
{
	/// <summary>
	/// Generador de documentos PDF editoriales con identidad visual Aguas Frescas El Mirador® (QuestPDF).
	/// </summary>
	public static class MiradorPdfReportGenerator
	{
		private const string InkHex = "#121212";
		private const string OrangeHex = "#F27A1A";
		private const string OrangeDeepHex = "#C45500";
		private const string OrangeSoftHex = "#FFF3E6";
		private const string CreamHex = "#FFFDF9";
		private const string BorderHex = "#E6DFD5";
		private const string MutedHex = "#5C5C5C";
		private const string GreenHex = "#3F7A1A";
		private const string GreenBgHex = "#EAF7E4";
		private const string RubyHex = "#B8293A";
		private const string RubyBgHex = "#FCEBED";
		private const string AmberHex = "#B45309";
		private const string AmberBgHex = "#FEF5E2";
		private const string BlueHex = "#0369A1";
		private const string BlueBgHex = "#E8F4FC";

		private static readonly byte[]? CachedLogoBytes;

		static MiradorPdfReportGenerator()
		{
			QuestPDF.Settings.License = LicenseType.Community;
			var path = Path.Combine(AppContext.BaseDirectory, "Assets", "logo-el-mirador.png");
			if (File.Exists(path))
			{
				CachedLogoBytes = File.ReadAllBytes(path);
			}
		}

		/// <summary>Genera el PDF ejecutivo del Expediente Individual de un Cliente.</summary>
		public static byte[] BuildClienteExpediente(ClienteExpedienteReporteData data)
		{
			var f = data.Ficha;
			var tendTxt = f.bTienePeriodoPrevio
				? $"{(f.dcVariacionPct >= 0 ? "+" : "")}{f.dcVariacionPct:N1}% ({f.vchTendenciaEtiqueta})"
				: f.vchTendenciaEtiqueta;

			return Document.Create(container =>
			{
				container.Page(page =>
				{
					ConfigurePage(page);
					page.Header().Element(c => RenderHeader(
						c,
						$"Expediente Comercial: {f.vchNombre}",
						$"Código {f.vchCodigo} · Giro: {f.vchGiro} · Zona: {f.vchZona}",
						data.EtiquetaPeriodo));

					page.Content().PaddingVertical(10).Column(col =>
					{
						col.Spacing(12);

						// 1. KPIs del cliente
						col.Item().Element(c => RenderKpiRow(c, new[]
						{
							("COMPRA PERIODO", f.mVentaPeriodo.ToString("$#,##0"), tendTxt),
							("LITROS / UNIDADES", $"{f.dcLitrosPeriodo:N1} L", $"{f.dcUnidadesPeriodo:N0} presentaciones"),
							("PEDIDOS Y TICKET", $"{f.iPedidosPeriodo} pedidos", $"Ticket prom.: {f.mTicketPromedio:$#,##0}"),
							("CICLO RECOMPRA", f.iCicloRecompraDias > 0 ? $"~{f.iCicloRecompraDias} días" : "En formación",
								f.iDiasSinComprar >= 0 ? $"Última hace {f.iDiasSinComprar}d" : "Sin compras")
						}));

						// 2. Ficha general y logística
						col.Item().Border(1).BorderColor(BorderHex).Background(CreamHex).Padding(10).Column(box =>
						{
							box.Spacing(6);
							box.Item().Text("FICHA COMERCIAL Y LOGÍSTICA DE ATENCIÓN").FontSize(9).Bold().FontColor(OrangeDeepHex);
							box.Item().Row(row =>
							{
								row.RelativeItem().Column(left =>
								{
									left.Spacing(3);
									RenderField(left, "Encargado / Contacto", string.IsNullOrWhiteSpace(f.vchContacto) ? "No especificado" : f.vchContacto);
									RenderField(left, "Teléfono", string.IsNullOrWhiteSpace(f.vchTelefono) ? "Sin teléfono" : f.vchTelefono);
									RenderField(left, "Dirección", string.Join(", ", new[] { f.vchDireccion, f.vchColonia, f.vchCiudad }.Where(s => !string.IsNullOrWhiteSpace(s))));
								});
								row.ConstantItem(14);
								row.RelativeItem().Column(right =>
								{
									right.Spacing(3);
									RenderField(right, "Repartidor Titular", f.vchVendedorTitular + (f.bClienteCompartido ? " (Compartido)" : ""));
									RenderField(right, "Días Habituales de Visita", f.vchDiasVisita);
									RenderField(right, "Visitas / GPS",
										$"{f.iVisitasConVentaHist}/{f.iVisitasTotalesHist} efectivas ({f.dcEfectividadVisitasHistPct:N1}%) · " +
										(f.bTieneGps ? $"GPS {f.dcLatitud:F5}, {f.dcLongitud:F5}" : "Sin GPS"));
								});
							});
						});

						// 3. Serie de evolución si tiene puntos
						if (data.SerieEvolucion.Count > 0)
						{
							var maxMonto = Math.Max(1m, data.SerieEvolucion.Max(x => x.mImporteActual));
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, "EVOLUCIÓN DE COMPRAS EN EL PERIODO");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.ConstantColumn(85);
										cd.RelativeColumn();
										cd.ConstantColumn(55);
										cd.ConstantColumn(65);
										cd.ConstantColumn(75);
									});
									RenderPdfTableHeader(t, ["Periodo", "Tendencia visual", "Pedidos", "Litros", "Importe"]);
									var idx = 0;
									foreach (var s in data.SerieEvolucion.Take(16))
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										var pct = (float)Math.Clamp((double)(s.mImporteActual / maxMonto), 0.04, 1.0);
										BodyCell(t, bg).Text(s.vchEtiqueta).Bold();
										BodyCell(t, bg).AlignMiddle().Row(bar =>
										{
											bar.RelativeItem(pct).Height(7).Background(OrangeHex);
											if (pct < 0.99f) bar.RelativeItem(1f - pct).Height(7).Background(OrangeSoftHex);
										});
										BodyCell(t, bg).AlignRight().Text($"{s.iPedidosActual}");
										BodyCell(t, bg).AlignRight().Text($"{s.dcLitrosActual:N1} L");
										BodyCell(t, bg).AlignRight().Text($"{s.mImporteActual:$#,##0}").Bold();
									}
								});
							});
						}

						// 4. Cambios en sabores y presentaciones
						if (data.CambiosProductos.Count > 0)
						{
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, "CAMBIOS EN SABORES Y PRESENTACIONES (ACTUAL VS. PREVIO)");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.RelativeColumn(2.2f);
										cd.ConstantColumn(65);
										cd.ConstantColumn(60);
										cd.ConstantColumn(60);
										cd.ConstantColumn(65);
										cd.ConstantColumn(75);
										cd.ConstantColumn(95);
									});
									RenderPdfTableHeader(t, ["Sabor", "Tamaño", "Uds. Act.", "Uds. Prev.", "Litros", "Importe", "Diagnóstico"]);
									var idx = 0;
									foreach (var c in data.CambiosProductos)
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										BodyCell(t, bg).Text(c.vchSabor).Bold();
										BodyCell(t, bg).Text(c.vchPresentacion);
										BodyCell(t, bg).AlignRight().Text($"{c.dcUnidadesActual:N0}");
										BodyCell(t, bg).AlignRight().Text($"{c.dcUnidadesPrevio:N0}");
										BodyCell(t, bg).AlignRight().Text($"{c.dcLitrosActual:N1} L");
										BodyCell(t, bg).AlignRight().Text($"{c.mImporteActual:$#,##0}").Bold();
										var (pBg, pFg, lbl) = CambioBadge(c);
										BodyCell(t, bg).AlignCenter().Background(pBg).PaddingVertical(2).PaddingHorizontal(5)
											.Text(lbl).FontSize(7.5f).Bold().FontColor(pFg);
									}
								});
							});
						}

						// 5. Últimos pedidos
						if (data.HistorialPedidos.Count > 0)
						{
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, $"HISTORIAL RECIENTE DE PEDIDOS (ÚLTIMOS {Math.Min(25, data.HistorialPedidos.Count)})");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.ConstantColumn(52);
										cd.ConstantColumn(62);
										cd.ConstantColumn(88);
										cd.RelativeColumn();
										cd.ConstantColumn(58);
										cd.ConstantColumn(68);
									});
									RenderPdfTableHeader(t, ["Folio", "Fecha", "Repartidor", "Mercancía Surtida", "Litros", "Total"]);
									var idx = 0;
									foreach (var p in data.HistorialPedidos.Take(25))
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										BodyCell(t, bg).Text($"#{p.iIdPedido}");
										BodyCell(t, bg).Text($"{p.dtFecha:dd/MM/yy}");
										BodyCell(t, bg).Text(p.vchVendedor);
										BodyCell(t, bg).Text(p.vchResumenProductos).FontSize(7.5f);
										BodyCell(t, bg).AlignRight().Text($"{p.dcLitros:N1} L");
										BodyCell(t, bg).AlignRight().Text($"{p.mImporte:$#,##0}").Bold();
									}
								});
							});
						}
					});

					page.Footer().Element(RenderFooter);
				});
			}).GeneratePdf();
		}

		/// <summary>Genera el PDF ejecutivo del Reporte General de Cartera de Clientes.</summary>
		public static byte[] BuildClientesGaleria(ClientesGaleriaReporteData data)
		{
			var res = data.Resumen;
			return Document.Create(container =>
			{
				container.Page(page =>
				{
					ConfigurePage(page, landscape: true);
					page.Header().Element(c => RenderHeader(
						c,
						"Reporte Ejecutivo de Cartera de Clientes",
						data.ResumenFiltros,
						data.EtiquetaPeriodo));

					page.Content().PaddingVertical(10).Column(col =>
					{
						col.Spacing(10);

						col.Item().Element(c => RenderKpiRow(c, new[]
						{
							("CLIENTES INCLUIDOS", $"{data.Clientes.Count}", $"Universo: {res.iTotalCatalogo}"),
							("VENTA DEL PERIODO", data.Clientes.Sum(x => x.mVentaPeriodo).ToString("$#,##0"), $"{data.Clientes.Sum(x => x.iPedidosPeriodo)} pedidos"),
							("VOLUMEN TOTAL", $"{data.Clientes.Sum(x => x.dcLitrosPeriodo):N1} L", $"{data.Clientes.Sum(x => x.dcUnidadesPeriodo):N0} unidades"),
							("SALUD DE CARTERA", $"{res.iConteoCrecimiento} subiendo", $"{res.iConteoBajando} bajando · {res.iConteoRiesgo} riesgo")
						}));

						col.Item().Table(t =>
						{
							t.ColumnsDefinition(cd =>
							{
								cd.ConstantColumn(50);
								cd.RelativeColumn(2.1f);
								cd.ConstantColumn(88);
								cd.ConstantColumn(82);
								cd.ConstantColumn(90);
								cd.ConstantColumn(68);
								cd.ConstantColumn(62);
								cd.ConstantColumn(72);
								cd.ConstantColumn(90);
								cd.ConstantColumn(86);
							});
							RenderPdfTableHeader(t, [
								"Código", "Establecimiento", "Giro", "Zona", "Repartidor",
								"Días Visita", "Litros", "Compra ($)", "Tendencia", "Última Compra"
							]);

							var idx = 0;
							foreach (var c in data.Clientes)
							{
								var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
								BodyCell(t, bg).Text(c.vchCodigo).FontSize(7.5f);
								BodyCell(t, bg).Text(c.vchNombre).Bold();
								BodyCell(t, bg).Text(c.vchGiro);
								BodyCell(t, bg).Text(c.vchZona);
								BodyCell(t, bg).Text(c.vchVendedorTitular);
								BodyCell(t, bg).Text(c.vchDiasVisita).FontSize(7.5f);
								BodyCell(t, bg).AlignRight().Text($"{c.dcLitrosPeriodo:N1} L");
								BodyCell(t, bg).AlignRight().Text($"{c.mVentaPeriodo:$#,##0}").Bold();

								var (tBg, tFg) = TendenciaColors(c.vchTendenciaClave);
								var tendTxt = c.bTienePeriodoPrevio
									? $"{(c.dcVariacionPct >= 0 ? "+" : "")}{c.dcVariacionPct:N1}%"
									: c.vchTendenciaEtiqueta;
								BodyCell(t, bg).AlignCenter().Background(tBg).PaddingVertical(2).PaddingHorizontal(4)
									.Text(tendTxt).FontSize(7.5f).Bold().FontColor(tFg);

								BodyCell(t, bg).Text(c.dtUltimaCompra.Year > 1901
									? $"{c.dtUltimaCompra:dd/MM/yy} ({c.iDiasSinComprar}d)"
									: "Sin compras").FontSize(7.5f);
							}
						});
					});

					page.Footer().Element(RenderFooter);
				});
			}).GeneratePdf();
		}

		/// <summary>Genera el PDF ejecutivo de Detalle de Distribuidor y Hoja de Ruta #1..#N.</summary>
		public static byte[] BuildDistribuidorDetalle(DistribuidorDetalleReporteData data)
		{
			var p = data.Perfil;
			return Document.Create(container =>
			{
				container.Page(page =>
				{
					ConfigurePage(page);
					page.Header().Element(c => RenderHeader(
						c,
						$"Distribuidor y Hoja de Ruta: {p.vchNombre}",
						$"Rol: {p.vchRol} · Zonas: {p.vchZona}",
						data.EtiquetaPeriodo));

					page.Content().PaddingVertical(10).Column(col =>
					{
						col.Spacing(12);

						col.Item().Element(c => RenderKpiRow(c, new[]
						{
							("VENTA NETA", p.mVentaNeta.ToString("$#,##0"), $"{(p.dcVariacionPct >= 0 ? "+" : "")}{p.dcVariacionPct:N1}% vs. previo"),
							("VOLUMEN VENDIDO", $"{p.dcLitros:N1} L", $"{p.dcUnidades:N0} unidades"),
							("PEDIDOS Y TICKET", $"{p.iPedidos} pedidos", $"Ticket prom.: {p.mTicketPromedio:$#,##0}"),
							("COBERTURA CARTERA", $"{p.iClientesAtendidos}/{p.iClientesAsignados}", $"{p.iClientesEnRiesgo} en riesgo (>21d)")
						}));

						if (data.Sabores.Count > 0)
						{
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, "SABORES Y PRESENTACIONES VENDIDAS");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.RelativeColumn();
										cd.ConstantColumn(75);
										cd.ConstantColumn(65);
										cd.ConstantColumn(70);
										cd.ConstantColumn(80);
									});
									RenderPdfTableHeader(t, ["Sabor", "Tamaño", "Unidades", "Litros", "Importe"]);
									var idx = 0;
									foreach (var s in data.Sabores)
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										BodyCell(t, bg).Text(s.vchSabor).Bold();
										BodyCell(t, bg).Text(s.vchPresentacion);
										BodyCell(t, bg).AlignRight().Text($"{s.dcUnidades:N0}");
										BodyCell(t, bg).AlignRight().Text($"{s.dcLitros:N1} L");
										BodyCell(t, bg).AlignRight().Text($"{s.mVentaNeta:$#,##0}").Bold();
									}
								});
							});
						}

						if (data.Itinerario.Count > 0)
						{
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, $"HOJA DE RUTA SECUENCIAL #1..#{data.Itinerario.Count} — {data.EtiquetaRutaActiva}");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.ConstantColumn(28);
										cd.RelativeColumn(1.8f);
										cd.RelativeColumn(1.8f);
										cd.ConstantColumn(68);
										cd.ConstantColumn(52);
										cd.ConstantColumn(82);
									});
									RenderPdfTableHeader(t, ["#", "Establecimiento", "Zona y Dirección", "Teléfono", "Hora", "Última Compra"]);
									var idx = 0;
									foreach (var stop in data.Itinerario)
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										BodyCell(t, bg).AlignCenter().Text($"{stop.iOrden}").Bold().FontColor(OrangeDeepHex);
										BodyCell(t, bg).Text(stop.vchCliente).Bold();
										BodyCell(t, bg).Text($"{stop.vchZona} · {stop.vchDireccion}").FontSize(7.5f);
										BodyCell(t, bg).Text(stop.vchTelefono).FontSize(7.5f);
										BodyCell(t, bg).Text(stop.vchHorarioHabitual);
										BodyCell(t, bg).Text(stop.dtUltimoPedido.Year > 1901
											? $"{stop.dtUltimoPedido:dd/MM/yy} {stop.mUltimoPedido:$#,##0}"
											: "Sin compras").FontSize(7.5f);
									}
								});
							});
						}
					});

					page.Footer().Element(RenderFooter);
				});
			}).GeneratePdf();
		}

		/// <summary>Genera el PDF ejecutivo del Consolidado Comparativo de Distribuidores y Rutas.</summary>
		public static byte[] BuildDistribuidoresResumen(DistribuidoresResumenReporteData data)
		{
			return Document.Create(container =>
			{
				container.Page(page =>
				{
					ConfigurePage(page, landscape: true);
					page.Header().Element(c => RenderHeader(
						c,
						"Consolidado Operativo de Distribuidores y Rutas",
						$"{data.Distribuidores.Count} distribuidores activos",
						data.EtiquetaPeriodo));

					page.Content().PaddingVertical(10).Column(col =>
					{
						col.Spacing(12);

						col.Item().Element(c => RenderKpiRow(c, new[]
						{
							("VENTA TOTAL EQUIPO", data.Distribuidores.Sum(x => x.mVentaNeta).ToString("$#,##0"), $"{data.Distribuidores.Sum(x => x.iTotalPedidos)} pedidos"),
							("VOLUMEN TOTAL", $"{data.Distribuidores.Sum(x => x.dcLitrosVendidos):N1} L", $"{data.Distribuidores.Sum(x => x.dcUnidadesVendidas):N0} unidades"),
							("RUTAS HABITUALES", $"{data.Distribuidores.Sum(x => x.iRutasAsignadas)}", "Combinaciones Zona × Día"),
							("CARTERA TITULAR", $"{data.Distribuidores.Sum(x => x.iClientesAsignados)} clientes", $"{data.Distribuidores.Sum(x => x.iClientesVisitadosPeriodo)} atendidos")
						}));

						col.Item().Table(t =>
						{
							t.ColumnsDefinition(cd =>
							{
								cd.RelativeColumn(1.4f);
								cd.ConstantColumn(95);
								cd.RelativeColumn(1.8f);
								cd.ConstantColumn(55);
								cd.ConstantColumn(75);
								cd.ConstantColumn(68);
								cd.ConstantColumn(58);
								cd.ConstantColumn(70);
								cd.ConstantColumn(75);
								cd.ConstantColumn(85);
							});
							RenderPdfTableHeader(t, [
								"Distribuidor", "Rol", "Zonas", "Rutas", "Cartera",
								"Cobertura", "Pedidos", "Ticket", "Litros", "Venta Neta"
							]);

							var idx = 0;
							foreach (var d in data.Distribuidores)
							{
								var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
								BodyCell(t, bg).Text(d.vchNombre).Bold();
								BodyCell(t, bg).Text(d.vchRol).FontSize(7.5f);
								BodyCell(t, bg).Text(d.vchZonas).FontSize(7.5f);
								BodyCell(t, bg).AlignCenter().Text($"{d.iRutasAsignadas}");
								BodyCell(t, bg).AlignCenter().Text($"{d.iClientesVisitadosPeriodo}/{d.iClientesAsignados}");
								BodyCell(t, bg).AlignRight().Text($"{d.dcCoberturaCarteraPct:N1}%");
								BodyCell(t, bg).AlignRight().Text($"{d.iTotalPedidos}");
								BodyCell(t, bg).AlignRight().Text($"{d.mTicketPromedio:$#,##0}");
								BodyCell(t, bg).AlignRight().Text($"{d.dcLitrosVendidos:N1} L");
								BodyCell(t, bg).AlignRight().Text($"{d.mVentaNeta:$#,##0}").Bold();
							}
						});
					});

					page.Footer().Element(RenderFooter);
				});
			}).GeneratePdf();
		}

		/// <summary>Genera el PDF ejecutivo del Dashboard de Inteligencia Comercial.</summary>
		public static byte[] BuildDashboardEjecutivo(DashboardEjecutivoReporteData data)
		{
			var kpis = data.EstadoGeneral.Where(x => x.vchTipoRegistro == "KPI").Take(4).ToList();
			var sabores = data.Mercado.Where(x => x.vchTipoRegistro == "SABOR").OrderByDescending(x => x.mVenta).Take(14).ToList();
			var vendedores = data.Desempeno.Where(x => x.vchTipoRegistro == "VENDEDOR").OrderByDescending(x => x.mVenta).ToList();
			var pareto = data.Clientes.Where(x => x.vchTipoRegistro == "PARETO").Take(12).ToList();

			return Document.Create(container =>
			{
				container.Page(page =>
				{
					ConfigurePage(page);
					page.Header().Element(c => RenderHeader(
						c,
						"Reporte Ejecutivo — Inteligencia Comercial",
						"Estado general, sabores vendidos, desempeño por ruta y clientes Pareto",
						data.EtiquetaPeriodo));

					page.Content().PaddingVertical(10).Column(col =>
					{
						col.Spacing(12);

						if (kpis.Count > 0)
						{
							col.Item().Element(c => RenderKpiRow(c, kpis.Select(k => (
								k.vchEtiqueta.ToUpperInvariant(),
								k.mValor != 0 ? k.mValor.ToString("$#,##0") : (k.dcValor != 0 ? k.dcValor.ToString("N1") : k.iEntero.ToString("N0")),
								string.IsNullOrWhiteSpace(k.vchSubtitulo) ? $"{k.dcVariacionPct:+0.0;-0.0;0.0}%" : k.vchSubtitulo
							)).ToArray()));
						}

						if (vendedores.Count > 0)
						{
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, "DESEMPEÑO COMERCIAL POR DISTRIBUIDOR");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.RelativeColumn();
										cd.ConstantColumn(65);
										cd.ConstantColumn(80);
										cd.ConstantColumn(75);
										cd.ConstantColumn(75);
										cd.ConstantColumn(85);
									});
									RenderPdfTableHeader(t, ["Distribuidor", "Pedidos", "Visitados", "Efectividad", "Ticket Prom.", "Venta ($)"]);
									var idx = 0;
									foreach (var v in vendedores)
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										BodyCell(t, bg).Text(v.vchVendedor).Bold();
										BodyCell(t, bg).AlignRight().Text($"{v.iPedidos}");
										BodyCell(t, bg).AlignRight().Text($"{v.iClientesVisitados}");
										BodyCell(t, bg).AlignRight().Text($"{v.dcEfectividadPct:N1}%");
										BodyCell(t, bg).AlignRight().Text($"{v.mTicketPromedio:$#,##0}");
										BodyCell(t, bg).AlignRight().Text($"{v.mVenta:$#,##0}").Bold();
									}
								});
							});
						}

						if (sabores.Count > 0)
						{
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, "RANKING DE SABORES Y PRESENTACIONES");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.RelativeColumn();
										cd.ConstantColumn(85);
										cd.ConstantColumn(85);
										cd.ConstantColumn(95);
									});
									RenderPdfTableHeader(t, ["Sabor", "Presentación", "Unidades", "Importe ($)"]);
									var idx = 0;
									foreach (var s in sabores)
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										BodyCell(t, bg).Text(s.vchSabor).Bold();
										BodyCell(t, bg).Text(s.vchPresentacion);
										BodyCell(t, bg).AlignRight().Text($"{s.dcLitros:N0}");
										BodyCell(t, bg).AlignRight().Text($"{s.mVenta:$#,##0}").Bold();
									}
								});
							});
						}

						if (pareto.Count > 0)
						{
							col.Item().Column(sec =>
							{
								sec.Spacing(4);
								RenderSectionTitle(sec, "PRINCIPALES CLIENTES PARETO DEL PERIODO");
								sec.Item().Table(t =>
								{
									t.ColumnsDefinition(cd =>
									{
										cd.RelativeColumn(1.8f);
										cd.ConstantColumn(90);
										cd.ConstantColumn(90);
										cd.ConstantColumn(95);
										cd.ConstantColumn(70);
										cd.ConstantColumn(80);
									});
									RenderPdfTableHeader(t, ["Establecimiento", "Giro", "Zona", "Repartidor", "% Venta", "Compra ($)"]);
									var idx = 0;
									foreach (var c in pareto)
									{
										var bg = idx++ % 2 == 1 ? CreamHex : "#FFFFFF";
										BodyCell(t, bg).Text(c.vchEtiqueta).Bold();
										BodyCell(t, bg).Text(c.vchSegmento);
										BodyCell(t, bg).Text(c.vchZona);
										BodyCell(t, bg).Text(c.vchVendedor);
										BodyCell(t, bg).AlignRight().Text($"{c.dcValor:N1}%");
										BodyCell(t, bg).AlignRight().Text($"{c.mValor:$#,##0}").Bold();
									}
								});
							});
						}
					});

					page.Footer().Element(RenderFooter);
				});
			}).GeneratePdf();
		}

		// =====================================================================
		// Componentes Visuales Compartidos QuestPDF (Identidad El Mirador®)
		// =====================================================================
		private static void ConfigurePage(PageDescriptor page, bool landscape = false)
		{
			page.Size(landscape ? PageSizes.Letter.Landscape() : PageSizes.Letter);
			page.MarginHorizontal(26);
			page.MarginVertical(22);
			page.PageColor(Colors.White);
			page.DefaultTextStyle(x => x.FontSize(8.5f).FontColor(InkHex));
		}

		private static void RenderHeader(IContainer container, string titulo, string subtitulo, string periodo)
		{
			container.Column(col =>
			{
				col.Item().Background(InkHex).PaddingHorizontal(14).PaddingVertical(10).Row(row =>
				{
					if (CachedLogoBytes is not null)
					{
						row.ConstantItem(38).Height(38).AlignMiddle().Image(CachedLogoBytes).FitArea();
						row.ConstantItem(10);
					}

					row.RelativeItem().AlignMiddle().Column(brand =>
					{
						brand.Item().Text("EL MIRADOR® · AGUAS FRESCAS · SANTIAGO PAPASQUIARO")
							.FontSize(8).Bold().FontColor(OrangeHex);
						brand.Item().Text(titulo).FontSize(13.5f).Bold().FontColor(Colors.White);
						brand.Item().Text(subtitulo).FontSize(8.2f).FontColor("#D6D3CE");
					});

					row.ConstantItem(155).AlignRight().AlignMiddle().Background(OrangeHex).PaddingVertical(5).PaddingHorizontal(9).Column(badge =>
					{
						badge.Item().AlignRight().Text("PERIODO ANALIZADO").FontSize(6.5f).Bold().FontColor(Colors.White);
						badge.Item().AlignRight().Text(periodo).FontSize(8.2f).Bold().FontColor(Colors.White);
					});
				});

				col.Item().Height(3).Background(OrangeHex);
			});
		}

		private static void RenderKpiRow(IContainer container, IReadOnlyList<(string Label, string Value, string Sub)> kpis)
		{
			container.Row(row =>
			{
				for (var i = 0; i < kpis.Count; i++)
				{
					if (i > 0) row.ConstantItem(8);
					var k = kpis[i];
					row.RelativeItem().Border(1).BorderColor(BorderHex).Background(CreamHex).Column(card =>
					{
						card.Item().Height(3).Background(OrangeHex);
						card.Item().Padding(8).Column(inner =>
						{
							inner.Item().Text(k.Label).FontSize(7).Bold().FontColor(MutedHex);
							inner.Item().PaddingVertical(2).Text(k.Value).FontSize(13).Bold().FontColor(InkHex);
							inner.Item().Text(k.Sub).FontSize(7.3f).FontColor(MutedHex);
						});
					});
				}
			});
		}

		private static void RenderSectionTitle(ColumnDescriptor col, string title)
		{
			col.Item().Background(OrangeSoftHex).BorderBottom(1.5f).BorderColor(OrangeHex)
				.PaddingHorizontal(8).PaddingVertical(4)
				.Text(title).FontSize(8.8f).Bold().FontColor(InkHex);
		}

		private static void RenderPdfTableHeader(TableDescriptor table, IReadOnlyList<string> headers)
		{
			table.Header(h =>
			{
				foreach (var text in headers)
				{
					h.Cell().Background(InkHex).PaddingVertical(5).PaddingHorizontal(6)
						.Text(text).FontSize(7.8f).Bold().FontColor(Colors.White);
				}
			});
		}

		private static IContainer BodyCell(TableDescriptor table, string bgHex) =>
			table.Cell().Background(bgHex).BorderBottom(0.5f).BorderColor(BorderHex).PaddingVertical(4).PaddingHorizontal(6);

		private static void RenderField(ColumnDescriptor col, string label, string value)
		{
			col.Item().Text(txt =>
			{
				txt.Span($"{label}: ").FontSize(8).Bold().FontColor(MutedHex);
				txt.Span(string.IsNullOrWhiteSpace(value) ? "—" : value).FontSize(8.2f).FontColor(InkHex);
			});
		}

		private static void RenderFooter(IContainer container)
		{
			container.BorderTop(1).BorderColor(BorderHex).PaddingTop(5).Row(row =>
			{
				row.RelativeItem().Text($"Aguas Frescas El Mirador® · Santiago Papasquiaro · Generado el {DateTime.Now:dd/MM/yyyy HH:mm}")
					.FontSize(7.5f).FontColor(MutedHex);

				row.ConstantItem(100).AlignRight().Text(txt =>
				{
					txt.Span("Página ").FontSize(7.5f).FontColor(MutedHex);
					txt.CurrentPageNumber().FontSize(7.5f).Bold().FontColor(InkHex);
					txt.Span(" de ").FontSize(7.5f).FontColor(MutedHex);
					txt.TotalPages().FontSize(7.5f).Bold().FontColor(InkHex);
				});
			});
		}

		private static (string Bg, string Fg) TendenciaColors(string clave) => clave switch
		{
			"CRECIMIENTO" => (GreenBgHex, GreenHex),
			"BAJANDO" => (AmberBgHex, AmberHex),
			"RIESGO" => (RubyBgHex, RubyHex),
			_ => (BlueBgHex, BlueHex)
		};

		private static (string Bg, string Fg, string Label) CambioBadge(ClienteEvolucionRow c) => c.vchEstadoCambio switch
		{
			"DEJO_DE_PEDIR" => (RubyBgHex, RubyHex, "Dejó de pedir"),
			"BAJO" => (AmberBgHex, AmberHex, c.bTienePeriodoPrevio ? $"Bajó {c.dcVariacionPct:N0}%" : "Bajó"),
			"SUBIO" => (GreenBgHex, GreenHex, c.bTienePeriodoPrevio ? $"Subió +{c.dcVariacionPct:N0}%" : "Subió"),
			"NUEVO_SABOR" => (BlueBgHex, BlueHex, "Nuevo sabor"),
			"IGUAL" => (OrangeSoftHex, InkHex, "Igual"),
			_ => (OrangeSoftHex, InkHex, "Activo")
		};
	}
}
