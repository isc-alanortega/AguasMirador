namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Filtro para desglose de clientes de un motivo sin venta.
	/// </summary>
	public class DtoGetMotivoSinVentaDetalle
	{
		/// <summary>Empresa multi-tenant (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Inicio del periodo de negocio.</summary>
		public DateTime dtFechaInicio { get; set; }

		/// <summary>Fin del periodo de negocio.</summary>
		public DateTime dtFechaFin { get; set; }

		/// <summary>Texto del motivo (ResultadoVisita.vchDescripcion normalizado).</summary>
		public string vchMotivo { get; set; } = string.Empty;

		/// <summary>Ruta; 0 = todas.</summary>
		public int iIdRuta { get; set; }

		/// <summary>Vendedor; 0 = todos.</summary>
		public int iIdVendedor { get; set; }
	}
}
