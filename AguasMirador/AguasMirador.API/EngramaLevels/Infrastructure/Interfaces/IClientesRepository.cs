using AguasMirador.API.EngramaLevels.Infrastructure.Entity;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Interfaces
{
	/// <summary>
	/// Contrato de repositorio Engrama para los procedimientos almacenados del módulo Clientes en TAMIA.
	/// </summary>
	public interface IClientesRepository
	{
		/// <summary>Ejecuta TAMIA.spGetClientesGaleria.</summary>
		Task<IEnumerable<spGetClientesGaleria.Result>> spGetClientesGaleria(spGetClientesGaleria.Request model);

		/// <summary>Ejecuta TAMIA.spGetClienteExpediente.</summary>
		Task<IEnumerable<spGetClienteExpediente.Result>> spGetClienteExpediente(spGetClienteExpediente.Request model);

		/// <summary>Ejecuta TAMIA.spGetClienteEvolucionYMix.</summary>
		Task<IEnumerable<spGetClienteEvolucionYMix.Result>> spGetClienteEvolucionYMix(spGetClienteEvolucionYMix.Request model);

		/// <summary>Ejecuta TAMIA.spGetClienteHistorial.</summary>
		Task<IEnumerable<spGetClienteHistorial.Result>> spGetClienteHistorial(spGetClienteHistorial.Request model);

		/// <summary>Ejecuta TAMIA.spSaveClienteGiro.</summary>
		Task<spSaveClienteGiro.Result> spSaveClienteGiro(spSaveClienteGiro.Request model);
	}
}
