namespace AguasMirador.Share.DtoModels.DistribuidoresRutas
{
	/// <summary>
	/// Parámetros para consultar el perfil completo, mix de productos y rutas de un distribuidor (TAMIA.spGetDistribuidorPerfil).
	/// </summary>
	public class DtoGetDistribuidorPerfil
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del distribuidor / usuario en TAMIA.Usuario.</summary>
		public int iIdUsuario { get; set; }

		/// <summary>Fecha inicial del periodo de análisis.</summary>
		public DateTime dtFechaInicio { get; set; } = DateTime.Today.AddDays(-29);

		/// <summary>Fecha final del periodo de análisis.</summary>
		public DateTime dtFechaFin { get; set; } = DateTime.Today;
	}
}
