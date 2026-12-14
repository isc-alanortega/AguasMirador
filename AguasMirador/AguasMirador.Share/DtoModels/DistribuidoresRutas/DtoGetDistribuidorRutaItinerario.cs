namespace AguasMirador.Share.DtoModels.DistribuidoresRutas
{
	/// <summary>
	/// Parámetros para obtener el itinerario secuencial y pines GPS de una ruta (TAMIA.spGetDistribuidorRutaItinerario).
	/// </summary>
	public class DtoGetDistribuidorRutaItinerario
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del distribuidor.</summary>
		public int iIdUsuario { get; set; }

		/// <summary>Zona a filtrar (0 = todas las zonas del distribuidor).</summary>
		public int iIdZona { get; set; }

		/// <summary>Día ISO de la semana (0 = todos, 1 = Lunes .. 7 = Domingo).</summary>
		public int iDiaSemana { get; set; }

		/// <summary>Fecha específica para modo Replay cronológico real (null = orden habitual por mediana).</summary>
		public DateTime? dtFechaJornada { get; set; }
	}
}
