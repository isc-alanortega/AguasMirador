namespace AguasMirador.Share.DtoModels.DistribuidoresRutas
{
	/// <summary>
	/// Filtro para consultar el directorio resumen de distribuidores (TAMIA.spGetDistribuidoresResumen).
	/// </summary>
	public class DtoGetDistribuidoresResumen
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Fecha inicial del periodo a evaluar (DATE).</summary>
		public DateTime dtFechaInicio { get; set; } = DateTime.Today.AddDays(-29);

		/// <summary>Fecha final del periodo a evaluar (DATE).</summary>
		public DateTime dtFechaFin { get; set; } = DateTime.Today;
	}
}
