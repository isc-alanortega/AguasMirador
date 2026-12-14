namespace AguasMirador.Share.DtoModels.Clientes
{
	/// <summary>
	/// Parámetros para consultar las estadísticas de evolución temporal y cambios por sabor/presentación (TAMIA.spGetClienteEvolucionYMix).
	/// </summary>
	public class DtoGetClienteEvolucionYMix
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del cliente.</summary>
		public int iIdCliente { get; set; }

		/// <summary>Fecha inicial del periodo a analizar.</summary>
		public DateTime dtFechaInicio { get; set; } = DateTime.Today.AddDays(-29);

		/// <summary>Fecha final del periodo a analizar.</summary>
		public DateTime dtFechaFin { get; set; } = DateTime.Today;

		/// <summary>Agrupación temporal de la gráfica ('DIA', 'SEMANA', 'MES').</summary>
		public string vchAgrupacion { get; set; } = "SEMANA";

		/// <summary>Indica si se solicita todo el histórico completo del cliente.</summary>
		public bool bHistorico { get; set; }
	}
}
