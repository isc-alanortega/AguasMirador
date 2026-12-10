namespace AguasMirador.Share.DtoModels.HandySync
{
	/// <summary>Solicitud para lanzar el probe exhaustivo de GET Handy v2.</summary>
	public class DtoProbeHandyAll
	{
		/// <summary>Empresa Engrama (default 1).</summary>
		public int iIdEmpresa { get; set; } = 1;
	}
}
