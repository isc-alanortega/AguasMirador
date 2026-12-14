using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.Reportes;
using AguasMirador.Share.Objects.Reportes;

namespace AguasMirador.API.EngramaLevels.Domain.Interfaces
{
	/// <summary>
	/// Contrato de dominio Engrama para generación de reportes ejecutivos (PDF y Excel) y envío por correo.
	/// </summary>
	public interface IReportesDomain
	{
		/// <summary>Genera el reporte solicitado en formato PDF o Excel (.xlsx).</summary>
		Task<Response<ReporteArchivoResult>> GenerarReporte(DtoGenerarReporte postModel);

		/// <summary>Genera los adjuntos solicitados y los envía por correo electrónico (o valida su preparación).</summary>
		Task<Response<ReporteCorreoResult>> EnviarCorreo(DtoEnviarReporteCorreo postModel);
	}
}
