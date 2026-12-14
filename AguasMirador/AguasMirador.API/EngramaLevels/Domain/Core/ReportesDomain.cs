using System.Text.RegularExpressions;

using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.Services.Reportes;
using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.DtoModels.DashboardInteligencia;
using AguasMirador.Share.DtoModels.DistribuidoresRutas;
using AguasMirador.Share.DtoModels.Reportes;
using AguasMirador.Share.Objects.Clientes;
using AguasMirador.Share.Objects.DistribuidoresRutas;
using AguasMirador.Share.Objects.Reportes;

namespace AguasMirador.API.EngramaLevels.Domain.Core
{
	/// <summary>
	/// Dominio Engrama orquestador de Reportes Ejecutivos (PDF QuestPDF y Excel ClosedXML) y envío por correo.
	/// Reutiliza los dominios de Clientes, Distribuidores y Dashboard sin acceder directamente a SQL.
	/// </summary>
	public class ReportesDomain : IReportesDomain
	{
		private const string PdfMime = "application/pdf";
		private const string ExcelMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

		private readonly IClientesDomain _clientesDomain;
		private readonly IDistribuidoresRutasDomain _distribuidoresDomain;
		private readonly IDashboardInteligenciaDomain _dashboardDomain;
		private readonly IReporteEmailService _emailService;

		/// <summary>Inicializa el dominio de reportes con los dominios operativos y el servicio de correo.</summary>
		public ReportesDomain(
			IClientesDomain clientesDomain,
			IDistribuidoresRutasDomain distribuidoresDomain,
			IDashboardInteligenciaDomain dashboardDomain,
			IReporteEmailService emailService)
		{
			_clientesDomain = clientesDomain;
			_distribuidoresDomain = distribuidoresDomain;
			_dashboardDomain = dashboardDomain;
			_emailService = emailService;
		}

		/// <inheritdoc />
		public async Task<Response<ReporteArchivoResult>> GenerarReporte(DtoGenerarReporte postModel)
		{
			try
			{
				var esExcel = string.Equals(postModel.vchFormato?.Trim(), "EXCEL", StringComparison.OrdinalIgnoreCase);
				var ext = esExcel ? "xlsx" : "pdf";
				var mime = esExcel ? ExcelMime : PdfMime;
				var tipo = (postModel.vchTipoReporte ?? string.Empty).Trim().ToUpperInvariant();
				var etiquetaPeriodo = ConstruirEtiquetaPeriodo(postModel);

				byte[] bytes;
				string baseName;

				switch (tipo)
				{
					case "CLIENTE_EXPEDIENTE":
					{
						var data = await CargarDatosExpedienteClienteAsync(postModel, etiquetaPeriodo);
						bytes = esExcel
							? MiradorExcelReportGenerator.BuildClienteExpediente(data)
							: MiradorPdfReportGenerator.BuildClienteExpediente(data);
						baseName = $"Expediente_{LimpiarNombreArchivo(data.Ficha.vchNombre)}_{DateTime.Today:yyyyMMdd}";
						break;
					}

					case "CLIENTES_GALERIA":
					{
						var data = await CargarDatosGaleriaClientesAsync(postModel, etiquetaPeriodo);
						bytes = esExcel
							? MiradorExcelReportGenerator.BuildClientesGaleria(data)
							: MiradorPdfReportGenerator.BuildClientesGaleria(data);
						baseName = $"Cartera_Clientes_ElMirador_{DateTime.Today:yyyyMMdd}";
						break;
					}

					case "DISTRIBUIDOR_DETALLE":
					{
						var data = await CargarDatosDistribuidorDetalleAsync(postModel, etiquetaPeriodo);
						bytes = esExcel
							? MiradorExcelReportGenerator.BuildDistribuidorDetalle(data)
							: MiradorPdfReportGenerator.BuildDistribuidorDetalle(data);
						baseName = $"Distribuidor_{LimpiarNombreArchivo(data.Perfil.vchNombre)}_{DateTime.Today:yyyyMMdd}";
						break;
					}

					case "DISTRIBUIDORES_RESUMEN":
					{
						var data = await CargarDatosDistribuidoresResumenAsync(postModel, etiquetaPeriodo);
						bytes = esExcel
							? MiradorExcelReportGenerator.BuildDistribuidoresResumen(data)
							: MiradorPdfReportGenerator.BuildDistribuidoresResumen(data);
						baseName = $"Consolidado_Distribuidores_Rutas_{DateTime.Today:yyyyMMdd}";
						break;
					}

					default:
					{
						var data = await CargarDatosDashboardAsync(postModel, etiquetaPeriodo);
						bytes = esExcel
							? MiradorExcelReportGenerator.BuildDashboardEjecutivo(data)
							: MiradorPdfReportGenerator.BuildDashboardEjecutivo(data);
						baseName = $"Inteligencia_Comercial_ElMirador_{DateTime.Today:yyyyMMdd}";
						break;
					}
				}

				return new Response<ReporteArchivoResult>
				{
					IsSuccess = true,
					Message = string.Empty,
					Data = new ReporteArchivoResult
					{
						vchNombreArchivo = $"{baseName}.{ext}",
						vchContentType = mime,
						vchBase64 = Convert.ToBase64String(bytes)
					}
				};
			}
			catch (Exception ex)
			{
				return Response<ReporteArchivoResult>.BadResult(
					$"No fue posible generar el reporte: {ex.Message}",
					new ReporteArchivoResult());
			}
		}

