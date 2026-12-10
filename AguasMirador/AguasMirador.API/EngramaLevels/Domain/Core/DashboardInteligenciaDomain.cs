using EngramaCoreStandar;
using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.Share.DtoModels.DashboardInteligencia;
using AguasMirador.Share.Objects.DashboardInteligencia;

namespace AguasMirador.API.EngramaLevels.Domain.Core
{
	/// <summary>
	/// Dominio Engrama: mapea DTOs ↔ Requests TAMIA y valida respuestas SP.
	/// Mapeo explícito (sin AutoMapper) porque hay TVP Share≠Infra y fechas SQL-safe.
	/// </summary>
	public class DashboardInteligenciaDomain : IDashboardInteligenciaDomain
	{
		private readonly IDashboardInteligenciaRepository repository;
		private readonly IResponseHelper responseHelper;

		/// <summary>
		/// Inicializa repositorio y helper de validación de respuesta Engrama.
		/// </summary>
		public DashboardInteligenciaDomain(
			IDashboardInteligenciaRepository repository,
			IResponseHelper responseHelper)
		{
			this.repository = repository;
			this.responseHelper = responseHelper;
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DashboardEstadoGeneralRow>>> GetEstadoGeneral(DtoGetDashboardFiltro postModel)
		{
			try
			{
				var model = new spGetDashboardEstadoGeneral.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor
				};
				var result = await repository.spGetDashboardEstadoGeneral(model);
				return responseHelper.Validacion<spGetDashboardEstadoGeneral.Result, DashboardEstadoGeneralRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DashboardEstadoGeneralRow>>.BadResult(ex.Message, new List<DashboardEstadoGeneralRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<MetricasMercadoMermaRow>>> GetMetricasMercado(DtoGetDashboardFiltro postModel)
		{
			try
			{
				var model = new spGetMetricasMercadoYMerma.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor
				};
				var result = await repository.spGetMetricasMercadoYMerma(model);
				return responseHelper.Validacion<spGetMetricasMercadoYMerma.Result, MetricasMercadoMermaRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<MetricasMercadoMermaRow>>.BadResult(ex.Message, new List<MetricasMercadoMermaRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DesempenoVendedorRutaRow>>> GetDesempeno(DtoGetDashboardFiltro postModel)
		{
			try
			{
				var model = new spGetDesempenoVendedoresRutas.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor
				};
				var result = await repository.spGetDesempenoVendedoresRutas(model);
				return responseHelper.Validacion<spGetDesempenoVendedoresRutas.Result, DesempenoVendedorRutaRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DesempenoVendedorRutaRow>>.BadResult(ex.Message, new List<DesempenoVendedorRutaRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<ClientesCrecimientoRow>>> GetClientesCrecimiento(DtoGetDashboardFiltro postModel)
		{
			try
			{
				var model = new spGetClientesCrecimiento.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor
				};
				var result = await repository.spGetClientesCrecimiento(model);
				return responseHelper.Validacion<spGetClientesCrecimiento.Result, ClientesCrecimientoRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<ClientesCrecimientoRow>>.BadResult(ex.Message, new List<ClientesCrecimientoRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DashboardDetalleRow>>> GetProductoDetalle(DtoGetProductoDetalle postModel)
		{
			try
			{
				var model = new spGetProductoDetalle.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					vchSabor = postModel.vchSabor ?? string.Empty,
					vchPresentacion = postModel.vchPresentacion ?? string.Empty,
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor
				};
				var result = await repository.spGetProductoDetalle(model);
				return responseHelper.Validacion<spGetProductoDetalle.Result, DashboardDetalleRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DashboardDetalleRow>>.BadResult(ex.Message, new List<DashboardDetalleRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DashboardDetalleRow>>> GetRutaDetalle(DtoGetRutaDetalle postModel)
		{
			try
			{
				var model = new spGetRutaDetalle.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor
				};
				var result = await repository.spGetRutaDetalle(model);
				return responseHelper.Validacion<spGetRutaDetalle.Result, DashboardDetalleRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DashboardDetalleRow>>.BadResult(ex.Message, new List<DashboardDetalleRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DashboardDetalleRow>>> GetPedidoTicket(DtoGetPedidoTicket postModel)
		{
			try
			{
				var model = new spGetPedidoTicket.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdPedido = postModel.iIdPedido
				};
				var result = await repository.spGetPedidoTicket(model);
				return responseHelper.Validacion<spGetPedidoTicket.Result, DashboardDetalleRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DashboardDetalleRow>>.BadResult(ex.Message, new List<DashboardDetalleRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DashboardDetalleRow>>> GetClienteDetalle(DtoGetClienteDetalle postModel)
		{
			try
			{
				var model = new spGetClienteDetalle.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdCliente = postModel.iIdCliente,
					vchAgrupacion = string.IsNullOrWhiteSpace(postModel.vchAgrupacion) ? "DIA" : postModel.vchAgrupacion
				};
				var result = await repository.spGetClienteDetalle(model);
				return responseHelper.Validacion<spGetClienteDetalle.Result, DashboardDetalleRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DashboardDetalleRow>>.BadResult(ex.Message, new List<DashboardDetalleRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DashboardDetalleRow>>> GetMotivoSinVentaDetalle(DtoGetMotivoSinVentaDetalle postModel)
		{
			try
			{
				var model = new spGetMotivoSinVentaDetalle.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					vchMotivo = postModel.vchMotivo ?? string.Empty,
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor
				};
				var result = await repository.spGetMotivoSinVentaDetalle(model);
				return responseHelper.Validacion<spGetMotivoSinVentaDetalle.Result, DashboardDetalleRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DashboardDetalleRow>>.BadResult(ex.Message, new List<DashboardDetalleRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<ClientesCrecimientoRow>>> GetClientesPareto(DtoGetClientesPareto postModel)
		{
			try
			{
				var busqueda = string.IsNullOrWhiteSpace(postModel.vchBusqueda)
					? null
					: postModel.vchBusqueda.Trim();
				var model = new spGetClientesPareto.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor,
					iOffset = postModel.iOffset < 0 ? 0 : postModel.iOffset,
					iPageSize = postModel.iPageSize <= 0 ? 20 : postModel.iPageSize,
					vchBusqueda = busqueda
				};
				var result = await repository.spGetClientesPareto(model);
				return responseHelper.Validacion<spGetClientesPareto.Result, ClientesCrecimientoRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<ClientesCrecimientoRow>>.BadResult(ex.Message, new List<ClientesCrecimientoRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<ResumenOperativoMedioDia>>> GetResumenOperativo(DtoGetResumenOperativo postModel)
		{
			try
			{
				var model = new spGetResumenOperativoMedioDia.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFecha = NormalizeOptionalDate(postModel.dtFecha),
					iIdVendedor = postModel.iIdVendedor
				};

				var result = await repository.spGetResumenOperativoMedioDia(model);
				return responseHelper.Validacion<spGetResumenOperativoMedioDia.Result, ResumenOperativoMedioDia>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<ResumenOperativoMedioDia>>.BadResult(ex.Message, new List<ResumenOperativoMedioDia>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<AnalisisIACache>>> GetAnalisisIACache(DtoGetAnalisisIACache postModel)
		{
			try
			{
				var model = new spGetAnalisisIACache.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					vchClaveCache = postModel.vchClaveCache ?? string.Empty,
					vchHashEntrada = postModel.vchHashEntrada ?? string.Empty,
					vchTipo = postModel.vchTipo ?? string.Empty
				};

				var result = await repository.spGetAnalisisIACache(model);
				return responseHelper.Validacion<spGetAnalisisIACache.Result, AnalisisIACache>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<AnalisisIACache>>.BadResult(ex.Message, new List<AnalisisIACache>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<AnalisisIACache>> SaveAnalisisIACache(DtoSaveAnalisisIACache postModel)
		{
			try
			{
				// TVP Share.DTIaHallazgo ≠ Infrastructure.DTIaHallazgo: mapear a mano (patrón TestModule).
				var model = new spSaveAnalisisIACache.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					vchTipo = postModel.vchTipo ?? string.Empty,
					vchClaveCache = postModel.vchClaveCache ?? string.Empty,
					vchHashEntrada = postModel.vchHashEntrada ?? string.Empty,
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdRuta = postModel.iIdRuta,
					iIdVendedor = postModel.iIdVendedor,
					vchProveedor = postModel.vchProveedor ?? string.Empty,
					vchModelo = postModel.vchModelo ?? string.Empty,
					iTokensEntrada = postModel.iTokensEntrada,
					iTokensSalida = postModel.iTokensSalida,
					mCostoEstimado = postModel.mCostoEstimado,
					nvchJsonEntrada = postModel.nvchJsonEntrada ?? string.Empty,
					nvchJsonSalida = postModel.nvchJsonSalida ?? string.Empty,
					vchResumenCorto = postModel.vchResumenCorto ?? string.Empty,
					dtExpiracionUtc = ToSqlDate(postModel.dtExpiracionUtc),
					Hallazgos = (postModel.Hallazgos ?? Enumerable.Empty<Share.DtoModels.DashboardInteligencia.DTIaHallazgo>())
						.Select(h => new Infrastructure.Entity.DTIaHallazgo
						{
							iOrden = h.iOrden,
							vchSeccion = h.vchSeccion ?? string.Empty,
							vchSeveridad = h.vchSeveridad ?? string.Empty,
							vchCategoria = h.vchCategoria ?? string.Empty,
							vchTexto = h.vchTexto ?? string.Empty,
							vchEntidadTipo = h.vchEntidadTipo ?? string.Empty,
							iIdEntidad = h.iIdEntidad
						})
						.ToList()
				};

				var result = await repository.spSaveAnalisisIACache(model);
				var validation = responseHelper.Validacion<spSaveAnalisisIACache.Result, AnalisisIACache>(result);
				if (validation.IsSuccess)
				{
					validation.Data.vchTipo = model.vchTipo;
					validation.Data.vchClaveCache = model.vchClaveCache;
					validation.Data.vchHashEntrada = model.vchHashEntrada;
					validation.Data.vchResumenCorto = model.vchResumenCorto;
					validation.Data.vchProveedor = model.vchProveedor;
					validation.Data.vchModelo = model.vchModelo;
					validation.Data.mCostoEstimado = model.mCostoEstimado;
					validation.Data.dtExpiracionUtc = model.dtExpiracionUtc;
					validation.Data.bVigente = true;
					validation.Data.nvchJsonSalida = model.nvchJsonSalida;
				}

				return validation;
			}
			catch (Exception ex)
			{
				return Response<AnalisisIACache>.BadResult(ex.Message, new());
			}
		}

		/// <inheritdoc />
		public async Task<Response<HandySyncCursor>> SaveHandySyncCursor(DtoSaveHandySyncCursor postModel)
		{
			try
			{
				var model = new spSaveHandySyncCursor.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					vchRecurso = postModel.vchRecurso ?? string.Empty,
					vchFiltroFecha = string.IsNullOrWhiteSpace(postModel.vchFiltroFecha) ? "dateCreated" : postModel.vchFiltroFecha,
					dtCursorUtc = ToSqlDate(postModel.dtCursorUtc),
					iPagina = postModel.iPagina <= 0 ? 1 : postModel.iPagina,
					bBackfillCompleto = postModel.bBackfillCompleto,
					vchHashEstado = postModel.vchHashEstado ?? string.Empty
				};

				var result = await repository.spSaveHandySyncCursor(model);
				var validation = responseHelper.Validacion<spSaveHandySyncCursor.Result, HandySyncCursor>(result);
				if (validation.IsSuccess)
				{
					validation.Data.iIdEmpresa = model.iIdEmpresa;
					validation.Data.vchRecurso = model.vchRecurso;
				}

				return validation;
			}
			catch (Exception ex)
			{
				return Response<HandySyncCursor>.BadResult(ex.Message, new());
			}
		}

		/// <summary>Empresa seed = 1 cuando el cliente no envía iIdEmpresa.</summary>
		private static int EmpresaOrDefault(int iIdEmpresa) => iIdEmpresa <= 0 ? 1 : iIdEmpresa;

		/// <summary>Fecha opcional: null o &lt; SqlMin → null para que el SP use hoy.</summary>
		private static DateTime? NormalizeOptionalDate(DateTime? value)
		{
			if (!value.HasValue)
			{
				return null;
			}

			return value.Value < Defaults.SqlMinDate() ? null : value.Value.Date;
		}

		/// <summary>Coerce fechas CLR inválidas al mínimo Engrama (1900-01-01).</summary>
		private static DateTime ToSqlDate(DateTime value)
		{
			return value < Defaults.SqlMinDate() ? Defaults.SqlMinDate() : value;
		}
	}
}

