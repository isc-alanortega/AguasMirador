using EngramaCoreStandar;
using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.API.EngramaLevels.Domain.Core
{
	/// <summary>
	/// Dominio Engrama del módulo Clientes: normaliza filtros de búsqueda/fechas,
	/// invoca los SPs en TAMIA y valida la salida con IResponseHelper.
	/// </summary>
	public class ClientesDomain : IClientesDomain
	{
		private readonly IClientesRepository repository;
		private readonly IResponseHelper responseHelper;

		/// <summary>
		/// Inicializa el dominio con su repositorio y validador de respuesta Engrama.
		/// </summary>
		public ClientesDomain(
			IClientesRepository repository,
			IResponseHelper responseHelper)
		{
			this.repository = repository;
			this.responseHelper = responseHelper;
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<ClienteGaleriaRow>>> GetGaleria(DtoGetClientesGaleria postModel)
		{
			try
			{
				var model = new spGetClientesGaleria.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					vchBusqueda = NormalizeOptionalText(postModel.vchBusqueda),
					iIdVendedor = postModel.iIdVendedor < 0 ? 0 : postModel.iIdVendedor,
					iIdZona = postModel.iIdZona < 0 ? 0 : postModel.iIdZona,
					iDiaSemana = postModel.iDiaSemana < 0 ? 0 : postModel.iDiaSemana,
					vchGiro = NormalizeOptionalText(postModel.vchGiro),
					vchTendencia = NormalizeOptionalText(postModel.vchTendencia),
					vchOrden = string.IsNullOrWhiteSpace(postModel.vchOrden) ? "VENTA_DESC" : postModel.vchOrden.Trim(),
					iOffset = postModel.iOffset < 0 ? 0 : postModel.iOffset,
					iPageSize = postModel.iPageSize <= 0 ? 24 : postModel.iPageSize
				};

				var result = await repository.spGetClientesGaleria(model);
				return responseHelper.Validacion<spGetClientesGaleria.Result, ClienteGaleriaRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<ClienteGaleriaRow>>.BadResult(ex.Message, new List<ClienteGaleriaRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<ClienteExpedienteRow>>> GetExpediente(DtoGetClienteExpediente postModel)
		{
			try
			{
				var model = new spGetClienteExpediente.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdCliente = postModel.iIdCliente,
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin)
				};

				var result = await repository.spGetClienteExpediente(model);
				return responseHelper.Validacion<spGetClienteExpediente.Result, ClienteExpedienteRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<ClienteExpedienteRow>>.BadResult(ex.Message, new List<ClienteExpedienteRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<ClienteEvolucionRow>>> GetEvolucionYMix(DtoGetClienteEvolucionYMix postModel)
		{
			try
			{
				var model = new spGetClienteEvolucionYMix.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdCliente = postModel.iIdCliente,
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					vchAgrupacion = string.IsNullOrWhiteSpace(postModel.vchAgrupacion) ? "SEMANA" : postModel.vchAgrupacion.Trim(),
					bHistorico = postModel.bHistorico
				};

				var result = await repository.spGetClienteEvolucionYMix(model);
				return responseHelper.Validacion<spGetClienteEvolucionYMix.Result, ClienteEvolucionRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<ClienteEvolucionRow>>.BadResult(ex.Message, new List<ClienteEvolucionRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<ClienteHistorialRow>>> GetHistorial(DtoGetClienteHistorial postModel)
		{
			try
			{
				var model = new spGetClienteHistorial.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdCliente = postModel.iIdCliente,
					dtFechaInicio = NormalizeOptionalDate(postModel.dtFechaInicio),
					dtFechaFin = NormalizeOptionalDate(postModel.dtFechaFin),
					iTopPedidos = postModel.iTopPedidos <= 0 ? 150 : postModel.iTopPedidos
				};

				var result = await repository.spGetClienteHistorial(model);
				return responseHelper.Validacion<spGetClienteHistorial.Result, ClienteHistorialRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<ClienteHistorialRow>>.BadResult(ex.Message, new List<ClienteHistorialRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<ClienteGiroResult>> SaveGiro(DtoSaveClienteGiro postModel)
		{
			try
			{
				var model = new spSaveClienteGiro.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdCliente = postModel.iIdCliente,
					vchGiro = (postModel.vchGiro ?? string.Empty).Trim(),
					vchCanal = string.IsNullOrWhiteSpace(postModel.vchCanal) ? "HORECA" : postModel.vchCanal.Trim()
				};

				var result = await repository.spSaveClienteGiro(model);
				return responseHelper.Validacion<spSaveClienteGiro.Result, ClienteGiroResult>(result);
			}
			catch (Exception ex)
			{
				return Response<ClienteGiroResult>.BadResult(ex.Message, new ClienteGiroResult());
			}
		}

		private static int EmpresaOrDefault(int iIdEmpresa) => iIdEmpresa <= 0 ? 1 : iIdEmpresa;

		private static DateTime ToSqlDate(DateTime value) =>
			value < Defaults.SqlMinDate() ? Defaults.SqlMinDate() : value.Date;

		private static DateTime? NormalizeOptionalDate(DateTime? value)
		{
			if (!value.HasValue || value.Value <= Defaults.SqlMinDate())
			{
				return null;
			}

			return value.Value.Date;
		}

		private static string? NormalizeOptionalText(string? value) =>
			string.IsNullOrWhiteSpace(value) ? null : value.Trim();
	}
}