		/// <inheritdoc />
		public async Task<Response<ReporteCorreoResult>> EnviarCorreo(DtoEnviarReporteCorreo postModel)
		{
			try
			{
				var formato = (postModel.vchAdjuntoFormato ?? "AMBOS").Trim().ToUpperInvariant();
				var adjuntos = new List<ReporteArchivoResult>();

				if (formato is "PDF" or "AMBOS")
				{
					var reqPdf = ClonarConFormato(postModel.Reporte, "PDF");
					var resPdf = await GenerarReporte(reqPdf);
					if (!resPdf.IsSuccess || string.IsNullOrWhiteSpace(resPdf.Data?.vchBase64))
					{
						return Response<ReporteCorreoResult>.BadResult(resPdf.Message, new ReporteCorreoResult());
					}
					adjuntos.Add(resPdf.Data);
				}

				if (formato is "EXCEL" or "AMBOS")
				{
					var reqXls = ClonarConFormato(postModel.Reporte, "EXCEL");
					var resXls = await GenerarReporte(reqXls);
					if (!resXls.IsSuccess || string.IsNullOrWhiteSpace(resXls.Data?.vchBase64))
					{
						return Response<ReporteCorreoResult>.BadResult(resXls.Message, new ReporteCorreoResult());
					}
					adjuntos.Add(resXls.Data);
				}

				var resultado = await _emailService.EnviarReporteAsync(
					postModel.vchDestinatarios,
					postModel.vchAsunto,
					postModel.vchMensaje,
					adjuntos);

				return new Response<ReporteCorreoResult>
				{
					IsSuccess = true,
					Message = resultado.vchDetalle,
					Data = resultado
				};
			}
			catch (Exception ex)
			{
				return Response<ReporteCorreoResult>.BadResult(
					$"Error al procesar envío por correo: {ex.Message}",
					new ReporteCorreoResult());
			}
		}

