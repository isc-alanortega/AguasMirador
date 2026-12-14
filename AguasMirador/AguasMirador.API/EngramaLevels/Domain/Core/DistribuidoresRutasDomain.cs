using EngramaCoreStandar;
using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.Share.DtoModels.DistribuidoresRutas;
using AguasMirador.Share.Objects.DistribuidoresRutas;

namespace AguasMirador.API.EngramaLevels.Domain.Core
{
	/// <summary>
	/// Dominio Engrama del módulo Distribuidores y Rutas: normaliza filtros de fecha,
	/// invoca los SPs en TAMIA y valida la salida con IResponseHelper.
	/// </summary>
	public class DistribuidoresRutasDomain : IDistribuidoresRutasDomain
	{
		private readonly IDistribuidoresRutasRepository repository;
		private readonly IResponseHelper responseHelper;

		/// <summary>
		/// Inicializa el dominio con su repositorio y validador de respuesta Engrama.
		/// </summary>
		public DistribuidoresRutasDomain(
			IDistribuidoresRutasRepository repository,
			IResponseHelper responseHelper)
		{
			this.repository = repository;
			this.responseHelper = responseHelper;
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DistribuidorResumenRow>>> GetResumen(DtoGetDistribuidoresResumen postModel)
		{
			try
			{
				var model = new spGetDistribuidoresResumen.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin)
				};

				var result = await repository.spGetDistribuidoresResumen(model);
				return responseHelper.Validacion<spGetDistribuidoresResumen.Result, DistribuidorResumenRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DistribuidorResumenRow>>.BadResult(ex.Message, new List<DistribuidorResumenRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DistribuidorPerfilRow>>> GetPerfil(DtoGetDistribuidorPerfil postModel)
		{
			try
			{
				var model = new spGetDistribuidorPerfil.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdUsuario = postModel.iIdUsuario,
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin)
				};

				var result = await repository.spGetDistribuidorPerfil(model);
				return responseHelper.Validacion<spGetDistribuidorPerfil.Result, DistribuidorPerfilRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DistribuidorPerfilRow>>.BadResult(ex.Message, new List<DistribuidorPerfilRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DistribuidorParadaRow>>> GetItinerario(DtoGetDistribuidorRutaItinerario postModel)
		{
			try
			{
				var model = new spGetDistribuidorRutaItinerario.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdUsuario = postModel.iIdUsuario,
					iIdZona = postModel.iIdZona < 0 ? 0 : postModel.iIdZona,
					iDiaSemana = postModel.iDiaSemana < 0 ? 0 : postModel.iDiaSemana,
					dtFechaJornada = NormalizeOptionalDate(postModel.dtFechaJornada)
				};

				var result = await repository.spGetDistribuidorRutaItinerario(model);
				return responseHelper.Validacion<spGetDistribuidorRutaItinerario.Result, DistribuidorParadaRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DistribuidorParadaRow>>.BadResult(ex.Message, new List<DistribuidorParadaRow>());
			}
		}

		/// <inheritdoc />
		public async Task<Response<IEnumerable<DistribuidorCarteraRow>>> GetCartera(DtoGetDistribuidorCartera postModel)
		{
			try
			{
				var busqueda = string.IsNullOrWhiteSpace(postModel.vchBusqueda)
					? null
					: postModel.vchBusqueda.Trim();

				var model = new spGetDistribuidorCartera.Request
				{
					iIdEmpresa = EmpresaOrDefault(postModel.iIdEmpresa),
					iIdUsuario = postModel.iIdUsuario,
					dtFechaInicio = ToSqlDate(postModel.dtFechaInicio),
					dtFechaFin = ToSqlDate(postModel.dtFechaFin),
					iIdZona = postModel.iIdZona < 0 ? 0 : postModel.iIdZona,
					vchBusqueda = busqueda
				};

				var result = await repository.spGetDistribuidorCartera(model);
				return responseHelper.Validacion<spGetDistribuidorCartera.Result, DistribuidorCarteraRow>(result);
			}
			catch (Exception ex)
			{
				return Response<IEnumerable<DistribuidorCarteraRow>>.BadResult(ex.Message, new List<DistribuidorCarteraRow>());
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
	}
}
