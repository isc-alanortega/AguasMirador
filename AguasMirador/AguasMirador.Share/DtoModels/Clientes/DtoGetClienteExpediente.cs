namespace AguasMirador.Share.DtoModels.Clientes
{
	/// <summary>
	/// Parámetros para consultar el expediente general, logística, GPS y resumen de un cliente (TAMIA.spGetClienteExpediente).
	/// </summary>
	public class DtoGetClienteExpediente
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del cliente en TAMIA.Cliente.</summary>
		public int iIdCliente { get; set; }

		/// <summary>Fecha inicial del periodo comercial.</summary>
		public DateTime dtFechaInicio { get; set; } = DateTime.Today.AddDays(-29);

		/// <summary>Fecha final del periodo comercial.</summary>
		public DateTime dtFechaFin { get; set; } = DateTime.Today;
	}
}