		// =====================================================================
		// Carga orquestada de datos para cada tipo de reporte
		// =====================================================================
		private async Task<ClienteExpedienteReporteData> CargarDatosExpedienteClienteAsync(DtoGenerarReporte req, string etiquetaPeriodo)
		{
			var expTask = _clientesDomain.GetExpediente(new DtoGetClienteExpediente
			{
				iIdEmpresa = req.iIdEmpresa,
				iIdCliente = req.iIdCliente,
				dtFechaInicio = req.dtFechaInicio,
				dtFechaFin = req.dtFechaFin
			});

			var evoTask = _clientesDomain.GetEvolucionYMix(new DtoGetClienteEvolucionYMix
			{
				iIdEmpresa = req.iIdEmpresa,
				iIdCliente = req.iIdCliente,
				dtFechaInicio = req.dtFechaInicio,
				dtFechaFin = req.dtFechaFin,
				vchAgrupacion = string.IsNullOrWhiteSpace(req.vchAgrupacion) ? "SEMANA" : req.vchAgrupacion,
				bHistorico = req.bHistorico
			});

			var histTask = _clientesDomain.GetHistorial(new DtoGetClienteHistorial
			{
				iIdEmpresa = req.iIdEmpresa,
				iIdCliente = req.iIdCliente,
				dtFechaInicio = null,
				dtFechaFin = null,
				iTopPedidos = 150
			});

			await Task.WhenAll(expTask, evoTask, histTask);

			var expRows = (await expTask).Data?.ToList() ?? new List<ClienteExpedienteRow>();
			var evoRows = (await evoTask).Data?.ToList() ?? new List<ClienteEvolucionRow>();
			var histRows = (await histTask).Data?.ToList() ?? new List<ClienteHistorialRow>();

			var ficha = expRows.FirstOrDefault(r => r.vchTipoRegistro == "FICHA")
				?? new ClienteExpedienteRow { iIdCliente = req.iIdCliente, vchNombre = $"Cliente #{req.iIdCliente}" };

			return new ClienteExpedienteReporteData
			{
				EtiquetaPeriodo = etiquetaPeriodo,
				FechaInicio = req.dtFechaInicio,
				FechaFin = req.dtFechaFin,
				Ficha = ficha,
				DiasSemana = expRows.Where(r => r.vchTipoRegistro == "DIA_SEMANA").OrderBy(r => r.iDiaSemana).ToList(),
				MotivosVisita = expRows.Where(r => r.vchTipoRegistro == "MOTIVO_VISITA").ToList(),
				KpiEvolucion = evoRows.FirstOrDefault(r => r.vchTipoRegistro == "KPI_PERIODO"),
				SerieEvolucion = evoRows.Where(r => r.vchTipoRegistro == "SERIE").OrderBy(r => r.dtFechaBucket).ToList(),
				CambiosProductos = evoRows.Where(r => r.vchTipoRegistro == "CAMBIO_PRODUCTO").ToList(),
				RankingSabores = histRows.Where(r => r.vchTipoRegistro == "RANKING_SABOR").ToList(),
				HistorialPedidos = histRows.Where(r => r.vchTipoRegistro == "PEDIDO").ToList(),
				VisitasSinVenta = histRows.Where(r => r.vchTipoRegistro == "VISITA_SIN_VENTA").ToList()
			};
		}

		private async Task<ClientesGaleriaReporteData> CargarDatosGaleriaClientesAsync(DtoGenerarReporte req, string etiquetaPeriodo)
		{
			var todosClientes = new List<ClienteGaleriaRow>();
			ClienteGaleriaRow? resumen = null;
			var offset = 0;
			const int pageSize = 200;

			while (true)
			{
				var pageResp = await _clientesDomain.GetGaleria(new DtoGetClientesGaleria
				{
					iIdEmpresa = req.iIdEmpresa,
					dtFechaInicio = req.dtFechaInicio,
					dtFechaFin = req.dtFechaFin,
					vchBusqueda = req.vchBusqueda,
					iIdVendedor = req.iIdVendedor,
					iIdZona = req.iIdZona,
					iDiaSemana = req.iDiaSemana,
					vchGiro = req.vchGiro,
					vchTendencia = req.vchTendencia,
					vchOrden = req.vchOrden,
					iOffset = offset,
					iPageSize = pageSize
				});

				var rows = pageResp.Data?.ToList() ?? new List<ClienteGaleriaRow>();
				resumen ??= rows.FirstOrDefault(r => r.vchTipoRegistro == "RESUMEN");
				var lote = rows.Where(r => r.vchTipoRegistro == "CLIENTE").ToList();
				todosClientes.AddRange(lote);

				var totalEsperado = resumen?.iTotalFiltrado ?? 0;
				if (lote.Count < pageSize || todosClientes.Count >= totalEsperado)
				{
					break;
				}

				offset += pageSize;
			}

			var partesFiltro = new List<string>();
			if (!string.IsNullOrWhiteSpace(req.vchBusqueda)) partesFiltro.Add($"Búsqueda: '{req.vchBusqueda}'");
			if (!string.IsNullOrWhiteSpace(req.vchGiro) && req.vchGiro != "TODOS") partesFiltro.Add($"Giro: {req.vchGiro}");
			if (!string.IsNullOrWhiteSpace(req.vchTendencia)) partesFiltro.Add($"Tendencia: {req.vchTendencia}");
			if (req.iDiaSemana > 0) partesFiltro.Add($"Día visita: #{req.iDiaSemana}");

			return new ClientesGaleriaReporteData
			{
				EtiquetaPeriodo = etiquetaPeriodo,
				FechaInicio = req.dtFechaInicio,
				FechaFin = req.dtFechaFin,
				ResumenFiltros = partesFiltro.Count == 0 ? "Cartera activa completa" : string.Join(" · ", partesFiltro),
				Resumen = resumen ?? new ClienteGaleriaRow { iTotalFiltrado = todosClientes.Count, iTotalCatalogo = todosClientes.Count },
				Clientes = todosClientes
			};
		}

