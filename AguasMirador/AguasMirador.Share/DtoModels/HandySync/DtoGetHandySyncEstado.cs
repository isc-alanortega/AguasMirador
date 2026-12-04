namespace AguasMirador.Share.DtoModels.HandySync
{
	/// <summary>
	/// Consulta el estado de la sincronización Handy. Ruta: api/HandySync/PostGetEstado.
	/// </summary>
	public class DtoGetHandySyncEstado
	{
		/// <summary>Empresa (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;
	}
}