		private async Task<DistribuidorDetalleReporteData> CargarDatosDistribuidorDetalleAsync(DtoGenerarReporte req, string etiquetaPeriodo)
		{
			var perfilResp = await _distribuidoresDomain.GetPerfil(new DtoGetDistribuidorPerfil
			{
				iIdEmpresa = req.iIdEmpresa,
				iIdUsuario = req.iIdVendedor,
				dtFechaInicio = req.dtFechaInicio,
				dtFechaFin = req.dtFechaFin
			});

			var perfilRows = perfilResp.Data?.ToList() ?? new List<DistribuidorPerfilRow>();
			var perfil = perfilRows.FirstOrDefault(r => r.vchTipoRegistro == "PERFIL")
				?? new DistribuidorPerfilRow { iIdUsuario = req.iIdVendedor, vchNombre = $"Distribuidor #{req.iIdVendedor}" };
			var sabores = perfilRows.Where(r => r.vchTipoRegistro == "PRODUCTO").ToList();
			var rutas = perfilRows.Where(r => r.vchTipoRegistro == "RUTA_HABITUAL").ToList();

			var idZonaRuta = req.iIdZona;
			var idDiaRuta = req.iDiaSemana;
			var etiquetaRuta = "Itinerario principal";

			if (req.dtFechaJornada.HasValue)
			{
				etiquetaRuta = $"Corrida real del {req.dtFechaJornada.Value:dd/MM/yyyy}";
			}
			else if (idZonaRuta == 0 && idDiaRuta == 0 && rutas.Count > 0)
			{
				var primera = rutas[0];
				idZonaRuta = primera.iIdZona;
				idDiaRuta = primera.iDiaSemana;
				etiquetaRuta = $"{primera.vchDiaSemana} · {primera.vchZona}";
			}
			else if (idZonaRuta > 0 || idDiaRuta > 0)
			{
				var match = rutas.FirstOrDefault(r => r.iIdZona == idZonaRuta && r.iDiaSemana == idDiaRuta);
				if (match is not null)
				{
					etiquetaRuta = $"{match.vchDiaSemana} · {match.vchZona}";
				}
			}

			var itinTask = _distribuidoresDomain.GetItinerario(new DtoGetDistribuidorRutaItinerario
			{
				iIdEmpresa = req.iIdEmpresa,
				iIdUsuario = req.iIdVendedor,
				iIdZona = idZonaRuta,
				iDiaSemana = idDiaRuta,
				dtFechaJornada = req.dtFechaJornada
			});

			var cartTask = _distribuidoresDomain.GetCartera(new DtoGetDistribuidorCartera
			{
				iIdEmpresa = req.iIdEmpresa,
				iIdUsuario = req.iIdVendedor,
				dtFechaInicio = req.dtFechaInicio,
				dtFechaFin = req.dtFechaFin
			});

			await Task.WhenAll(itinTask, cartTask);

			return new DistribuidorDetalleReporteData
			{
				EtiquetaPeriodo = etiquetaPeriodo,
				FechaInicio = req.dtFechaInicio,
				FechaFin = req.dtFechaFin,
				EtiquetaRutaActiva = etiquetaRuta,
				Perfil = perfil,
				Sabores = sabores,
				RutasHabituales = rutas,
				Itinerario = (await itinTask).Data?.ToList() ?? new List<DistribuidorParadaRow>(),
				Cartera = (await cartTask).Data?.ToList() ?? new List<DistribuidorCarteraRow>()
			};
		}

		private async Task<DistribuidoresResumenReporteData> CargarDatosDistribuidoresResumenAsync(DtoGenerarReporte req, string etiquetaPeriodo)
		{
			var resp = await _distribuidoresDomain.GetResumen(new DtoGetDistribuidoresResumen
			{
				iIdEmpresa = req.iIdEmpresa,
				dtFechaInicio = req.dtFechaInicio,
				dtFechaFin = req.dtFechaFin
			});

			return new DistribuidoresResumenReporteData
			{
				EtiquetaPeriodo = etiquetaPeriodo,
				FechaInicio = req.dtFechaInicio,
				FechaFin = req.dtFechaFin,
				Distribuidores = resp.Data?.ToList() ?? new List<DistribuidorResumenRow>()
			};
		}

		private async Task<DashboardEjecutivoReporteData> CargarDatosDashboardAsync(DtoGenerarReporte req, string etiquetaPeriodo)
		{
			var filtro = new DtoGetDashboardFiltro
			{
				iIdEmpresa = req.iIdEmpresa <= 0 ? 1 : req.iIdEmpresa,
				dtFechaInicio = req.dtFechaInicio,
				dtFechaFin = req.dtFechaFin,
				iIdRuta = req.iIdRuta,
				iIdVendedor = req.iIdVendedor
			};

			var tEstado = _dashboardDomain.GetEstadoGeneral(filtro);
			var tMercado = _dashboardDomain.GetMetricasMercado(filtro);
			var tDesemp = _dashboardDomain.GetDesempeno(filtro);
			var tClientes = _dashboardDomain.GetClientesCrecimiento(filtro);

			await Task.WhenAll(tEstado, tMercado, tDesemp, tClientes);

			return new DashboardEjecutivoReporteData
			{
				EtiquetaPeriodo = etiquetaPeriodo,
				FechaInicio = req.dtFechaInicio,
				FechaFin = req.dtFechaFin,
				EstadoGeneral = (await tEstado).Data?.ToList() ?? new(),
				Mercado = (await tMercado).Data?.ToList() ?? new(),
				Desempeno = (await tDesemp).Data?.ToList() ?? new(),
				Clientes = (await tClientes).Data?.ToList() ?? new()
			};
		}

		private static string ConstruirEtiquetaPeriodo(DtoGenerarReporte req)
		{
			if (req.bHistorico)
			{
				return "Histórico completo";
			}

			if (!string.IsNullOrWhiteSpace(req.vchEtiquetaPeriodo))
			{
				return $"{req.vchEtiquetaPeriodo} ({req.dtFechaInicio:dd/MM/yyyy} – {req.dtFechaFin:dd/MM/yyyy})";
			}

			return $"{req.dtFechaInicio:dd/MM/yyyy} – {req.dtFechaFin:dd/MM/yyyy}";
		}

		private static string LimpiarNombreArchivo(string? nombre)
		{
			if (string.IsNullOrWhiteSpace(nombre)) return "Reporte";
			var clean = Regex.Replace(nombre.Trim(), @"[^a-zA-Z0-9áéíóúÁÉÍÓÚñÑ]+", "_").Trim('_');
			return clean.Length > 36 ? clean[..36] : clean;
		}

		private static DtoGenerarReporte ClonarConFormato(DtoGenerarReporte src, string formato) => new()
		{
			iIdEmpresa = src.iIdEmpresa,
			vchTipoReporte = src.vchTipoReporte,
			vchFormato = formato,
			dtFechaInicio = src.dtFechaInicio,
			dtFechaFin = src.dtFechaFin,
			vchEtiquetaPeriodo = src.vchEtiquetaPeriodo,
			iIdCliente = src.iIdCliente,
			iIdVendedor = src.iIdVendedor,
			iIdZona = src.iIdZona,
			iIdRuta = src.iIdRuta,
			iDiaSemana = src.iDiaSemana,
			dtFechaJornada = src.dtFechaJornada,
			vchBusqueda = src.vchBusqueda,
			vchGiro = src.vchGiro,
			vchTendencia = src.vchTendencia,
			vchOrden = src.vchOrden,
			vchAgrupacion = src.vchAgrupacion,
			bHistorico = src.bHistorico
		};
	}
}
